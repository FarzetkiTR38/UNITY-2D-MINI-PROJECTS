namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Shapes revision 4 raster: samples a silhouette straight into cells at a medium resolution (no 2x2 tiles),
    /// with 3x3 supersampled majority colour per cell and removal of isolated specks, so features stay readable.
    /// </summary>
    public static class ShapesRevision4Raster
    {
        /// <summary>Samples one silhouette into a cropped colour grid whose long side is <paramref name="longSide"/> cells.</summary>
        public static Color[,] Build(int index, int longSide)
        {
            const int probe = 192;
            float minX = 1f, minY = 1f, maxX = -1f, maxY = -1f;
            for (int y = 0; y <= probe; y++) for (int x = 0; x <= probe; x++)
            {
                float u = x * 2f / probe - 1f, v = y * 2f / probe - 1f;
                if (DenseShapeLibrary.Sample(index, u, v).a <= .5f) continue;
                minX = Mathf.Min(minX, u); maxX = Mathf.Max(maxX, u); minY = Mathf.Min(minY, v); maxY = Mathf.Max(maxY, v);
            }
            if (minX > maxX) throw new InvalidOperationException("Empty shape reference " + index);
            float pitch = Mathf.Max(maxX - minX, maxY - minY) / longSide;
            int w = Mathf.CeilToInt((maxX - minX) / pitch) + 1, h = Mathf.CeilToInt((maxY - minY) / pitch) + 1;
            float cx = (minX + maxX) * .5f, cy = (minY + maxY) * .5f;
            var cells = new Color[w, h];
            var votes = new Dictionary<Color32, int>();
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                votes.Clear(); int empty = 0;
                for (int sy = 0; sy < 3; sy++) for (int sx = 0; sx < 3; sx++)
                {
                    var c = DenseShapeLibrary.Sample(index, cx + (x + (sx + .5f) / 3f - w * .5f) * pitch, cy + (y + (sy + .5f) / 3f - h * .5f) * pitch);
                    if (c.a <= .5f) { empty++; continue; }
                    Color32 key = c; votes.TryGetValue(key, out int n); votes[key] = n + 1;
                }
                if (empty >= 5) { cells[x, y] = Color.clear; continue; }
                Color32 best = default; int bestVotes = -1;
                foreach (var pair in votes) if (pair.Value > bestVotes) { best = pair.Key; bestVotes = pair.Value; }
                cells[x, y] = best;
            }
            Clean(cells);
            return Crop(cells);
        }

        /// <summary>Recolours single-cell colour specks to their dominant neighbour and drops filled cells with no filled neighbour.</summary>
        private static void Clean(Color[,] cells)
        {
            int w = cells.GetLength(0), h = cells.GetLength(1);
            for (int pass = 0; pass < 2; pass++)
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    if (cells[x, y].a <= .5f) continue;
                    int same = 0, filled = 0; Color32 dominant = default; int dominantCount = 0;
                    var counts = new Dictionary<Color32, int>();
                    foreach (var n in Neighbours(x, y))
                    {
                        if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || cells[n.x, n.y].a <= .5f) continue;
                        filled++;
                        if (ShapesBalancedSource.SameInk(cells[n.x, n.y], cells[x, y])) { same++; continue; }
                        Color32 key = cells[n.x, n.y]; counts.TryGetValue(key, out int c); counts[key] = ++c;
                        if (c > dominantCount) { dominant = key; dominantCount = c; }
                    }
                    if (filled == 0) cells[x, y] = Color.clear;
                    else if (same == 0) cells[x, y] = dominant;
                }
        }

        private static IEnumerable<Vector2Int> Neighbours(int x, int y)
        {
            yield return new Vector2Int(x + 1, y); yield return new Vector2Int(x - 1, y);
            yield return new Vector2Int(x, y + 1); yield return new Vector2Int(x, y - 1);
        }

        private static Color[,] Crop(Color[,] cells)
        {
            int w = cells.GetLength(0), h = cells.GetLength(1), left = w, right = -1, bottom = h, top = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (cells[x, y].a > .5f) { left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
            var result = new Color[right - left + 1, top - bottom + 1];
            for (int y = bottom; y <= top; y++) for (int x = left; x <= right; x++) result[x - left, y - bottom] = cells[x, y];
            return result;
        }
    }
}
