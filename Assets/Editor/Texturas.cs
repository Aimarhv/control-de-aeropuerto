using System.IO;
using UnityEngine;
using UnityEditor;

// =====================================================================
// TEXTURAS PROCEDURALES (se generan por codigo, no hace falta descargar nada)
// Se guardan como PNG en Assets/Texturas. Si ya existen no se vuelven a crear.
// Todas se repiten sin costuras (ruido "tileable").
// =====================================================================
public static class Texturas
{
    const string Dir = "Assets/Texturas";
    const string V = "_v1";   // subir si cambia el dibujo de alguna textura

    // ---------- Suelo de terrazo pulido: 4x4 baldosas, juntas finas, chinitas ----------
    public static void Terrazo(out Texture2D albedo, out Texture2D normal)
    {
        const int S = 1024, T = 4;
        Make("SueloTerrazo", S, (x, y, u, v) =>
        {
            float fu = Frac(u * T), fv = Frac(v * T);
            int tx = (int)(u * T), ty = (int)(v * T);
            float edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            bool grout = edge < 0.0045f;
            float tone = Hash(tx, ty, 7) * 0.05f - 0.025f;
            Color c = new Color(0.80f, 0.79f, 0.76f) * (1f + tone);
            float fine = Fbm(u, v, 32, 3, 1) * 0.06f - 0.03f;
            c *= 1f + fine;
            // chinitas del terrazo
            float chip = Noise(u * 256f, v * 256f, 256, 3);
            if (chip > 0.80f) c = Color.Lerp(c, new Color(0.38f, 0.37f, 0.36f), 0.85f);
            else if (chip < 0.14f) c = Color.Lerp(c, new Color(0.95f, 0.94f, 0.92f), 0.8f);
            else if (Hash(x, y, 11) > 0.992f) c = Color.Lerp(c, new Color(0.55f, 0.45f, 0.38f), 0.7f);
            float h = 1f;
            if (grout) { c = new Color(0.5f, 0.5f, 0.49f); h = 0f; }
            // brillo (alfa): pulido, con huellas suaves; las juntas no brillan
            float smudge = Fbm(u, v, 8, 3, 5);
            c.a = grout ? 0.25f : Mathf.Lerp(0.95f, 0.72f, smudge);
            return (c, h);
        }, 3f, out albedo, out normal);
    }

    // ---------- Paneles de pared (2 columnas por textura), aluminio claro ----------
    public static void Paneles(out Texture2D albedo, out Texture2D normal)
    {
        const int S = 1024;
        Make("ParedPaneles", S, (x, y, u, v) =>
        {
            float fu = Frac(u * 2f);
            float seamU = Mathf.Min(fu, 1f - fu), seamV = Mathf.Min(v, 1f - v);
            bool seam = seamU < 0.004f || seamV < 0.003f;
            float brushed = Noise(u * 4f, v * 256f, 4, 256, 9) * 0.03f;
            float tone = Hash((int)(u * 2f), 0, 3) * 0.03f;
            Color c = new Color(0.86f, 0.87f, 0.88f) * (0.97f + brushed + tone);
            float h = 1f;
            if (seam) { c = new Color(0.32f, 0.33f, 0.35f); h = 0f; }
            c.a = seam ? 0.1f : 0.55f;
            return (c, h);
        }, 4f, out albedo, out normal);
    }

    // ---------- Techo de lamas (8 lamas por textura) ----------
    public static void Lamas(out Texture2D albedo, out Texture2D normal)
    {
        const int S = 512;
        Make("TechoLamas", S, (x, y, u, v) =>
        {
            float f = Frac(u * 8f);
            bool gap = f < 0.14f;
            float round = Mathf.Sin(Mathf.InverseLerp(0.14f, 1f, f) * Mathf.PI);
            Color c = gap ? new Color(0.12f, 0.12f, 0.13f) : new Color(0.9f, 0.89f, 0.86f) * (0.9f + 0.1f * round);
            c.a = gap ? 0f : 0.35f;
            return (c, gap ? 0f : 0.6f + 0.4f * round);
        }, 4f, out albedo, out normal);
    }

    // ---------- Hormigon de la pista (losas de 5 m, manchas) ----------
    public static void Hormigon(out Texture2D albedo, out Texture2D normal)
    {
        const int S = 1024;
        Make("PistaHormigon", S, (x, y, u, v) =>
        {
            float fu = Frac(u * 2f), fv = Frac(v * 2f);
            bool joint = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv)) < 0.002f;
            float n = Fbm(u, v, 8, 5, 21);
            float stain = Fbm(u, v, 4, 3, 33);
            Color c = new Color(0.56f, 0.56f, 0.55f) * (0.85f + n * 0.3f);
            c = Color.Lerp(c, new Color(0.3f, 0.3f, 0.3f), Mathf.Clamp01((stain - 0.55f) * 2.5f));
            if (Hash(x, y, 4) > 0.97f) c *= 0.85f;
            if (joint) c *= 0.45f;
            c.a = 0.15f + n * 0.1f;
            return (c, joint ? 0f : 0.8f + n * 0.2f);
        }, 2f, out albedo, out normal);
    }

    // ---------- Degradado del cielo (blanco abajo, gris arriba: el color lo pone DiaNoche) ----------
    public static Texture2D Cielo()
    {
        return Simple("CieloDegradado", 16, 256, (u, v) =>
        {
            float t = Mathf.Pow(Mathf.Clamp01((v - 0.12f) / 0.88f), 0.6f);
            float g = Mathf.Lerp(1.15f, 0.45f, t) / 1.15f;
            return new Color(g, g, g, 1f);
        });
    }

    // ---------- Resplandor del horizonte (blanco, se desvanece hacia arriba) ----------
    public static Texture2D Horizonte()
    {
        return Simple("HorizonteBrillo", 16, 256, (u, v) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Abs(v - 0.22f) / 0.55f);
            return new Color(1f, 1f, 1f, a * a);
        });
    }

    // ======================= Motor =======================
    delegate (Color, float) Pixel(int x, int y, float u, float v);

    static void Make(string name, int S, Pixel fn, float bump, out Texture2D albedo, out Texture2D normal)
    {
        string aPath = Dir + "/" + name + V + ".png", nPath = Dir + "/" + name + V + "_N.png";
        if (!File.Exists(aPath) || !File.Exists(nPath))
        {
            Directory.CreateDirectory(Dir);
            var col = new Color[S * S];
            var h = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    var (c, hh) = fn(x, y, (x + 0.5f) / S, (y + 0.5f) / S);
                    col[y * S + x] = c;
                    h[y * S + x] = hh;
                }
            // Mapa de normales a partir de la altura (con vuelta en los bordes)
            var nor = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = h[y * S + (x + 1) % S] - h[y * S + (x - 1 + S) % S];
                    float dy = h[((y + 1) % S) * S + x] - h[((y - 1 + S) % S) * S + x];
                    var n = new Vector3(-dx * bump, -dy * bump, 1f).normalized;
                    nor[y * S + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            Save(aPath, S, S, col);
            Save(nPath, S, S, nor);
            AssetDatabase.ImportAsset(aPath);
            AssetDatabase.ImportAsset(nPath);
        }
        Setup(aPath, false, true);
        Setup(nPath, true, true);
        albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(aPath);
        normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nPath);
    }

    static Texture2D Simple(string name, int w, int hgt, System.Func<float, float, Color> fn)
    {
        string path = Dir + "/" + name + V + ".png";
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(Dir);
            var col = new Color[w * hgt];
            for (int y = 0; y < hgt; y++)
                for (int x = 0; x < w; x++)
                    col[y * w + x] = fn((x + 0.5f) / w, (y + 0.5f) / hgt);
            Save(path, w, hgt, col);
            AssetDatabase.ImportAsset(path);
        }
        Setup(path, false, false);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void Save(string path, int w, int h, Color[] c)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        t.SetPixels(c);
        t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
    }

    // Ajustes de importacion: repetir, filtro anisotropico, normal map, etc.
    static void Setup(string path, bool isNormal, bool repeat)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        bool changed = false;
        var type = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        if (imp.textureType != type) { imp.textureType = type; changed = true; }
        if (imp.wrapMode != wrap) { imp.wrapMode = wrap; changed = true; }
        if (imp.anisoLevel != 8) { imp.anisoLevel = 8; changed = true; }
        if (imp.filterMode != FilterMode.Trilinear) { imp.filterMode = FilterMode.Trilinear; changed = true; }
        if (changed) imp.SaveAndReimport();
    }

    // ---------- Ruido que se repite (periodo en celdas) ----------
    static float Frac(float x) => x - Mathf.Floor(x);

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215f;
        }
    }

    // Ruido de valor en coordenadas de celda, con vuelta cada "period" celdas
    static float Noise(float x, float y, int period, int seed) => Noise(x, y, period, period, seed);

    static float Noise(float x, float y, int px, int py, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int X0 = ((x0 % px) + px) % px, Y0 = ((y0 % py) + py) % py;
        int X1 = (X0 + 1) % px, Y1 = (Y0 + 1) % py;
        float a = Hash(X0, Y0, seed), b = Hash(X1, Y0, seed), c = Hash(X0, Y1, seed), d = Hash(X1, Y1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    // Varias capas de ruido (u,v en 0..1)
    static float Fbm(float u, float v, int baseCells, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        int cells = baseCells;
        for (int i = 0; i < octaves; i++)
        {
            sum += Noise(u * cells, v * cells, cells, seed + i * 17) * amp;
            norm += amp;
            amp *= 0.5f;
            cells *= 2;
        }
        return sum / norm;
    }
}
