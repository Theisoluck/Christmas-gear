using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Dorian. Pivote en los pies. Se mueve relativo a la cámara activa.
    [RequireComponent(typeof(CharacterController))]
    public class Jugador : MonoBehaviour
    {
        public const int MaxBolas = 3;
        const float Radio = 0.2f;
        const float VelCaminar = 2.4f, VelCorrer = 4.8f, VelAgachado = 1.3f, VelArrastrado = 0.7f;
        const float AlturaPie = 1.35f, AlturaAgachado = 0.85f, AlturaArrastrado = 0.4f;
        const float IntervaloRuido = 0.35f;
        const float DistanciaGolpe = 1.4f, AnguloGolpe = 70f;

        public static Jugador Actual { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => Actual = null;

        public bool LeerTeclado = true;
        public Transform Visual;
        public int BolasNieve;
        /// Lleva una caja de regalo (puesta o no).
        public bool TieneCaja;
        public Transform CajaVisual;

        public Postura Postura { get; private set; } = Postura.DePie;
        public bool Escondido { get; private set; }
        public bool EscondidoEfectivo => Escondido && !vistoAlEsconderse;
        public bool EnCobertura { get; private set; }
        /// Tiene la caja de regalo puesta encima.
        public bool ConCaja { get; private set; }
        /// La caja protege si nadie lo vio ponérsela y la alerta no está activa.
        public bool CajaEfectiva => ConCaja && !vistoConCaja && !(DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase == FaseAlerta.Alerta);
        public bool Corriendo { get; private set; }
        public bool Moviendose { get; private set; }
        public string AccionDisponible { get; private set; } = "";
        /// Punto que los guardias intentan ver: la parte alta de Dorian según su postura.
        public Vector3 Centro => transform.position + Vector3.up * (controlador.height * 0.85f);

        CharacterController controlador;
        readonly RetencionDireccion retencion = new RetencionDireccion();
        bool vistoAlEsconderse;
        bool vistoConCaja;
        MontonRegalos montonCerca;
        Vector3 normalCobertura;
        float velocidadVertical;
        float tiempoRuido;
        float tiempoPaso;
        MonticuloNieve monticuloCerca;
        readonly Collider[] buffer = new Collider[16];
        MaterialPropertyBlock bloque;
        const float FactorOscuro = 0.55f;

        void Awake()
        {
            controlador = GetComponent<CharacterController>();
            AplicarAltura(AlturaPie);
        }

        void OnEnable() => Actual = this;
        void OnDisable() { if (Actual == this) Actual = null; }

        /// Le dio el taser de un guardia: el modelo tiembla aunque el juego quede detenido.
        public bool Electrocutado { get; private set; }
        Transform temblando;
        Vector3 basePosTemblor;

        public void Electrocutar()
        {
            if (Electrocutado) return;
            Electrocutado = true;
            temblando = ConCaja ? CajaVisual : Visual;
            if (temblando != null) basePosTemblor = temblando.localPosition;
        }

        void LateUpdate()
        {
            if (!Electrocutado || temblando == null) return;
            float t = Time.unscaledTime * 90f;
            temblando.localPosition = basePosTemblor + new Vector3(Mathf.Sin(t) * 0.03f, 0f, Mathf.Cos(t * 1.3f) * 0.03f);
        }

        void Update()
        {
            if (!GestorJuego.PermiteControl) return;
            float dt = Time.deltaTime;
            BuscarCercanos();
            ActualizarEscondite();

            if (!LeerTeclado) return;

            if (Controles.Presionado(Controles.Caja))
            {
                if (ConCaja) QuitarseCaja();
                else PonerseCaja();
            }
            if (!ConCaja)
            {
                if (Controles.Presionado(Controles.Agacharse))
                    CambiarPostura(Postura == Postura.DePie ? Postura.Agachado : Postura == Postura.Agachado ? Postura.DePie : Postura.Agachado);
                if (Controles.Presionado(Controles.Arrastrarse))
                    CambiarPostura(Postura == Postura.Arrastrado ? Postura.Agachado : Postura.Arrastrado);
                if (Controles.Presionado(Controles.Cobertura))
                    AlternarCobertura();
                if (Controles.Presionado(Controles.Lanzar))
                    Lanzar();
            }
            if (Controles.Presionado(Controles.Accion))
                Accion();

            Mover(Controles.Direccion(), Controles.Mantenido(Controles.Correr), dt);
        }

        public void Mover(Vector2 entrada, bool correr, float dt)
        {
            var cam = Camera.main;
            float yaw = cam != null ? cam.transform.eulerAngles.y : 0f;
            Vector3 dir = retencion.Actualizar(entrada, yaw);

            if (EnCobertura)
            {
                Vector3 tangente = Vector3.Cross(Vector3.up, normalCobertura);
                dir = tangente * Vector3.Dot(dir, tangente);
                if (dir.sqrMagnitude > 0.0001f && !HayParedDetras(transform.position + dir.normalized * 0.3f))
                    dir = Vector3.zero;
            }

            Moviendose = dir.sqrMagnitude > 0.0001f;
            Corriendo = Moviendose && correr && Postura == Postura.DePie && !EnCobertura && !ConCaja;

            float vel = Postura switch
            {
                Postura.Agachado => VelAgachado,
                Postura.Arrastrado => VelArrastrado,
                _ => Corriendo ? VelCorrer : VelCaminar
            };
            if (EnCobertura) vel = VelAgachado;

            if (controlador.isGrounded) velocidadVertical = -1f;
            else velocidadVertical -= 20f * dt;

            controlador.Move((dir * vel + Vector3.up * velocidadVertical) * dt);

            if (EnCobertura)
                transform.rotation = Quaternion.LookRotation(normalCobertura);
            else if (Moviendose)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 15f * dt);

            tiempoRuido -= dt;
            if (Moviendose && tiempoRuido <= 0f)
            {
                BusRuido.Emitir(transform.position, Ruido.Radio(Postura, Corriendo, true));
                tiempoRuido = IntervaloRuido;
            }

            tiempoPaso -= dt;
            if (Moviendose && tiempoPaso <= 0f)
            {
                DirectorAudio.Instancia.PasoJugador(Pasos.Volumen(Postura, Corriendo, ConCaja));
                tiempoPaso = Pasos.Intervalo(Postura, Corriendo, ConCaja);
            }
        }

        public void ForzarPostura(Postura p)
        {
            Postura = p;
            AplicarAltura(AlturaDe(p));
        }

        public bool CambiarPostura(Postura nueva)
        {
            if (nueva == Postura) return true;
            float altura = AlturaDe(nueva);
            if (altura > controlador.height && !CabeDePie(altura)) return false;
            if (nueva == Postura.Arrastrado) EnCobertura = false;
            ForzarPostura(nueva);
            return true;
        }

        static float AlturaDe(Postura p) => p switch
        {
            Postura.Agachado => AlturaAgachado,
            Postura.Arrastrado => AlturaArrastrado,
            _ => AlturaPie
        };

        void AplicarAltura(float h)
        {
            if (controlador == null) controlador = GetComponent<CharacterController>();
            controlador.radius = Radio;
            controlador.height = h;
            controlador.center = new Vector3(0f, h * 0.5f, 0f);
            if (Visual == null) return;
            if (Postura == Postura.Arrastrado)
            {
                Visual.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Visual.localPosition = new Vector3(0f, 0.2f, -0.65f);
                Visual.localScale = Vector3.one;
            }
            else
            {
                Visual.localRotation = Quaternion.identity;
                Visual.localPosition = Vector3.zero;
                Visual.localScale = new Vector3(1f, h / AlturaPie, 1f);
            }
        }

        bool CabeDePie(float altura)
        {
            Vector3 abajo = transform.position + Vector3.up * (Radio + 0.05f);
            Vector3 arriba = transform.position + Vector3.up * (altura - Radio);
            int n = Physics.OverlapCapsuleNonAlloc(abajo, arriba, Radio * 0.9f, buffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (buffer[i] != controlador) return false;
            return true;
        }

        void BuscarCercanos()
        {
            monticuloCerca = null;
            montonCerca = null;
            int n = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.4f, 1.1f, buffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (monticuloCerca == null) monticuloCerca = buffer[i].GetComponentInParent<MonticuloNieve>();
                if (montonCerca == null) montonCerca = buffer[i].GetComponentInParent<MontonRegalos>();
            }

            if (!ConCaja && GuardiaGolpeable() != null) AccionDisponible = "E: Golpear";
            else if (monticuloCerca != null && BolasNieve < MaxBolas) AccionDisponible = "E: Recoger nieve";
            else if (montonCerca != null && !TieneCaja) AccionDisponible = "E: Tomar caja de regalo";
            else AccionDisponible = "";
        }

        void Accion()
        {
            if (!ConCaja && IntentarGolpe()) return;
            if (monticuloCerca != null && BolasNieve < MaxBolas) { BolasNieve = MaxBolas; return; }
            TomarCaja();
        }

        Guardia GuardiaGolpeable()
        {
            foreach (var g in Guardia.Todos)
                if (g.Cerebro.PuedeSerNoqueado && Vision.DesdeAtras(g.transform.position, g.transform.forward, transform.position, DistanciaGolpe, AnguloGolpe))
                    return g;
            return null;
        }

        public bool IntentarGolpe()
        {
            var g = GuardiaGolpeable();
            if (g == null) return false;
            g.Noquear();
            BusRuido.Emitir(transform.position, 1.5f);
            return true;
        }

        /// Sin tecla: dentro de un arbusto Dorian se camufla y al salir deja de estarlo.
        /// Si un guardia lo estaba viendo en serio al entrar, el escondite no sirve hasta que termine la alerta.
        void ActualizarEscondite()
        {
            bool dentro = Escondite.Contiene(transform.position + Vector3.up * 0.1f);
            if (dentro == Escondido) return;
            Escondido = dentro;
            if (dentro)
            {
                vistoAlEsconderse = Guardia.AlgunoVeAlJugador();
                EnCobertura = false;
            }
            else
            {
                vistoAlEsconderse = false;
            }
            Oscurecer(dentro);
        }

        /// Dentro del arbusto Dorian se ve más oscuro para que el jugador sepa dónde está.
        void Oscurecer(bool oscuro)
        {
            if (Visual == null) return;
            if (bloque == null) bloque = new MaterialPropertyBlock();
            foreach (var r in Visual.GetComponentsInChildren<Renderer>(true))
            {
                if (!oscuro) { r.SetPropertyBlock(null); continue; }
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_BaseColor")) continue;
                Color c = m.GetColor("_BaseColor");
                bloque.Clear();
                bloque.SetColor("_BaseColor", new Color(c.r * FactorOscuro, c.g * FactorOscuro, c.b * FactorOscuro, c.a));
                r.SetPropertyBlock(bloque);
            }
        }

        /// Al terminar una alerta, los guardias olvidan haberlo visto entrar al escondite o ponerse la caja.
        public void OlvidarVisto()
        {
            vistoAlEsconderse = false;
            vistoConCaja = false;
        }

        /// Junto a un montón de regalos toma una caja. Solo lleva una.
        public bool TomarCaja()
        {
            if (TieneCaja || montonCerca == null) return false;
            TieneCaja = true;
            return true;
        }

        /// Se pone la caja encima: pasa a agachado y su modelo queda oculto bajo la caja.
        public bool PonerseCaja()
        {
            if (!TieneCaja || ConCaja) return false;
            if (Postura != Postura.Agachado && !CambiarPostura(Postura.Agachado)) return false;
            vistoConCaja = Guardia.AlgunoVeAlJugador();
            EnCobertura = false;
            ConCaja = true;
            if (Visual != null) Visual.gameObject.SetActive(false);
            if (CajaVisual != null) CajaVisual.gameObject.SetActive(true);
            return true;
        }

        public void QuitarseCaja()
        {
            if (!ConCaja) return;
            ConCaja = false;
            vistoConCaja = false;
            if (Visual != null) Visual.gameObject.SetActive(true);
            if (CajaVisual != null) CajaVisual.gameObject.SetActive(false);
        }

        void AlternarCobertura()
        {
            if (EnCobertura) { EnCobertura = false; return; }
            if (Postura == Postura.Arrastrado) return;
            Vector3 origen = transform.position + Vector3.up * 0.4f;
            Vector3 frente = transform.forward;
            if (Physics.Raycast(origen, frente, out var hit, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Cobertura>() != null)
            {
                normalCobertura = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                Vector3 destino = hit.point + normalCobertura * (Radio + 0.05f);
                transform.position = new Vector3(destino.x, transform.position.y, destino.z);
                Physics.SyncTransforms();
                EnCobertura = true;
            }
        }

        bool HayParedDetras(Vector3 pos)
        {
            Vector3 origen = pos + Vector3.up * 0.4f;
            return Physics.Raycast(origen, -normalCobertura, out var hit, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Cobertura>() != null;
        }

        public void Colocar(Vector3 posicion, int bolas)
        {
            transform.position = posicion;
            Physics.SyncTransforms();
            BolasNieve = bolas;
            ActualizarEscondite();
        }

        void Lanzar()
        {
            if (BolasNieve <= 0 || Escondido || ConCaja) return;
            BolasNieve--;
            Vector3 frente = transform.forward;
            Vector3 inicio = transform.position + Vector3.up * 1.05f + frente * 0.45f;
            var bola = FabricaPersonajes.CrearBolaNieve(inicio);
            Physics.IgnoreCollision(bola.GetComponent<Collider>(), controlador);
            bola.Origen = transform.position;
            bola.GetComponent<Rigidbody>().linearVelocity = frente * 9f + Vector3.up * 3.5f;
        }
    }
}
