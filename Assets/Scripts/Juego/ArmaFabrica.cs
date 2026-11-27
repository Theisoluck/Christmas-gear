using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Arsenal de juguete que Dorian recoge en la fábrica. V dispara el arma seleccionada con munición;
    /// si no hay arma o está agotada, cae al taser recogido. Así el bosque y las pruebas siguen igual.
    public class ArmaFabrica : MonoBehaviour
    {
        public Municion[] Municiones { get; }
        public bool[] Obtenidas { get; }
        public int Indice { get; private set; } = -1;
        public ArmaDatos Seleccionada => Indice >= 0 ? ArmaDatos.Catalogo[Indice] : null;
        public string UltimoMensaje { get; private set; }

        public ArmaFabrica()
        {
            Municiones = new Municion[ArmaDatos.Catalogo.Length];
            Obtenidas = new bool[ArmaDatos.Catalogo.Length];
            for (int i = 0; i < Municiones.Length; i++) Municiones[i] = new Municion(ArmaDatos.Catalogo[i]);
        }

        /// Recoge un arma y algo de munición. Devuelve false si no había nada que recoger.
        public bool Recoger(TipoArma id, int cantidad = 0)
        {
            int indice = System.Array.FindIndex(ArmaDatos.Catalogo, a => a.Id == id);
            if (indice < 0) return false;
            bool nueva = !Obtenidas[indice];
            Obtenidas[indice] = true;
            int guardadas = Municiones[indice].Recoger(cantidad);
            if (Indice < 0) Indice = indice;
            UltimoMensaje = nueva ? ArmaDatos.Catalogo[indice].Nombre + " recogida" : null;
            return nueva || guardadas > 0;
        }

        /// Las teclas 1-5 seleccionan un arma ya recogida.
        public bool Seleccionar(int indice)
        {
            if (indice < 0 || indice >= Obtenidas.Length || !Obtenidas[indice]) return false;
            Indice = indice;
            UltimoMensaje = ArmaDatos.Catalogo[indice].Nombre;
            return true;
        }

        public bool Seleccionar(TipoArma id)
        {
            int indice = System.Array.FindIndex(ArmaDatos.Catalogo, a => a.Id == id);
            return indice >= 0 && Seleccionar(indice);
        }

        /// Dispara el arma seleccionada, si es que Dorian tiene alguna.
        public bool Disparar(Vector3 origen, Vector3 direccion, JefeGigante jefe)
        {
            if (Seleccionada == null)
            {
                UltimoMensaje = "Sin arsenal: busca el almacén";
                return false;
            }
            var resultado = Disparo.Resolver(Municiones[Indice], Time.time);
            if (resultado == ResultadoDisparo.SinMunicion)
            {
                UltimoMensaje = Seleccionada.Nombre + " sin munición";
                return false;
            }
            if (resultado == ResultadoDisparo.Enfriamiento) return false;

            UltimoMensaje = null;
            if (Seleccionada.Id == TipoArma.Nieve)
            {
                var bola = FabricaPersonajes.CrearBolaNieve(origen + direccion * 0.4f);
                bola.Origen = origen;
                var rb = bola.GetComponent<Rigidbody>();
                rb.linearVelocity = direccion * 14f;
                return true;
            }
            ProyectilFabrica.Crear(Seleccionada, origen + direccion * 0.4f, direccion, jefe);
            return true;
        }

        public string EstadoHud()
        {
            if (Seleccionada == null) return null;
            return (Indice + 1) + " " + Seleccionada.Nombre + " " + Municiones[Indice].Actual;
        }
    }
}
