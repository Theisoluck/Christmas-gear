namespace ChristmasGear.Nucleo
{
    /// Fases globales del nivel: Normal, Alerta (lo vieron) y Evasion (lo perdieron y siguen buscando).
    public class SistemaAlerta
    {
        readonly float duracionAlerta;
        readonly float duracionEvasion;

        public FaseAlerta Fase { get; private set; } = FaseAlerta.Normal;
        public float Restante { get; private set; }

        public SistemaAlerta(float duracionAlerta, float duracionEvasion)
        {
            this.duracionAlerta = duracionAlerta;
            this.duracionEvasion = duracionEvasion;
        }

        public void Disparar()
        {
            Fase = FaseAlerta.Alerta;
            Restante = duracionAlerta;
        }

        /// Devuelve true si la fase cambió.
        public bool Actualizar(float dt, bool alguienVeJugador)
        {
            if (Fase == FaseAlerta.Normal) return false;
            if (alguienVeJugador)
            {
                bool cambio = Fase != FaseAlerta.Alerta;
                Disparar();
                return cambio;
            }
            Restante -= dt;
            if (Restante > 0f) return false;
            if (Fase == FaseAlerta.Alerta)
            {
                Fase = FaseAlerta.Evasion;
                Restante = duracionEvasion;
            }
            else
            {
                Fase = FaseAlerta.Normal;
                Restante = 0f;
            }
            return true;
        }
    }
}
