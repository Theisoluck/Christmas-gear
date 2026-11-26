using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Panel que apaga o enciende un grupo de cámaras. Se usa con E desde su volumen.
    public class DispositivoCamaras : MonoBehaviour
    {
        public CamaraVigilancia[] Camaras = new CamaraVigilancia[0];
        public string Mensaje = "Pulsa E: cortar la señal de las cámaras";
        public bool Desactivadas { get; private set; }

        void OnTriggerStay(Collider otro)
        {
            if (otro.GetComponent<Jugador>() == null) return;
            if (!Controles.Presionado(Controles.Accion)) return;

            Desactivadas = !Desactivadas;
            foreach (var camara in Camaras)
            {
                if (camara == null) continue;
                if (Desactivadas) camara.Desactivar();
                else camara.Reactivar();
            }
            string aviso = Desactivadas ? "Señal de cámaras cortada" : "Cámaras reactivadas";
            ControlMisionFabrica.Instancia?.Avisar(aviso);
            if (DirectorAudio.Existe) DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipChasquido);
        }
    }
}
