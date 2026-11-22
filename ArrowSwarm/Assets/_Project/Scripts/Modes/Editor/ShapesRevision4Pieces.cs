namespace ArrowSwarm.Modes.Editor
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Shapes revision 4 layout: every colour region is filled with tidy parallel straight runs (rows for wide regions,
    /// columns for tall ones; small features run across their surroundings so they stand out). A lone leftover cell
    /// bends onto the tail of a neighbouring run, so heads always keep a straight neck.
    /// </summary>
    public static class ShapesRevision4Pieces
    {
        /// <summary>One future arrow: ordered cells along its axis and, for a bent tail, which end must hold the head.</summary>
        public sealed class Piece
        {
            public readonly List<Vector2Int> Cells = new List<Vector2Int>();
            public Color Color;
            public bool Horizontal;
            public int Line;
            /// <summary>-1 free, 0 head at Cells[0], 1 head at the last cell.</summary>
            public int FixedHead = -1;
        }

        /// <summary>Splits the raster into runs of at most <paramref name="maxLength"/> cells; reports dropped lone cells.</summary>
        public static List<Piece> Build(Color[,] cells, int maxLength, out int dropped)
        {
            int w = cells.GetLength(0), h = cells.GetLength(1);
            var region = Label(cells, out var regionCells);
            var horizontal = new bool[regionCells.Count];
            for (int r = 0; r < regionCells.Count; r++) horizontal[r] = WideRegion(regionCells[r]);
            for (int r = 0; r < regionCells.Count; r++)
                if (regionCells[r].Count <= 10) horizontal[r] = !horizontal[DominantNeighbour(region, regionCells, r, w, h)];

            var pieces = new List<Piece>(); var singles = new List<Piece>();
            for (int r = 0; r < regionCells.Count; r++)
            {
                bool hor = horizontal[r]; int lines = hor ? h : w, length = hor ? w : h;
                for (int line = 0; line < lines; line++)
                {
                    int start = -1;
                    for (int i = 0; i <= length; i++)
                    {
                        bool inside = i < length && region[hor ? i : line, hor ? line : i] == r;
                        if (inside && start < 0) start = i;
                        if (inside || start < 0) continue;
                        Split(start, i - start, line, hor, maxLength, cells, pieces, singles);
                        start = -1;
                    }
                }
            }
            dropped = AttachSingles(pieces, singles);
            return pieces;
        }

        private static void Split(int start, int count, int line, bool hor, int maxLength, Color[,] cells, List<Piece> pieces, List<Piece> singles)
        {
            int parts = Mathf.CeilToInt(count / (float)maxLength), at = start;
            for (int p = 0; p < parts; p++)
            {
                int size = count / parts + (p < count % parts ? 1 : 0);
                var piece = new Piece { Horizontal = hor, Line = line };
                for (int i = 0; i < size; i++) piece.Cells.Add(hor ? new Vector2Int(at + i, line) : new Vector2Int(line, at + i));
                piece.Color = cells[piece.Cells[0].x, piece.Cells[0].y];
                (size >= 2 ? pieces : singles).Add(piece);
                at += size;
            }
        }

        /// <summary>Joins adjacent lone cells into pairs, else bends each onto a free run end of the same colour.</summary>
        private static int AttachSingles(List<Piece> pieces, List<Piece> singles)
        {
            var used = new bool[singles.Count]; int dropped = 0;
            for (int i = 0; i < singles.Count; i++)
            {
                if (used[i]) continue;
                var cell = singles[i].Cells[0];
                for (int j = i + 1; j < singles.Count && !used[i]; j++)
                {
                    var other = singles[j].Cells[0];
                    if (used[j] || (cell - other).sqrMagnitude != 1 || !ShapesBalancedSource.SameInk(singles[i].Color, singles[j].Color)) continue;
                    var pair = new Piece { Color = singles[i].Color, Horizontal = cell.y == other.y, Line = cell.y == other.y ? cell.y : cell.x };
                    bool ordered = cell.y == other.y ? cell.x < other.x : cell.y < other.y;
                    pair.Cells.Add(ordered ? cell : other); pair.Cells.Add(ordered ? other : cell);
                    pieces.Add(pair); used[i] = used[j] = true;
                }
                if (used[i]) continue;
                foreach (var piece in pieces)
                {
                    if (piece.FixedHead >= 0 || !ShapesBalancedSource.SameInk(piece.Color, singles[i].Color)) continue;
                    if ((piece.Cells[0] - cell).sqrMagnitude == 1 && piece.Cells.Count >= 2)
                    { piece.Cells.Insert(0, cell); piece.FixedHead = 1; used[i] = true; break; }
                    if ((piece.Cells[piece.Cells.Count - 1] - cell).sqrMagnitude == 1)
                    { piece.Cells.Add(cell); piece.FixedHead = 0; used[i] = true; break; }
                }
                if (!used[i]) dropped++;
            }
            return dropped;
        }

        private static bool WideRegion(List<Vector2Int> cells)
        {
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var c in cells) { minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x); minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y); }
            return maxX - minX >= maxY - minY;
        }

        private static int DominantNeighbour(int[,] region, List<List<Vector2Int>> regionCells, int r, int w, int h)
        {
            var counts = new Dictionary<int, int>(); int best = r, bestCount = 0;
            foreach (var c in regionCells[r])
                for (int d = 0; d < 4; d++)
                {
                    int x = c.x + (d == 0 ? 1 : d == 1 ? -1 : 0), y = c.y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (x < 0 || y < 0 || x >= w || y >= h || region[x, y] < 0 || region[x, y] == r) continue;
                    counts.TryGetValue(region[x, y], out int n); counts[region[x, y]] = ++n;
                    if (n > bestCount && regionCells[region[x, y]].Count > regionCells[r].Count) { best = region[x, y]; bestCount = n; }
                }
            return best;
        }

        private static int[,] Label(Color[,] cells, out List<List<Vector2Int>> regionCells)
        {
            int w = cells.GetLength(0), h = cells.GetLength(1);
            var region = new int[w, h]; regionCells = new List<List<Vector2Int>>();
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) region[x, y] = -1;
            var stack = new Stack<Vector2Int>();
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (cells[x, y].a <= .5f || region[x, y] >= 0) continue;
                int id = regionCells.Count; var list = new List<Vector2Int>(); regionCells.Add(list);
                region[x, y] = id; stack.Push(new Vector2Int(x, y));
                while (stack.Count > 0)
                {
                    var c = stack.Pop(); list.Add(c);
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = c.x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = c.y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || region[nx, ny] >= 0 || cells[nx, ny].a <= .5f) continue;
                        if (!ShapesBalancedSource.SameInk(cells[nx, ny], cells[x, y])) continue;
                        region[nx, ny] = id; stack.Push(new Vector2Int(nx, ny));
                    }
                }
            }
            return region;
        }
    }
}
