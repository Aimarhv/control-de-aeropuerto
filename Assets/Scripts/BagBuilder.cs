using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// EQUIPAJE 3D (se construye por codigo con piezas)
// 0 = maleta de cabina con ruedas, 1 = mochila, 2 = bolsa de deporte, 3 = maletin
// El objeto que devuelve tiene el origen en el CENTRO del bulto.
// =====================================================================
public static class BagBuilder
{
    public const int Variants = 4;
    public static readonly string[] Names = { "MALETA", "MOCHILA", "BOLSA DE DEPORTE", "MALETÍN" };

    // Tamano de cada bulto de pie (ancho x alto x fondo, en metros)
    public static Vector3 Size(int v)
    {
        switch (v)
        {
            case 0: return new Vector3(0.38f, 0.54f, 0.23f);
            case 1: return new Vector3(0.32f, 0.44f, 0.2f);
            case 2: return new Vector3(0.56f, 0.28f, 0.28f);
            default: return new Vector3(0.42f, 0.3f, 0.1f);
        }
    }

    const string Handle = "Asa telescopica";

    // Saca o mete el asa telescopica de la maleta con ruedas
    public static void SetHandle(Transform bag, bool extended)
    {
        if (bag == null) return;
        foreach (Transform c in bag)
            if (c.name == Handle) c.gameObject.SetActive(extended);
    }

    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    static Material Mat(Color c, float smooth, float metal = 0f)
    {
        string key = ColorUtility.ToHtmlStringRGB(c) + smooth + metal;
        if (cache.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        cache[key] = m;
        return m;
    }

    public static GameObject Build(int v, Color color)
    {
        var root = new GameObject(Names[v % Variants]);
        var dark = Mat(new Color(0.05f, 0.05f, 0.06f), 0.4f);
        var alu = Mat(new Color(0.75f, 0.77f, 0.8f), 0.85f, 1f);
        var shade = Mat(color * 0.7f, 0.45f);
        var tagColor = Color.HSVToRGB(Random.value, 0.7f, 0.95f);
        switch (v % Variants)
        {
            case 0:   // Maleta rigida con estrias, ruedas, asa telescopica y etiqueta
            {
                var body = Mat(color, 0.62f);
                Box(root, new Vector3(0f, 0f, 0f), new Vector3(0.38f, 0.54f, 0.23f), body);
                for (int i = -1; i <= 1; i++)
                {
                    Box(root, new Vector3(i * 0.1f, 0f, 0.118f), new Vector3(0.03f, 0.46f, 0.01f), shade);   // estrias delante
                    Box(root, new Vector3(i * 0.1f, 0f, -0.118f), new Vector3(0.03f, 0.46f, 0.01f), shade);  // y detras
                }
                Box(root, new Vector3(0f, 0f, 0f), new Vector3(0.39f, 0.55f, 0.012f), dark);              // cremallera
                Box(root, new Vector3(0f, 0.28f, 0f), new Vector3(0.14f, 0.025f, 0.035f), dark);         // asa de arriba
                foreach (float x in new[] { -0.15f, 0.15f })
                {
                    Rod(root, new Vector3(x, 0.47f, -0.09f), 0.012f, 0.42f, alu).name = Handle;         // barras del asa
                    foreach (float z in new[] { -0.08f, 0.08f })
                        Rod(root, new Vector3(x, -0.29f, z), 0.025f, 0.03f, dark, Quaternion.Euler(0f, 0f, 90f));   // ruedas
                }
                Box(root, new Vector3(0f, 0.68f, -0.09f), new Vector3(0.34f, 0.03f, 0.03f), dark).name = Handle;   // agarre
                Box(root, new Vector3(0.12f, 0.2f, 0.13f), new Vector3(0.06f, 0.09f, 0.004f), Mat(tagColor, 0.3f));   // etiqueta
                break;
            }
            case 1:   // Mochila con bolsillo, cremalleras y correas
            {
                var body = Mat(color, 0.25f);
                Box(root, new Vector3(0f, -0.04f, 0f), new Vector3(0.32f, 0.36f, 0.2f), body);
                var top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Prep(top, root, new Vector3(0f, 0.14f, 0f), new Vector3(0.32f, 0.16f, 0.2f), body);
                Box(root, new Vector3(0f, -0.08f, 0.11f), new Vector3(0.24f, 0.18f, 0.05f), shade);      // bolsillo
                Box(root, new Vector3(0f, 0.01f, 0.137f), new Vector3(0.2f, 0.008f, 0.005f), dark);      // cremallera
                Box(root, new Vector3(0f, 0.16f, 0.06f), new Vector3(0.22f, 0.008f, 0.08f), dark);
                foreach (float x in new[] { -0.09f, 0.09f })
                    Box(root, new Vector3(x, 0f, -0.11f), new Vector3(0.05f, 0.34f, 0.025f), dark);     // correas
                Box(root, new Vector3(0f, 0.24f, -0.04f), new Vector3(0.06f, 0.02f, 0.02f), dark);       // asa
                Box(root, new Vector3(0.17f, -0.1f, 0f), new Vector3(0.03f, 0.14f, 0.1f), Mat(tagColor, 0.3f)); // bolsillo lateral
                break;
            }
            case 2:   // Bolsa de deporte (cilindro tumbado) con asas y franja
            {
                var body = Mat(color, 0.35f);
                Rod(root, Vector3.zero, 0.14f, 0.52f, body, Quaternion.Euler(0f, 0f, 90f));
                foreach (float x in new[] { -0.265f, 0.265f })
                    Rod(root, new Vector3(x, 0f, 0f), 0.135f, 0.02f, shade, Quaternion.Euler(0f, 0f, 90f));
                Box(root, new Vector3(0f, 0f, 0.141f), new Vector3(0.5f, 0.05f, 0.004f), Mat(tagColor, 0.4f));   // franja
                Box(root, new Vector3(0f, 0.141f, 0f), new Vector3(0.44f, 0.004f, 0.012f), dark);       // cremallera
                foreach (float x in new[] { -0.08f, 0.08f })
                {
                    Box(root, new Vector3(x, 0.2f, 0f), new Vector3(0.02f, 0.12f, 0.02f), dark);        // asas
                }
                Box(root, new Vector3(0f, 0.26f, 0f), new Vector3(0.18f, 0.025f, 0.025f), dark);
                break;
            }
            default:  // Maletin de piel con solapa y cierres
            {
                var body = Mat(color, 0.55f);
                Box(root, Vector3.zero, new Vector3(0.42f, 0.3f, 0.1f), body);
                Box(root, new Vector3(0f, 0.07f, 0.052f), new Vector3(0.41f, 0.15f, 0.006f), shade);    // solapa
                foreach (float x in new[] { -0.12f, 0.12f })
                    Box(root, new Vector3(x, 0.0f, 0.057f), new Vector3(0.04f, 0.03f, 0.008f), alu);    // cierres
                Box(root, new Vector3(0f, 0.19f, 0f), new Vector3(0.14f, 0.025f, 0.03f), shade);       // asa
                foreach (float x in new[] { -0.06f, 0.06f })
                    Box(root, new Vector3(x, 0.165f, 0f), new Vector3(0.02f, 0.04f, 0.02f), shade);
                break;
            }
        }
        return root;
    }

    static GameObject Box(GameObject parent, Vector3 pos, Vector3 size, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Prep(go, parent, pos, size, m);
        return go;
    }

    // Cilindro: radio y largo (por defecto vertical)
    static GameObject Rod(GameObject parent, Vector3 pos, float radius, float length, Material m, Quaternion? rot = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Prep(go, parent, pos, new Vector3(radius * 2f, length / 2f, radius * 2f), m);
        if (rot.HasValue) go.transform.localRotation = rot.Value;
        return go;
    }

    static void Prep(GameObject go, GameObject parent, Vector3 pos, Vector3 scale, Material m)
    {
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }
}
