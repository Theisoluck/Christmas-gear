using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// HUD y pantallas con IMGUI, sobre un lienzo virtual de 640x360 escalado a la ventana.
    public class Interfaz : MonoBehaviour
    {
        const float Ancho = 640f, Alto = 360f;
        public string Titulo = "Christmas Gear";
        /// Subtítulo de la pantalla de título. Lo cambia el constructor de cada nivel.
        public string Nivel = "NIVEL 1: EL BOSQUE";

        /// Barlow Condensed para títulos, menús, instrucciones y avisos. La asigna ConstructorNivel.
        public Font FuenteTitulos;
        /// Share Tech Mono para radio, radar, HUD e interrogatorio. La asigna ConstructorNivel.
        public Font FuenteMono;

        // Único lugar donde se fijan fuentes y tamaños (lienzo virtual de 640x360).
        const int TamTitulo = 34, TamEncabezado = 18, TamTexto = 12, TamPequeno = 10;
        GUIStyle titulo, encabezado, texto, centro, pequeno, icono;
        GUIStyle mono, monoCentro, monoGrande, monoPequeno;
        Texture2D blanco;
        bool ruletaAbierta;

        void Update() => ruletaAbierta = GestorJuego.PermiteControl && Controles.Mantenido(Controles.Ruleta);

        void Asegurar()
        {
            if (texto != null) return;
            blanco = Texture2D.whiteTexture;
            var baseTitulos = Estilo(FuenteTitulos, TamTexto, TextAnchor.UpperLeft);
            var baseMono = Estilo(FuenteMono, TamTexto, TextAnchor.UpperLeft);
            texto = baseTitulos;
            centro = new GUIStyle(baseTitulos) { alignment = TextAnchor.MiddleCenter };
            pequeno = new GUIStyle(centro) { fontSize = TamPequeno };
            encabezado = new GUIStyle(centro) { fontSize = TamEncabezado };
            titulo = new GUIStyle(centro) { fontSize = TamTitulo };
            icono = new GUIStyle(centro) { fontSize = 22, fontStyle = FontStyle.Bold };
            mono = baseMono;
            monoCentro = new GUIStyle(baseMono) { alignment = TextAnchor.MiddleCenter };
            monoGrande = new GUIStyle(monoCentro) { fontSize = 30 };
            monoPequeno = new GUIStyle(baseMono) { fontSize = TamPequeno };
        }

        /// Sin fuente asignada (pruebas o escena vieja) usa la del skin para no romper nada.
        static GUIStyle Estilo(Font fuente, int tam, TextAnchor alineacion)
        {
            var e = new GUIStyle(GUI.skin.label) { fontSize = tam, wordWrap = true, alignment = alineacion };
            if (fuente != null) e.font = fuente;
            e.normal.textColor = Color.white;
            return e;
        }

        void Caja(Rect r, Color c)
        {
            var antes = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, blanco);
            GUI.color = antes;
        }

        void Etiqueta(Rect r, string s, GUIStyle estilo, Color c)
        {
            var sombra = new Rect(r.x + 1, r.y + 1, r.width, r.height);
            var antes = estilo.normal.textColor;
            estilo.normal.textColor = Color.black;
            GUI.Label(sombra, s, estilo);
            estilo.normal.textColor = c;
            GUI.Label(r, s, estilo);
            estilo.normal.textColor = antes;
        }

        void OnGUI()
        {
            Asegurar();
            float escala = Screen.height / Alto;
            float anchoVirtual = Screen.width / escala;
            GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));
            float cx = anchoVirtual * 0.5f;

            var gestor = GestorJuego.Instancia;
            var estado = gestor != null ? gestor.Estado : EstadoJuego.Jugando;

            if (estado == EstadoJuego.Titulo)
            {
                Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0.02f, 0.03f, 0.06f, 0.85f));
                Etiqueta(new Rect(0, 100, anchoVirtual, 50), Titulo.ToUpperInvariant(), titulo, new Color(0.9f, 0.95f, 1f));
                Etiqueta(new Rect(0, 150, anchoVirtual, 24), Nivel, encabezado, new Color(0.7f, 0.8f, 0.9f));
                Etiqueta(new Rect(0, 230, anchoVirtual, 20), "ENTER: JUGAR      ESC: SALIR", centro, Color.white);
                Etiqueta(new Rect(0, 282, anchoVirtual, 60),
                    "WASD mover   Shift correr   C agacharse   Z arrastrarse   Q cobertura o soltar\n" +
                    "E acción y sujetar (mantener: estrangular)   X golpe   H interrogar   Tab ruleta\n" +
                    "1-5 elegir arma   V usar arma o taser   F lanzar nieve   G caja   Esc pausa", centro, new Color(0.7f, 0.7f, 0.7f));
                return;
            }

            // En la celda y en "Misión fallida" no se dibuja nada del juego.
            bool encerrado = estado == EstadoJuego.Celda || estado == EstadoJuego.MisionFallida;
            if (!encerrado)
            {
                DibujarIconosGuardias(escala);
                DibujarInterrogatorio(escala);
                DibujarHud(anchoVirtual);
                if (estado != EstadoJuego.Fin) DibujarRadar(anchoVirtual);
            }

            switch (estado)
            {
                case EstadoJuego.Radio:
                    DibujarRadio(gestor, anchoVirtual);
                    break;
                case EstadoJuego.Pausa:
                    Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0f, 0f, 0f, 0.6f));
                    Etiqueta(new Rect(0, 120, anchoVirtual, 40), "PAUSA", titulo, Color.white);
                    Etiqueta(new Rect(0, 190, anchoVirtual, 60), "Esc: Continuar\nR: Reiniciar desde el punto de control\nT: Salir al título", centro, Color.white);
                    break;
                case EstadoJuego.Celda:
                    Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0f, 0f, 0f, FundidoCelda(gestor.TiempoCelda)));
                    break;
                case EstadoJuego.MisionFallida:
                    Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0f, 0f, 0f, 0.85f));
                    Etiqueta(new Rect(0, 140, anchoVirtual, 40), "MISIÓN FALLIDA", titulo, new Color(0.85f, 0.3f, 0.28f));
                    Etiqueta(new Rect(0, 210, anchoVirtual, 20), "ENTER: REINTENTAR      ESC: SALIR", centro, Color.white);
                    break;
                case EstadoJuego.Fin:
                    bool siguiente = gestor != null && !string.IsNullOrEmpty(gestor.SiguienteEscena);
                    Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0f, 0f, 0f, 0.8f));
                    Etiqueta(new Rect(0, 120, anchoVirtual, 40), "FIN DE LA DEMO", titulo, Color.white);
                    Etiqueta(new Rect(0, 170, anchoVirtual, 20), siguiente ? "Dorian llegó a la fábrica." : "Dorian llegó a la entrada de la base.", centro, new Color(0.8f, 0.8f, 0.8f));
                    Etiqueta(new Rect(0, 230, anchoVirtual, 20), siguiente ? "Enter: Continuar a la fábrica" : "Enter: Volver al título", centro, Color.white);
                    break;
            }
        }

        /// Silueta de Dorian según su postura: ningún texto para decir si está agachado o arrastrándose.
        void DibujarFigura(Jugador j, float x, float y)
        {
            if (j.EnCobertura) Caja(new Rect(x - 2f, y - 1f, 30f, 28f), new Color(0.1f, 0.35f, 0.2f, 0.9f));
            Color c = j.EscondidoEfectivo || j.CajaEfectiva ? new Color(0.35f, 0.9f, 0.6f) : new Color(0.9f, 0.95f, 1f);
            if (j.Postura == Postura.Arrastrado)
            {
                Caja(new Rect(x + 1f, y + 12f, 7f, 7f), c);
                Caja(new Rect(x + 8f, y + 14f, 13f, 5f), c);
                Caja(new Rect(x + 20f, y + 11f, 6f, 3f), c);
                Caja(new Rect(x + 6f, y + 19f, 6f, 2f), c);
            }
            else if (j.Postura == Postura.Agachado)
            {
                Caja(new Rect(x + 8f, y + 7f, 7f, 7f), c);
                Caja(new Rect(x + 9f, y + 14f, 7f, 6f), c);
                Caja(new Rect(x + 5f, y + 15f, 3f, 6f), c);
                Caja(new Rect(x + 17f, y + 15f, 3f, 6f), c);
                Caja(new Rect(x + 8f, y + 20f, 4f, 5f), c);
                Caja(new Rect(x + 14f, y + 20f, 4f, 5f), c);
            }
            else
            {
                Caja(new Rect(x + 8f, y + 1f, 8f, 8f), c);
                Caja(new Rect(x + 9f, y + 9f, 7f, 10f), c);
                Caja(new Rect(x + 5f, y + 10f, 3f, 8f), c);
                Caja(new Rect(x + 17f, y + 10f, 3f, 8f), c);
                Caja(new Rect(x + 8f, y + 19f, 4f, 7f), c);
                Caja(new Rect(x + 14f, y + 19f, 4f, 7f), c);
            }
            if (j.ConCaja)
            {
                Color b = new Color(1f, 0.55f, 0.45f);
                Caja(new Rect(x + 3f, y + 3f, 20f, 2f), b);
                Caja(new Rect(x + 3f, y + 24f, 20f, 2f), b);
                Caja(new Rect(x + 3f, y + 3f, 2f, 23f), b);
                Caja(new Rect(x + 21f, y + 3f, 2f, 23f), b);
            }
        }

        /// Ojo de visibilidad: exaltado al correr, abierto si está expuesto y cerrado si está oculto.
        void DibujarOjo(Jugador j, float x, float y)
        {
            if (j.EscondidoEfectivo || j.CajaEfectiva || j.EnCobertura)
            {
                Caja(new Rect(x, y + 7f, 26f, 3f), new Color(0.35f, 0.9f, 0.6f));
                Caja(new Rect(x + 3f, y + 4f, 4f, 2f), new Color(0.35f, 0.9f, 0.6f));
                Caja(new Rect(x + 19f, y + 4f, 4f, 2f), new Color(0.35f, 0.9f, 0.6f));
                return;
            }
            if (j.Corriendo)
            {
                Color rayo = new Color(1f, 0.85f, 0.3f);
                Caja(new Rect(x + 11f, y, 3f, 4f), rayo);
                Caja(new Rect(x + 11f, y + 20f, 3f, 4f), rayo);
                Caja(new Rect(x - 3f, y + 9f, 3f, 3f), rayo);
                Caja(new Rect(x + 26f, y + 9f, 3f, 3f), rayo);
                Caja(new Rect(x + 1f, y + 3f, 24f, 16f), new Color(0.9f, 0.95f, 1f));
                Caja(new Rect(x + 12f, y + 5f, 4f, 12f), new Color(0.9f, 0.2f, 0.15f));
                return;
            }
            Caja(new Rect(x + 1f, y + 4f, 24f, 12f), new Color(0.05f, 0.1f, 0.08f));
            Caja(new Rect(x + 3f, y + 6f, 20f, 8f), new Color(0.85f, 0.95f, 0.9f));
            Caja(new Rect(x + 11f, y + 6f, 4f, 8f), new Color(0.05f, 0.1f, 0.08f));
        }

        /// Ruleta que aparece al mantener Tab. No cambia las teclas: 1-5 eligen, V/F/G usan.
        void DibujarRuleta(Jugador j)
        {
            const int segmentos = 8;
            float cx = Ancho * 0.5f, cy = Alto * 0.5f;
            Caja(new Rect(cx - 84f, cy - 84f, 168f, 168f), new Color(0f, 0f, 0f, 0.78f));
            string[] nombres = { "F NIEVE", "1 ESPUMA", "2 LANZANIEVE", "3 RIFLE", "4 HUMO", "5 SEÑUELO", "V TASER", "G CAJA" };
            bool[] disponible = new bool[segmentos];
            disponible[0] = j.BolasNieve > 0;
            for (int i = 0; i < 5; i++)
                disponible[i + 1] = j.Armas != null && j.Armas.Obtenidas[i] && j.Armas.Municiones[i].Actual > 0;
            disponible[6] = !j.Taser.Inutilizada && j.Taser.Tiros > 0;
            disponible[7] = j.TieneCaja;

            var matriz = GUI.matrix;
            for (int i = 0; i < segmentos; i++)
            {
                bool activo = i > 0 && i < 6 && j.Armas != null && j.Armas.Indice == i - 1;
                Color c = activo ? new Color(1f, 0.9f, 0.45f) : disponible[i]
                    ? new Color(0.3f, 0.8f, 0.5f) : new Color(0.25f, 0.28f, 0.32f);
                GUIUtility.RotateAroundPivot(i * 360f / segmentos, new Vector2(cx, cy));
                Caja(new Rect(cx - 5f, cy - 66f, 10f, 28f), c);
                GUI.matrix = matriz;
            }
            for (int i = 0; i < segmentos; i++)
            {
                float a = (i * 360f / segmentos - 90f) * Mathf.Deg2Rad;
                var p = new Vector2(cx + Mathf.Cos(a) * 47f, cy + Mathf.Sin(a) * 47f);
                Etiqueta(new Rect(p.x - 24f, p.y - 8f, 48f, 16f), nombres[i], monoPequeno,
                    disponible[i] ? Color.white : new Color(0.45f, 0.48f, 0.52f));
            }
            Etiqueta(new Rect(cx - 40f, cy - 10f, 80f, 16f), "ARSENAL", monoCentro, Color.white);
            Etiqueta(new Rect(cx - 62f, cy + 11f, 124f, 14f), "1-5 ELEGIR  V/F/G USAR", monoPequeno, new Color(0.7f, 0.85f, 0.75f));
        }

        /// Negro que entra al encerrar, se abre sobre la celda y vuelve al final de la secuencia.
        static float FundidoCelda(float t)
        {
            if (t < 0.3f) return t / 0.3f;
            if (t < 0.6f) return 1f - (t - 0.3f) / 0.3f;
            float fin = GestorJuego.DuracionCelda - 0.3f;
            return t < fin ? 0f : Mathf.Clamp01((t - fin) / 0.3f);
        }

        void DibujarHud(float anchoVirtual)
        {
            var j = Jugador.Actual;
            if (j != null)
            {
                bool avisoCaja = j.TieneCaja && !j.ConCaja;
                string taser = j.Taser.Tiros > 0 ? "TASER 1  (V)" : j.Taser.Inutilizada ? "TASER INUTILIZADO" : null;
                string arma = j.Armas == null ? null : j.Armas.EstadoHud();
                float alto = 40 + (avisoCaja ? 14 : 0) + (taser != null ? 14 : 0) + (arma != null ? 14 : 0);
                float yPanel = Alto - 10 - alto;
                float vidaY = yPanel - 6;
                bool parpadea = j.TiempoDano > 0f && Mathf.FloorToInt(Time.unscaledTime * 12f) % 2 == 0;
                Etiqueta(new Rect(16, vidaY, 60, 12), "VIDA", monoPequeno, parpadea ? new Color(1f, 0.45f, 0.4f) : Color.white);
                Caja(new Rect(58, vidaY + 2, 80, 8), new Color(0f, 0f, 0f, 0.8f));
                float anchoVida = 80f * Mathf.Clamp01((float)j.Vida.Actual / Vida.Max);
                if (anchoVida > 0f)
                    Caja(new Rect(58, vidaY + 2, anchoVida, 8), parpadea ? new Color(1f, 0.35f, 0.3f) : new Color(0.35f, 0.85f, 0.55f));
                Caja(new Rect(10, yPanel, 140, alto), new Color(0f, 0f, 0f, 0.5f));
                DibujarFigura(j, 14f, yPanel + 4f);
                DibujarOjo(j, 100f, yPanel + 7f);
                Etiqueta(new Rect(43, yPanel + 7, 52, 14), "F " + j.BolasNieve, monoPequeno, new Color(0.8f, 0.9f, 1f));
                float fila = yPanel + 22;
                if (avisoCaja)
                {
                    Etiqueta(new Rect(43, fila, 96, 14), "G CAJA", monoPequeno, new Color(1f, 0.75f, 0.75f));
                    fila += 14;
                }
                if (taser != null)
                {
                    Etiqueta(new Rect(43, fila, 96, 14), taser, monoPequeno, j.Taser.Inutilizada ? new Color(1f, 0.45f, 0.4f) : new Color(0.6f, 0.9f, 1f));
                    fila += 14;
                }
                if (arma != null)
                    Etiqueta(new Rect(43, fila, 96, 14), arma + " (V)", monoPequeno, new Color(1f, 0.8f, 0.5f));
                if (!string.IsNullOrEmpty(j.AccionDisponible))
                    Etiqueta(new Rect(0, Alto - 40, anchoVirtual, 20), j.AccionDisponible, centro, new Color(1f, 0.95f, 0.6f));
                if (j.Agarrado)
                {
                    Caja(new Rect(0, Alto - 18, anchoVirtual, 8), new Color(0f, 0f, 0f, 0.8f));
                    Caja(new Rect(0, Alto - 18, anchoVirtual * j.Forcejeo.Progreso, 8), new Color(1f, 0.8f, 0.25f, 0.95f));
                }
                if (ruletaAbierta) DibujarRuleta(j);
            }

            if (DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase != FaseAlerta.Normal)
            {
                bool alerta = DirectorAlerta.Instancia.Fase == FaseAlerta.Alerta;
                string t = $"{(alerta ? "ALERTA" : "EVASIÓN")}  {DirectorAlerta.Instancia.Restante:0.0}";
                Caja(new Rect(anchoVirtual * 0.5f - 90, 10, 180, 26), alerta ? new Color(0.6f, 0f, 0f, 0.8f) : new Color(0.6f, 0.35f, 0f, 0.8f));
                Etiqueta(new Rect(anchoVirtual * 0.5f - 90, 10, 180, 26), t, encabezado, Color.white);
            }

            var mision = ControlMisionFabrica.Instancia;
            if (mision == null) return;
            if (mision.Mision.Etapa != EtapaFabrica.Completada)
                Etiqueta(new Rect(0, 38, anchoVirtual, 16), "OBJETIVO: " + mision.Mision.Objetivo.ToUpperInvariant(),
                    pequeno, new Color(1f, 0.88f, 0.55f));
            if (!string.IsNullOrEmpty(mision.Aviso) && Time.unscaledTime < mision.AvisoHasta)
            {
                Caja(new Rect(anchoVirtual * 0.5f - 170, 60, 340, 24), new Color(0f, 0f, 0f, 0.8f));
                Etiqueta(new Rect(anchoVirtual * 0.5f - 170, 60, 340, 24), mision.Aviso, centro, Color.white);
            }
        }

        /// Radar en la esquina superior derecha: un píxel de la textura por píxel del lienzo virtual.
        void DibujarRadar(float anchoVirtual)
        {
            var radar = Radar.Actual;
            if (radar == null || radar.Textura == null) return;
            var r = new Rect(anchoVirtual - Radar.Tam - 12, 12, Radar.Tam, Radar.Tam);
            Caja(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0.3f, 0.75f, 0.5f, 0.9f));
            GUI.DrawTexture(r, radar.Textura);
            Etiqueta(new Rect(r.x, r.yMax + 1, r.width, 14), "RADAR", monoPequeno, new Color(0.5f, 1f, 0.6f));
        }

        /// Respuesta del guardia sujetado, escrita en mono sobre su cabeza.
        void DibujarInterrogatorio(float escala)
        {
            var j = Jugador.Actual;
            var cam = Camera.main;
            if (j == null || cam == null || j.Interrogatorio == null || j.GuardiaInterrogado == null) return;
            Vector3 p = cam.WorldToScreenPoint(j.GuardiaInterrogado.transform.position + Vector3.up * 2.4f);
            if (p.z < 0f) return;
            const float ancho = 230f;
            // El alto se calcula con la línea completa para que la caja no crezca mientras se escribe.
            float texto = monoPequeno.CalcHeight(new GUIContent(j.Interrogatorio.Texto), ancho - 12f);
            float alto = texto + 22f;
            var r = new Rect(p.x / escala - ancho * 0.5f, (Screen.height - p.y) / escala - alto, ancho, alto);
            Caja(r, new Color(0f, 0f, 0f, 0.7f));
            Etiqueta(new Rect(r.x + 6, r.y + 3, r.width - 12, 14), "GUARDIA", monoPequeno, new Color(1f, 0.85f, 0.4f));
            Etiqueta(new Rect(r.x + 6, r.y + 18, r.width - 12, texto + 2f), j.Interrogatorio.TextoVisible, monoPequeno, Color.white);
        }

        void DibujarIconosGuardias(float escala)
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var g in Guardia.Todos)
            {
                string s; Color c;
                switch (g.Estado)
                {
                    case EstadoGuardia.Sospechando:
                    case EstadoGuardia.Investigando: s = "?"; c = new Color(1f, 0.85f, 0.2f); break;
                    case EstadoGuardia.Alertado: s = "!"; c = new Color(1f, 0.2f, 0.2f); break;
                    case EstadoGuardia.Buscando: s = "?"; c = new Color(1f, 0.5f, 0.1f); break;
                    case EstadoGuardia.Inconsciente: s = "zz"; c = new Color(0.7f, 0.8f, 1f); break;
                    default: continue;
                }
                Vector3 p = cam.WorldToScreenPoint(g.transform.position + Vector3.up * 2.3f);
                if (p.z < 0f) continue;
                var r = new Rect(p.x / escala - 15, (Screen.height - p.y) / escala - 15, 30, 30);
                Etiqueta(r, s, icono, c);
            }
        }

        // ---------- radio ----------

        static readonly float[] FrecuenciasNivel = { 118.2f, 121.45f, 124.85f, 127.3f, 130.05f };
        static readonly Color VerdeRadio = new Color(0.5f, 1f, 0.6f);
        readonly Intermitente parpadeoDorian = new Intermitente(11, 2f, 5f, 0.12f);
        readonly Intermitente parpadeoSebastian = new Intermitente(23, 2f, 5f, 0.12f);
        readonly Intermitente interferencia = new Intermitente(37, 3f, 6f, 0.1f);
        Texture2D estatica;
        float siguienteEstatica;
        readonly System.Random azar = new System.Random(5);

        void DibujarRadio(GestorJuego gestor, float anchoVirtual)
        {
            var llamada = gestor.Llamada;
            if (llamada == null || llamada.Fase == FaseLlamada.Terminada) return;
            // El juego está detenido durante la radio: todo se anima en tiempo real.
            float t = Time.unscaledTime;
            bool sintonizando = llamada.Fase == FaseLlamada.Sintonizando;

            Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0f, 0.05f, 0.03f, 0.75f));
            float x0 = anchoVirtual * 0.5f - 230;
            float cx = anchoVirtual * 0.5f;

            bool hablaDorian = llamada.Hablante == "Dorian";
            bool hablaSebastian = llamada.Hablante == "Sebastian";
            bool ruido = interferencia.Activo(t);
            DibujarRetrato(new Rect(x0, 50, 110, 130), PersonajeRadio.Dorian, "Dorian", hablaDorian, sintonizando,
                AnimacionRadio.Boca(llamada.Escribiendo && hablaDorian, t), parpadeoDorian.Activo(t), ruido);
            DibujarRetrato(new Rect(x0 + 350, 50, 110, 130), PersonajeRadio.Sebastian, "Sebastian", hablaSebastian, sintonizando,
                AnimacionRadio.Boca(llamada.Escribiendo && hablaSebastian, t), parpadeoSebastian.Activo(t), ruido);

            // Frecuencia, estación y dial en el centro.
            Etiqueta(new Rect(cx - 110, 52, 220, 16), "RADIO", monoCentro, VerdeRadio);
            Etiqueta(new Rect(cx - 110, 70, 220, 36), LlamadaRadio.Formato(llamada.FrecuenciaDial), monoGrande, VerdeRadio);
            Etiqueta(new Rect(cx - 110, 108, 220, 16), sintonizando ? "SINTONIZANDO..." : llamada.Estacion, monoCentro, Color.white);
            DibujarDial(new Rect(cx - 100, 140, 200, 30), llamada.FrecuenciaDial);

            // Cuadro de texto.
            Caja(new Rect(x0, 215, 460, 90), new Color(0f, 0f, 0f, 0.8f));
            if (!sintonizando)
            {
                Etiqueta(new Rect(x0 + 10, 220, 440, 16), llamada.Hablante.ToUpperInvariant(), mono, VerdeRadio);
                Etiqueta(new Rect(x0 + 10, 238, 440, 64), llamada.TextoVisible, mono, Color.white);
            }
            Etiqueta(new Rect(x0, 308, 460, 16), "ESPACIO: CONTINUAR", pequeno, new Color(0.6f, 0.6f, 0.6f));
        }

        void DibujarDial(Rect r, float frecuencia)
        {
            float y = r.y + 12;
            Caja(new Rect(r.x, y, r.width, 3), new Color(0.3f, 0.5f, 0.35f, 0.9f));
            foreach (float f in FrecuenciasNivel)
                Caja(new Rect(r.x + r.width * LlamadaRadio.PosicionDial(f) - 1, y - 4, 2, 11), new Color(0.4f, 0.7f, 0.45f, 0.9f));
            Caja(new Rect(r.x + r.width * LlamadaRadio.PosicionDial(frecuencia) - 2, y - 8, 4, 19), VerdeRadio);
            Etiqueta(new Rect(r.x - 30, y - 7, 28, 16), "118", monoPequeno, new Color(0.6f, 0.8f, 0.65f));
            Etiqueta(new Rect(r.xMax + 4, y - 7, 28, 16), "131", monoPequeno, new Color(0.6f, 0.8f, 0.65f));
        }

        void DibujarRetrato(Rect r, PersonajeRadio p, string nombre, bool hablando, bool sintonizando, int boca, bool parpadeo, bool ruido)
        {
            Caja(r, hablando ? new Color(0.5f, 1f, 0.6f, 0.9f) : new Color(0.3f, 0.3f, 0.3f, 0.8f));
            var dentro = new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6);
            var antes = GUI.color;
            if (sintonizando)
            {
                GUI.DrawTexture(dentro, Estatica(), ScaleMode.StretchToFill);
            }
            else
            {
                // Quien no habla queda más oscuro. La interferencia desplaza el retrato y lo aclara un instante.
                GUI.color = hablando ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
                var cuadro = ruido ? new Rect(dentro.x + 3, dentro.y, dentro.width - 3, dentro.height) : dentro;
                GUI.DrawTexture(cuadro, Retratos.Obtener(p, boca, parpadeo), ScaleMode.StretchToFill);
                GUI.color = antes;
                if (ruido) Caja(dentro, new Color(1f, 1f, 1f, 0.15f));
            }
            for (float y = dentro.y; y < dentro.yMax; y += 4f)
                Caja(new Rect(dentro.x, y, dentro.width, 1f), new Color(0f, 0f, 0f, 0.18f));
            GUI.color = antes;
            Etiqueta(new Rect(r.x, r.yMax + 2, r.width, 16), nombre.ToUpperInvariant(), monoCentro, Color.white);
        }

        /// Estática de 32x32 en grises que cambia cada 0.05 s.
        Texture2D Estatica()
        {
            if (estatica == null)
                estatica = new Texture2D(Retratos.Tam, Retratos.Tam, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "EstaticaRadio" };
            if (Time.unscaledTime >= siguienteEstatica)
            {
                siguienteEstatica = Time.unscaledTime + 0.05f;
                var px = new Color32[Retratos.Tam * Retratos.Tam];
                for (int i = 0; i < px.Length; i++)
                {
                    byte v = (byte)azar.Next(20, 200);
                    px[i] = new Color32(v, v, v, 255);
                }
                estatica.SetPixels32(px);
                estatica.Apply(false, false);
            }
            return estatica;
        }

        void OnDestroy()
        {
            if (estatica != null) Destroy(estatica);
        }
    }
}
