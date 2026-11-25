using System.Linq;
using ChristmasGear.Juego;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class FuentesTests
    {
        const string RutaTitulos = "Assets/Art/Fuentes/BarlowCondensed-SemiBold.ttf";
        const string RutaMono = "Assets/Art/Fuentes/ShareTechMono-Regular.ttf";

        [Test]
        public void Fuentes_ExistenComoFont()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>(RutaTitulos), "Barlow Condensed");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>(RutaMono), "Share Tech Mono");
        }

        [Test]
        public void Bosque_InterfazTieneLasDosFuentes()
        {
            // Aditiva para no cerrar la escena que el usuario tenga abierta.
            var escena = EditorSceneManager.OpenScene("Assets/Scenes/Bosque.unity", OpenSceneMode.Additive);
            try
            {
                var interfaz = escena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Interfaz>(true)).FirstOrDefault();
                Assert.IsNotNull(interfaz, "La escena no tiene Interfaz");
                Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Font>(RutaTitulos), interfaz.FuenteTitulos);
                Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Font>(RutaMono), interfaz.FuenteMono);
            }
            finally
            {
                EditorSceneManager.CloseScene(escena, true);
            }
        }
    }
}
