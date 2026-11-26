using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Genera en ejecución una malla continua con piel y la ata a los pivotes de AnimadorPiezas.
    public class CuerpoPiel : MonoBehaviour
    {
        public SegmentoCuerpo[] Segmentos;
        public Transform[] Huesos;
        public Material Material;

        bool construido;

        void Awake() => Construir();

        public void Construir()
        {
            if (construido || Segmentos == null || Huesos == null || Segmentos.Length == 0) return;
            construido = true;

            const int lados = 8;
            const int anillos = 5;
            var datos = MallaCuerpo.Construir(Segmentos, lados, anillos);

            var mesh = new Mesh { name = "CuerpoContinuo" };
            mesh.vertices = datos.Vertices;
            mesh.normals = datos.Normales;
            mesh.uv = datos.Uv;
            mesh.triangles = datos.Triangulos;
            mesh.boneWeights = datos.Pesos;
            mesh.bindposes = CrearBindPoses();
            mesh.RecalculateBounds();

            var hijo = new GameObject("Piel");
            hijo.transform.SetParent(transform, false);
            var smr = hijo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = Huesos;
            smr.rootBone = Huesos[(int)Articulacion.Raiz] != null ? Huesos[(int)Articulacion.Raiz] : transform;
            smr.updateWhenOffscreen = true;
            smr.sharedMaterial = Material;
        }

        Matrix4x4[] CrearBindPoses()
        {
            var bind = new Matrix4x4[Huesos.Length];
            Matrix4x4 raizLocalToWorld = transform.localToWorldMatrix;
            for (int i = 0; i < Huesos.Length; i++)
            {
                var h = Huesos[i] != null ? Huesos[i] : transform;
                bind[i] = h.worldToLocalMatrix * raizLocalToWorld;
            }
            return bind;
        }
    }
}
