namespace ArrowSwarm.Modes.Editor
{
    using System.IO;
    using UnityEngine;

    /// <summary>Editor-only flat render of a Shapes level (strokes and heads) for fast batch review before publishing.</summary>
    public static class ShapesRevision4Preview
    {
        /// <summary>Writes a PNG with <paramref name="pixelsPerCell"/> per cell to <paramref name="path"/>.</summary>
        public static void Write(PuzzleLevel level, string path, int pixelsPerCell = 24)
        {
            int pad = pixelsPerCell, w = level.Width * pixelsPerCell + pad * 2, h = level.Height * pixelsPerCell + pad * 2;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var bg = new Color32(250, 248, 243, 255); var pixels = new Color32[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;
            float stroke = pixelsPerCell * .26f;
            foreach (var arrow in level.Arrows)
            {
                Color32 c = arrow.Color;
                for (int i = 0; i + 1 < arrow.Points.Count; i++) Segment(pixels, w, h, Center(arrow.Points[i], pixelsPerCell, pad), Center(arrow.Points[i + 1], pixelsPerCell, pad), stroke, c);
                Vector2 head = Center(arrow.Head, pixelsPerCell, pad), dir = arrow.Direction;
                Triangle(pixels, w, h, head + dir * pixelsPerCell * .45f, head - dir * pixelsPerCell * .15f, new Vector2(-dir.y, dir.x) * pixelsPerCell * .38f, c);
            }
            tex.SetPixels32(pixels); tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static Vector2 Center(Vector2Int p, int ppc, int pad) => new Vector2(pad + (p.x + .5f) * ppc, pad + (p.y + .5f) * ppc);

        private static void Segment(Color32[] px, int w, int h, Vector2 a, Vector2 b, float r, Color32 c)
        {
            int minX = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r), maxX = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r);
            int minY = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r), maxY = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r);
            Vector2 ab = b - a; float len2 = Mathf.Max(ab.sqrMagnitude, 1e-4f);
            for (int y = Mathf.Max(0, minY); y <= Mathf.Min(h - 1, maxY); y++)
                for (int x = Mathf.Max(0, minX); x <= Mathf.Min(w - 1, maxX); x++)
                {
                    Vector2 p = new Vector2(x + .5f, y + .5f); float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    if ((a + ab * t - p).sqrMagnitude <= r * r) px[y * w + x] = c;
                }
        }

        private static void Triangle(Color32[] px, int w, int h, Vector2 tip, Vector2 baseCenter, Vector2 halfWidth, Color32 c)
        {
            Vector2 b1 = baseCenter + halfWidth, b2 = baseCenter - halfWidth;
            int minX = Mathf.FloorToInt(Mathf.Min(tip.x, Mathf.Min(b1.x, b2.x))), maxX = Mathf.CeilToInt(Mathf.Max(tip.x, Mathf.Max(b1.x, b2.x)));
            int minY = Mathf.FloorToInt(Mathf.Min(tip.y, Mathf.Min(b1.y, b2.y))), maxY = Mathf.CeilToInt(Mathf.Max(tip.y, Mathf.Max(b1.y, b2.y)));
            for (int y = Mathf.Max(0, minY); y <= Mathf.Min(h - 1, maxY); y++)
                for (int x = Mathf.Max(0, minX); x <= Mathf.Min(w - 1, maxX); x++)
                {
                    Vector2 p = new Vector2(x + .5f, y + .5f);
                    float d1 = Cross(p, tip, b1), d2 = Cross(p, b1, b2), d3 = Cross(p, b2, tip);
                    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                    if (!(neg && pos)) px[y * w + x] = c;
                }
        }

        private static float Cross(Vector2 p, Vector2 a, Vector2 b) => (a.x - p.x) * (b.y - p.y) - (b.x - p.x) * (a.y - p.y);
    }
}
