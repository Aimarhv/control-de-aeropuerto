using System.IO;
using UnityEditor;
using UnityEngine;

// Herramienta de depuracion: si existe Temp/captura.txt ("x y z yaw pitch nombre" por linea),
// al recompilar hace una foto de la escena desde cada punto y la guarda en Steam/_tmp.
[InitializeOnLoad]
static class CapturaVista
{
    static double next;
    static CapturaVista()
    {
        EditorApplication.delayCall += Run; EditorApplication.update += Poll;
        Application.logMessageReceived += (msg, stack, type) =>
        {
            try { File.AppendAllText("Temp/log.txt", "[" + type + "] " + msg + (type == LogType.Exception || type == LogType.Error ? "\n" + stack : "") + "\n"); } catch { }
        };
    }

    // Tambien funciona jugando (para ver a los pasajeros): mira cada segundo si hay peticion
    static void Poll()
    {
        if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 1.0;
        Run();
    }

    static void Run()
    {
        const string flag = "Temp/captura.txt";
        if (!File.Exists(flag) || (EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)) return;
        var lines = File.ReadAllLines(flag);
        File.Delete(flag);
        var go = new GameObject("CamCaptura");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 600f;
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        foreach (var l in lines)
        {
            var a = l.Split(' ');
            if (a.Length < 6) continue;
            go.transform.position = new Vector3(float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture));
            go.transform.rotation = Quaternion.Euler(float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture), 0f);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            Directory.CreateDirectory("Steam/_tmp");
            File.WriteAllBytes("Steam/_tmp/" + a[5] + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
        Debug.Log("[Mi juego] Capturas hechas: " + lines.Length);
    }
}
