using System.IO;
using UnityEditor;
using UnityEngine;

// =====================================================================
// Ajustes del jugador para publicar (como un juego de Steam):
// nombre, version, icono de la aplicacion, ventana a pantalla completa
// y sin el logo de Unity al arrancar. Se aplica solo una vez por version.
// =====================================================================
[InitializeOnLoad]
public static class Branding
{
    const int Version = 2;   // 2: nombre en castellano "Control de Aeropuerto"
    const string Flag = "ProjectSettings/Aeroportua_Branding.txt";
    const string IconPath = "Assets/Branding/Icono.png";

    public const string Nombre = "Control de Aeropuerto";
    const string BuildFlag = "Temp/compilar.txt";

    static Branding() { EditorApplication.delayCall += Apply; EditorApplication.delayCall += BuildIfAsked; }

    // Compila el juego en "Mi juego/Control de Aeropuerto/Control de Aeropuerto.exe"
    [MenuItem("Mi juego/Compilar el juego (.exe)")]
    public static void Build()
    {
        Apply();
        var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Nombre + "/" + Nombre + ".exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var r = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[Mi juego] Compilacion: " + r.summary.result + " (" + (r.summary.totalSize / (1024 * 1024)) + " MB, " + r.summary.totalTime.TotalSeconds.ToString("0") + " s)");
        File.WriteAllText("Temp/compilado.txt", r.summary.result.ToString());
    }

    // Si existe Temp/compilar.txt, compila al abrir/recompilar (asi se puede lanzar sin tocar Unity)
    static void BuildIfAsked()
    {
        if (!File.Exists(BuildFlag) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        File.Delete(BuildFlag);
        Build();
    }

    [MenuItem("Mi juego/Aplicar icono y ajustes de publicacion")]
    static void ApplyNow() { File.Delete(Flag); Apply(); }

    static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (File.Exists(Flag) && File.ReadAllText(Flag).Trim() == Version.ToString()) return;

        // El icono tiene que importarse como textura legible y sin compresion
        var imp = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (imp == null) return;
        if (imp.textureType != TextureImporterType.Default || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.mipmapEnabled)
        {
            imp.textureType = TextureImporterType.Default;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null) return;

        PlayerSettings.productName = Nombre;
        PlayerSettings.bundleVersion = "1.1.0";
        // Icono por defecto (todas las plataformas: el .exe, la barra de tareas y la ventana)
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        // Ventana: pantalla completa sin bordes, se puede cambiar de tamano en modo ventana
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.visibleInBackground = true;
        PlayerSettings.defaultIsNativeResolution = true;

        // Arranque directo al juego (sin el logo de Unity)
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;

        File.WriteAllText(Flag, Version.ToString());
        AssetDatabase.SaveAssets();
        Debug.Log("[Mi juego] Icono y ajustes de publicacion aplicados.");
    }
}
