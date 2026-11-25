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

        public CerebroGuardia Cerebro { get; } = new CerebroGuardia();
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

        void Awake()
        {
            agente = GetComponent<NavMeshAgent>();
            capsula = GetComponent<CapsuleCollider>();
            Animador = GetComponent<AnimadorPiezas>();
            puesto = transform.position;
            yawPuesto = transform.eulerAngles.y;
            chispa = Buscar(transform, "Chispa");
            CrearRayo();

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
            Percibir(dt);

            bool llego = agente.isOnNavMesh && !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.15f;
            Cerebro.Actualizar(dt, llego);

            if (Estado != estadoAnterior)
            {
                if (Estado == EstadoGuardia.Alertado) DirectorAlerta.Instancia.Disparar(Cerebro.PuntoInteres);
                if (estadoAnterior == EstadoGuardia.Inconsciente) Despertar();
                estadoAnterior = Estado;
            }

            Actuar(dt, llego);
            ActualizarTaser(dt);
            SonarPasos(dt);
            RevisarCaptura();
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
            bool cargabaAntes = taser.Cargando;
            ResultadoTaser r = ResultadoTaser.Nada;
            if (j == null) taser.Reiniciar();
            else
            {
                float distancia = Vector3.Distance(transform.position, j.transform.position);
                r = taser.Actualizar(dt, Estado == EstadoGuardia.Alertado, ViendoJugador && !j.EscondidoEfectivo, distancia);
            }

            if (chispa != null)
                chispa.gameObject.SetActive(taser.Cargando && Mathf.FloorToInt(Time.time / 0.05f) % 2 == 0);

            if (taser.Cargando && !cargabaAntes) voz.PlayOneShot(DirectorAudio.Instancia.ClipTaser);
            if (r == ResultadoTaser.Fallo) voz.Stop();

            if (r == ResultadoTaser.Disparo)
            {
                voz.Stop();
                // El efecto 2D del director sigue sonando aunque Atrapar detenga el juego.
                DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipDisparo);
                Vector3 origen = chispa != null ? chispa.position : transform.position + Vector3.up * 1f + transform.forward * 0.4f;
                rayo.SetPosition(0, origen);
                rayo.SetPosition(1, j.Centro);
                rayo.enabled = true;
                tiempoRayo = DuracionRayo;
                j.Electrocutar();
                GestorJuego.Atrapar();
            }
        }

        void Percibir(float dt)
        {
            var j = Jugador.Actual;
            if (j == null || Estado == EstadoGuardia.Inconsciente)
            {
                ViendoJugador = false;
                medidor.Actualizar(dt, false, 0f, 1f);
                return;
            }

            Vector3 ojos = transform.position + Vector3.up * AlturaOjos;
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

            foreach (var otro in Todos)
            {
                if (otro == this || otro.reportado || otro.Estado != EstadoGuardia.Inconsciente) continue;
                Vector3 p = otro.transform.position + Vector3.up * 0.3f;
                if (Escondite.Contiene(otro.transform.position)) continue;
                if (Vision.Ve(ojos, transform.forward, p, Alcance * 0.8f, AnguloMedio) && LineaLibre(ojos, p, otro.transform))
                {
                    otro.reportado = true;
                    Cerebro.VerCompaneroCaido(otro.transform.position);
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
            if (Estado == EstadoGuardia.Alertado || Estado == EstadoGuardia.Inconsciente) return;
            if (Ruido.Oye(transform.position, pos, radio)) Cerebro.OirRuido(pos);
        }

        /// Una bola de nieve le pegó: voltea hacia donde vino.
        public void Golpeado(Vector3 origen)
        {
            if (Estado == EstadoGuardia.Alertado || Estado == EstadoGuardia.Inconsciente) return;
            Cerebro.OirRuido(origen);
        }

        public void Noquear()
        {
            if (!Cerebro.Noquear()) return;
            estadoAnterior = EstadoGuardia.Inconsciente;
            medidor.Reiniciar();
            taser.Reiniciar();
            if (voz != null) voz.Stop();
            if (chispa != null) chispa.gameObject.SetActive(false);
            ViendoJugador = false;
            reportado = false;
            if (agente.isOnNavMesh) agente.ResetPath();
            if (Animador != null)
            {
                Animador.Respira = true;
                Animador.Reproducir(BibliotecaPoses.Caer, true);
            }
            // El colisionador se acuesta cuando el cuerpo ya tocó el suelo.
            CancelInvoke(nameof(AcostarCapsula));
            Invoke(nameof(AcostarCapsula), BibliotecaPoses.Caer.Duracion);
        }

        void AcostarCapsula()
        {
            if (capsula == null || Estado != EstadoGuardia.Inconsciente) return;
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

        void RevisarCaptura()
        {
            if (Estado != EstadoGuardia.Alertado) return;
            var j = Jugador.Actual;
            if (j == null || j.EscondidoEfectivo) return;
            if (Vector3.Distance(transform.position, j.transform.position) <= DistCaptura)
                GestorJuego.Atrapar();
        }
    }
}
