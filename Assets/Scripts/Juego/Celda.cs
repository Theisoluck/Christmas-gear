using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Celda donde terminan los duendes atrapados. GestorJuego la anima mientras dura el estado Celda.
    public class Celda : MonoBehaviour
    {
        public static Celda Instancia { get; private set; }

        public Transform Interior;
        public Camera Camara;
        public Transform Reja;
        public Transform[] CabezasPresos = new Transform[0];

        public int SonidosReja { get; private set; }
        bool rejaSonada;
        Vector3 rejaArriba;
        Vector3 rejaAbajo;

        void Awake() => Instancia = this;
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// Lleva a Dorian dentro de la celda y cambia a su cámara.
        public void Iniciar(Jugador j)
        {
            SonidosReja = 0;
            rejaSonada = false;
            if (Reja != null)
            {
                rejaArriba = Reja.localPosition;
                rejaAbajo = rejaArriba + Vector3.down * 2.2f;
                Reja.localPosition = rejaArriba;
            }
            if (j != null)
            {
                j.Soltar();
                j.QuitarseCaja();
                j.CancelarAturdimiento();
                j.CancelarForcejeo();
                if (Interior != null) j.transform.position = Interior.position;
                j.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            if (Camara != null)
            {
                Camara.gameObject.SetActive(true);
                Camara.enabled = true;
            }
        }

        /// Avanza la secuencia: t son los segundos reales desde que empezó.
        public void Animar(float t)
        {
            if (Reja != null)
            {
                float k = Mathf.Clamp01((t - 1.2f) / 0.4f);
                Reja.localPosition = Vector3.Lerp(rejaArriba, rejaAbajo, k);
            }
            if (!rejaSonada && t >= 1.6f)
            {
                rejaSonada = true;
                SonidosReja++;
                if (DirectorAudio.Instancia != null)
                    DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipReja, 0.9f);
            }
            if (t >= 1.8f && Interior != null)
            {
                foreach (var c in CabezasPresos)
                {
                    if (c == null) continue;
                    Vector3 hacia = Interior.position - c.position;
                    hacia.y = 0f;
                    if (hacia.sqrMagnitude < 0.0001f) continue;
                    Quaternion q = Quaternion.LookRotation(hacia.normalized);
                    c.rotation = Quaternion.Slerp(c.rotation, q, Time.unscaledDeltaTime * 2f);
                }
            }
        }
    }
}
