using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Nube de humo de la granada de juguete. Sus bolas tienen colisionador: tapan la vista
    /// de los guardias mientras duran, igual que un mueble, pero no hacen daño a nadie.
    public class CortinaHumo : MonoBehaviour
    {
        static readonly Color ColorHumo = new Color(0.72f, 0.76f, 0.82f);
        const float Duracion = 6f;

        public static CortinaHumo Crear(Vector3 posicion)
        {
            var go = new GameObject("CortinaHumo");
            go.transform.position = posicion;
            var cortina = go.AddComponent<CortinaHumo>();
            for (int i = 0; i < 4; i++)
            {
                float angulo = i * Mathf.PI * 0.5f;
                var bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bola.name = "Nube" + (i + 1);
                bola.transform.SetParent(go.transform, false);
                bola.transform.localPosition = new Vector3(Mathf.Cos(angulo) * 0.55f, 0.4f + i * 0.18f, Mathf.Sin(angulo) * 0.55f);
                bola.transform.localScale = Vector3.one * (0.9f + i * 0.1f);
                bola.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(ColorHumo);
                var col = bola.GetComponent<Collider>();
                var j = Jugador.Actual;
                if (j != null)
                {
                    var controlador = j.GetComponent<CharacterController>();
                    if (controlador != null) Physics.IgnoreCollision(col, controlador);
                }
                foreach (var guardia in Guardia.Todos)
                {
                    var capsula = guardia.GetComponent<CapsuleCollider>();
                    if (capsula != null) Physics.IgnoreCollision(col, capsula);
                }
            }
            Destroy(go, Duracion);
            return cortina;
        }
    }
}
