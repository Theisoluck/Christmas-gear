using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Sonido del juego, todo sintetizado por código: pasos, música de suspenso durante la alerta y el taser.
    /// Se crea solo la primera vez que se necesita (en el nivel vive en el objeto GestorJuego).
    public class DirectorAudio : MonoBehaviour
    {
        public const float VolumenMusicaAlerta = 0.6f;
        const float VelocidadFundido = 0.5f;

        static DirectorAudio instancia;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => instancia = null;

        public static DirectorAudio Instancia
        {
            get
            {
                if (instancia == null) instancia = new GameObject("DirectorAudio").AddComponent<DirectorAudio>();
                return instancia;
            }
        }

        public static bool Existe => instancia != null;

        public float VolumenMusica { get; private set; }
        public AudioClip ClipTaser { get; private set; }
        public AudioClip ClipDisparo { get; private set; }
        public AudioClip ClipEstatica { get; private set; }
        public AudioClip ClipChasquido { get; private set; }
        /// Solo para pruebas: silencia la música como si el juego estuviera en pausa.
        public bool SilenciarParaPrueba;

        AudioClip[] pasos;
        AudioClip suspenso;
        AudioSource efectos;
        AudioSource musica;

        void Awake()
        {
            if (instancia != null && instancia != this)
            {
                Destroy(this);
                return;
            }
            instancia = this;

            pasos = new AudioClip[4];
            for (int i = 0; i < pasos.Length; i++) pasos[i] = Clip($"Paso{i + 1}", Sintetizador.Paso(i + 1));
            suspenso = Clip("Suspenso", Sintetizador.Suspenso());
            ClipTaser = Clip("Taser", Sintetizador.Taser());
            ClipDisparo = Clip("Disparo", Sintetizador.Disparo());
            ClipEstatica = Clip("Estatica", Sintetizador.Estatica());
            ClipChasquido = Clip("Chasquido", Sintetizador.Chasquido());

            efectos = gameObject.AddComponent<AudioSource>();
            efectos.playOnAwake = false;
            efectos.spatialBlend = 0f;

            musica = gameObject.AddComponent<AudioSource>();
            musica.playOnAwake = false;
            musica.spatialBlend = 0f;
            musica.loop = true;
            musica.clip = suspenso;
            musica.volume = 0f;
            musica.Play();
        }

        void OnDestroy() { if (instancia == this) instancia = null; }

        static AudioClip Clip(string nombre, float[] muestras)
        {
            var c = AudioClip.Create(nombre, muestras.Length, 1, Sintetizador.Frecuencia, false);
            c.SetData(muestras, 0);
            return c;
        }

        void Update()
        {
            bool alerta = DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase != FaseAlerta.Normal;
            float objetivo = alerta && GestorJuego.PermiteControl && !SilenciarParaPrueba ? VolumenMusicaAlerta : 0f;
            // Tiempo real: en pausa o con la radio el tiempo del juego está en 0 y la música igual debe bajar.
            VolumenMusica = Mathf.MoveTowards(VolumenMusica, objetivo, VelocidadFundido * Time.unscaledDeltaTime);
            musica.volume = VolumenMusica;
        }

        public AudioClip PasoAleatorio() => pasos[Random.Range(0, pasos.Length)];

        public void PasoJugador(float volumen) => efectos.PlayOneShot(PasoAleatorio(), volumen);

        /// Efecto sin posición (se oye igual en todas partes).
        public void Reproducir(AudioClip clip, float volumen = 1f) => efectos.PlayOneShot(clip, volumen);

        /// Corta los efectos sin posición que estén sonando (por ejemplo, la estática al saltar la sintonía).
        public void DetenerEfectos() => efectos.Stop();
    }
}
