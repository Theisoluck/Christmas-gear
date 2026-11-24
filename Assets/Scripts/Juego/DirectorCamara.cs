using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChristmasGear.Juego
{
    /// Cámara en tercera persona desde arriba, con ángulo fijo, que sigue a Dorian y mira un poco hacia donde camina.
    /// Una ZonaCamara puede reemplazar el encuadre mientras Dorian esté dentro (los cambios de zona son cortes).
    /// Lo que se interpone entre la cámara y Dorian se oculta y conserva su sombra.
    [RequireComponent(typeof(Camera))]
    public class DirectorCamara : MonoBehaviour
    {
        public Vector3 Desplazamiento = new Vector3(0f, 7.6f, -4.9f);
        public float Inclinacion = 57f;
        public float CampoVision = 45f;
        public float Anticipacion = 2.5f;

        ZonaCamara actual;
        readonly List<ZonaCamara> zonas = new List<ZonaCamara>();
        readonly HashSet<Renderer> ocultos = new HashSet<Renderer>();
        readonly HashSet<Renderer> tapanAhora = new HashSet<Renderer>();
        readonly RaycastHit[] golpes = new RaycastHit[16];
        Camera cam;
        Vector3 foco;
        bool primerCuadro = true;

        void Start()
        {
            cam = GetComponent<Camera>();
            zonas.AddRange(FindObjectsByType<ZonaCamara>());
            zonas.Sort((a, b) => b.Prioridad.CompareTo(a.Prioridad));
        }

        void LateUpdate()
        {
            var j = Jugador.Actual;
            if (j == null) return;
            Vector3 p = j.transform.position;

            bool corte = primerCuadro;
            primerCuadro = false;
            if (actual == null || !actual.Contiene(p))
            {
                ZonaCamara nueva = null;
                foreach (var z in zonas)
                    if (z.Contiene(p)) { nueva = z; break; }
                if (nueva != actual) { actual = nueva; corte = true; }
            }

            float suave = corte ? 1f : 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
            if (actual == null) Seguir(j, suave);
            else Encuadrar(actual, j, suave);

            Desocultar(j);
        }

        void Seguir(Jugador j, float suave)
        {
            Vector3 frente = j.transform.forward;
            frente.y = 0f;
            Vector3 objetivo = j.transform.position + frente.normalized * Anticipacion;
            foco = suave >= 1f ? objetivo : Vector3.Lerp(foco, objetivo, suave);
            cam.fieldOfView = CampoVision;
            transform.SetPositionAndRotation(foco + Desplazamiento, Quaternion.Euler(Inclinacion, 0f, 0f));
        }

        void Encuadrar(ZonaCamara z, Jugador j, float suave)
        {
            Vector3 p = j.transform.position;
            foco = p;
            cam.fieldOfView = z.CampoVision;
            switch (z.Modo)
            {
                case ModoCamara.Fija:
                    transform.SetPositionAndRotation(z.Posicion, Quaternion.Euler(z.Rotacion));
                    break;
                case ModoCamara.MiraJugador:
                    transform.position = z.Posicion;
                    var mira = Quaternion.LookRotation(p + Vector3.up * 0.5f - z.Posicion);
                    transform.rotation = Quaternion.Slerp(transform.rotation, mira, suave);
                    break;
                case ModoCamara.Sigue:
                    transform.rotation = Quaternion.Euler(z.Rotacion);
                    Vector3 offset = Quaternion.Euler(0f, z.Rotacion.y, 0f) * z.Desplazamiento;
                    transform.position = Vector3.Lerp(transform.position, p + offset, suave);
                    break;
            }
        }

        /// Oculta (dejando la sombra) lo que tapa a Dorian y vuelve a mostrar lo que ya no lo tapa.
        void Desocultar(Jugador j)
        {
            tapanAhora.Clear();
            Vector3 desde = transform.position;
            Vector3 hasta = j.Centro;
            Vector3 dir = hasta - desde;
            float dist = dir.magnitude;
            int n = Physics.SphereCastNonAlloc(desde, 0.3f, dir / dist, golpes, dist - 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = golpes[i].collider;
                if (c.GetComponentInParent<Jugador>() != null || c.GetComponentInParent<Guardia>() != null) continue;
                // Un objeto armado con piezas (un pino) tiene el colisionador en una sola pieza: se oculta el objeto completo.
                var raiz = c.transform;
                if (raiz.parent != null && raiz.parent.parent != null) raiz = raiz.parent;
                foreach (var r in raiz.GetComponentsInChildren<Renderer>()) tapanAhora.Add(r);
            }

            foreach (var r in tapanAhora)
                if (r != null && ocultos.Add(r)) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

            ocultos.RemoveWhere(r =>
            {
                if (r == null) return true;
                if (tapanAhora.Contains(r)) return false;
                r.shadowCastingMode = ShadowCastingMode.On;
                return true;
            });
        }
    }
}
