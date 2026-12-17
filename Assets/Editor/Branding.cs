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

    // ---------- Version para navegador (CrazyGames / itch.io web) ----------
    const string WebFlag = "Temp/compilar_web.txt";

    // Compila en "Mi juego/Web/Control de Aeropuerto" (comprimido con Brotli, texturas a 512)
    [MenuItem("Mi juego/Compilar para navegador (WebGL)")]
    public static void BuildWeb() => BuildWeb(WebGLCompressionFormat.Brotli, "Web/" + Nombre);

    // itch.io no sirve bien los archivos Brotli: para alli, gzip (pesa algo mas)
    [MenuItem("Mi juego/Compilar para navegador (itch.io, gzip)")]
    public static void BuildWebItch() => BuildWeb(WebGLCompressionFormat.Gzip, "Web/itchio");

    static void BuildWeb(WebGLCompressionFormat format, string folder)
    {
        Apply();
        var web = UnityEditor.Build.NamedBuildTarget.WebGL;
        PlayerSettings.WebGL.compressionFormat = format;   // CrazyGames: Brotli; itch.io: gzip
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.WebGL.showDiagnostics = false;
        PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Medium);
        PlayerSettings.SetIl2CppCodeGeneration(web, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.runInBackground = false;

        // Texturas mas pequenas solo en esta compilacion (el .exe de Windows no cambia)
        int oldMax = EditorUserBuildSettings.overrideMaxTextureSize;
        EditorUserBuildSettings.overrideMaxTextureSize = 512;
        try
        {
            var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = folder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });
            Report();
            Debug.Log("[Mi juego] Compilacion web: " + r.summary.result + " (" + (r.summary.totalSize / (1024 * 1024)) + " MB, " + r.summary.totalTime.TotalSeconds.ToString("0") + " s)");
        }
        finally { EditorUserBuildSettings.overrideMaxTextureSize = oldMax; }
    }

    // Lista de lo que mas ocupa en la ultima compilacion (Temp/informe_compilacion.txt)
    [MenuItem("Mi juego/Depurar/Informe de la ultima compilacion")]
    public static void Report()
    {
        var r = UnityEditor.Build.Reporting.BuildReport.GetLatestReport();
        if (r == null) { Debug.Log("[Mi juego] No hay informe de compilacion."); return; }
        var byPath = new System.Collections.Generic.Dictionary<string, ulong>();
        foreach (var pa in r.packedAssets)
            foreach (var c in pa.contents) { byPath.TryGetValue(c.sourceAssetPath, out var v); byPath[c.sourceAssetPath] = v + c.packedSize; }
        var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, ulong>>(byPath);
        list.Sort((a, b) => b.Value.CompareTo(a.Value));
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(r.summary.platform + " total " + (r.summary.totalSize / 1048576f).ToString("0.0") + " MB");
        var byType = new System.Collections.Generic.Dictionary<string, ulong>();
        foreach (var kv in list) { string ext = Path.GetExtension(kv.Key).ToLower(); byType.TryGetValue(ext, out var v); byType[ext] = v + kv.Value; }
        foreach (var kv in byType) sb.AppendLine("  " + kv.Key + " " + (kv.Value / 1048576f).ToString("0.00") + " MB");
        for (int i = 0; i < list.Count && i < 60; i++) sb.AppendLine((list[i].Value / 1048576f).ToString("0.00") + " MB  " + list[i].Key);
        File.WriteAllText("Temp/informe_compilacion.txt", sb.ToString());
        Debug.Log("[Mi juego] Informe escrito en Temp/informe_compilacion.txt");
    }

    // Si existe Temp/compilar.txt, compila al abrir/recompilar (asi se puede lanzar sin tocar Unity)
    static void BuildIfAsked()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (File.Exists("Temp/informe.txt")) { File.Delete("Temp/informe.txt"); Report(); }
        if (File.Exists(WebFlag)) { File.Delete(WebFlag); BuildWeb(); return; }
        if (!File.Exists(BuildFlag)) return;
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
