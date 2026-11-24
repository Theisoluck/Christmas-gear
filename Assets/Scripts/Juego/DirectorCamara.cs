using System.Collections.Generic;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Cámara en tercera persona desde arriba, con ángulo fijo, que sigue a Dorian y mira un poco hacia donde camina.
    /// Una ZonaCamara puede reemplazar el encuadre mientras Dorian esté dentro (los cambios de zona son cortes).
    /// Lo grande que tapa a Dorian o queda encima de él (techos, copas de pinos) se vuelve semitransparente.
    [RequireComponent(typeof(Camera))]
    public class DirectorCamara : MonoBehaviour
    {
        public Vector3 Desplazamiento = new Vector3(0f, 7.6f, -4.9f);
        public float Inclinacion = 57f;
        public float CampoVision = 45f;
        public float Anticipacion = 2.5f;
        /// Solo se transparenta lo que es más alto que esto (metros): lo bajo nunca estorba.
        public float AlturaMinima = 1.2f;
        /// Pares de materiales preparados por el constructor del nivel (opaco y su versión transparente).
        public Material[] Opacos = new Material[0];
        public Material[] Transparentes = new Material[0];

        const float Retardo = 0.25f;

        class Grupo
        {
            public Renderer[] Piezas;
            public Material[][] Originales;
            public Material[][] Claros;
            public Bounds Limites;
            public bool Transparente;
            public float UltimoToque;
        }

        ZonaCamara actual;
        readonly List<ZonaCamara> zonas = new List<ZonaCamara>();
        readonly List<Grupo> grupos = new List<Grupo>();
        Camera cam;
        Vector3 foco;
        bool primerCuadro = true;

        void Start()
        {
            cam = GetComponent<Camera>();
            zonas.AddRange(FindObjectsByType<ZonaCamara>());
            zonas.Sort((a, b) => b.Prioridad.CompareTo(a.Prioridad));
            ArmarGrupos();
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

            Transparentar(j);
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

        // ---------- transparencias ----------

        /// Agrupa las piezas de cada objeto de la escena (un pino, la cabaña, un barril) para transparentarlo completo.
        void ArmarGrupos()
        {
            var pares = new Dictionary<Material, Material>();
            for (int i = 0; i < Mathf.Min(Opacos.Length, Transparentes.Length); i++)
                if (Opacos[i] != null && Transparentes[i] != null) pares[Opacos[i]] = Transparentes[i];

            var porRaiz = new Dictionary<Transform, List<Renderer>>();
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (r.GetComponentInParent<Jugador>() != null || r.GetComponentInParent<Guardia>() != null
                    || r.GetComponentInParent<BolaNieve>() != null || r.GetComponentInParent<Camera>() != null)
                    continue;
                // Raíz del grupo: el hijo directo del objeto raíz de la escena (Nivel/Pino/pieza -> Pino).
                var raiz = r.transform;
                while (raiz.parent != null && raiz.parent.parent != null) raiz = raiz.parent;
                if (!porRaiz.TryGetValue(raiz, out var lista)) porRaiz[raiz] = lista = new List<Renderer>();
                lista.Add(r);
            }

            foreach (var lista in porRaiz.Values)
            {
                var g = new Grupo { Piezas = lista.ToArray() };
                g.Limites = lista[0].bounds;
                foreach (var r in lista) g.Limites.Encapsulate(r.bounds);
                if (g.Limites.max.y < AlturaMinima) continue;
                g.Originales = new Material[lista.Count][];
                g.Claros = new Material[lista.Count][];
                for (int i = 0; i < lista.Count; i++)
                {
                    var mats = lista[i].sharedMaterials;
                    g.Originales[i] = mats;
                    g.Claros[i] = new Material[mats.Length];
                    for (int k = 0; k < mats.Length; k++)
                        g.Claros[i][k] = mats[k] == null ? null : pares.TryGetValue(mats[k], out var t) ? t : Paleta.Transparente(mats[k]);
                }
                grupos.Add(g);
            }
        }

        void Transparentar(Jugador j)
        {
            Vector3 centro = j.Centro;
            Vector3 hacia = centro - transform.position;
            float largo = hacia.magnitude - 0.3f;
            var linea = new Ray(transform.position, hacia.normalized);
            var arriba = new Ray(centro, Vector3.up);
            float ahora = Time.unscaledTime;

            foreach (var g in grupos)
            {
                bool tapa = (g.Limites.IntersectRay(linea, out float d) && d <= largo)
                    || (g.Limites.IntersectRay(arriba, out float d2) && d2 <= 25f);
                if (tapa) g.UltimoToque = ahora;

                if (tapa && !g.Transparente) Aplicar(g, g.Claros, true);
                else if (!tapa && g.Transparente && ahora - g.UltimoToque > Retardo) Aplicar(g, g.Originales, false);
            }
        }

        static void Aplicar(Grupo g, Material[][] materiales, bool transparente)
        {
            for (int i = 0; i < g.Piezas.Length; i++)
                if (g.Piezas[i] != null) g.Piezas[i].sharedMaterials = materiales[i];
            g.Transparente = transparente;
        }

        void OnDestroy()
        {
            foreach (var g in grupos)
                if (g.Transparente) Aplicar(g, g.Originales, false);
        }
    }
}
