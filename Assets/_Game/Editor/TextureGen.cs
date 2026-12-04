using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Genera texturas repetibles (color + mapa de normales) por código, sin assets externos.
// Cada patrón devuelve un color y una altura; la altura se convierte en relieve (normal map).
public static class TextureGen
{
    public const string Dir = "Assets/_Game/Textures";

    public struct Maps
    {
        public Texture2D albedo;
        public Texture2D normal;
    }

    // ----------------- Ruido repetible -----------------

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 144665;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    static int Wrap(int v, int p) => ((v % p) + p) % p;

    // Ruido de valor que se repite cada "period" celdas (para que la textura no tenga costuras).
    static float Noise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        float a = Hash(Wrap(x0, period), Wrap(y0, period), seed);
        float b = Hash(Wrap(x0 + 1, period), Wrap(y0, period), seed);
        float c = Hash(Wrap(x0, period), Wrap(y0 + 1, period), seed);
        float d = Hash(Wrap(x0 + 1, period), Wrap(y0 + 1, period), seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    // u, v en 0..1. Suma de octavas.
    static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        int p = basePeriod;
        for (int i = 0; i < octaves; i++)
        {
            sum += Noise(u * p, v * p, p, seed + i * 31) * amp;
            norm += amp;
            amp *= 0.5f;
            p *= 2;
        }
        return sum / norm;
    }

    // Voronoi repetible: devuelve (distancia al centro más cercano, distancia al borde aproximada, id de celda).
    static (float f1, float edge, float id) Voronoi(float u, float v, int cells, int seed)
    {
        float x = u * cells, y = v * cells;
        int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
        float f1 = 9f, f2 = 9f, id = 0f;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                int wx = Wrap(gx, cells), wy = Wrap(gy, cells);
                float px = gx + 0.15f + 0.7f * Hash(wx, wy, seed);
                float py = gy + 0.15f + 0.7f * Hash(wx, wy, seed + 7);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(px, py));
                if (d < f1) { f2 = f1; f1 = d; id = Hash(wx, wy, seed + 13); }
                else if (d < f2) f2 = d;
            }
        return (f1, f2 - f1, id);
    }

    // ----------------- Generación y guardado -----------------

    public static Maps Make(string name, int size, float normalStrength, Func<float, float, (Color color, float height)> pattern, bool force = false)
    {
        string albedoPath = $"{Dir}/{name}.png";
        string normalPath = $"{Dir}/{name}_N.png";

        if (force || !File.Exists(albedoPath) || !File.Exists(normalPath))
        {
            Directory.CreateDirectory(Dir);
            var colors = new Color[size * size];
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var (c, h) = pattern((x + 0.5f) / size, (y + 0.5f) / size);
                    c.a = 1f;
                    colors[y * size + x] = c;
                    heights[y * size + x] = h;
                }

            var normals = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float l = heights[y * size + Wrap(x - 1, size)];
                    float r = heights[y * size + Wrap(x + 1, size)];
                    float d = heights[Wrap(y - 1, size) * size + x];
                    float u = heights[Wrap(y + 1, size) * size + x];
                    var n = new Vector3((l - r) * normalStrength, (d - u) * normalStrength, 1f).normalized;
                    normals[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }

            Save(albedoPath, size, colors);
            Save(normalPath, size, normals);
            AssetDatabase.ImportAsset(albedoPath);
            AssetDatabase.ImportAsset(normalPath);
            var ni = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            ni.textureType = TextureImporterType.NormalMap;
            ni.SaveAndReimport();
            var ai = (TextureImporter)AssetImporter.GetAtPath(albedoPath);
            ai.anisoLevel = 4;
            ai.SaveAndReimport();
        }

        return new Maps
        {
            albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath),
            normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath)
        };
    }

    static void Save(string path, int size, Color[] pixels)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    static Color Gray(float g) => new Color(g, g, g);

    // ----------------- Patrones -----------------
    // Los "Gray" se tiñen con el color base del material (sirven para casas de distintos colores).

    // Tablas horizontales de fachada (1 repetición = 1.5 m, 6 tablas).
    public static Maps Siding() => Make("Fachada", 512, 6f, (u, v) =>
    {
        const int boards = 6;
        float b = v * boards;
        int row = Mathf.FloorToInt(b);
        float f = b - row;                                    // 0 abajo, 1 arriba de la tabla
        float grain = Fbm(u * 0.25f + Hash(row, 0, 3), v * 4f, 8, 4, 11 + row);
        float lap = Mathf.SmoothStep(0f, 0.12f, f);           // sombra del traslape
        float h = lap * (0.6f + f * 0.4f) + grain * 0.08f;
        float g = 0.78f + 0.18f * lap + (grain - 0.5f) * 0.12f + (Hash(row, 1, 5) - 0.5f) * 0.06f;
        return (Gray(g), h);
    });

    // Duela de madera para pisos (1 repetición = 2 m).
    public static Maps Planks() => Make("Duela", 512, 5f, (u, v) =>
    {
        const int rows = 8;
        float b = v * rows;
        int row = Mathf.FloorToInt(b);
        float f = b - row;
        float offset = Hash(row, 2, 9);
        float along = (u + offset) * 2f;
        int plank = Mathf.FloorToInt(along);
        float pf = along - plank;
        float seam = Mathf.Min(Mathf.SmoothStep(0f, 0.04f, f), Mathf.SmoothStep(0f, 0.04f, 1f - f));
        seam = Mathf.Min(seam, Mathf.SmoothStep(0f, 0.01f, pf), Mathf.SmoothStep(0f, 0.01f, 1f - pf));
        float grain = Fbm(u * 0.5f, v * 8f + row, 4, 5, 21);
        float rings = Mathf.Sin((grain * 6f + v * rows * 0.3f) * Mathf.PI * 2f) * 0.5f + 0.5f;
        float tone = Hash(row, plank, 4);
        var light = new Color(0.62f, 0.42f, 0.25f);
        var dark = new Color(0.36f, 0.22f, 0.12f);
        var c = Color.Lerp(dark, light, 0.35f + tone * 0.35f + rings * 0.2f) * (0.55f + 0.45f * seam);
        return (c, seam * 0.8f + grain * 0.1f);
    });

    // Tejas de techo escalonadas (1 repetición = 1.6 m, 8 hileras).
    public static Maps Shingles() => Make("Tejas", 512, 8f, (u, v) =>
    {
        const int rows = 8, perRow = 8;
        float b = (1f - v) * rows;
        int row = Mathf.FloorToInt(b);
        float f = b - row;
        float x = u * perRow + (row % 2) * 0.5f;
        int col = Mathf.FloorToInt(x);
        float fx = x - col - 0.5f;
        float round = 1f - fx * fx * 2.4f;                   // borde inferior redondeado
        float shape = Mathf.Clamp01((round - f) * 6f);
        float noise = Fbm(u, v, 16, 3, 41);
        float h = shape * (0.5f + f * 0.5f) + noise * 0.1f;
        float g = 0.55f + 0.35f * shape * (0.7f + f * 0.3f) + (Hash(col, row, 6) - 0.5f) * 0.15f + (noise - 0.5f) * 0.1f;
        return (Gray(g), h);
    });

    // Ladrillo rojo (1 repetición = 1 m).
    public static Maps Brick() => Make("Ladrillo", 512, 7f, (u, v) =>
    {
        const int rows = 12, perRow = 4;
        float b = v * rows;
        int row = Mathf.FloorToInt(b);
        float fy = b - row;
        float x = u * perRow + (row % 2) * 0.5f;
        int col = Mathf.FloorToInt(x);
        float fx = x - col;
        float mortar = Mathf.Min(Mathf.SmoothStep(0f, 0.08f, fy), Mathf.SmoothStep(0f, 0.08f, 1f - fy),
                                 Mathf.SmoothStep(0f, 0.03f, fx), Mathf.SmoothStep(0f, 0.03f, 1f - fx));
        float noise = Fbm(u, v, 16, 4, 51);
        var brick = Color.Lerp(new Color(0.45f, 0.14f, 0.1f), new Color(0.72f, 0.3f, 0.2f), Hash(col, row, 8) * 0.7f + noise * 0.3f);
        var mortarColor = new Color(0.78f, 0.76f, 0.72f) * (0.85f + noise * 0.2f);
        return (Color.Lerp(mortarColor, brick, mortar), mortar * 0.7f + noise * 0.15f);
    });

    // Piedra irregular gris (1 repetición = 2 m).
    public static Maps Stone() => Make("Piedra", 512, 7f, (u, v) =>
    {
        var (f1, edge, id) = Voronoi(u, v, 7, 61);
        float noise = Fbm(u, v, 8, 5, 62);
        float joint = Mathf.SmoothStep(0.02f, 0.12f, edge);
        float bulge = Mathf.Clamp01(1f - f1 * 0.9f);
        float g = (0.42f + id * 0.25f + (noise - 0.5f) * 0.25f) * (0.45f + 0.55f * joint);
        return (new Color(g, g * 0.98f, g * 0.95f), joint * (0.5f + bulge * 0.5f) + noise * 0.2f);
    });

    // Nieve con relieve suave y brillitos (1 repetición = 4 m).
    public static Maps Snow() => Make("NieveTex", 512, 3f, (u, v) =>
    {
        float n = Fbm(u, v, 4, 6, 71);
        float sparkle = Hash(Mathf.FloorToInt(u * 512), Mathf.FloorToInt(v * 512), 72) > 0.997f ? 0.25f : 0f;
        float g = 0.86f + (n - 0.5f) * 0.18f + sparkle;
        return (new Color(g * 0.94f, g * 0.97f, Mathf.Min(1f, g * 1.04f)), n);
    });

    // Adoquín con nieve entre las piedras, para la calle (1 repetición = 3 m).
    public static Maps Cobble() => Make("Adoquin", 512, 6f, (u, v) =>
    {
        var (f1, edge, id) = Voronoi(u, v, 10, 81);
        float noise = Fbm(u, v, 8, 4, 82);
        float joint = Mathf.SmoothStep(0.03f, 0.15f, edge);
        var stone = Color.Lerp(new Color(0.28f, 0.3f, 0.36f), new Color(0.45f, 0.46f, 0.52f), id * 0.7f + noise * 0.3f);
        var snow = new Color(0.85f, 0.88f, 0.95f);
        return (Color.Lerp(snow, stone, joint), joint * (1f - f1 * 0.5f) + noise * 0.1f);
    });

    // Pelaje (para Gruñón): mechones finos en escala de grises.
    public static Maps Fur() => Make("Pelaje", 512, 4f, (u, v) =>
    {
        float strands = Fbm(u * 1f, v * 0.15f, 64, 3, 91);
        float clumps = Fbm(u, v, 6, 3, 92);
        float g = 0.65f + (strands - 0.5f) * 0.5f + (clumps - 0.5f) * 0.3f;
        return (Gray(Mathf.Clamp01(g)), strands * 0.7f + clumps * 0.3f);
    });

    // Tejido de punto (bufandas, gorros, pijamas): puntos en "V".
    public static Maps Knit() => Make("Tejido", 256, 5f, (u, v) =>
    {
        const int cols = 16, rows = 24;
        float x = u * cols, y = v * rows;
        float fx = x - Mathf.Floor(x), fy = y - Mathf.Floor(y);
        float side = fx < 0.5f ? fx * 2f : (1f - fx) * 2f;      // forma de V
        float stitch = Mathf.Sin(Mathf.Clamp01(fy + side * 0.5f) * Mathf.PI);
        float noise = Fbm(u, v, 8, 3, 101);
        float g = 0.7f + stitch * 0.25f + (noise - 0.5f) * 0.1f;
        return (Gray(g), stitch);
    });
}
