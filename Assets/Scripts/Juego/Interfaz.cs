using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// HUD y pantallas con IMGUI, sobre un lienzo virtual de 640x360 escalado a la ventana.
    public class Interfaz : MonoBehaviour
    {
        const float Ancho = 640f, Alto = 360f;
        public string Titulo = "Christmas Gear";

        GUIStyle texto, grande, centro, icono;
        Texture2D blanco;

        void Asegurar()
        {
            if (texto != null) return;
            blanco = Texture2D.whiteTexture;
            texto = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            texto.normal.textColor = Color.white;
            centro = new GUIStyle(texto) { alignment = TextAnchor.MiddleCenter };
            grande = new GUIStyle(centro) { fontSize = 30, fontStyle = FontStyle.Bold };
            icono = new GUIStyle(centro) { fontSize = 22, fontStyle = FontStyle.Bold };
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
                Etiqueta(new Rect(0, 100, anchoVirtual, 50), Titulo, grande, new Color(0.9f, 0.95f, 1f));
                Etiqueta(new Rect(0, 150, anchoVirtual, 20), "Nivel 1: El bosque", centro, new Color(0.7f, 0.8f, 0.9f));
                Etiqueta(new Rect(0, 230, anchoVirtual, 20), "Enter: Jugar      Esc: Salir", centro, Color.white);
                Etiqueta(new Rect(0, 290, anchoVirtual, 40),
                    "WASD mover   Shift correr   C agacharse   Z arrastrarse   Q cobertura\nE acción   F lanzar nieve   Esc pausa", centro, new Color(0.7f, 0.7f, 0.7f));
                return;
            }

            DibujarIconosGuardias(escala);
            DibujarHud(anchoVirtual);
            if (estado != EstadoJuego.Fin) DibujarRadar(anchoVirtual);

            switch (estado)
            {
                case EstadoJuego.Radio:
                    DibujarRadio(gestor, anchoVirtual);
                    break;
                case EstadoJuego.Pausa:
                    Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0f, 0f, 0f, 0.6f));
                    Etiqueta(new Rect(0, 120, anchoVirtual, 40), "PAUSA", grande, Color.white);
                    Etiqueta(new Rect(0, 190, anchoVirtual, 60), "Esc: Continuar\nR: Reiniciar desde el punto de control\nT: Salir al título", centro, Color.white);
                    break;
                case EstadoJuego.Atrapado:
                    Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0.3f, 0f, 0f, 0.6f));
                    Etiqueta(new Rect(0, 150, anchoVirtual, 40), "TE ATRAPARON", grande, new Color(1f, 0.6f, 0.6f));
                    break;
                case EstadoJuego.Fin:
                    Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0f, 0f, 0f, 0.8f));
                    Etiqueta(new Rect(0, 120, anchoVirtual, 40), "Fin de la demo", grande, Color.white);
                    Etiqueta(new Rect(0, 170, anchoVirtual, 20), "Dorian llegó a la entrada de la base.", centro, new Color(0.8f, 0.8f, 0.8f));
                    Etiqueta(new Rect(0, 230, anchoVirtual, 20), "Enter: Volver al título", centro, Color.white);
                    break;
            }
        }

        void DibujarHud(float anchoVirtual)
        {
            var j = Jugador.Actual;
            if (j != null)
            {
                string postura = j.Escondido ? "Escondido" : j.ConCaja ? "Con caja" : j.EnCobertura ? "En cobertura" : j.Postura switch
                {
                    Postura.Agachado => "Agachado",
                    Postura.Arrastrado => "Arrastrado",
                    _ => j.Corriendo ? "Corriendo" : "De pie"
                };
                bool avisoCaja = j.TieneCaja && !j.ConCaja;
                float alto = avisoCaja ? 52 : 36;
                Caja(new Rect(10, Alto - 10 - alto, 130, alto), new Color(0f, 0f, 0f, 0.5f));
                Etiqueta(new Rect(16, Alto - 8 - alto, 120, 16), postura, texto, Color.white);
                Etiqueta(new Rect(16, Alto - alto + 8, 120, 16), $"Nieve: {j.BolasNieve}/{Jugador.MaxBolas}", texto, new Color(0.8f, 0.9f, 1f));
                if (avisoCaja)
                    Etiqueta(new Rect(16, Alto - 28, 120, 16), "Caja: G", texto, new Color(1f, 0.75f, 0.75f));
                if (!string.IsNullOrEmpty(j.AccionDisponible))
                    Etiqueta(new Rect(0, Alto - 40, anchoVirtual, 20), j.AccionDisponible, centro, new Color(1f, 0.95f, 0.6f));
            }

            if (DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase != FaseAlerta.Normal)
            {
                bool alerta = DirectorAlerta.Instancia.Fase == FaseAlerta.Alerta;
                string t = $"{(alerta ? "ALERTA" : "EVASIÓN")}  {DirectorAlerta.Instancia.Restante:0.0}";
                Caja(new Rect(anchoVirtual * 0.5f - 90, 10, 180, 26), alerta ? new Color(0.6f, 0f, 0f, 0.8f) : new Color(0.6f, 0.35f, 0f, 0.8f));
                Etiqueta(new Rect(anchoVirtual * 0.5f - 90, 10, 180, 26), t, centro, Color.white);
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
            Etiqueta(new Rect(r.x, r.yMax + 1, r.width, 14), "RADAR", centro, new Color(0.5f, 1f, 0.6f));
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

        void DibujarRadio(GestorJuego gestor, float anchoVirtual)
        {
            if (gestor.LineasRadio == null || gestor.LineaActual >= gestor.LineasRadio.Length) return;
            string linea = gestor.LineasRadio[gestor.LineaActual];
            int sep = linea.IndexOf('|');
            string hablante = sep >= 0 ? linea.Substring(0, sep) : "";
            string contenido = sep >= 0 ? linea.Substring(sep + 1) : linea;
            bool esDorian = hablante == "Dorian";

            Caja(new Rect(0, 0, anchoVirtual, Alto), new Color(0f, 0.05f, 0.03f, 0.75f));
            float x0 = anchoVirtual * 0.5f - 230;
            DibujarRetrato(new Rect(x0, 60, 110, 130), "Dorian", esDorian, new Color(0.22f, 0.45f, 0.25f));
            DibujarRetrato(new Rect(x0 + 350, 60, 110, 130), "Contacto", !esDorian, new Color(0.25f, 0.3f, 0.45f));
            Etiqueta(new Rect(0, 110, anchoVirtual, 20), "RADIO", centro, new Color(0.5f, 1f, 0.6f));

            Caja(new Rect(x0, 215, 460, 90), new Color(0f, 0f, 0f, 0.8f));
            Etiqueta(new Rect(x0 + 10, 220, 440, 16), hablante, texto, new Color(0.5f, 1f, 0.6f));
            Etiqueta(new Rect(x0 + 10, 238, 440, 60), contenido, texto, Color.white);
            Etiqueta(new Rect(x0, 308, 460, 16), "Espacio: continuar", centro, new Color(0.6f, 0.6f, 0.6f));
        }

        void DibujarRetrato(Rect r, string nombre, bool hablando, Color c)
        {
            Caja(r, hablando ? new Color(0.5f, 1f, 0.6f, 0.9f) : new Color(0.3f, 0.3f, 0.3f, 0.8f));
            Caja(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), c * (hablando ? 1f : 0.5f));
            Etiqueta(new Rect(r.x, r.yMax + 2, r.width, 16), nombre, centro, Color.white);
        }
    }
}
