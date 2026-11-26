using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;
using UnityEngine.AI;

namespace ChristmasGear.Juego
{
    /// Guardia de la corporación. Conecta CerebroGuardia con la escena: percepción, NavMesh y captura.
    [RequireComponent(typeof(NavMeshAgent))]
    public class Guardia : MonoBehaviour
    {
        public static readonly List<Guardia> Todos = new List<Guardia>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => Todos.Clear();

        public Vector3[] Ruta = new Vector3[0];
        public float[] AngulosVigilancia = new float[0];
        public float Alcance = 10f;
        public float AnguloMedio = 50f;
        public float VelPatrulla = 1.6f;
        public float VelInvestigar = 2.4f;
        public float VelPersecucion = 4.3f;
        public float DistCaptura = 0.9f;
        public float AlturaOjos = 1.7f;
        public Transform Visual;
        public AnimadorPiezas Animador { get; private set; }
        /// Conserva su taser hasta que Dorian se lo quita estando en el suelo.
        public bool TieneTaser = true;
        public bool Interrogado;
        /// Lo que dice un guardia interrogado: la pista de dónde está Santa.
        public const string LineaSanta = "Está bien, está bien... Santa está en la base gris del norte. Cruza la valla por el hueco del oeste y sigue hasta la puerta.";
        public const string LineaYaDijo = "Ya te dije todo.";
        /// Recibió un golpe del combo: no se mueve ni dispara.
        public bool Aturdido => aturdido > 0f;
        /// Dorian lo sujeta o arrastra: la escena lo mueve y su navegación queda apagada.
        public bool Sujetado { get; private set; }
        /// Tiene agarrado a Dorian: se detiene y forcejea con él.
        public bool Agarrando { get; private set; }

        public CerebroGuardia Cerebro { get; } = new CerebroGuardia();
        public CicloPelea Pelea { get; } = new CicloPelea();
        public EstadoGuardia Estado => Cerebro.Estado;
        public float Sospecha => medidor.Valor;
        public bool ViendoJugador { get; private set; }
        public bool TaserCargando => taser.Cargando;

        static readonly Color ColorChispa = new Color(0.5f, 0.85f, 1f);
        const float DuracionRayo = 0.25f;

        readonly MedidorSospecha medidor = new MedidorSospecha();
        readonly CargaTaser taser = new CargaTaser();
        Transform chispa;
        LineRenderer rayo;
        float tiempoRayo;
        AudioSource voz;
        float tiempoPaso;
        NavMeshAgent agente;
        CapsuleCollider capsula;
        Vector3 puesto;
        float yawPuesto;
        int indiceRuta;
        float tiempoPausa;
        float tiempoVigilancia;
        int indiceVigilancia;
        bool reportado;
        EstadoGuardia estadoAnterior;
        float aturdido;
        Vector3 agresor;
        float graciaCaptura;

        void Awake()
        {
            agente = GetComponent<NavMeshAgent>();
            capsula = GetComponent<CapsuleCollider>();
            Animador = GetComponent<AnimadorPiezas>();
            puesto = transform.position;
            yawPuesto = transform.eulerAngles.y;
            chispa = Buscar(transform, "Chispa");
            CrearRayo();
            Pelea.Reiniciar();

            // Sonido con posición: los pasos y el taser se oyen más fuerte cerca del guardia.
            voz = gameObject.AddComponent<AudioSource>();
            voz.playOnAwake = false;
            voz.spatialBlend = 1f;
            voz.rolloffMode = AudioRolloffMode.Linear;
            voz.minDistance = 2f;
            voz.maxDistance = 18f;
        }

        static Transform Buscar(Transform padre, string nombre)
        {
            foreach (var t in padre.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
            return null;
        }

        void CrearRayo()
        {
            var go = new GameObject("RayoTaser");
            go.transform.SetParent(transform, false);
            rayo = go.AddComponent<LineRenderer>();
            rayo.positionCount = 2;
            rayo.useWorldSpace = true;
            rayo.startWidth = rayo.endWidth = 0.04f;
            rayo.startColor = rayo.endColor = ColorChispa;
            rayo.sharedMaterial = Paleta.Mat(ColorChispa);
            rayo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rayo.enabled = false;
        }

        void OnEnable()
        {
            Todos.Add(this);
            BusRuido.AlEmitir += AlOirRuido;
        }

        void OnDisable()
        {
            Todos.Remove(this);
            BusRuido.AlEmitir -= AlOirRuido;
        }

        /// Un guardia "vio" a Dorian si lo tiene a la vista y ya sospecha en serio o está alertado.
        /// Un vistazo breve con poca sospecha no cuenta.
        public static bool AlgunoVeAlJugador()
        {
            foreach (var g in Todos)
                if (g.ViendoJugador && (g.Sospecha >= CerebroGuardia.UmbralSospecha || g.Estado == EstadoGuardia.Alertado))
                    return true;
            return false;
        }

        void Update()
        {
            // El rayo se ve aunque el juego se detenga al atrapar a Dorian: cuenta en tiempo real.
            if (rayo.enabled)
            {
                tiempoRayo -= Time.unscaledDeltaTime;
                if (tiempoRayo <= 0f) rayo.enabled = false;
            }

            bool activo = GestorJuego.PermiteControl;
            if (agente.isOnNavMesh) agente.isStopped = !activo;
            if (!activo) return;

            float dt = Time.deltaTime;
            if (Sujetado)
            {
                // Un cuerpo arrastrado sigue contando su tiempo para despertar.
                Cerebro.Actualizar(dt, false);
                RevisarCambioEstado();
                return;
            }

            if (graciaCaptura > 0f) graciaCaptura -= dt;
            Percibir(dt);

            bool llego = agente.isOnNavMesh && !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.15f;
            Cerebro.Actualizar(dt, llego);

            if (aturdido > 0f)
            {
                aturdido -= dt;
                // Si Dorian no siguió el combo, el guardia se recupera alertado contra él.
                if (aturdido <= 0f && !Cerebro.Caido)
                {
                    Cerebro.Agredido(agresor);
                    graciaCaptura = ReglasCombate.GraciaCaptura;
                }
            }
            RevisarCambioEstado();

            if (Agarrando)
            {
                if (Cerebro.Caido) Agarrando = false;
                else { Detener(); return; }
                return;
            }

            if (ActuarPelea(dt)) return;

            if (Aturdido)
            {
                Detener();
                CortarTaser();
                return;
            }

            Actuar(dt, llego);
            ActualizarTaser(dt);
            SonarPasos(dt);
            RevisarAgarre();
        }

        void RevisarCambioEstado()
        {
            if (Estado == estadoAnterior) return;
            if (Estado == EstadoGuardia.Alertado) DirectorAlerta.Instancia.Disparar(Cerebro.PuntoInteres);
            if (estadoAnterior == EstadoGuardia.Inconsciente && Estado != EstadoGuardia.Muerto) Despertar();
            estadoAnterior = Estado;
        }

        void CortarTaser()
        {
            taser.Reiniciar();
            if (voz != null && voz.isPlaying) voz.Stop();
            if (chispa != null) chispa.gameObject.SetActive(false);
        }

        /// Guardia sin cartucho: se detiene a 1.2 m, se cubre y golpea abriendo un hueco.
        bool ActuarPelea(float dt)
        {
            var j = Jugador.Actual;
            bool puedePelear = !TieneTaser && Estado == EstadoGuardia.Alertado && !Aturdido && !Agarrando
                && j != null && !j.Aturdido && !j.Agarrado && !j.EscondidoEfectivo && !Cerebro.Caido;
            if (!puedePelear)
            {
                Pelea.Reiniciar();
                return false;
            }

            Vector3 hacia = j.transform.position - transform.position;
            hacia.y = 0f;
            if (hacia.magnitude > ReglasCombate.AlcanceGolpe)
            {
                Pelea.Reiniciar();
                return false;
            }

            Detener();
            MirarA(j.transform.position, dt);
            bool golpe = Pelea.Actualizar(dt);
            if (Pelea.Fase == FasePelea.Preparando && Animador != null && !Animador.Reproduciendo)
                Animador.Reproducir(BibliotecaPoses.PrepararGolpe);
            if (golpe)
            {
                if (Animador != null) Animador.Reproducir(BibliotecaPoses.GolpeGuardia);
                Vector3 ahora = j.transform.position - transform.position;
                ahora.y = 0f;
                if (ahora.magnitude <= ReglasCombate.AlcanceGolpe && ahora.sqrMagnitude > 0.0001f
                    && Vector3.Angle(transform.forward, ahora) <= ReglasCombate.AnguloGolpe)
                    j.RecibirGolpe(transform.position);
            }
            return true;
        }

        void SonarPasos(float dt)
        {
            tiempoPaso -= dt;
            if (tiempoPaso > 0f || agente.velocity.magnitude <= 0.3f) return;
            voz.PlayOneShot(DirectorAudio.Instancia.PasoAleatorio(), 0.7f);
            tiempoPaso = 0.5f;
        }

        void ActualizarTaser(float dt)
        {
            var j = Jugador.Actual;
            // Desarmado, cartucho gastado o Dorian aturdido: guarda el tiro para cuando pueda usarlo.
            if (!TieneTaser || j == null || j.Aturdido || j.Agarrado)
            {
                taser.Reiniciar();
                if (chispa != null) chispa.gameObject.SetActive(false);
                return;
            }
            bool cargabaAntes = taser.Cargando;
            float distancia = Vector3.Distance(transform.position, j.transform.position);
            ResultadoTaser r = taser.Actualizar(dt, Estado == EstadoGuardia.Alertado, ViendoJugador && !j.EscondidoEfectivo, distancia);

            if (chispa != null)
                chispa.gameObject.SetActive(taser.Cargando && Mathf.FloorToInt(Time.time / 0.05f) % 2 == 0);

            if (taser.Cargando && !cargabaAntes) voz.PlayOneShot(DirectorAudio.Instancia.ClipTaser);
            if (r == ResultadoTaser.Fallo) voz.Stop();

            if (r == ResultadoTaser.Disparo)
            {
                voz.Stop();
                // Un solo cartucho: acertó, se gastó. La malla del taser sigue a la vista.
                TieneTaser = false;
                DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipDisparo);
                Vector3 origen = chispa != null ? chispa.position : transform.position + Vector3.up * 1f + transform.forward * 0.4f;
                rayo.SetPosition(0, origen);
                rayo.SetPosition(1, j.Centro);
                rayo.enabled = true;
                tiempoRayo = DuracionRayo;
                j.Electrocutar();
            }
        }

        void Percibir(float dt)
        {
            if (Cerebro.Caido)
            {
                ViendoJugador = false;
                medidor.Actualizar(dt, false, 0f, 1f);
                return;
            }

            Vector3 ojos = transform.position + Vector3.up * AlturaOjos;
            BuscarCompanerosCaidos(ojos);

            var j = Jugador.Actual;
            if (j == null)
            {
                ViendoJugador = false;
                medidor.Actualizar(dt, false, 0f, 1f);
                return;
            }

            float alcance = Camuflaje.Alcance(Alcance, j.Postura, j.EscondidoEfectivo, j.CajaEfectiva, j.Moviendose);
            if (Estado == EstadoGuardia.Alertado && alcance > 0f) alcance = Mathf.Max(alcance, Alcance * 1.2f);

            bool ve = alcance > 0f
                && Vision.Ve(ojos, transform.forward, j.Centro, alcance, AnguloMedio)
                && LineaLibre(ojos, j.Centro, j.transform);

            ViendoJugador = ve;
            float distancia = Vector3.Distance(transform.position, j.transform.position);
            float s = medidor.Actualizar(dt * (ve ? Camuflaje.FactorSospecha(j.CajaEfectiva) : 1f), ve, distancia, Mathf.Max(alcance, 0.01f));
            Cerebro.Percibir(ve, s, j.transform.position);
            if (ve && Estado == EstadoGuardia.Alertado) DirectorAlerta.Instancia.Avistamiento(j.transform.position);
        }

        /// Un compañero en el suelo y a la vista (fuera de un arbusto) se reporta una sola vez.
        void BuscarCompanerosCaidos(Vector3 ojos)
        {
            foreach (var otro in Todos)
            {
                if (otro == this || otro.reportado || !otro.Cerebro.Caido) continue;
                Vector3 p = otro.transform.position + Vector3.up * 0.3f;
                if (Escondite.Contiene(otro.transform.position)) continue;
                if (Vision.Ve(ojos, transform.forward, p, Alcance * 0.8f, AnguloMedio) && LineaLibre(ojos, p, otro.transform))
                {
                    otro.reportado = true;
                    Cerebro.VerCompaneroCaido(otro.transform.position);
                    // Un inconsciente solo se investiga. Un cadáver dispara la alerta general.
                    if (otro.Estado == EstadoGuardia.Muerto) DirectorAlerta.Instancia.Disparar(otro.transform.position);
                }
            }
        }

        static bool LineaLibre(Vector3 desde, Vector3 hasta, Transform objetivo)
        {
            if (Escondite.BloqueaLinea(desde, hasta)) return false;
            if (!Physics.Linecast(desde, hasta, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return true;
            return hit.transform == objetivo || hit.transform.IsChildOf(objetivo);
        }

        void AlOirRuido(Vector3 pos, float radio)
        {
            if (Sujetado || Estado == EstadoGuardia.Alertado || Cerebro.Caido) return;
            if (Ruido.Oye(transform.position, pos, radio)) Cerebro.OirRuido(pos);
        }

        /// Una bola de nieve le pegó: voltea hacia donde vino.
        public void Golpeado(Vector3 origen)
        {
            if (Sujetado || Estado == EstadoGuardia.Alertado || Cerebro.Caido) return;
            Cerebro.OirRuido(origen);
        }

        /// Dorian le quita el taser estando en el suelo.
        public bool QuitarTaser()
        {
            if (!TieneTaser || !Cerebro.Caido) return false;
            TieneTaser = false;
            var t = Buscar(transform, "Taser");
            if (t != null) t.gameObject.SetActive(false);
            return true;
        }

        /// Lo deja inconsciente. Con forzar (combo o estrangulamiento) también vale si está alertado.
        public void Noquear(bool forzar = false)
        {
            if (!(forzar ? Cerebro.Derribar() : Cerebro.Noquear())) return;
            estadoAnterior = EstadoGuardia.Inconsciente;
            Caer(true);
        }

        /// Muerte definitiva: cae sin respirar y no vuelve a levantarse.
        public void Matar()
        {
            if (!Cerebro.Matar()) return;
            estadoAnterior = EstadoGuardia.Muerto;
            Caer(false);
        }

        void Caer(bool respira)
        {
            aturdido = 0f;
            medidor.Reiniciar();
            CortarTaser();
            ViendoJugador = false;
            reportado = false;
            if (agente.isOnNavMesh) agente.ResetPath();
            if (Animador != null)
            {
                Animador.Respira = respira;
                Animador.Reproducir(BibliotecaPoses.Caer, true);
            }
            // El colisionador se acuesta cuando el cuerpo ya tocó el suelo.
            CancelInvoke(nameof(AcostarCapsula));
            Invoke(nameof(AcostarCapsula), BibliotecaPoses.Caer.Duracion);
        }

        /// Golpe de Dorian (número 1, 2 o 3 del combo). Un guardia alertado que lo mira de frente lo bloquea.
        public ResultadoGolpe RecibirGolpe(Vector3 posDorian, int numero)
        {
            if (Cerebro.Caido || Sujetado) return ResultadoGolpe.Nada;
            bool cubierto = TieneTaser || Pelea.Bloquea;
            if (ReglasCombate.Bloquea(Estado == EstadoGuardia.Alertado, Aturdido, transform.position, transform.forward, posDorian) && cubierto)
            {
                if (Animador != null) Animador.Reproducir(BibliotecaPoses.Bloqueo);
                return ResultadoGolpe.Bloqueado;
            }
            agresor = posDorian;
            CortarTaser();
            Pelea.Reiniciar();
            if (numero >= 3)
            {
                // La patada lo tumba de espaldas, lejos de Dorian.
                Encarar(posDorian);
                Noquear(true);
                return ResultadoGolpe.Derribo;
            }
            aturdido = ReglasCombate.Aturdimiento;
            Detener();
            if (Animador != null) Animador.Reproducir(BibliotecaPoses.Tambaleo);
            return ResultadoGolpe.Aturdio;
        }

        /// Dorian lo toma por la espalda (o toma su cuerpo para arrastrarlo).
        public void SerSujetado()
        {
            if (Sujetado) return;
            Sujetado = true;
            aturdido = 0f;
            CortarTaser();
            medidor.Reiniciar();
            ViendoJugador = false;
            Detener();
            agente.enabled = false;
            if (Animador != null && !Cerebro.Caido) Animador.Reproducir(BibliotecaPoses.SujetarGuardia, true);
        }

        /// Dorian lo suelta: según cómo terminó, cae inconsciente, muere o queda alertado contra él.
        public void Liberar(FinSujecion fin)
        {
            if (!Sujetado) return;
            Sujetado = false;
            agente.enabled = true;
            var dorian = Jugador.Actual;
            // Al dormirlo o matarlo cae de espaldas hacia delante, no encima de Dorian.
            if (dorian != null && (fin == FinSujecion.Inconsciente || fin == FinSujecion.Muerto)) Encarar(dorian.transform.position);
            switch (fin)
            {
                case FinSujecion.Inconsciente:
                    Noquear(true);
                    break;
                case FinSujecion.Muerto:
                    Matar();
                    break;
                default:
                    if (Cerebro.Caido) break;
                    if (Animador != null) Animador.Liberar();
                    Cerebro.Agredido(dorian != null ? dorian.transform.position : transform.position - transform.forward);
                    // Queda pegado a Dorian: sin este margen lo atraparía en el mismo cuadro.
                    graciaCaptura = ReglasCombate.GraciaCaptura;
                    break;
            }
        }

        /// Gira de inmediato hacia un punto (solo en el plano).
        void Encarar(Vector3 punto)
        {
            Vector3 d = punto - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d);
        }

        void AcostarCapsula()
        {
            if (capsula == null || !Cerebro.Caido) return;
            capsula.direction = 2;
            capsula.center = new Vector3(0f, 0.35f, -0.6f);
        }

        void Despertar()
        {
            reportado = false;
            CancelInvoke(nameof(AcostarCapsula));
            if (Animador != null)
            {
                Animador.Respira = false;
                Animador.Reproducir(BibliotecaPoses.Levantarse);
            }
            if (capsula != null)
            {
                capsula.direction = 1;
                capsula.center = new Vector3(0f, capsula.height * 0.5f, 0f);
            }
        }

        void IrA(Vector3 destino, float velocidad)
        {
            if (!agente.isOnNavMesh) return;
            agente.speed = velocidad;
            agente.updateRotation = true;
            if ((agente.destination - destino).sqrMagnitude > 0.04f || !agente.hasPath)
                agente.SetDestination(destino);
        }

        void Detener()
        {
            if (agente.isOnNavMesh && agente.hasPath) agente.ResetPath();
            agente.updateRotation = false;
        }

        void GirarHacia(float yaw, float dt, float velocidad = 180f)
        {
            float actual = transform.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, Mathf.MoveTowardsAngle(actual, yaw, velocidad * dt), 0f);
        }

        void MirarA(Vector3 punto, float dt)
        {
            Vector3 d = punto - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) GirarHacia(Quaternion.LookRotation(d).eulerAngles.y, dt);
        }

        void Actuar(float dt, bool llego)
        {
            switch (Estado)
            {
                case EstadoGuardia.Patrullando:
                case EstadoGuardia.Regresando:
                    Patrullar(dt, llego);
                    break;
                case EstadoGuardia.Sospechando:
                    Detener();
                    MirarA(Cerebro.PuntoInteres, dt);
                    break;
                case EstadoGuardia.Investigando:
                    if (!llego) IrA(Cerebro.PuntoInteres, VelInvestigar);
                    else { Detener(); GirarHacia(transform.eulerAngles.y + 90f, dt, 90f); }
                    break;
                case EstadoGuardia.Alertado:
                    if (taser.Cargando && Jugador.Actual != null)
                    {
                        Detener();
                        MirarA(Jugador.Actual.transform.position, dt);
                        break;
                    }
                    IrA(Cerebro.PuntoInteres, VelPersecucion);
                    if (ViendoJugador) MirarA(Cerebro.PuntoInteres, dt);
                    break;
                case EstadoGuardia.Buscando:
                    if (llego || !agente.hasPath)
                    {
                        Vector3 azar = Cerebro.PuntoInteres + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                        if (NavMesh.SamplePosition(azar, out var hit, 3f, NavMesh.AllAreas)) IrA(hit.position, VelInvestigar);
                    }
                    break;
                case EstadoGuardia.Inconsciente:
                case EstadoGuardia.Muerto:
                    Detener();
                    break;
            }
        }

        void Patrullar(float dt, bool llego)
        {
            if (Ruta != null && Ruta.Length >= 2)
            {
                Vector3 objetivo = Ruta[indiceRuta];
                Vector3 plano = objetivo - transform.position;
                plano.y = 0f;
                if (plano.magnitude > 0.4f)
                {
                    IrA(objetivo, VelPatrulla);
                    return;
                }
                Detener();
                tiempoPausa += dt;
                if (tiempoPausa >= 1.5f)
                {
                    tiempoPausa = 0f;
                    indiceRuta = (indiceRuta + 1) % Ruta.Length;
                }
                return;
            }

            Vector3 aPuesto = puesto - transform.position;
            aPuesto.y = 0f;
            if (aPuesto.magnitude > 0.4f)
            {
                IrA(puesto, VelPatrulla);
                return;
            }
            Detener();
            if (AngulosVigilancia != null && AngulosVigilancia.Length > 0)
            {
                tiempoVigilancia += dt;
                if (tiempoVigilancia >= 3f)
                {
                    tiempoVigilancia = 0f;
                    indiceVigilancia = (indiceVigilancia + 1) % AngulosVigilancia.Length;
                }
                GirarHacia(AngulosVigilancia[indiceVigilancia], dt, 60f);
            }
            else
            {
                GirarHacia(yawPuesto, dt, 120f);
            }
        }

        /// Dorian fue alcanzado: deja de perseguir y se queda forcejeando con él.
        public void Agarrar(Jugador j)
        {
            if (j == null || Agarrando || Cerebro.Caido) return;
            Agarrando = true;
            aturdido = 0f;
            CortarTaser();
            Detener();
            Encarar(j.transform.position);
            if (Animador != null) Animador.Reproducir(BibliotecaPoses.SujetarDorian, true);
        }

        /// Dorian se soltó: el guardia queda tambaleándose y tarda en volver a agarrar.
        public void SoltarAgarre()
        {
            if (!Agarrando) return;
            Agarrando = false;
            aturdido = ReglasCombate.TambaleoEscape;
            graciaCaptura = ReglasCombate.GraciaCaptura;
            agresor = Jugador.Actual != null ? Jugador.Actual.transform.position : transform.position - transform.forward;
            if (Animador != null)
            {
                Animador.Liberar();
                Animador.Reproducir(BibliotecaPoses.Tambaleo);
            }
        }

        void RevisarAgarre()
        {
            if (Estado != EstadoGuardia.Alertado || graciaCaptura > 0f || Agarrando) return;
            var j = Jugador.Actual;
            if (j == null || j.EscondidoEfectivo || !j.Aturdido || j.Agarrado) return;
            if (Vector3.Distance(transform.position, j.transform.position) <= DistCaptura)
                j.SerAgarrado(this);
        }
    }
}
