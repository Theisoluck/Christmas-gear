namespace ChristmasGear.Nucleo
{
    public enum FaseJefe { Intro, Acechar, GolpePesado, Barrido, Recuperacion, Derrotado }
    public enum AccionJefe { Ninguna, GolpePesado, Barrido }

    /// Comportamiento propio del guardia gigante: introduce, acecha, prepara dos ataques
    /// y deja una ventana de contraataque tras el barrido o tras desestabilizarlo.
    public class CerebroJefe
    {
        public const float DuracionIntro = 2f;
        public const float EsperaAtaque = 1.2f;
        public const float PreparacionGolpe = 0.9f;
        public const float PreparacionBarrido = 0.6f;
        public const float DuracionRecuperacion = 2.5f;
        public const float DistanciaAtaque = 3.2f;

        public FaseJefe Fase { get; private set; } = FaseJefe.Intro;
        public float Temporizador { get; private set; }
        public VidaJefe Vida { get; } = new VidaJefe();
        public bool VentanaAbierta => Fase == FaseJefe.Recuperacion;

        int ataques;

        /// Devuelve una acción solo en el instante del impacto, no al empezar a prepararla.
        public AccionJefe Actualizar(float dt, float distancia, bool viendoJugador)
        {
            if (dt <= 0f || Fase == FaseJefe.Derrotado) return AccionJefe.Ninguna;
            Temporizador += dt;

            switch (Fase)
            {
                case FaseJefe.Intro:
                    if (Temporizador < DuracionIntro) break;
                    IrA(FaseJefe.Acechar);
                    break;

                case FaseJefe.Acechar:
                    // Sin jugador a la vista patrulla el área, pero no inicia ataques a ciegas.
                    if (!viendoJugador || distancia > DistanciaAtaque || Temporizador < EsperaAtaque) break;
                    IrA(ataques % 2 == 0 ? FaseJefe.GolpePesado : FaseJefe.Barrido);
                    ataques++;
                    break;

                case FaseJefe.GolpePesado:
                    if (Temporizador < PreparacionGolpe) break;
                    IrA(FaseJefe.Acechar);
                    return AccionJefe.GolpePesado;

                case FaseJefe.Barrido:
                    if (Temporizador < PreparacionBarrido) break;
                    IrA(FaseJefe.Recuperacion);
                    return AccionJefe.Barrido;

                case FaseJefe.Recuperacion:
                    if (Temporizador < DuracionRecuperacion) break;
                    IrA(FaseJefe.Acechar);
                    break;
            }
            return AccionJefe.Ninguna;
        }

        /// Los impactos de juguete desestabilizan al jefe y pueden abrir la ventana antes del barrido.
        public bool RecibirImpacto(float impacto)
        {
            if (Fase == FaseJefe.Derrotado) return false;
            if (!Vida.RecibirImpacto(impacto)) return false;
            IrA(FaseJefe.Recuperacion);
            return true;
        }

        /// Golpe de Dorian aprovechando la ventana. Fuera de ella no cambia nada.
        public bool Contraatacar()
        {
            if (!VentanaAbierta || !Vida.Contraatacar()) return false;
            if (Vida.Derrotada) IrA(FaseJefe.Derrotado);
            else IrA(FaseJefe.Acechar);
            return true;
        }

        public void Reiniciar()
        {
            Fase = FaseJefe.Intro;
            Temporizador = 0f;
            ataques = 0;
            Vida.Reiniciar();
        }

        void IrA(FaseJefe fase)
        {
            Fase = fase;
            Temporizador = 0f;
        }
    }
}
