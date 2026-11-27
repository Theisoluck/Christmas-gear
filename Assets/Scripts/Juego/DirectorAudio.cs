using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Sonido del juego, todo sintetizado por código: pasos, música de suspenso durante la alerta y el taser.
    /// Se crea solo la primera vez que se necesita (en el nivel vive en el objeto GestorJuego).
    public class DirectorAudio : MonoBehaviour
    {
        public const float VolumenMusicaAlerta = 0.6f;
        /// La música del jefe entra más fuerte que el suspenso de las patrullas.
        public const float VolumenMusicaCombate = 0.75f;
        /// Volumen de los pitidos de diálogo: por debajo de la música y los efectos para no taparlos.
        public const float VolumenVoz = 0.35f;
        /// Tono base del clip de pitido. Cada hablante cambia el tono con el pitch de la fuente.
        const float TonoBasePitido = 500f;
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
        public float VolumenCombate { get; private set; }
        /// El director de la pelea cambia la música de infiltración por la de combate.
        public bool ModoCombate { get; set; }
        public AudioClip ClipTaser { get; private set; }
        public AudioClip ClipDisparo { get; private set; }
        public AudioClip ClipGolpe { get; private set; }
        public AudioClip ClipEstatica { get; private set; }
        public AudioClip ClipChasquido { get; private set; }
        public AudioClip ClipPitido { get; private set; }
        public AudioClip ClipReja { get; private set; }
        public AudioClip ClipEspuma { get; private set; }
        public AudioClip ClipHumo { get; private set; }
        public AudioClip ClipSenuelo { get; private set; }
        public AudioClip ClipAlarma { get; private set; }
        /// Cuántos pitidos de diálogo sonaron desde que se creó el director (lo usan las pruebas).
        public int PitidosEmitidos { get; private set; }
        public bool VozSonando => vozRadio != null && vozRadio.isPlaying;
        /// Solo para pruebas: silencia la música como si el juego estuviera en pausa.
        public bool SilenciarParaPrueba;

        AudioClip[] pasos;
        AudioClip suspenso;
        AudioClip combate;
        AudioSource efectos;
        AudioSource musica;
        AudioSource musicaCombate;
        AudioSource vozRadio;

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
            combate = Clip("Combate", Sintetizador.Combate());
            ClipTaser = Clip("Taser", Sintetizador.Taser());
            ClipDisparo = Clip("Disparo", Sintetizador.Disparo());
            ClipGolpe = Clip("Golpe", Sintetizador.Golpe());
            ClipEstatica = Clip("Estatica", Sintetizador.Estatica());
            ClipChasquido = Clip("Chasquido", Sintetizador.Chasquido());
            ClipPitido = Clip("Pitido", Sintetizador.Pitido(TonoBasePitido));
            ClipReja = Clip("Reja", Sintetizador.Reja());
            ClipEspuma = Clip("Espuma", Sintetizador.Espuma());
            ClipHumo = Clip("Humo", Sintetizador.Humo());
            ClipSenuelo = Clip("Senuelo", Sintetizador.Senuelo());
            ClipAlarma = Clip("Alarma", Sintetizador.Alarma());

            efectos = gameObject.AddComponent<AudioSource>();
            efectos.playOnAwake = false;
            efectos.spatialBlend = 0f;

            // Fuente propia para los pitidos: cortar la estática no los corta y al revés.
            vozRadio = gameObject.AddComponent<AudioSource>();
            vozRadio.playOnAwake = false;
            vozRadio.spatialBlend = 0f;
            vozRadio.volume = VolumenVoz;
            vozRadio.clip = ClipPitido;

            musica = gameObject.AddComponent<AudioSource>();
            musica.playOnAwake = false;
            musica.spatialBlend = 0f;
            musica.loop = true;
            musica.clip = suspenso;
            musica.volume = 0f;
            musica.Play();

            musicaCombate = gameObject.AddComponent<AudioSource>();
            musicaCombate.playOnAwake = false;
            musicaCombate.spatialBlend = 0f;
            musicaCombate.loop = true;
            musicaCombate.clip = combate;
            musicaCombate.volume = 0f;
            musicaCombate.Play();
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
            bool suena = alerta && GestorJuego.PermiteControl && !SilenciarParaPrueba;
            // Tiempo real: en pausa o con la radio el tiempo del juego está en 0 y la música igual debe bajar.
            float objetivoSuspenso = suena && !ModoCombate ? VolumenMusicaAlerta : 0f;
            float objetivoCombate = suena && ModoCombate ? VolumenMusicaCombate : 0f;
            VolumenMusica = Mathf.MoveTowards(VolumenMusica, objetivoSuspenso, VelocidadFundido * Time.unscaledDeltaTime);
            VolumenCombate = Mathf.MoveTowards(VolumenCombate, objetivoCombate, VelocidadFundido * Time.unscaledDeltaTime);
            musica.volume = VolumenMusica;
            musicaCombate.volume = VolumenCombate;
        }

        public AudioClip PasoAleatorio() => pasos[Random.Range(0, pasos.Length)];

        public void PasoJugador(float volumen) => efectos.PlayOneShot(PasoAleatorio(), volumen);

        /// Efecto sin posición (se oye igual en todas partes).
        public void Reproducir(AudioClip clip, float volumen = 1f) => efectos.PlayOneShot(clip, volumen);

        /// Corta los efectos sin posición que estén sonando (por ejemplo, la estática al saltar la sintonía).
        public void DetenerEfectos() => efectos.Stop();

        /// Pitido de diálogo con el tono de quien habla y una variación leve para que no suene mecánico.
        public void Pitido(string hablante)
        {
            vozRadio.pitch = PitidoTexto.Tono(hablante) / TonoBasePitido * Random.Range(0.96f, 1.04f);
            vozRadio.Play();
            PitidosEmitidos++;
        }

        public void DetenerVoz() => vozRadio.Stop();
    }
}
