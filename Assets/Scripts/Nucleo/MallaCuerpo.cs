using UnityEngine;

namespace ChristmasGear.Nucleo
{
    /// Un segmento de la malla continua: va de Inicio a Fin en la pose de reposo.
    public struct SegmentoCuerpo
    {
        public int Hueso;
        public int Padre;
        public Vector3 Inicio;
        public Vector3 Fin;
        public Vector2 RadioInicio;
        public Vector2 RadioFin;
        /// Fracción desde Inicio que reparte peso con Padre. -1 si no tiene padre.
        public float Mezcla;
    }

    public class DatosMalla
    {
        public Vector3[] Vertices;
        public Vector3[] Normales;
        public Vector2[] Uv;
        public int[] Triangulos;
        public BoneWeight[] Pesos;
    }

    /// Genera una malla con piel a partir de segmentos cilíndricos con tapas redondeadas.
    public static class MallaCuerpo
    {
        public static DatosMalla Construir(SegmentoCuerpo[] segmentos, int lados, int anillos)
        {
            lados = Mathf.Max(3, lados);
            anillos = Mathf.Max(2, anillos);
            int vertsPorSegmento = anillos * lados + 2; // 1 vértice central por tapa
            int trisPorSegmento = (anillos - 1) * lados * 6 + lados * 3 * 2; // tubo + 2 tapas

            var datos = new DatosMalla
            {
                Vertices = new Vector3[segmentos.Length * vertsPorSegmento],
                Normales = new Vector3[segmentos.Length * vertsPorSegmento],
                Uv = new Vector2[segmentos.Length * vertsPorSegmento],
                Triangulos = new int[segmentos.Length * trisPorSegmento],
                Pesos = new BoneWeight[segmentos.Length * vertsPorSegmento]
            };

            int vi = 0;
            int ti = 0;
            for (int s = 0; s < segmentos.Length; s++)
            {
                var seg = segmentos[s];
                Vector3 eje = seg.Fin - seg.Inicio;
                float largo = eje.magnitude;
                if (largo < 0.0001f) { eje = Vector3.up; largo = 0.0001f; }
                Vector3 dir = eje / largo;
                CrearBase(dir, out var u, out var v);

                int baseVert = vi;

                // Anillos del tubo
                for (int a = 0; a < anillos; a++)
                {
                    float t = anillos == 1 ? 0f : (float)a / (anillos - 1);
                    float suavizado = Suavizado.Suave(t);
                    Vector2 radio = Vector2.Lerp(seg.RadioInicio, seg.RadioFin, suavizado);
                    Vector3 centro = Vector3.Lerp(seg.Inicio, seg.Fin, t);
                    for (int l = 0; l < lados; l++)
                    {
                        float ang = l * Mathf.PI * 2f / lados;
                        float ca = Mathf.Cos(ang);
                        float sa = Mathf.Sin(ang);
                        Vector3 normalLocal = (u * ca * radio.x + v * sa * radio.y).normalized;
                        if (normalLocal.sqrMagnitude < 0.0001f) normalLocal = u;
                        // normal de una elipse aproximada: normalizar por radios
                        Vector3 normal = (u * (ca / Mathf.Max(0.0001f, radio.x)) + v * (sa / Mathf.Max(0.0001f, radio.y))).normalized;
                        datos.Vertices[vi] = centro + u * (ca * radio.x) + v * (sa * radio.y);
                        datos.Normales[vi] = normal;
                        datos.Uv[vi] = new Vector2((float)l / lados, t);
                        datos.Pesos[vi] = Peso(seg, t);
                        vi++;
                    }
                }

                // Triángulos del tubo
                for (int a = 0; a < anillos - 1; a++)
                {
                    int anillo0 = baseVert + a * lados;
                    int anillo1 = baseVert + (a + 1) * lados;
                    for (int l = 0; l < lados; l++)
                    {
                        int l1 = (l + 1) % lados;
                        int a0 = anillo0 + l;
                        int a1 = anillo0 + l1;
                        int b0 = anillo1 + l;
                        int b1 = anillo1 + l1;
                        datos.Triangulos[ti++] = a0; datos.Triangulos[ti++] = b0; datos.Triangulos[ti++] = a1;
                        datos.Triangulos[ti++] = a1; datos.Triangulos[ti++] = b0; datos.Triangulos[ti++] = b1;
                    }
                }

                // Tapa inicio
                int tapaInicio = vi;
                datos.Vertices[vi] = seg.Inicio - dir * Mathf.Min(seg.RadioInicio.x, seg.RadioInicio.y) * 0.35f;
                datos.Normales[vi] = -dir;
                datos.Uv[vi] = new Vector2(0.5f, 0f);
                datos.Pesos[vi] = Peso(seg, 0f);
                vi++;
                for (int l = 0; l < lados; l++)
                {
                    int l1 = (l + 1) % lados;
                    datos.Triangulos[ti++] = tapaInicio;
                    datos.Triangulos[ti++] = baseVert + l1;
                    datos.Triangulos[ti++] = baseVert + l;
                }

                // Tapa fin
                int baseFin = baseVert + (anillos - 1) * lados;
                int tapaFin = vi;
                datos.Vertices[vi] = seg.Fin + dir * Mathf.Min(seg.RadioFin.x, seg.RadioFin.y) * 0.35f;
                datos.Normales[vi] = dir;
                datos.Uv[vi] = new Vector2(0.5f, 1f);
                datos.Pesos[vi] = Peso(seg, 1f);
                vi++;
                for (int l = 0; l < lados; l++)
                {
                    int l1 = (l + 1) % lados;
                    datos.Triangulos[ti++] = tapaFin;
                    datos.Triangulos[ti++] = baseFin + l;
                    datos.Triangulos[ti++] = baseFin + l1;
                }
            }

            return datos;
        }

        static BoneWeight Peso(SegmentoCuerpo seg, float t)
        {
            var bw = new BoneWeight();
            if (seg.Padre >= 0 && seg.Mezcla > 0f && t < seg.Mezcla)
            {
                float p = 0.5f * (1f - t / seg.Mezcla);
                bw.boneIndex0 = seg.Padre;
                bw.weight0 = p;
                bw.boneIndex1 = seg.Hueso;
                bw.weight1 = 1f - p;
            }
            else
            {
                bw.boneIndex0 = seg.Hueso;
                bw.weight0 = 1f;
            }
            return bw;
        }

        static void CrearBase(Vector3 dir, out Vector3 u, out Vector3 v)
        {
            Vector3 refVec = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
            u = Vector3.Cross(refVec, dir).normalized;
            v = Vector3.Cross(dir, u).normalized;
        }
    }
}
