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
        /// Sujetar usa las reglas del antiguo noqueo: por la espalda, a 1.4 m y dentro de 70 grados.
        const float AlcanceSujetar = 1.4f, AnguloSujetar = 70f;
        /// Tiempo mínimo entre golpes, para que el combo se vea y no se resuelva en un cuadro.
        const float IntervaloGolpe = 0.25f;
        const float DistanciaSujeto = 0.5f, DistanciaCuerpo = 0.6f;
        const float DistanciaAgarre = 0.5f;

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
        /// Guardia (o cuerpo) que Dorian sujeta.
        public Guardia Sujeto { get; private set; }
        public Sujecion Sujecion { get; } = new Sujecion();
        /// Guardia que lo tiene agarrado. Mientras dura, la E sirve para forcejear.
        public Guardia AgarradoPor { get; private set; }
        public bool Agarrado => AgarradoPor != null;
        public Forcejeo Forcejeo { get; } = new Forcejeo();
        /// Retrocede tras un bloqueo o se tambalea cuando un guardia se le escapa.
        public bool SinControl => sinControl > 0f;
        /// Sin teclado (pruebas): si E está mantenida para estrangular.
        public bool EntradaEstrangular { get; set; }
        /// Taser quitado a un guardia caído: un solo tiro.
        public ArmaRecogida Taser { get; } = new ArmaRecogida();
        /// Arsenal no letal recogido en la fábrica. Se usa con las teclas 1-5 y V.
        public ArmaFabrica Armas { get; private set; }
        /// Respuesta del guardia interrogado mientras se escribe en pantalla.
        public LineaEscrita Interrogatorio { get; private set; }
        public Guardia GuardiaInterrogado { get; private set; }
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
        readonly Combo combo = new Combo();
        AnimadorPiezas animador;
        float sinControl;
        Vector3 empuje;
        float enfriamientoGolpe;
        float cicloEstrangular;
        bool estrangulabaAntes;
        bool respuestaCompleta;
        Transform taserMano;
        LineRenderer rayoTaser;
        float tiempoRayo;
        const float DuracionRayo = 0.1f;
        static readonly Color ColorRayo = new Color(0.5f, 0.85f, 1f);

        void Awake()
        {
            controlador = GetComponent<CharacterController>();
            animador = GetComponent<AnimadorPiezas>();
            Armas = gameObject.AddComponent<ArmaFabrica>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "TaserMano") taserMano = t;
            AplicarAltura(AlturaPie);
        }

        void OnEnable() => Actual = this;
        void OnDisable() { if (Actual == this) Actual = null; }

        /// Vida de Dorian. Al llegar a cero va a la celda.
        public Vida Vida { get; } = new ChristmasGear.Nucleo.Vida();
        /// Tiembla y no puede moverse ni actuar. Lo causa el taser; el agarre usa su propio estado.
        public bool Aturdido { get; private set; }
        /// Segundos que queda de parpadeo de la barra de vida tras un impacto.
        public float TiempoDano { get; private set; }
        Transform temblando;
        Vector3 basePosTemblor;
        float tiempoAturdimiento;

        /// Impacto del taser: suelta, corta el interrogatorio, sale de la caja, aturde y quita vida.
        public void Electrocutar()
        {
            if (Aturdido) return;
            Soltar();
            if (Interrogatorio != null)
            {
                Interrogatorio = null;
                GuardiaInterrogado = null;
                DirectorAudio.Instancia.DetenerVoz();
            }
            if (ConCaja) QuitarseCaja();
            Aturdir(ReglasCombate.AturdimientoTaser);
            RecibirDano(ReglasCombate.DanoTaser);
        }

        public void Aturdir(float s)
        {
            if (s <= 0f) return;
            tiempoAturdimiento = Mathf.Max(tiempoAturdimiento, s);
            Aturdido = true;
            temblando = ConCaja ? CajaVisual : Visual;
            if (temblando != null) basePosTemblor = temblando.localPosition;
        }

        public void RecibirDano(int cantidad)
        {
            if (cantidad <= 0) return;
            TiempoDano = 0.3f;
            DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipGolpe, 0.7f);
            if (Vida.Danar(cantidad)) GestorJuego.Encerrar();
        }

        /// Golpe cuerpo a cuerpo del guardia: quita vida y empuja hacia atrás.
        public void RecibirGolpe(Vector3 desde)
        {
            if (Aturdido || Agarrado) return;
            Vector3 empujeDir = transform.position - desde;
            empujeDir.y = 0f;
            if (empujeDir.sqrMagnitude < 0.0001f) empujeDir = -transform.forward;
            empujeDir.Normalize();
            sinControl = ReglasCombate.Retroceso;
            empuje = empujeDir * 1.5f;
            if (animador != null) animador.Reproducir(BibliotecaPoses.Tambaleo);
            RecibirDano(ReglasCombate.DanoGolpeGuardia);
        }

        void ActualizarAturdimiento(float dt)
        {
            if (tiempoAturdimiento <= 0f) return;
            tiempoAturdimiento -= dt;
            if (tiempoAturdimiento > 0f) return;
            tiempoAturdimiento = 0f;
            Aturdido = false;
            if (temblando != null) temblando.localPosition = basePosTemblor;
            temblando = null;
        }

        public void CancelarAturdimiento()
        {
            tiempoAturdimiento = 0f;
            Aturdido = false;
            if (temblando != null) temblando.localPosition = basePosTemblor;
            temblando = null;
        }

        public void CancelarForcejeo()
        {
            if (!Agarrado) return;
            var g = AgarradoPor;
            AgarradoPor = null;
            if (animador != null) animador.Liberar();
            if (g != null) g.SoltarAgarre();
        }

        /// Un guardia alertado lo alcanza: el temblor se convierte en forcejeo.
        public bool SerAgarrado(Guardia g)
        {
            if (g == null || Agarrado || !Aturdido || g.Cerebro.Caido) return false;
            if (Sujeto != null) Soltar();
            if (ConCaja) QuitarseCaja();
            tiempoAturdimiento = 0f;
            Aturdido = false;
            if (temblando != null) temblando.localPosition = basePosTemblor;
            temblando = null;

            AgarradoPor = g;
            Forcejeo.Iniciar();
            g.Agarrar(this);

            Vector3 frente = g.transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude > 0.0001f) frente.Normalize();
            transform.position = g.transform.position + frente * DistanciaAgarre;
            Vector3 haciaGuardia = g.transform.position - transform.position;
            haciaGuardia.y = 0f;
            if (haciaGuardia.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(haciaGuardia);
            if (animador != null) animador.Reproducir(BibliotecaPoses.SujetarGuardia, true);
            AccionDisponible = "E: FORCEJEAR";
            return true;
        }

        /// La E mientras lo agarran: una pulsación más para soltarse.
        public void Forcejear()
        {
            if (!Agarrado) return;
            Forcejeo.Pulsar();
        }

        void ActualizarForcejeo(float dt)
        {
            if (!Agarrado) return;
            if (!AgarradoPor)
            {
                TerminarForcejeo(true);
                return;
            }
            AccionDisponible = "E: FORCEJEAR";
            if (LeerTeclado && Controles.Presionado(Controles.Accion)) Forcejear();
            var r = Forcejeo.Actualizar(dt);
            if (r != ResultadoForcejeo.EnCurso) TerminarForcejeo(r == ResultadoForcejeo.Libre);
        }

        void TerminarForcejeo(bool libre)
        {
            var g = AgarradoPor;
            AgarradoPor = null;
            if (animador != null) animador.Liberar();
            if (g != null) g.SoltarAgarre();
            if (!libre)
            {
                GestorJuego.Encerrar();
                return;
            }
            tiempoAturdimiento = 0f;
            Aturdido = false;
            AccionDisponible = "";
        }

        void LateUpdate()
        {
            ColocarSujeto();
            if (rayoTaser != null && rayoTaser.enabled)
            {
                tiempoRayo -= Time.deltaTime;
                if (tiempoRayo <= 0f) rayoTaser.enabled = false;
            }
            if (!Aturdido || temblando == null) return;
            float t = Time.unscaledTime * 90f;
            temblando.localPosition = basePosTemblor + new Vector3(Mathf.Sin(t) * 0.03f, 0f, Mathf.Cos(t * 1.3f) * 0.03f);
        }

        void Update()
        {
            if (!GestorJuego.PermiteControl) return;
            float dt = Time.deltaTime;
            if (TiempoDano > 0f) TiempoDano -= dt;
            if (Agarrado)
            {
                ActualizarForcejeo(dt);
                return;
            }
            ActualizarAturdimiento(dt);
            if (Aturdido) return;
            BuscarCercanos();
            ActualizarEscondite();

            combo.Actualizar(dt);
            Taser.Actualizar(dt);
            if (taserMano != null) taserMano.gameObject.SetActive(Taser.Tiros > 0);
            if (enfriamientoGolpe > 0f) enfriamientoGolpe -= dt;
            if (sinControl > 0f)
            {
                sinControl -= dt;
                controlador.Move((empuje + Vector3.down) * dt);
            }
            ActualizarInterrogatorio(dt);
            ActualizarSujecion(dt);

            if (!LeerTeclado || SinControl) return;

            if (Sujeto != null)
            {
                if (Controles.Presionado(Controles.Cobertura)) Soltar();
                else if (Controles.Presionado(Controles.Golpe)) Matar();
                else if (Controles.Presionado(Controles.Interrogar)) Interrogar();
                Mover(Controles.Direccion(), false, dt);
                return;
            }

            if (Controles.Armas != null)
                for (int i = 0; i < Controles.Armas.Length; i++)
                    if (Controles.Presionado(Controles.Armas[i])) Armas.Seleccionar(i);
            if (!ConCaja && Controles.Presionado(Controles.Golpe))
                Golpear();
            if (Controles.Presionado(Controles.Disparar) && !DispararArma())
                DispararTaser();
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
            if (Aturdido || Agarrado) return;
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
            Corriendo = Moviendose && correr && Postura == Postura.DePie && !EnCobertura && !ConCaja && Sujeto == null;

            float vel = Postura switch
            {
                Postura.Agachado => VelAgachado,
                Postura.Arrastrado => VelArrastrado,
                _ => Corriendo ? VelCorrer : VelCaminar
            };
            if (EnCobertura) vel = VelAgachado;
            if (Sujeto != null) vel = ReglasCombate.VelArrastre;

            if (controlador.isGrounded) velocidadVertical = -1f;
            else velocidadVertical -= 20f * dt;

            controlador.Move((dir * vel + Vector3.up * velocidadVertical) * dt);

            if (EnCobertura)
                transform.rotation = Quaternion.LookRotation(normalCobertura);
            else if (Moviendose)
            {
                // Un cuerpo se arrastra caminando de espaldas. A un guardia vivo se lo empuja por delante.
                Vector3 mirar = Sujeto != null && Sujecion.ConCuerpo ? -dir : dir;
                float giro = Sujeto != null ? 4f : 15f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mirar), giro * dt);
            }

            tiempoRuido -= dt;
            // Arrastrar y sujetar son silenciosos.
            if (Moviendose && tiempoRuido <= 0f && Sujeto == null)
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
            if (Sujeto != null) return false;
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
            // Acostar al modelo es trabajo de la animación (pivote Raiz), no del contenedor Visual:
            // así el ciclo de arrastre dobla brazos y rodillas en lugar de arrastrar un muñeco rígido.
            if (animador != null) animador.Arrastrando = Postura == Postura.Arrastrado;
            if (Visual == null) return;
            Visual.localRotation = Quaternion.identity;
            Visual.localPosition = Vector3.zero;
            Visual.localScale = Postura == Postura.Arrastrado
                ? Vector3.one
                : new Vector3(1f, h / AlturaPie, 1f);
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

            Guardia sujetable;
            if (Sujeto != null)
                AccionDisponible = Sujecion.ConCuerpo
                    ? "Moverse: Arrastrar   Q: Soltar"
                    : "E (mantener): Estrangular   H: Interrogar   X: Matar   Q: Soltar";
            else if (!ConCaja && (sujetable = GuardiaParaSujetar()) != null)
                AccionDisponible = !sujetable.Cerebro.Caido ? "E: Sujetar"
                    : sujetable.TieneTaser && Taser.Tiros == 0 ? "E: Tomar taser"
                    : "E: Arrastrar cuerpo";
            else if (!ConCaja && GuardiaAlFrente() != null) AccionDisponible = "X: Golpear";
            else if (monticuloCerca != null && BolasNieve < MaxBolas) AccionDisponible = "E: Recoger nieve";
            else if (montonCerca != null && !TieneCaja) AccionDisponible = "E: Tomar caja de regalo";
            else if (BolasNieve > 0 && LectorAlFrente() != null) AccionDisponible = "F: LANZAR AL LECTOR";
            else AccionDisponible = "";
        }

        /// Aviso en pantalla mientras Dorian lleva nieve y mira al lector sin activar.
        SensorNieveAcceso LectorAlFrente()
        {
            foreach (var sensor in FindObjectsByType<SensorNieveAcceso>(FindObjectsSortMode.None))
            {
                if (sensor.Activado) continue;
                Vector3 d = sensor.transform.position - transform.position;
                if (d.magnitude <= 9f && Vector3.Dot(transform.forward, d.normalized) > 0.75f) return sensor;
            }
            return null;
        }

        /// Tecla E fuera de la radio. Pública para las pruebas.
        public void Accion()
        {
            if (Sujeto != null || Aturdido || Agarrado) return;
            if (!ConCaja)
            {
                // E actúa sobre el mismo guardia que nombra el aviso. Si es un caído con taser, la primera E
                // toma el taser y la siguiente sujeta el cuerpo.
                var objetivo = GuardiaParaSujetar();
                if (objetivo != null && objetivo.Cerebro.Caido && objetivo.TieneTaser && TomarTaserDe(objetivo)) return;
                if (Sujetar()) return;
            }
            if (monticuloCerca != null && BolasNieve < MaxBolas) { BolasNieve = MaxBolas; return; }
            TomarCaja();
        }

        /// El guardia más cercano que se puede sujetar: un cuerpo al alcance o un guardia de espaldas que no esté alertado.
        Guardia GuardiaParaSujetar()
        {
            Guardia mejor = null;
            float mejorDist = float.MaxValue;
            foreach (var g in Guardia.Todos)
            {
                if (g.Sujetado) continue;
                float d = Vector3.Distance(g.transform.position, transform.position);
                bool vale = g.Cerebro.Caido
                    ? d <= AlcanceSujetar
                    : g.Cerebro.PuedeSerSujetado && Vision.DesdeAtras(g.transform.position, g.transform.forward, transform.position, AlcanceSujetar, AnguloSujetar);
                if (vale && d < mejorDist) { mejor = g; mejorDist = d; }
            }
            return mejor;
        }

        /// El guardia en pie más cercano delante de Dorian, al alcance de un golpe.
        Guardia GuardiaAlFrente()
        {
            Guardia mejor = null;
            float mejorDist = float.MaxValue;
            foreach (var g in Guardia.Todos)
            {
                if (g.Cerebro.Caido || g.Sujetado) continue;
                Vector3 hacia = g.transform.position - transform.position;
                hacia.y = 0f;
                float d = hacia.magnitude;
                if (d > ReglasCombate.AlcanceGolpe || d >= mejorDist) continue;
                if (d > 0.01f && Vector3.Angle(transform.forward, hacia) > ReglasCombate.AnguloGolpe) continue;
                mejor = g;
                mejorDist = d;
            }
            return mejor;
        }

        /// Puñetazo, cruzado y patada. El tercero seguido derriba. Contra un guardia alertado de frente, rebota.
        public ResultadoGolpe Golpear()
        {
            if (SinControl || Sujeto != null || ConCaja || Aturdido || Agarrado || enfriamientoGolpe > 0f) return ResultadoGolpe.Nada;
            enfriamientoGolpe = IntervaloGolpe;

            // El gigante no entra en el combo normal: solo recibe un contraataque en su ventana.
            var jefe = FindFirstObjectByType<JefeGigante>();
            if (jefe != null && !jefe.Derrotado)
            {
                Vector3 haciaJefe = jefe.transform.position - transform.position;
                haciaJefe.y = 0f;
                if (haciaJefe.magnitude <= 3f)
                {
                    if (haciaJefe.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(haciaJefe);
                    if (jefe.Contraatacar())
                    {
                        if (animador != null) animador.Reproducir(BibliotecaPoses.Patada);
                        BusRuido.Emitir(transform.position, ReglasCombate.RuidoGolpe);
                        return ResultadoGolpe.Aturdio;
                    }
                    ControlMisionFabrica.Instancia?.Avisar("El gigante está protegido: espera al barrido o desestabilízalo");
                }
            }

            var g = GuardiaAlFrente();
            if (g == null)
            {
                if (animador != null) animador.Reproducir(BibliotecaPoses.Directo);
                return ResultadoGolpe.Nada;
            }

            Vector3 hacia = g.transform.position - transform.position;
            hacia.y = 0f;
            if (hacia.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(hacia);

            int numero = combo.Registrar();
            var r = g.RecibirGolpe(transform.position, numero);
            if (r == ResultadoGolpe.Bloqueado)
            {
                combo.Reiniciar();
                sinControl = ReglasCombate.Retroceso;
                empuje = -transform.forward * 1.5f;
                if (animador != null) animador.Reproducir(BibliotecaPoses.Tambaleo);
            }
            else if (animador != null)
            {
                animador.Reproducir(numero == 1 ? BibliotecaPoses.Directo : numero == 2 ? BibliotecaPoses.Cruzado : BibliotecaPoses.Patada);
            }
            if (r == ResultadoGolpe.Derribo) combo.Reiniciar();
            BusRuido.Emitir(transform.position, numero >= 3 ? ReglasCombate.RuidoPatada : ReglasCombate.RuidoGolpe);
            return r;
        }

        /// Sujeta por la espalda a un guardia o toma un cuerpo para arrastrarlo. Dorian queda de pie.
        public bool Sujetar()
        {
            if (Sujeto != null || ConCaja || SinControl || Aturdido || Agarrado) return false;
            var g = GuardiaParaSujetar();
            if (g == null) return false;
            if (Postura != Postura.DePie && !CambiarPostura(Postura.DePie)) return false;
            bool cuerpo = g.Cerebro.Caido;
            bool e = LeerTeclado ? Controles.Mantenido(Controles.Accion) : EntradaEstrangular;
            if (!Sujecion.Iniciar(cuerpo, e)) return false;

            EnCobertura = false;
            combo.Reiniciar();
            Sujeto = g;
            estrangulabaAntes = false;
            var col = g.GetComponent<Collider>();
            if (col != null) Physics.IgnoreCollision(controlador, col, true);

            Vector3 hacia = g.transform.position - transform.position;
            hacia.y = 0f;
            if (cuerpo && hacia.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(hacia);
            else if (!cuerpo) transform.rotation = Quaternion.Euler(0f, g.transform.eulerAngles.y, 0f);

            g.SerSujetado();
            if (animador != null)
            {
                if (cuerpo) animador.Mantener(BibliotecaPoses.ArrastrarDorian);
                else animador.Reproducir(BibliotecaPoses.SujetarDorian, true);
            }
            ColocarSujeto();
            return true;
        }

        /// Toma el taser de un guardia caído al alcance. Solo lleva uno, con un tiro.
        public bool TomarTaser()
        {
            if (Taser.Tiros > 0 || Sujeto != null) return false;
            Guardia mejor = null;
            float mejorDist = AlcanceSujetar;
            foreach (var g in Guardia.Todos)
            {
                if (!g.Cerebro.Caido || !g.TieneTaser || g.Sujetado) continue;
                float d = Vector3.Distance(g.transform.position, transform.position);
                if (d <= mejorDist) { mejor = g; mejorDist = d; }
            }
            return mejor != null && TomarTaserDe(mejor);
        }

        bool TomarTaserDe(Guardia g)
        {
            if (Taser.Tiros > 0 || Sujeto != null || !g.QuitarTaser()) return false;
            Taser.Recoger();
            return true;
        }

        /// Dispara en línea recta hasta 6 m: el primer guardia que alcanza cae inconsciente. El arma queda inútil.
        /// V usa el arma de juguete seleccionada; si no tiene munición, cae al taser recogido.
        bool DispararArma()
        {
            if (Armas == null || Armas.Seleccionada == null || Armas.Municiones[Armas.Indice].Actual <= 0) return false;
            if (Sujeto != null || ConCaja || SinControl || Aturdido || Agarrado) return false;
            bool disparado = Armas.Disparar(Centro, transform.forward, FindFirstObjectByType<JefeGigante>());
            if (disparado && animador != null) animador.Reproducir(BibliotecaPoses.DispararTaser);
            if (!disparado && !string.IsNullOrEmpty(Armas.UltimoMensaje))
                ControlMisionFabrica.Instancia?.Avisar(Armas.UltimoMensaje);
            return disparado;
        }

        /// Recoge un arma y su munición desde una estantería del almacén.
        public void RecogerArma(TipoArma id, int cantidad)
        {
            if (Armas == null || !Armas.Recoger(id, cantidad)) return;
            if (!string.IsNullOrEmpty(Armas.UltimoMensaje))
                ControlMisionFabrica.Instancia?.Avisar(Armas.UltimoMensaje);
            if (DirectorAudio.Existe) DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipChasquido, 0.6f);
        }

        public bool DispararTaser()
        {
            if (Taser.Tiros == 0 || Sujeto != null || ConCaja || SinControl || Aturdido || Agarrado) return false;
            Taser.Disparar();

            Vector3 origen = transform.position + Vector3.up * 1.0f + transform.forward * 0.25f;
            Vector3 fin = origen + transform.forward * ReglasCombate.AlcanceTaser;
            if (Physics.Raycast(origen, transform.forward, out var hit, ReglasCombate.AlcanceTaser, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                fin = hit.point;
                var g = hit.collider.GetComponentInParent<Guardia>();
                if (g != null && !g.Cerebro.Caido) g.Noquear(true);
            }

            MostrarRayo(origen, fin);
            DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipDisparo);
            BusRuido.Emitir(transform.position, ReglasCombate.RuidoTaser);
            if (animador != null) animador.Reproducir(BibliotecaPoses.DispararTaser);
            if (taserMano != null) taserMano.gameObject.SetActive(false);
            return true;
        }

        void MostrarRayo(Vector3 desde, Vector3 hasta)
        {
            if (rayoTaser == null)
            {
                var go = new GameObject("RayoTaserDorian");
                go.transform.SetParent(transform, false);
                rayoTaser = go.AddComponent<LineRenderer>();
                rayoTaser.positionCount = 2;
                rayoTaser.useWorldSpace = true;
                rayoTaser.startWidth = rayoTaser.endWidth = 0.04f;
                rayoTaser.startColor = rayoTaser.endColor = ColorRayo;
                rayoTaser.sharedMaterial = Paleta.Mat(ColorRayo);
                rayoTaser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            rayoTaser.SetPosition(0, desde);
            rayoTaser.SetPosition(1, hasta);
            rayoTaser.enabled = true;
            tiempoRayo = DuracionRayo;
        }

        /// Mata al guardia que sujeta. Silencioso, pero si otro encuentra el cuerpo salta la alerta general.
        public bool Matar()
        {
            if (Sujeto == null || Sujecion.ConCuerpo) return false;
            Terminar(Sujecion.Matar());
            return true;
        }

        public void Soltar()
        {
            if (Sujeto == null) return;
            Terminar(Sujecion.Soltar());
        }

        void ActualizarSujecion(float dt)
        {
            if (Sujeto == null) return;
            if (!Sujeto) { Sujeto = null; Sujecion.Soltar(); return; }
            // El cuerpo despertó mientras lo arrastraba.
            if (Sujecion.ConCuerpo && !Sujeto.Cerebro.Caido) { Soltar(); return; }

            bool e = LeerTeclado ? Controles.Mantenido(Controles.Accion) : EntradaEstrangular;
            // Mientras el guardia habla no intenta soltarse.
            bool hablando = Interrogatorio != null && GuardiaInterrogado == Sujeto;
            var fin = Sujecion.Actualizar(dt, e, hablando);
            AnimarEstrangulamiento(dt);
            if (fin != FinSujecion.Ninguno) Terminar(fin);
        }

        /// Pregunta al guardia sujetado dónde está Santa. La primera vez responde con la pista y el radar marca la meta.
        public bool Interrogar()
        {
            if (Sujeto == null || Sujecion.ConCuerpo || Sujeto.Cerebro.Caido || Aturdido || Agarrado) return false;
            if (Interrogatorio != null && !Interrogatorio.Terminada) return false;
            GuardiaInterrogado = Sujeto;
            Interrogatorio = new LineaEscrita("Guardia", Sujeto.Interrogado ? Guardia.LineaYaDijo : Guardia.LineaSanta);
            respuestaCompleta = false;
            return true;
        }

        void ActualizarInterrogatorio(float dt)
        {
            if (Interrogatorio == null) return;
            // Si lo soltó, lo mató o lo dejó inconsciente antes de terminar, la respuesta se corta.
            if (!respuestaCompleta && (GuardiaInterrogado == null || Sujeto != GuardiaInterrogado || GuardiaInterrogado.Cerebro.Caido))
            {
                Interrogatorio = null;
                GuardiaInterrogado = null;
                DirectorAudio.Instancia.DetenerVoz();
                return;
            }

            int antes = Interrogatorio.LetrasVisibles;
            Interrogatorio.Actualizar(dt);
            if (PitidoTexto.Debe(Interrogatorio.Texto, antes, Interrogatorio.LetrasVisibles))
                DirectorAudio.Instancia.Pitido(Interrogatorio.Hablante);

            if (Interrogatorio.Completa && !respuestaCompleta)
            {
                respuestaCompleta = true;
                if (Interrogatorio.Texto == Guardia.LineaSanta) GestorJuego.RevelarMeta();
                GuardiaInterrogado.Interrogado = true;
            }
            if (Interrogatorio.Terminada)
            {
                Interrogatorio = null;
                GuardiaInterrogado = null;
            }
        }

        void AnimarEstrangulamiento(float dt)
        {
            if (animador == null || Sujecion.ConCuerpo) return;
            var guardia = Sujeto.Animador;
            if (Sujecion.Estrangulando)
            {
                cicloEstrangular -= dt;
                if (!estrangulabaAntes || cicloEstrangular <= 0f)
                {
                    animador.Reproducir(BibliotecaPoses.Estrangular, true);
                    if (guardia != null) guardia.Reproducir(BibliotecaPoses.EstrangularGuardia, true);
                    cicloEstrangular = BibliotecaPoses.Estrangular.Duracion;
                }
            }
            else if (estrangulabaAntes)
            {
                animador.Mantener(BibliotecaPoses.SujetarDorian.Evaluar(BibliotecaPoses.SujetarDorian.Duracion));
                if (guardia != null) guardia.Mantener(BibliotecaPoses.SujetarGuardia.Evaluar(BibliotecaPoses.SujetarGuardia.Duracion));
            }
            estrangulabaAntes = Sujecion.Estrangulando;
        }

        void Terminar(FinSujecion fin)
        {
            var g = Sujeto;
            Sujeto = null;
            estrangulabaAntes = false;
            if (animador != null) animador.Liberar();
            if (g == null) return;
            var col = g.GetComponent<Collider>();
            if (col != null) Physics.IgnoreCollision(controlador, col, false);
            g.Liberar(fin);
            if (fin == FinSujecion.Escapo)
            {
                // El guardia se suelta de un empujón.
                sinControl = ReglasCombate.TambaleoEscape;
                empuje = -transform.forward * 1f;
                if (animador != null) animador.Reproducir(BibliotecaPoses.Tambaleo);
            }
        }

        /// El guardia sujeto va pegado delante de Dorian. Un cuerpo queda tendido con los pies hacia él.
        void ColocarSujeto()
        {
            if (Sujeto == null) return;
            if (!Sujeto) { Sujeto = null; Sujecion.Soltar(); return; }
            bool cuerpo = Sujecion.ConCuerpo;
            Vector3 p = transform.position + transform.forward * (cuerpo ? DistanciaCuerpo : DistanciaSujeto);
            float yaw = transform.eulerAngles.y + (cuerpo ? 180f : 0f);
            Sujeto.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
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
            if (!TieneCaja || ConCaja || Sujeto != null || Aturdido || Agarrado) return false;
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

        public bool Lanzar()
        {
            if (BolasNieve <= 0 || Escondido || ConCaja || Sujeto != null || Aturdido || Agarrado) return false;
            BolasNieve--;
            Vector3 frente = transform.forward;
            Vector3 inicio = transform.position + Vector3.up * 1.05f + frente * 0.45f;
            var bola = FabricaPersonajes.CrearBolaNieve(inicio);
            Physics.IgnoreCollision(bola.GetComponent<Collider>(), controlador);
            bola.Origen = transform.position;
            bola.GetComponent<Rigidbody>().linearVelocity = frente * 9f + Vector3.up * 3.5f;
            return true;
        }
    }
}
