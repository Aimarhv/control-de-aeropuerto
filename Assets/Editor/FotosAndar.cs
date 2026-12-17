using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

// Mi juego > Depurar > Fotos de como andan
// Saca 6 fotos de lado de la animacion que trae cada personaje de Mixamo (y de Walk.fbx)
// en Fotos/andar.jpg, y en Fotos/andar.txt apunta que fila es cada uno.
// Sirve para ver que personajes traen un andar bueno y cuales andan raro.
public static class FotosAndar
{
    const int W = 200, H = 320, N = 6;

    [MenuItem("Mi juego/Depurar/Fotos de como andan")]
    public static void Shoot()
    {
        var items = new List<(string name, GameObject model, AnimationClip clip)>();
        var walkModel = (GameObject)null;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Modelos/Personajes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLower().EndsWith(".fbx")) continue;
            ModelSetup.PrepareOwnWalk(path);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var clip = ModelSetup.FirstClip(path);
            if (walkModel == null) walkModel = model;
            if (model != null && clip != null) items.Add((Path.GetFileNameWithoutExtension(path), model, clip));
            else Debug.Log("FotosAndar: " + path + " no trae animacion");
        }
        var baseWalk = ModelSetup.FirstClip("Assets/Modelos/Animaciones/Walk.fbx");
        if (baseWalk != null && walkModel != null) items.Add(("Walk.fbx (comun)", walkModel, baseWalk));

        var sheet = new Texture2D(W * N, H * items.Count, TextureFormat.RGB24, false);
        var rt = new RenderTexture(W, H, 24);
        var camGo = new GameObject("CamFotoAndar");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.75f, 0.8f, 0.85f);
        cam.targetTexture = rt;
        cam.cullingMask = 1 << 31;
        var light = new GameObject("LuzFotoAndar").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(40f, -60f, 0f);

        var lines = new List<string>();
        AnimationMode.StartAnimationMode();
        try
        {
            for (int k = 0; k < items.Count; k++)
            {
                var (name, model, clip) = items[k];
                var inst = Object.Instantiate(model);
                inst.SetActive(true);
                inst.transform.position = new Vector3(5000f, 0f, 0f);
                inst.transform.rotation = Quaternion.identity;
                foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
                var anim = inst.GetComponentInChildren<Animator>(true);
                if (anim == null) anim = inst.AddComponent<Animator>();
                anim.enabled = true;

                for (int f = 0; f < N; f++)
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(anim.gameObject, clip, clip.length * f / N);
                    AnimationMode.EndSampling();

                    var b = new Bounds(inst.transform.position + Vector3.up, Vector3.one * 0.1f);
                    foreach (var r in inst.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                    cam.orthographicSize = Mathf.Max(b.size.y, 1.6f) * 0.6f;
                    cam.transform.position = new Vector3(b.center.x + 6f, b.center.y, b.center.z);
                    cam.transform.LookAt(b.center);
                    cam.Render();
                    RenderTexture.active = rt;
                    sheet.ReadPixels(new Rect(0, 0, W, H), f * W, (items.Count - 1 - k) * H);
                }
                Object.DestroyImmediate(inst);
                lines.Add("fila " + (k + 1) + " = " + name + "  (dura " + clip.length.ToString("0.00") + " s, avanza " +
                          clip.averageSpeed.magnitude.ToString("0.00") + " m/s, bucle " + clip.isLooping + ")");
            }
        }
        finally
        {
            AnimationMode.StopAnimationMode();
            RenderTexture.active = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(light.gameObject);
            Object.DestroyImmediate(rt);
        }

        sheet.Apply();
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "Fotos");
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "andar.jpg"), sheet.EncodeToJPG(85));
        File.WriteAllLines(Path.Combine(dir, "andar.txt"), lines);
        Object.DestroyImmediate(sheet);
        Debug.Log("FotosAndar: guardado en Fotos/andar.jpg");
    }
}
