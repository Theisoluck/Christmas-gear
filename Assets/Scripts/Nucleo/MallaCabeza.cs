using System.Collections.Generic;
using UnityEngine;

namespace ChristmasGear.Nucleo
{
    public enum TipoCabeza { Dorian, Guardia, Preso }

    /// Cabeza low poly compartida por todo el elenco. Cada caja conserva las normales planas del cubo
    /// de Unity y se reparte en cuatro submeshes: piel, sombras, cabello/casco y acento.
    public static class MallaCabeza
    {
        static readonly Mesh[] cache = new Mesh[3];

        public static Mesh Obtener(TipoCabeza tipo)
        {
            int i = (int)tipo;
            if (cache[i] == null) cache[i] = Construir(tipo);
            return cache[i];
        }

        static Mesh Construir(TipoCabeza tipo)
        {
            var baseCubo = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var vertices = new List<Vector3>();
            var normales = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };

            void Caja(int sub, Vector3 centro, Vector3 tam)
            {
                int offset = vertices.Count;
                for (int v = 0; v < baseCubo.vertexCount; v++)
                {
                    vertices.Add(Vector3.Scale(baseCubo.vertices[v], tam) + centro);
                    normales.Add(baseCubo.normals[v]);
                    uv.Add(baseCubo.uv[v]);
                }
                foreach (int indice in baseCubo.triangles) tris[sub].Add(offset + indice);
            }

            // Rostro común: cráneo y mandíbola en bloque, nariz y boca como piezas geométricas.
            Caja(0, new Vector3(0f, 0.145f, 0f), new Vector3(0.245f, 0.24f, 0.225f));
            Caja(0, new Vector3(0f, 0.035f, 0.025f), new Vector3(0.19f, 0.09f, 0.19f));
            Caja(0, new Vector3(0f, 0.13f, 0.125f), new Vector3(0.045f, 0.07f, 0.055f));
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Caja(1, new Vector3(lado * 0.055f, 0.16f, 0.121f), new Vector3(0.035f, 0.02f, 0.012f));
                Caja(1, new Vector3(lado * 0.055f, 0.185f, 0.119f), new Vector3(0.05f, 0.012f, 0.012f));
                Caja(1, new Vector3(lado * 0.108f, 0.11f, 0.076f), new Vector3(0.018f, 0.06f, 0.095f));
            }
            Caja(1, new Vector3(0f, 0.075f, 0.126f), new Vector3(0.075f, 0.012f, 0.012f));

            switch (tipo)
            {
                case TipoCabeza.Guardia:
                    Caja(2, new Vector3(0f, 0.27f, -0.01f), new Vector3(0.3f, 0.1f, 0.28f));
                    Caja(2, new Vector3(0f, 0.19f, -0.115f), new Vector3(0.29f, 0.18f, 0.06f));
                    Caja(1, new Vector3(0f, 0.18f, 0.14f), new Vector3(0.24f, 0.05f, 0.025f));
                    Caja(3, new Vector3(0f, 0.28f, 0.14f), new Vector3(0.12f, 0.02f, 0.02f));
                    break;
                case TipoCabeza.Preso:
                    Caja(2, new Vector3(0f, 0.255f, -0.01f), new Vector3(0.25f, 0.09f, 0.23f));
                    Caja(2, new Vector3(0f, 0.17f, -0.105f), new Vector3(0.24f, 0.16f, 0.06f));
                    break;
                default:
                    Caja(2, new Vector3(0f, 0.285f, -0.01f), new Vector3(0.26f, 0.1f, 0.24f));
                    Caja(2, new Vector3(0f, 0.17f, -0.105f), new Vector3(0.25f, 0.17f, 0.06f));
                    for (int lado = -1; lado <= 1; lado += 2)
                        Caja(2, new Vector3(lado * 0.125f, 0.19f, -0.01f), new Vector3(0.03f, 0.13f, 0.2f));
                    Caja(3, new Vector3(0f, 0.235f, 0.112f), new Vector3(0.26f, 0.028f, 0.02f));
                    break;
            }

            var mesh = new Mesh { name = "CabezaPS1_" + tipo };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normales);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = tris.Length;
            for (int i = 0; i < tris.Length; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
