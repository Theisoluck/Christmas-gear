using System.Collections.Generic;
using System.Linq;
using ChristmasGear.Juego;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class ScriptsTests
    {
        /// Un componente que vive en un archivo con otro nombre no tiene MonoScript propio.
        /// El editor lo tolera, pero el ejecutable no puede cargar la escena (level0 "corrupted").
        [Test]
        public void CadaComponente_VivEnUnArchivoConSuMismoNombre()
        {
            var malos = new List<string>();
            var tipos = typeof(Jugador).Assembly.GetTypes()
                .Where(t => typeof(MonoBehaviour).IsAssignableFrom(t) && !t.IsAbstract);
            foreach (var t in tipos)
            {
                bool tieneArchivo = AssetDatabase.FindAssets(t.Name + " t:MonoScript")
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Any(p => System.IO.Path.GetFileNameWithoutExtension(p) == t.Name
                              && AssetDatabase.LoadAssetAtPath<MonoScript>(p).GetClass() == t);
                if (!tieneArchivo) malos.Add(t.Name);
            }
            Assert.IsEmpty(malos, "Componentes sin archivo propio: " + string.Join(", ", malos));
        }
    }
}
