using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Proyectil de juguete. Avanza por raycast para no atravesar obstáculos a alta velocidad.
    /// Solo desestabiliza al jefe o distrae a los guardias: nunca quita vida a una persona.
    public class ProyectilFabrica : MonoBehaviour
    {
        ArmaDatos arma;
        Vector3 direccion;
        Vector3 origen;
        float velocidad;
        float recorrido;
        JefeGigante jefe;
        bool terminado;

        static readonly Color ColorEspuma = new Color(1f, 0.35f, 0.55f);
        static readonly Color ColorNieve = new Color(0.95f, 0.97f, 1f);
        static readonly Color ColorHumo = new Color(0.65f, 0.72f, 0.8f);
        static readonly Color ColorSenuelo = new Color(1f, 0.78f, 0.2f);

        public static ProyectilFabrica Crear(ArmaDatos arma, Vector3 posicion, Vector3 direccion, JefeGigante jefe)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Proyectil" + arma.Id;
            go.transform.position = posicion;
            float tam = arma.Id == TipoArma.Rifle ? 0.11f : 0.16f;
            go.transform.localScale = Vector3.one * tam;
            go.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(ColorProyectil(arma.Id));
            Destroy(go.GetComponent<Collider>());
            var proyectil = go.AddComponent<ProyectilFabrica>();
            proyectil.arma = arma;
            proyectil.direccion = direccion.normalized;
            proyectil.origen = posicion;
            proyectil.velocidad = arma.Id == TipoArma.Humo || arma.Id == TipoArma.Senuelo ? 12f : 22f;
            proyectil.jefe = jefe;
            return proyectil;
        }

        static Color ColorProyectil(TipoArma id) => id switch
        {
            TipoArma.Nieve => ColorNieve,
            TipoArma.Humo => ColorHumo,
            TipoArma.Senuelo => ColorSenuelo,
            _ => ColorEspuma
        };

        void Update()
        {
            if (terminado || !GestorJuego.PermiteControl) return;
            float paso = velocidad * Time.deltaTime;
            Vector3 desde = transform.position;
            bool hayImpacto = Physics.Raycast(desde, direccion, out var hit, paso,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 destino = hayImpacto ? hit.point : desde + direccion * paso;
            transform.position = destino;
            recorrido += Vector3.Distance(desde, destino);

            if (hayImpacto && hit.collider.GetComponentInParent<Jugador>() == null)
            {
                Impactar(hit);
                return;
            }
            if (recorrido > arma.Alcanza || recorrido > 40f) Finalizar();
        }

        void Impactar(RaycastHit hit)
        {
            var objetivo = hit.collider.GetComponentInParent<JefeGigante>();
            if (objetivo != null) objetivo.RecibirImpacto(arma.Impacto);

            var guardia = hit.collider.GetComponentInParent<Guardia>();
            if (guardia != null && arma.Id != TipoArma.Humo && arma.Id != TipoArma.Senuelo)
            {
                if (arma.Id == TipoArma.Nieve) guardia.Golpeado(origen);
                else guardia.RecibirGolpe(origen, 1);
            }

            if (arma.Id == TipoArma.Humo) CortinaHumo.Crear(hit.point);
            if (DirectorAudio.Existe)
            {
                var audio = DirectorAudio.Instancia;
                audio.Reproducir(arma.Id switch
                {
                    TipoArma.Nieve => audio.ClipDisparo,
                    TipoArma.Humo => audio.ClipHumo,
                    TipoArma.Senuelo => audio.ClipSenuelo,
                    _ => audio.ClipEspuma
                }, 0.8f);
            }
            BusRuido.Emitir(hit.point, Disparo.Ruido(arma, recorrido));
            Finalizar();
        }

        void Finalizar()
        {
            if (terminado) return;
            terminado = true;
            Destroy(gameObject);
        }
    }
}
