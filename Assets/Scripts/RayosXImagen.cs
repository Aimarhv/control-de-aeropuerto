using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// IMAGEN DE RAYOS X (se calcula pixel a pixel, como un escaner de verdad)
// Cada objeto esta hecho de piezas de un material con un grosor.
// Los rayos atraviesan todo y se van "gastando":  luz = e^-(absorcion * grosor)
// Cada material absorbe distinto cada color, por eso salen los colores tipicos:
//   ORGANICO (ropa, papel, comida, drogas) -> naranja (muy denso: marron oscuro)
//   PLASTICO / mezcla                     -> verde
//   METAL                                 -> azul
//   METAL DENSO (armas, plomo)            -> casi negro
// Donde se solapan cosas la imagen se oscurece (igual que en la realidad).
// =====================================================================
public static class RayosXImagen
{
    public const int W = 940, H = 440;
    public enum Mat { Organico = 0, Plastico = 1, Metal = 2, Denso = 3 }

    // Absorcion de cada material para R, G y B
    static readonly Vector3[] Mu =
    {
        new Vector3(0.16f, 0.55f, 1.25f),   // organico -> naranja
        new Vector3(0.95f, 0.30f, 0.85f),   // plastico -> verde
        new Vector3(1.45f, 0.95f, 0.30f),   // metal -> azul
        new Vector3(3.2f, 3.0f, 2.8f),      // denso -> negro
    };

    // ---------- Piezas ----------
    internal enum Kind { Box, Disc, Rod, Ring }
    internal class Prim
    {
        public Kind kind; public Mat mat; public float thick, fill = 1f, edge;
        public Vector2 c, a, b; public float w, h, r, ang, a0 = -999f, a1 = 999f;
    }

    // Un objeto de la maleta (para dibujarlo y para poder tocarlo)
    public class Item
    {
        public string kind;
        public Vector2 center, size;   // en pixeles de la imagen
        public float angle;            // grados (sentido horario en pantalla)
        internal readonly List<Prim> prims = new List<Prim>();
    }

    // El resultado: capas de grosor por material (para cambiar de filtro sin recalcular)
    public class Scan
    {
        public readonly float[][] layers = { new float[W * H], new float[W * H], new float[W * H], new float[W * H] };
        public readonly List<Item> items = new List<Item>();
        public int seed;
    }

    // ================= Montar el escaneo de una maleta =================
    public static Scan Build(int bagVariant, List<string> contents, int seed)
    {
        var scan = new Scan { seed = seed };
        var r = new System.Random(seed);

        // Carcasa del bulto (no se puede tocar)
        var shell = new Item { kind = "bulto", center = new Vector2(470, 215) };
        Shell(shell, bagVariant);
        Raster(scan, shell);

        // Huecos para las cosas (se desordenan y se mueven un poco)
        Vector2[] slots = { new Vector2(230, 150), new Vector2(470, 140), new Vector2(712, 150), new Vector2(232, 290), new Vector2(470, 286), new Vector2(712, 292) };
        var order = new List<int> { 0, 1, 2, 3, 4, 5 };
        for (int i = 0; i < order.Count; i++) { int k = r.Next(order.Count); (order[i], order[k]) = (order[k], order[i]); }
        int slot = 0;
        foreach (var kind in contents)
        {
            var it = new Item { kind = kind };
            if (kind == "doble fondo")
            {
                // Va pegado al fondo del bulto, debajo de todo
                it.center = new Vector2(470, 352);
                it.angle = 0f;
            }
            else
            {
                if (slot >= slots.Length) continue;
                it.center = slots[order[slot++]] + new Vector2(r.Next(-26, 27), r.Next(-18, 19));
                it.angle = r.Next(-32, 33);
            }
            Define(it, r);
            Raster(scan, it);
            scan.items.Add(it);
        }
        return scan;
    }

    // ================= Pasar las capas a colores segun el filtro =================
    // filtro: 0 = color, 1 = solo metal, 2 = solo organico, 3 = blanco y negro
    public static void Paint(Scan s, int filter, Texture2D tex)
    {
        Vector4 wgt = filter == 1 ? new Vector4(0.05f, 0.05f, 1f, 1f)
                    : filter == 2 ? new Vector4(1f, 0.06f, 0.06f, 0.06f)
                    : new Vector4(1f, 1f, 1f, 1f);
        var px = new Color32[W * H];
        var r = new System.Random(s.seed * 31 + filter);
        var band = new float[H];
        for (int y = 0; y < H; y++) band[y] = 1f + (float)(r.NextDouble() - 0.5) * 0.018f;   // rayas del sensor
        for (int y = 0; y < H; y++)
        {
            int dst = (H - 1 - y) * W;   // la textura va de abajo arriba
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                const float C = 1.3f;   // contraste: un poco mas de "grosor" para que todo se vea mas marcado
                float o = s.layers[0][i] * wgt.x * C, p = s.layers[1][i] * wgt.y * C, m = s.layers[2][i] * wgt.z * C, d = s.layers[3][i] * wgt.w * C;
                float ar = o * Mu[0].x + p * Mu[1].x + m * Mu[2].x + d * Mu[3].x;
                float ag = o * Mu[0].y + p * Mu[1].y + m * Mu[2].y + d * Mu[3].y;
                float ab = o * Mu[0].z + p * Mu[1].z + m * Mu[2].z + d * Mu[3].z;
                float cr, cg, cb;
                if (filter == 3)
                {
                    float g = Mathf.Exp(-(ar + ag + ab) * 0.38f);
                    cr = cg = cb = g;
                }
                else
                {
                    cr = Mathf.Exp(-ar); cg = Mathf.Exp(-ag); cb = Mathf.Exp(-ab);
                }
                // Grano (mas en las zonas oscuras, como en los escaneres reales)
                float n = ((Hash(x, y, s.seed + filter) - 0.5f) * 0.05f) * (0.4f + 0.6f * (1f - cg));
                float k = band[y];
                px[dst + x] = new Color32(B((cr * 0.985f + n) * k), B((cg * 0.99f + n) * k), B((cb + n) * k), 255);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false);
    }

    static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }

    // ================= Dibujar las piezas en las capas =================
    static void Raster(Scan s, Item it)
    {
        float ca = Mathf.Cos(it.angle * Mathf.Deg2Rad), sa = Mathf.Sin(it.angle * Mathf.Deg2Rad);
        foreach (var p in it.prims)
        {
            // Pasar la pieza al sitio del objeto (girada)
            Vector2 Tr(Vector2 v) => it.center + new Vector2(v.x * ca - v.y * sa, v.x * sa + v.y * ca);
            Vector2 c = Tr(p.c), a = Tr(p.a), b = Tr(p.b);
            float ang = (p.ang + it.angle) * Mathf.Deg2Rad;
            float pc = Mathf.Cos(ang), ps = Mathf.Sin(ang);

            // Caja que lo contiene
            float ext;
            Vector2 lo, hi;
            if (p.kind == Kind.Rod)
            {
                ext = p.r + 1f;
                lo = Vector2.Min(a, b) - Vector2.one * ext; hi = Vector2.Max(a, b) + Vector2.one * ext;
            }
            else
            {
                ext = p.kind == Kind.Ring ? p.r + p.w : Mathf.Sqrt(p.w * p.w + p.h * p.h) * 0.5f + 1f;
                lo = c - Vector2.one * ext; hi = c + Vector2.one * ext;
            }
            int x0 = Mathf.Max(0, (int)lo.x), x1 = Mathf.Min(W - 1, (int)hi.x + 1);
            int y0 = Mathf.Max(0, (int)lo.y), y1 = Mathf.Min(H - 1, (int)hi.y + 1);
            var layer = s.layers[(int)p.mat];

            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float v = 0f;
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    switch (p.kind)
                    {
                        case Kind.Box:
                        case Kind.Disc:
                        {
                            Vector2 d = q - c;
                            var l = new Vector2(d.x * pc + d.y * ps, -d.x * ps + d.y * pc);   // al sistema de la pieza
                            float sd;
                            if (p.kind == Kind.Box)
                            {
                                float rr = Mathf.Min(p.r, Mathf.Min(p.w, p.h) * 0.5f);
                                var k = new Vector2(Mathf.Abs(l.x) - (p.w * 0.5f - rr), Mathf.Abs(l.y) - (p.h * 0.5f - rr));
                                sd = Vector2.Max(k, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(k.x, k.y), 0f) - rr;
                            }
                            else
                            {
                                float rx = p.w * 0.5f, ry = p.h * 0.5f;
                                sd = (new Vector2(l.x / rx, l.y / ry).magnitude - 1f) * Mathf.Min(rx, ry);
                            }
                            if (sd > 0.7f) continue;
                            float cov = Mathf.Clamp01(0.5f - sd);
                            v = cov * (p.fill + p.edge * Mathf.Exp(sd / 3f));   // bordes mas oscuros (paredes)
                            break;
                        }
                        case Kind.Rod:
                        {
                            Vector2 ab = b - a;
                            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
                            float dist = (q - (a + ab * t)).magnitude;
                            if (dist > p.r + 0.7f) continue;
                            float u = Mathf.Clamp01(dist / p.r);
                            v = Mathf.Max(Mathf.Sqrt(1f - u * u), 0.25f) * Mathf.Clamp01(p.r + 0.5f - dist);   // tubo: mas grueso en el centro
                            break;
                        }
                        case Kind.Ring:
                        {
                            Vector2 d = q - c;
                            if (p.a0 > -999f)
                            {
                                float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - it.angle;
                                deg = Mathf.Repeat(deg - p.a0, 360f);
                                if (deg > Mathf.Repeat(p.a1 - p.a0, 360f)) continue;
                            }
                            float dist = Mathf.Abs(d.magnitude - p.r);
                            float half = p.w * 0.5f;
                            if (dist > half + 0.7f) continue;
                            float u = Mathf.Clamp01(dist / half);
                            v = Mathf.Max(Mathf.Sqrt(1f - u * u), 0.25f) * Mathf.Clamp01(half + 0.5f - dist);
                            break;
                        }
                    }
                    layer[y * W + x] += v * p.thick;
                }
        }
    }

    // ================= Piezas (coordenadas locales del objeto, en pixeles) =================
    static void Box(Item it, float x, float y, float w, float h, float r, float ang, Mat m, float thick, float fill = 1f, float edge = 0f)
        => it.prims.Add(new Prim { kind = Kind.Box, c = new Vector2(x, y), w = w, h = h, r = r, ang = ang, mat = m, thick = thick, fill = fill, edge = edge });
    static void Disc(Item it, float x, float y, float rx, float ry, float ang, Mat m, float thick, float fill = 1f, float edge = 0f)
        => it.prims.Add(new Prim { kind = Kind.Disc, c = new Vector2(x, y), w = rx * 2f, h = ry * 2f, ang = ang, mat = m, thick = thick, fill = fill, edge = edge });
    static void Rod(Item it, float x1, float y1, float x2, float y2, float r, Mat m, float thick)
        => it.prims.Add(new Prim { kind = Kind.Rod, a = new Vector2(x1, y1), b = new Vector2(x2, y2), r = r, mat = m, thick = thick });
    static void Ring(Item it, float x, float y, float radius, float stroke, Mat m, float thick, float a0 = -999f, float a1 = 999f)
        => it.prims.Add(new Prim { kind = Kind.Ring, c = new Vector2(x, y), r = radius, w = stroke, mat = m, thick = thick, a0 = a0, a1 = a1 });
    static void Line(Item it, Vector2[] pts, float r, Mat m, float thick)
    {
        for (int i = 0; i + 1 < pts.Length; i++) Rod(it, pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, r, m, thick);
    }

    // Carcasa del bulto (centrada en 470,215)
    static void Shell(Item it, int v)
    {
        const Mat O = Mat.Organico, P = Mat.Plastico, M = Mat.Metal, D = Mat.Denso;
        switch (v)
        {
            case 0:   // maleta rigida: carcasa, barras del asa, ruedas y cremallera
                Box(it, 0, 0, 800, 330, 26, 0, P, 0.7f, 0.12f, 1.5f);
                Rod(it, -360, -140, 360, -140, 6, M, 1.0f);
                Rod(it, -360, -116, 360, -116, 6, M, 1.0f);
                foreach (var w in new[] { new Vector2(-378, -148), new Vector2(-378, 148), new Vector2(378, -148), new Vector2(378, 148) })
                { Disc(it, w.x, w.y, 20, 20, 0, P, 1.1f); Disc(it, w.x, w.y, 6, 6, 0, D, 0.7f); }
                Rod(it, -390, 0, 390, 0, 2.5f, M, 0.3f);
                Box(it, 0, -168, 140, 22, 8, 0, P, 0.9f);
                break;
            case 1:   // mochila: tela, cremalleras, bolsillo y correas
                Box(it, 0, 0, 760, 320, 90, 0, O, 0.6f, 0.12f, 1.3f);
                Rod(it, -300, -125, 300, -125, 2.5f, M, 0.5f);
                Box(it, 0, 45, 460, 150, 40, 0, O, 0.3f, 0.15f, 1.0f);
                Rod(it, -210, -20, 210, -20, 2f, M, 0.45f);
                Box(it, -110, 0, 40, 300, 12, 0, O, 0.35f);
                Box(it, 110, 0, 40, 300, 12, 0, O, 0.35f);
                Box(it, -110, 150, 50, 16, 4, 0, P, 1.0f);
                Box(it, 110, 150, 50, 16, 4, 0, P, 1.0f);
                break;
            case 2:   // bolsa de deporte: tela, cremallera larga, asas y anillas
                Box(it, 0, 0, 820, 300, 140, 0, O, 0.55f, 0.12f, 1.3f);
                Rod(it, -320, -125, 320, -125, 2.5f, M, 0.5f);
                Ring(it, 0, -150, 90, 12, O, 0.7f, 180f, 360f);
                Ring(it, -380, 0, 12, 4, M, 1.0f);
                Ring(it, 380, 0, 12, 4, M, 1.0f);
                break;
            default:  // maletin: piel, armazon metalico, cierres y asa
                Box(it, 0, 0, 760, 300, 18, 0, O, 0.75f, 0.2f, 1.6f);
                Rod(it, -370, -140, 370, -140, 4, M, 0.9f);
                Box(it, -140, -152, 40, 22, 4, 0, D, 0.6f);
                Box(it, 140, -152, 40, 22, 4, 0, D, 0.6f);
                Ring(it, 0, -158, 60, 14, O, 0.9f, 180f, 360f);
                break;
        }
    }

    // Cada cosa que puede ir en la maleta
    static void Define(Item it, System.Random r)
    {
        const Mat O = Mat.Organico, P = Mat.Plastico, M = Mat.Metal, D = Mat.Denso;
        switch (it.kind)
        {
            // ---------- Normales ----------
            case "ropa":
                it.size = new Vector2(210, 130);
                Box(it, 0, 0, 210, 130, 24, 0, O, 0.5f, 1f, 0.6f);
                Box(it, 0, -6, 180, 96, 18, 0, O, 0.35f);
                Box(it, -25, 12, 90, 60, 14, 15, O, 0.3f);
                for (int i = -1; i <= 1; i++) Disc(it, -60, i * 22, 4, 4, 0, P, 0.8f);
                break;
            case "vaqueros":
                it.size = new Vector2(190, 120);
                Box(it, 0, 0, 190, 120, 12, 0, O, 0.75f, 1f, 0.5f);
                Rod(it, -70, -50, 70, -50, 2.5f, M, 0.5f);
                Disc(it, 80, -48, 7, 7, 0, M, 1.3f);
                foreach (var p in new[] { new Vector2(-80, -35), new Vector2(60, -35), new Vector2(-80, 40), new Vector2(60, 40) }) Disc(it, p.x, p.y, 4, 4, 0, M, 1.1f);
                break;
            case "portatil":
                it.size = new Vector2(250, 170);
                Box(it, 0, 0, 250, 170, 10, 0, P, 0.5f, 0.6f, 1.2f);
                Box(it, 0, 45, 220, 44, 6, 0, M, 0.7f);
                Box(it, -40, -25, 110, 60, 4, 0, M, 0.45f);
                Box(it, -60, -28, 22, 22, 2, 0, D, 0.25f);
                Box(it, -18, -38, 26, 16, 2, 0, D, 0.22f);
                Ring(it, 70, -35, 24, 6, M, 0.6f);
                Box(it, -100, -82, 30, 8, 2, 0, M, 0.9f);
                Box(it, 100, -82, 30, 8, 2, 0, M, 0.9f);
                break;
            case "libro":
                it.size = new Vector2(120, 160);
                Box(it, 0, 0, 120, 160, 4, 0, O, 1.3f, 1f, 0.3f);
                Box(it, -57, 0, 8, 160, 2, 0, O, 0.6f);
                break;
            case "botella":   // pequena (menos de 100 ml): esta permitida
                it.size = new Vector2(40, 95);
                Box(it, 0, 0, 40, 95, 14, 0, P, 0.25f, 0.3f, 1.0f);
                Box(it, 0, 8, 32, 70, 10, 0, O, 0.9f);
                Box(it, 0, -48, 18, 14, 3, 0, P, 0.6f);
                break;
            case "movil":
                it.size = new Vector2(72, 145);
                Box(it, 0, 0, 72, 145, 12, 0, M, 0.55f, 1f, 0.6f);
                Box(it, 0, 10, 56, 80, 6, 0, M, 0.6f);
                Disc(it, -18, -55, 8, 8, 0, D, 0.4f);
                Box(it, 0, -30, 40, 20, 3, 0, D, 0.3f);
                break;
            case "zapatos":
                it.size = new Vector2(190, 150);
                foreach (float sx in new[] { -50f, 50f })
                {
                    Box(it, sx, 0, 70, 150, 32, 0, O, 0.75f, 1f, 0.8f);
                    Rod(it, sx, -10, sx, 50, 3, M, 0.8f);
                    for (int i = 0; i < 3; i++) { Disc(it, sx - 12, -45 + i * 14, 3, 3, 0, M, 0.8f); Disc(it, sx + 12, -45 + i * 14, 3, 3, 0, M, 0.8f); }
                }
                break;
            case "neceser":
                it.size = new Vector2(180, 110);
                Box(it, 0, 0, 180, 110, 26, 0, P, 0.2f, 0.3f, 1.0f);
                Box(it, -55, 10, 30, 70, 10, 0, O, 0.8f);
                Box(it, -15, 15, 26, 60, 10, 0, O, 0.7f);
                Box(it, 30, -15, 70, 12, 5, 0, P, 0.5f);
                Box(it, 60, 18, 12, 56, 3, 0, P, 0.4f);
                Box(it, 60, -14, 34, 10, 2, 0, M, 0.9f);
                Rod(it, -80, -50, 80, -50, 2, M, 0.3f);
                break;
            case "paraguas":   // varilla larga de metal... pero con varillas finas y mango curvo
                it.size = new Vector2(310, 70);
                Box(it, -10, 0, 220, 36, 14, 0, O, 0.25f);
                Rod(it, -140, 0, 120, 0, 4, M, 1.0f);
                foreach (float k in new[] { -12f, -6f, 6f, 12f }) Rod(it, -120, k, 100, k * 0.3f, 1.5f, M, 0.8f);
                Rod(it, 120, 0, 140, 0, 9, P, 0.8f);
                Ring(it, 140, 18, 18, 14, P, 0.8f, -90f, 90f);
                break;
            case "secador":    // tiene forma de pistola, pero es de plastico (verde) con un motor y una bobina
                it.size = new Vector2(200, 160);
                Rod(it, -70, -30, 50, -30, 30, P, 0.7f);
                Box(it, 70, -30, 40, 44, 8, 0, P, 0.6f);
                Rod(it, -10, -10, -25, 60, 16, P, 0.8f);
                Disc(it, -55, -30, 16, 16, 0, M, 1.4f);
                for (int i = 0; i < 5; i++) Ring(it, -25 + i * 14, -30, 13, 3, M, 0.6f);
                Line(it, new[] { new Vector2(-25, 60), new Vector2(-60, 72), new Vector2(-92, 58) }, 3, P, 0.5f);
                break;
            case "llaves":
                it.size = new Vector2(130, 90);
                Ring(it, -40, 0, 18, 5, M, 1.0f);
                foreach (float a in new[] { -25f, 0f, 25f })
                {
                    float rad = a * Mathf.Deg2Rad;
                    var dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    var st = new Vector2(-40, 0) + dir * 22f;
                    Disc(it, st.x + dir.x * 10, st.y + dir.y * 10, 11, 10, a, M, 1.0f);
                    Rod(it, st.x + dir.x * 18, st.y + dir.y * 18, st.x + dir.x * 70, st.y + dir.y * 70, 5.5f, M, 1.1f);
                }
                break;
            case "auriculares":
                it.size = new Vector2(180, 150);
                Ring(it, 0, 10, 70, 10, P, 0.6f, 180f, 360f);
                foreach (float sx in new[] { -70f, 70f }) { Disc(it, sx, 30, 24, 30, 0, P, 0.7f, 1f, 0.6f); Disc(it, sx, 30, 11, 11, 0, M, 1.3f); }
                break;
            case "camara":
                it.size = new Vector2(150, 100);
                Box(it, 0, 0, 150, 95, 14, 0, P, 0.55f, 0.8f, 0.8f);
                Ring(it, 10, 0, 32, 10, M, 0.8f);
                Disc(it, 10, 0, 22, 22, 0, P, 0.9f);
                Box(it, -50, 0, 24, 60, 3, 0, M, 0.9f);
                Box(it, 50, -35, 30, 12, 2, 0, M, 0.6f);
                break;
            case "cartera":
                it.size = new Vector2(120, 80);
                Box(it, 0, 0, 110, 70, 8, 0, O, 0.6f, 1f, 0.5f);
                for (int i = 0; i < 5; i++) Disc(it, -30 + r.Next(0, 60), -15 + r.Next(0, 30), 12, 12, 0, M, 1.0f);
                break;
            case "cargador":
                it.size = new Vector2(170, 90);
                Box(it, -45, 0, 50, 40, 6, 0, P, 0.7f);
                Box(it, -45, 0, 30, 24, 3, 0, M, 0.8f);
                Rod(it, -70, -8, -84, -8, 2, M, 1.0f);
                Rod(it, -70, 8, -84, 8, 2, M, 1.0f);
                var cable = new[] { new Vector2(-20, 0), new Vector2(15, -25), new Vector2(45, 12), new Vector2(78, -18) };
                Line(it, cable, 3.5f, P, 0.5f);
                Line(it, cable, 1.2f, M, 0.5f);
                break;

            // ---------- ARMAS ----------
            case "pistola":
                it.size = new Vector2(190, 130);
                Box(it, 0, -25, 175, 34, 4, 0, D, 0.8f, 1f, 0.6f);      // corredera
                Rod(it, -80, -25, 85, -25, 7, D, 0.6f);                 // canon
                Box(it, 55, 25, 48, 95, 8, 15, D, 0.7f);                // empunadura
                Box(it, 57, 30, 26, 80, 3, 15, D, 0.6f);                // cargador
                Ring(it, 22, 5, 16, 6, D, 0.8f, 0f, 180f);              // guardamonte
                Box(it, 22, 2, 6, 16, 2, 10, D, 0.5f);                  // gatillo
                break;
            case "cuchillo":
                it.size = new Vector2(240, 50);
                Box(it, -35, 0, 150, 26, 3, 0, M, 1.0f, 1f, 0.4f);      // hoja
                Box(it, -108, 3, 30, 16, 8, 20, M, 0.9f);               // punta
                Box(it, 30, 0, 8, 40, 2, 0, M, 1.2f);                   // guarda
                Box(it, 78, 0, 90, 32, 10, 0, P, 0.7f);                 // mango
                Box(it, 70, 0, 80, 10, 2, 0, M, 1.0f);                  // espiga
                Disc(it, 55, 0, 4, 4, 0, D, 0.6f); Disc(it, 95, 0, 4, 4, 0, D, 0.6f);
                break;
            case "municion":
                it.size = new Vector2(140, 100);
                Box(it, 0, 0, 130, 90, 4, 0, P, 0.3f, 0.15f, 1.2f);     // cajita
                foreach (float ry in new[] { -18f, 22f })
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -48 + i * 24;
                        Rod(it, x, ry - 10, x, ry + 16, 7, M, 1.3f);    // casquillo
                        Rod(it, x, ry - 22, x, ry - 10, 5.5f, D, 1.0f); // bala
                    }
                break;

            // ---------- SUSTANCIAS ILEGALES (organico muy denso: naranja oscuro / marron) ----------
            case "droga":      // paquete compacto envuelto en cinta
                it.size = new Vector2(175, 110);
                Box(it, 0, 0, 165, 100, 10, 0, O, 4.0f, 1f, 0.4f);   // muy denso: marron oscuro (que no se confunda con la ropa)
                Rod(it, -82, -25, 82, -25, 5, P, 0.4f);
                Rod(it, -82, 25, 82, 25, 5, P, 0.4f);
                Rod(it, -30, -50, -30, 50, 5, P, 0.4f);
                break;
            case "bolsitas":   // muchas bolsitas pequenas y densas juntas
                it.size = new Vector2(130, 90);
                for (int i = 0; i < 9; i++)
                {
                    float x = -48 + r.Next(0, 96), y = -30 + r.Next(0, 60);
                    Disc(it, x, y, 14, 10, r.Next(0, 180), O, 3.4f, 1f, 0.6f);
                    Disc(it, x + 12, y - 6, 3, 3, 0, P, 0.5f);
                }
                break;
            case "doble fondo":   // una plancha escondida en el fondo de la maleta
                it.size = new Vector2(690, 42);
                Box(it, 0, 0, 680, 36, 6, 0, O, 3.0f, 1f, 0.5f);
                Rod(it, -330, -18, 330, -18, 1.5f, M, 0.5f);
                break;
        }
    }
}
