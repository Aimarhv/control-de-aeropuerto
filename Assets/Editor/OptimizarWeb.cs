using System.IO;
using UnityEditor;
using UnityEngine;

// =====================================================================
// Ajustes para que la version de navegador (WebGL) pese menos de 50 MB:
//  - Mallas de los personajes de Mixamo con compresion alta (sin formas de cara ni camaras).
//  - Texturas de los personajes en WebGL: 512 px (relieve a 256) y comprimidas con "crunch".
// Solo cambia la version web: en Windows las texturas siguen igual.
// Se aplica con el menu o si existe Temp/optimizar_web.txt al recompilar.
// =====================================================================
[InitializeOnLoad]
public static class OptimizarWeb
{
    static OptimizarWeb() { EditorApplication.delayCall += () => { if (File.Exists("Temp/optimizar_web.txt")) { File.Delete("Temp/optimizar_web.txt"); Apply(); } }; }

    [MenuItem("Mi juego/Optimizar para navegador (WebGL)")]
    public static void Apply()
    {
        int models = 0, textures = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var dir in new[] { "Assets/Modelos/Personajes", "Assets/Modelos/Personal", "Assets/Modelos/Animaciones" })
            {
                if (!AssetDatabase.IsValidFolder(dir)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { dir }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!(AssetImporter.GetAtPath(path) is ModelImporter mi)) continue;
                    bool changed = false;
                    if (mi.meshCompression != ModelImporterMeshCompression.High) { mi.meshCompression = ModelImporterMeshCompression.High; changed = true; }
                    if (mi.importBlendShapes) { mi.importBlendShapes = false; changed = true; }
                    if (mi.importCameras) { mi.importCameras = false; changed = true; }
                    if (mi.importLights) { mi.importLights = false; changed = true; }
                    if (mi.animationCompression != ModelImporterAnimationCompression.Optimal) { mi.animationCompression = ModelImporterAnimationCompression.Optimal; changed = true; }
                    if (changed) { mi.SaveAndReimport(); models++; }
                }
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Modelos/Texturas" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                bool normal = ti.textureType == TextureImporterType.NormalMap || path.ToLower().Contains("normal");
                var s = ti.GetPlatformTextureSettings("WebGL");
                int size = normal ? 256 : 512;
                if (s.overridden && s.maxTextureSize == size && s.crunchedCompression) continue;
                s.overridden = true;
                s.maxTextureSize = size;
                s.format = TextureImporterFormat.Automatic;
                s.textureCompression = TextureImporterCompression.Compressed;
                s.crunchedCompression = true;
                s.compressionQuality = 50;
                ti.SetPlatformTextureSettings(s);
                ti.SaveAndReimport();
                textures++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        // En el navegador solo el nivel de calidad ligero (Mobile): menos variantes de shader
        var qs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
        if (qs.Length > 0)
        {
            var so = new SerializedObject(qs[0]);
            var levels = so.FindProperty("m_QualitySettings");
            for (int i = 0; i < levels.arraySize; i++)
            {
                var lv = levels.GetArrayElementAtIndex(i);
                if (lv.FindPropertyRelative("name").stringValue != "PC") continue;
                var ex = lv.FindPropertyRelative("excludedTargetPlatforms");
                bool has = false;
                for (int k = 0; k < ex.arraySize; k++) if (ex.GetArrayElementAtIndex(k).stringValue == "WebGL") has = true;
                if (!has) { ex.InsertArrayElementAtIndex(ex.arraySize); ex.GetArrayElementAtIndex(ex.arraySize - 1).stringValue = "WebGL"; }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        Debug.Log("[Mi juego] Optimizado para navegador: " + models + " modelos y " + textures + " texturas.");
    }
}
