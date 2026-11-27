namespace ChristmasGear.Nucleo
{
    /// Progreso de la misión de la fábrica, sin dependencias de Unity.
    /// Las transiciones son explícitas: cada disparador dice desde qué etapa puede avanzar.
    public class MisionFabrica
    {
        public EtapaFabrica Etapa { get; private set; }
        public bool AccesoAbierto { get; private set; }
        public bool AlmacenAbierto { get; private set; }
        public bool JefeDerrotado { get; private set; }
        public bool AlarmaGeneral { get; private set; }
        public bool SalidaBloqueada { get; private set; }

        public string Objetivo => Etapa switch
        {
            EtapaFabrica.Acceso => AccesoAbierto ? "Pasa la compuerta del muelle" : "Recoge nieve con E y lanza con F al lector rojo del muelle",
            EtapaFabrica.Infiltracion => "Infiltra la línea de ensamblaje",
            EtapaFabrica.Almacen => "Registra el almacén de armamento",
            EtapaFabrica.Jefe => "Detén al guardia gigante",
            EtapaFabrica.Escape => SalidaBloqueada ? "Abre la salida de emergencia" : "Sal de la fábrica",
            _ => "Misión completada"
        };

        /// El lector del muelle solo admite una bola de nieve y solo sirve durante el acceso.
        public bool AbrirAcceso()
        {
            if (Etapa != EtapaFabrica.Acceso || AccesoAbierto) return false;
            AccesoAbierto = true;
            return true;
        }

        /// Avanza una etapa solo si el disparador pertenece a la etapa actual.
        /// El acceso exige haber abierto el lector; la pelea del jefe tiene su propia transición.
        public bool Avanzar(EtapaFabrica desde)
        {
            if (desde != Etapa || Etapa == EtapaFabrica.Jefe || Etapa == EtapaFabrica.Completada) return false;
            if (desde == EtapaFabrica.Acceso && !AccesoAbierto) return false;
            Etapa = (EtapaFabrica)((int)Etapa + 1);
            if (Etapa == EtapaFabrica.Almacen) AlmacenAbierto = true;
            return true;
        }

        /// Un panel puede abrir el almacén antes del disparador, pero no durante la pelea ni después.
        public bool AbrirAlmacen()
        {
            if (AlmacenAbierto || Etapa < EtapaFabrica.Infiltracion || Etapa > EtapaFabrica.Almacen) return false;
            AlmacenAbierto = true;
            return true;
        }

        /// La derrota del jefe dispara la alarma general y cierra la salida hasta que se active el panel.
        public bool DerrotarJefe()
        {
            if (Etapa != EtapaFabrica.Jefe || JefeDerrotado) return false;
            JefeDerrotado = true;
            AlarmaGeneral = true;
            SalidaBloqueada = true;
            Etapa = EtapaFabrica.Escape;
            return true;
        }

        public bool AbrirSalida()
        {
            if (Etapa != EtapaFabrica.Escape || !JefeDerrotado || !SalidaBloqueada) return false;
            SalidaBloqueada = false;
            return true;
        }

        public bool Completar()
        {
            if (Etapa != EtapaFabrica.Escape || SalidaBloqueada) return false;
            Etapa = EtapaFabrica.Completada;
            return true;
        }

        public void Reiniciar()
        {
            Etapa = EtapaFabrica.Acceso;
            AccesoAbierto = false;
            AlmacenAbierto = false;
            JefeDerrotado = false;
            AlarmaGeneral = false;
            SalidaBloqueada = false;
        }
    }
}
