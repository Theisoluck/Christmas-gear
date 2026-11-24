using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Radar de la esquina: una imagen pixelada, con el norte arriba, que cada cuadro muestra los obstáculos,
    /// los escondites, la ruta sugerida, a los guardias con su cono de visión y a Dorian.
    /// El mapa fijo se dibuja una vez desde los colisionadores de la escena. Interfaz lo pinta en pantalla.
    public class Radar : MonoBehaviour
    {
        public const int Tam = 96;
        public const float PixelesPorMetro = 3f;
        /// El centro del radar va estos metros por delante de Dorian para mostrar más de lo que viene.
        public const float Adelanto = 5f;

        public static readonly Color32 ColorFondo = new Color32(10, 36, 24, 215);
        public static readonly Color32 ColorObstaculo = new Color32(90, 200, 130, 255);
        public static readonly Color32 ColorPasoBajo = new Color32(45, 115, 75, 255);
        public static readonly Color32 ColorEscondite = new Color32(25, 85, 40, 255);
        public static readonly Color32 ColorRuta = new Color32(255, 215, 60, 255);
        public static readonly Color32 ColorRutaHecha = new Color32(105, 95, 45, 235);
        public static readonly Color32 ColorMeta = new Color32(255, 255, 170, 255);
        public static readonly Color32 ColorJugador = new Color32(255, 255, 255, 255);
        public static readonly Color32 ColorGuardia = new Color32(255, 55, 55, 255);
        public static readonly Color32 ColorGuardiaFuera = new Color32(140, 140, 150, 255);
        static readonly Color32 ConoNormal = new Color32(200, 40, 40, 255);
        static readonly Color32 ConoSospecha = new Color32(230, 190, 40, 255);
        static readonly Color32 ConoAlerta = new Color32(255, 30, 30, 255);

        public static Radar Actual { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => Actual = null;

        public Texture2D Textura { get; private set; }

        Color32[] mapa;
        int mapaAncho, mapaAlto;
        Vector2 mapaOrigen;
        readonly Color32[] cuadro = new Color32[Tam * Tam];
        Vector2 ventanaOrigen;
        Vector2[] ruta = new Vector2[0];

        void OnEnable() => Actual = this;
        void OnDisable() { if (Actual == this) Actual = null; }

        void Start()
        {
            Textura = new Texture2D(Tam, Tam, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Radar" };
            var guia = FindAnyObjectByType<RutaGuia>();
            if (guia != null && guia.Puntos != null)
            {
                ruta = new Vector2[guia.Puntos.Length];
                for (int i = 0; i < ruta.Length; i++) ruta[i] = new Vector2(guia.Puntos[i].x, guia.Puntos[i].z);
            }
            DibujarMapa();
            Actualizar();
        }

        void LateUpdate() => Actualizar();

        // ---------- mapa fijo ----------

        enum Tipo { Ninguno, Escondite, PasoBajo, Obstaculo }

        static Tipo Clasificar(Collider c)
        {
            if (!c.enabled || c.GetComponentInParent<Jugador>() != null || c.GetComponentInParent<Guardia>() != null || c.GetComponentInParent<BolaNieve>() != null)
                return Tipo.Ninguno;
            if (c.isTrigger) return c.GetComponentInParent<Escondite>() != null ? Tipo.Escondite : Tipo.Ninguno;
            var b = c.bounds;
            if (b.max.y < 0.35f) return Tipo.Ninguno; // suelo, hielo y manchas planas
            return b.min.y > 0.3f ? Tipo.PasoBajo : Tipo.Obstaculo;
        }

        void DibujarMapa()
        {
            var colisionadores = new List<(Collider c, Tipo t)>();
            bool hay = false;
            Bounds total = default;
            foreach (var c in FindObjectsByType<Collider>())
            {
                var t = Clasificar(c);
                if (t == Tipo.Ninguno) continue;
                colisionadores.Add((c, t));
                if (!hay) { total = c.bounds; hay = true; } else total.Encapsulate(c.bounds);
            }
            foreach (var p in ruta)
            {
                var v = new Vector3(p.x, 0f, p.y);
                if (!hay) { total = new Bounds(v, Vector3.zero); hay = true; } else total.Encapsulate(v);
            }
            if (!hay) total = new Bounds(Vector3.zero, Vector3.zero);
            total.Expand(Tam / PixelesPorMetro);

            mapaOrigen = new Vector2(Mathf.Floor(total.min.x), Mathf.Floor(total.min.z));
            mapaAncho = Mathf.CeilToInt(total.size.x * PixelesPorMetro) + 1;
            mapaAlto = Mathf.CeilToInt(total.size.z * PixelesPorMetro) + 1;
            mapa = new Color32[mapaAncho * mapaAlto];
            for (int i = 0; i < mapa.Length; i++) mapa[i] = ColorFondo;

            // Por capas: lo que bloquea queda encima de lo que se cruza agachado o arrastrándose.
            foreach (var capa in new[] { Tipo.Escondite, Tipo.PasoBajo, Tipo.Obstaculo })
                foreach (var (c, t) in colisionadores)
                    if (t == capa) Rasterizar(c, ColorDe(t));
        }

        static Color32 ColorDe(Tipo t) => t switch
        {
            Tipo.Escondite => ColorEscondite,
            Tipo.PasoBajo => ColorPasoBajo,
            _ => ColorObstaculo
        };

        void Rasterizar(Collider c, Color32 color)
        {
            var b = c.bounds;
            float y = Mathf.Clamp(1f, b.min.y + 0.05f, b.max.y - 0.05f);
            bool exacto = !(c is MeshCollider mc) || mc.convex;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - mapaOrigen.x) * PixelesPorMetro));
            int x1 = Mathf.Min(mapaAncho - 1, Mathf.FloorToInt((b.max.x - mapaOrigen.x) * PixelesPorMetro));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - mapaOrigen.y) * PixelesPorMetro));
            int z1 = Mathf.Min(mapaAlto - 1, Mathf.FloorToInt((b.max.z - mapaOrigen.y) * PixelesPorMetro));
            for (int pz = z0; pz <= z1; pz++)
                for (int px = x0; px <= x1; px++)
                {
                    var p = new Vector3(mapaOrigen.x + (px + 0.5f) / PixelesPorMetro, y, mapaOrigen.y + (pz + 0.5f) / PixelesPorMetro);
                    if (exacto && (c.ClosestPoint(p) - p).sqrMagnitude > 0.0001f) continue;
                    mapa[pz * mapaAncho + px] = color;
                }
        }

        // ---------- cada cuadro ----------

        void Actualizar()
        {
            var j = Jugador.Actual;
            if (j == null || mapa == null) return;
            Vector3 pj = j.transform.position;

            float medio = Tam * 0.5f / PixelesPorMetro;
            int ox = Mathf.FloorToInt((pj.x - medio - mapaOrigen.x) * PixelesPorMetro);
            int oz = Mathf.FloorToInt((pj.z + Adelanto - medio - mapaOrigen.y) * PixelesPorMetro);
            ventanaOrigen = mapaOrigen + new Vector2(ox, oz) / PixelesPorMetro;
            for (int z = 0; z < Tam; z++)
                for (int x = 0; x < Tam; x++)
                {
                    int mx = ox + x, mz = oz + z;
                    cuadro[z * Tam + x] = mx >= 0 && mz >= 0 && mx < mapaAncho && mz < mapaAlto ? mapa[mz * mapaAncho + mx] : ColorFondo;
                }

            DibujarRuta(new Vector2(pj.x, pj.z));
            foreach (var g in Guardia.Todos) DibujarGuardia(g);
            Marca(new Vector2(pj.x, pj.z), 1, ColorJugador);
            Vector3 f = j.transform.forward;
            Marca(new Vector2(pj.x + f.x * 0.9f, pj.z + f.z * 0.9f), 0, ColorJugador);

            Textura.SetPixels32(cuadro);
            Textura.Apply(false);
        }

        void DibujarRuta(Vector2 dorian)
        {
            if (ruta.Length < 2) return;
            float avance = GuiaRuta.Avance(ruta, dorian);
            float recorrido = 0f, paso = 0.5f / PixelesPorMetro;
            for (int i = 1; i < ruta.Length; i++)
            {
                Vector2 a = ruta[i - 1], b = ruta[i];
                float largo = Vector2.Distance(a, b);
                for (float d = 0f; d <= largo; d += paso)
                    Poner(Vector2.Lerp(a, b, d / largo), recorrido + d > avance ? ColorRuta : ColorRutaHecha);
                recorrido += largo;
            }
            Marca(ruta[ruta.Length - 1], 2, ColorMeta);
        }

        void DibujarGuardia(Guardia g)
        {
            Vector3 p = g.transform.position;
            var centro = new Vector2(p.x, p.z);
            if (g.Estado == EstadoGuardia.Inconsciente)
            {
                Marca(centro, 1, ColorGuardiaFuera);
                return;
            }

            Color32 cono = g.Estado switch
            {
                EstadoGuardia.Alertado => ConoAlerta,
                EstadoGuardia.Patrullando => ConoNormal,
                _ => ConoSospecha
            };
            Vector2 frente = new Vector2(g.transform.forward.x, g.transform.forward.z).normalized;
            float cos = Mathf.Cos(g.AnguloMedio * Mathf.Deg2Rad);
            int radio = Mathf.CeilToInt(g.Alcance * PixelesPorMetro);
            Vector2Int c = APixel(centro);
            for (int z = Mathf.Max(0, c.y - radio); z <= Mathf.Min(Tam - 1, c.y + radio); z++)
                for (int x = Mathf.Max(0, c.x - radio); x <= Mathf.Min(Tam - 1, c.x + radio); x++)
                {
                    Vector2 d = new Vector2(x - c.x, z - c.y) / PixelesPorMetro;
                    float m = d.magnitude;
                    if (m < 0.01f || m > g.Alcance || Vector2.Dot(d / m, frente) < cos) continue;
                    int i = z * Tam + x;
                    cuadro[i] = Color32.Lerp(cuadro[i], cono, 0.45f);
                }
            Marca(centro, 1, ColorGuardia);
        }

        Vector2Int APixel(Vector2 mundo)
            => new Vector2Int(Mathf.FloorToInt((mundo.x - ventanaOrigen.x) * PixelesPorMetro), Mathf.FloorToInt((mundo.y - ventanaOrigen.y) * PixelesPorMetro));

        void Poner(Vector2 mundo, Color32 color)
        {
            var p = APixel(mundo);
            if (p.x >= 0 && p.y >= 0 && p.x < Tam && p.y < Tam) cuadro[p.y * Tam + p.x] = color;
        }

        /// Cuadro de (2r+1) píxeles de lado centrado en el punto.
        void Marca(Vector2 mundo, int r, Color32 color)
        {
            var p = APixel(mundo);
            for (int z = p.y - r; z <= p.y + r; z++)
                for (int x = p.x - r; x <= p.x + r; x++)
                    if (x >= 0 && z >= 0 && x < Tam && z < Tam) cuadro[z * Tam + x] = color;
        }

        /// Color del radar en ese punto del mundo (fondo si queda fuera de la ventana).
        public Color32 PixelEn(Vector3 mundo)
        {
            var p = APixel(new Vector2(mundo.x, mundo.z));
            return p.x >= 0 && p.y >= 0 && p.x < Tam && p.y < Tam ? cuadro[p.y * Tam + p.x] : ColorFondo;
        }
    }
}
