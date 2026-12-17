using System.Collections.Generic;
using UnityEngine;

// "Estudio de fotos" escondido lejos de la terminal: al empezar la partida
// saca la foto de carnet de cada personaje de Mixamo (para el DNI).
public class PhotoStudio : MonoBehaviour
{
    [Header("Las pone el montaje")]
    public Camera cam;
    public Transform spot;            // donde se pone el modelo para la foto

    const int Layer = 30;             // capa solo para las fotos
    readonly Dictionary<GameObject, Texture2D> photos = new Dictionary<GameObject, Texture2D>();

    public Texture2D Get(CharacterModel m, RuntimeAnimatorController ctrl)
    {
        if (m == null || m.prefab == null) return null;
        if (!photos.TryGetValue(m.prefab, out var tex) || tex == null)
        {
            tex = Shoot(m, ctrl);
            photos[m.prefab] = tex;
        }
        return tex;
    }

    Texture2D Shoot(CharacterModel m, RuntimeAnimatorController ctrl)
    {
        // El modelo, mirando a la camara (+Z) y en pose de reposo
        var go = Instantiate(m.prefab, spot.position, spot.rotation);
        go.transform.localScale = Vector3.one * m.scale;
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
        var anim = go.GetComponent<Animator>();
        if (anim == null) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.Update(0f);
        anim.Update(0.5f);

        // Encuadre: cabeza y hombros
        Vector3 head = go.transform.position + Vector3.up * 1.6f * m.scale;
        var hb = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
        if (hb != null) head = hb.position + Vector3.up * 0.05f;
        Vector3 fwd = go.transform.forward;
        cam.transform.position = head + fwd * 1.1f - Vector3.up * 0.04f;
        cam.transform.rotation = Quaternion.LookRotation(head - Vector3.up * 0.1f - cam.transform.position);
        cam.cullingMask = 1 << Layer;

        var rt = RenderTexture.GetTemporary(240, 300, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(240, 300, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, 240, 300), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);

        Destroy(go);
        return tex;
    }
}
