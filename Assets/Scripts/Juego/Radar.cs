using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Radar de la esquina: una imagen pixelada, con el norte arriba, que cada cuadro muestra los obstáculos,
    /// los escondites, la meta, a los guardias y las cámaras con su cono de visión, y a Dorian.
    /// El mapa fijo se dibuja una vez desde los colisionadores de la escena. Interfaz lo pinta en pantalla.
    public class Radar : MonoBehaviour
    {
        public const int Tam = 96;
        public const float PixelesPorMetro = 3f;
        /// El centro del radar va estos metros por delante de Dorian para mostrar más de lo que viene.
        public const float Adelanto = 5f;

        public static readonly Color32 ColorFondo = new Color32(10, 36, 24, 215);
        public static readonly Color32 ColorObstaculo = new Color32(90, 200, 130, 255);
        public static readonly Color32 ColorMuro = new Color32(165, 225, 255, 255);
        public static readonly Color32 ColorPasoBajo = new Color32(45, 115, 75, 255);
        public static readonly Color32 ColorEscondite = new Color32(25, 85, 40, 255);
        public static readonly Color32 ColorMeta = new Color32(255, 255, 170, 255);
        public static readonly Color32 ColorJugador = new Color32(255, 255, 255, 255);
        public static readonly Color32 ColorGuardia = new Color32(255, 55, 55, 255);
        public static readonly Color32 ColorGuardiaFuera = new Color32(140, 140, 150, 255);
        public static readonly Color32 ColorCamara = new Color32(255, 200, 70, 255);
        public static readonly Color32 ColorCamaraAlerta = new Color32(255, 70, 55, 255);
        public static readonly Color32 ColorCamaraApagada = new Color32(120, 122, 130, 255);
        public static readonly Color32 BordeMuro = new Color32(240, 255, 255, 255);
        public static readonly Color32 BordeObstaculo = new Color32(150, 255, 185, 255);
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
        CamaraVigilancia[] camaras = new CamaraVigilancia[0];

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
            camaras = FindObjectsByType<CamaraVigilancia>(FindObjectsSortMode.None);
            DibujarMapa();
            Actualizar();
        }

        void LateUpdate() => Actualizar();

        // ---------- mapa fijo ----------

        enum Tipo { Ninguno, Escondite, PasoBajo, Obstaculo, Muro }

        static Tipo Clasificar(Collider c)
        {
            if (!c.enabled || c.GetComponentInParent<Jugador>() != null || c.GetComponentInParent<Guardia>() != null || c.GetComponentInParent<BolaNieve>() != null)
                return Tipo.Ninguno;
            if (c.isTrigger) return c.GetComponentInParent<Escondite>() != null ? Tipo.Escondite : Tipo.Ninguno;
            var b = c.bounds;
            if (b.max.y < 0.35f) return Tipo.Ninguno; // suelo, hielo y manchas planas
            string nombre = c.name;
            if (nombre.Contains("Muro") || nombre.Contains("Dintel") || nombre.Contains("Compuerta")
                || nombre.Contains("Pared")) return Tipo.Muro;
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
            foreach (var capa in new[] { Tipo.Escondite, Tipo.PasoBajo, Tipo.Obstaculo, Tipo.Muro })
                foreach (var (c, t) in colisionadores)
                    if (t == capa) Rasterizar(c, ColorDe(t));
            Contornos();
        }

        static Color32 ColorDe(Tipo t) => t switch
        {
            Tipo.Escondite => ColorEscondite,
            Tipo.PasoBajo => ColorPasoBajo,
            Tipo.Muro => ColorMuro,
            _ => ColorObstaculo
        };

        /// Un borde claro separa muros, obstáculos y huecos para que el plano se lea de un vistazo.
        void Contornos()
        {
            var original = (Color32[])mapa.Clone();
            for (int z = 0; z < mapaAlto; z++)
                for (int x = 0; x < mapaAncho; x++)
                {
                    int i = z * mapaAncho + x;
                    Color32 c = original[i];
                    if (Igual(c, ColorFondo)) continue;
                    bool borde = x == 0 || z == 0 || x == mapaAncho - 1 || z == mapaAlto - 1;
                    if (!borde && (VecinoDistinto(original, x - 1, z, c) || VecinoDistinto(original, x + 1, z, c)
                        || VecinoDistinto(original, x, z - 1, c) || VecinoDistinto(original, x, z + 1, c))) borde = true;
                    if (!borde) continue;
                    if (Igual(c, ColorMuro)) mapa[i] = BordeMuro;
                    else if (Igual(c, ColorObstaculo)) mapa[i] = BordeObstaculo;
                }
        }

        static bool Igual(Color32 a, Color32 b)
            => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        bool VecinoDistinto(Color32[] original, int x, int z, Color32 c)
            => !Igual(original[z * mapaAncho + x], c);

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

            DibujarMeta();
            foreach (var c in camaras) DibujarCamara(c);
            foreach (var g in Guardia.Todos) DibujarGuardia(g);
            Marca(new Vector2(pj.x, pj.z), 1, ColorJugador);
            Vector3 f = j.transform.forward;
            Marca(new Vector2(pj.x + f.x * 0.9f, pj.z + f.z * 0.9f), 0, ColorJugador);

            Textura.SetPixels32(cuadro);
            Textura.Apply(false);
        }

        /// Solo la meta, y solo después de que un guardia la revele. El radar no muestra la ruta sugerida.
        void DibujarMeta()
        {
            if (ruta.Length == 0 || !GestorJuego.MetaRevelada) return;
            var meta = ruta[ruta.Length - 1];
            // Pulso de 2 s al revelarse, para que el jugador note el punto nuevo.
            float t = Time.time - GestorJuego.TiempoRevelada;
            if (t < DuracionPulso && Mathf.FloorToInt(t * 4f) % 2 == 0) Marca(meta, 4, ColorMeta);
            Marca(meta, 2, ColorMeta);
        }

        const float DuracionPulso = 2f;

        /// Los puntos de vista de las cámaras se marcan con su cono y un punto, como los guardias,
        /// pero en ámbar para distinguirlos y en gris cuando el panel ha cortado su señal.
        void DibujarCamara(CamaraVigilancia c)
        {
            if (c == null || c.Cerebro == null) return;
            var centro = new Vector2(c.transform.position.x, c.transform.position.z);
            if (!c.Activa)
            {
                Marca(centro, 1, ColorCamaraApagada);
                return;
            }

            Color32 cono = c.Detectando || (DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase != FaseAlerta.Normal)
                ? ColorCamaraAlerta : ColorCamara;
            Vector2 frente = new Vector2(Mathf.Sin(c.Cerebro.Yaw * Mathf.Deg2Rad), Mathf.Cos(c.Cerebro.Yaw * Mathf.Deg2Rad));
            float cos = Mathf.Cos(c.AnguloMedio * Mathf.Deg2Rad);
            int radio = Mathf.CeilToInt(c.Alcance * PixelesPorMetro);
            Vector2Int p = APixel(centro);
            for (int z = Mathf.Max(0, p.y - radio); z <= Mathf.Min(Tam - 1, p.y + radio); z++)
                for (int x = Mathf.Max(0, p.x - radio); x <= Mathf.Min(Tam - 1, p.x + radio); x++)
                {
                    Vector2 d = new Vector2(x - p.x, z - p.y) / PixelesPorMetro;
                    float m = d.magnitude;
                    if (m < 0.01f || m > c.Alcance || Vector2.Dot(d / m, frente) < cos) continue;
                    int i = z * Tam + x;
                    cuadro[i] = Color32.Lerp(cuadro[i], cono, 0.35f);
                }
            Marca(centro, 1, cono);
        }

        void DibujarGuardia(Guardia g)
        {
            Vector3 p = g.transform.position;
            var centro = new Vector2(p.x, p.z);
            if (g.Cerebro.Caido)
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
