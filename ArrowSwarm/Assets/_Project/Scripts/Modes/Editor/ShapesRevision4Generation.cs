namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Piece = ShapesRevision4Pieces.Piece;

    /// <summary>
    /// Shapes revision 4: medium-resolution silhouettes filled with tidy straight runs. Directions start from a
    /// per-line split (never two runs facing each other on one line), then stuck runs are flipped until the
    /// monotonic solver clears the board. Picks the candidate closest to the target arrow count.
    /// </summary>
    public static class ShapesRevision4Generation
    {
        public const int MinimumArrows = 40;
        public const int MaximumArrows = 85;
        /// <summary>Diagnostic for the last failed orientation.</summary>
        public static string LastFailure = "";
        private static readonly int[] MaxLengths = { 6, 8, 10, 12 };

        /// <summary>Creates one validated in-memory level (caller owns and destroys it).</summary>
        public static PuzzleLevel Create(int index, PuzzleLevel original, int longSide, out string report)
        {
            var cells = ShapesRevision4Raster.Build(index, longSide);
            int w = cells.GetLength(0), h = cells.GetLength(1);
            int filled = 0; foreach (var c in cells) if (c.a > .5f) filled++;
            int target = Mathf.Clamp(filled / 6, 48, 66);
            PuzzleLevel best = null; float bestScore = float.NegativeInfinity; report = "no candidate";
            foreach (int maxLength in MaxLengths)
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    var pieces = ShapesRevision4Pieces.Build(cells, maxLength, out int dropped);
                    if (pieces.Count < MinimumArrows || pieces.Count > MaximumArrows) continue;
                    var rng = new System.Random(7919 * (index + 1) + 104729 * attempt + maxLength);
                    var arrows = Orient(pieces, w, h, rng);
                    if (arrows == null) continue;
                    var level = ScriptableObject.CreateInstance<PuzzleLevel>();
                    level.Author(GameModeId.Shapes, original != null ? original.Title : DenseShapeLibrary.Name(index), w, h, arrows,
                        original != null ? original.WallColors : null, original != null ? original.TurnBudget : 0,
                        original != null ? original.SourceImage : null);
                    var solution = PuzzleSolver.Solve(level);
                    if (!solution.Solvable) { UnityEngine.Object.DestroyImmediate(level); continue; }
                    var metrics = ShapesDifficultyMetrics.Analyze(arrows, w, h);
                    float score = -Mathf.Abs(arrows.Count - target) * 2f - dropped * 4f + Mathf.Min(metrics.DependencyLayers, 8) * 1.5f
                        - Mathf.Max(0f, metrics.InitialLegalRatio - .35f) * 40f + (metrics.DirectionCount == 4 ? 4f : 0f);
                    if (score <= bestScore) { UnityEngine.Object.DestroyImmediate(level); continue; }
                    if (best != null) UnityEngine.Object.DestroyImmediate(best);
                    best = level; bestScore = score;
                    report = $"{w}x{h} cells {filled} arrows {arrows.Count} maxLen {maxLength} dropped {dropped} layers {metrics.DependencyLayers} legal {metrics.InitialLegalRatio:F2} dirs {metrics.DirectionCount}";
                }
            if (best == null) throw new InvalidOperationException(DenseShapeLibrary.Name(index) + ": no solvable revision 4 layout");
            return best;
        }

        /// <summary>Per-level targets for the revision 5 difficulty curve.</summary>
        public struct Tuning
        {
            public int MinArrows, MaxArrows, TargetArrows, LayerCap;
            public int[] MaxLengths;
            public float DesiredLegalRatio;
            public string Title;
        }

        /// <summary>Revision 5: same raster and layout, scored toward a per-level arrow count and opening difficulty.</summary>
        public static PuzzleLevel CreateTuned(int shapeIndex, Tuning tuning, int longSide, out string report)
        {
            var cells = ShapesRevision4Raster.Build(shapeIndex, longSide);
            int w = cells.GetLength(0), h = cells.GetLength(1);
            int filled = 0; foreach (var c in cells) if (c.a > .5f) filled++;
            PuzzleLevel best = null; float bestScore = float.NegativeInfinity; report = "no candidate";
            foreach (int maxLength in tuning.MaxLengths)
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    var pieces = ShapesRevision4Pieces.Build(cells, maxLength, out int dropped);
                    if (pieces.Count < tuning.MinArrows || pieces.Count > tuning.MaxArrows) continue;
                    var rng = new System.Random(7919 * (shapeIndex + 1) + 104729 * attempt + maxLength * 31 + longSide);
                    var arrows = Orient(pieces, w, h, rng);
                    if (arrows == null) continue;
                    var level = ScriptableObject.CreateInstance<PuzzleLevel>();
                    level.Author(GameModeId.Shapes, tuning.Title, w, h, arrows);
                    if (!PuzzleSolver.Solve(level).Solvable) { UnityEngine.Object.DestroyImmediate(level); continue; }
                    var metrics = ShapesDifficultyMetrics.Analyze(arrows, w, h);
                    float score = -Mathf.Abs(arrows.Count - tuning.TargetArrows) * 2f - dropped * 5f
                        + Mathf.Min(metrics.DependencyLayers, tuning.LayerCap) * 1.5f
                        - Mathf.Abs(metrics.InitialLegalRatio - tuning.DesiredLegalRatio) * 30f
                        + (tuning.TargetArrows >= 14 && metrics.DirectionCount == 4 ? 3f : 0f);
                    if (score <= bestScore) { UnityEngine.Object.DestroyImmediate(level); continue; }
                    if (best != null) UnityEngine.Object.DestroyImmediate(best);
                    best = level; bestScore = score;
                    report = $"{w}x{h} cells {filled} arrows {arrows.Count} (target {tuning.TargetArrows}) maxLen {maxLength} dropped {dropped} layers {metrics.DependencyLayers} legal {metrics.InitialLegalRatio:F2} dirs {metrics.DirectionCount}";
                }
            if (best == null) throw new InvalidOperationException(tuning.Title + ": no solvable layout at " + longSide);
            return best;
        }

        /// <summary>Assigns heads: split per line, then flip stuck runs until every run can leave the board.</summary>
        private static List<PuzzleArrowData> Orient(List<Piece> pieces, int w, int h, System.Random rng)
        {
            var sign = new int[pieces.Count];
            var lines = new Dictionary<int, List<int>>();
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                if (p.FixedHead >= 0) { sign[i] = p.FixedHead == 1 ? 1 : -1; continue; }
                int key = (p.Horizontal ? 1 : -1) * (p.Line + 1);
                if (!lines.TryGetValue(key, out var list)) lines[key] = list = new List<int>();
                list.Add(i);
            }
            foreach (var list in lines.Values)
            {
                list.Sort((a, b) => Axis(pieces[a]).CompareTo(Axis(pieces[b])));
                int split = rng.Next(list.Count + 1);
                for (int k = 0; k < list.Count; k++) sign[list[k]] = k < split ? -1 : 1;
            }
            for (int iteration = 0; iteration < 2000; iteration++)
            {
                var arrows = Build(pieces, sign);
                var stuck = Stuck(arrows, w, h, out var owner, out var removed);
                if (stuck.Count == 0) return arrows;
                // Prefer a stuck run whose reversed ray is already clear; otherwise unblock via a free blocker.
                var free = stuck;
                var ready = free.FindAll(i => { var pts = arrows[i].Points; var tail = pts[pts.Count - 1]; return RayClear(tail, tail - pts[pts.Count - 2], i, owner, removed, w, h); });
                int pick = -1;
                if (ready.Count > 0) pick = ready[rng.Next(ready.Count)];
                else if (free.Count > 0 && rng.Next(3) > 0) pick = free[rng.Next(free.Count)];
                else
                {
                    int s = stuck[rng.Next(stuck.Count)];
                    int blocker = FirstBlocker(arrows[s], owner, removed, w, h);
                    if (blocker >= 0) pick = blocker;
                    else if (free.Count > 0) pick = free[rng.Next(free.Count)];
                }
                if (pick < 0) { LastFailure = "stuck " + stuck.Count + " all fixed"; return null; }
                sign[pick] = -sign[pick];
                if (iteration == 1999) LastFailure = "stuck " + stuck.Count + " free " + free.Count + " ready " + ready.Count;
            }
            return null;
        }

        private static bool RayClear(Vector2Int from, Vector2Int dir, int self, int[,] owner, bool[] removed, int w, int h)
        {
            for (var p = from + dir; p.x >= 0 && p.y >= 0 && p.x < w && p.y < h; p += dir)
            { int o = owner[p.x, p.y]; if (o >= 0 && o != self && !removed[o]) return false; }
            return true;
        }

        private static int FirstBlocker(PuzzleArrowData arrow, int[,] owner, bool[] removed, int w, int h)
        {
            for (var p = arrow.Head + arrow.Direction; p.x >= 0 && p.y >= 0 && p.x < w && p.y < h; p += arrow.Direction)
            { int o = owner[p.x, p.y]; if (o >= 0 && !removed[o]) return o; }
            return -1;
        }

        private static int Axis(Piece p) => p.Horizontal ? p.Cells[0].x : p.Cells[0].y;

        private static List<PuzzleArrowData> Build(List<Piece> pieces, int[] sign)
        {
            var arrows = new List<PuzzleArrowData>(pieces.Count);
            for (int i = 0; i < pieces.Count; i++)
            {
                var points = new List<Vector2Int>(pieces[i].Cells);
                if (sign[i] > 0) points.Reverse();
                arrows.Add(new PuzzleArrowData(points, points[0] - points[1], pieces[i].Color));
            }
            return arrows;
        }

        /// <summary>Greedy monotonic removal (removing an arrow never blocks another); returns the indices left over.</summary>
        private static List<int> Stuck(List<PuzzleArrowData> arrows, int w, int h, out int[,] owner, out bool[] removed)
        {
            owner = new int[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) owner[x, y] = -1;
            for (int i = 0; i < arrows.Count; i++) foreach (var p in arrows[i].Points) owner[p.x, p.y] = i;
            removed = new bool[arrows.Count]; bool progress = true;
            while (progress)
            {
                progress = false;
                for (int i = 0; i < arrows.Count; i++)
                {
                    if (removed[i]) continue;
                    var p = arrows[i].Head + arrows[i].Direction; bool clear = true;
                    while (p.x >= 0 && p.y >= 0 && p.x < w && p.y < h)
                    {
                        int o = owner[p.x, p.y];
                        if (o >= 0 && !removed[o]) { clear = false; break; }
                        p += arrows[i].Direction;
                    }
                    if (!clear) continue;
                    removed[i] = true; progress = true;
                }
            }
            var stuck = new List<int>();
            for (int i = 0; i < arrows.Count; i++) if (!removed[i]) stuck.Add(i);
            return stuck;
        }
    }
}
