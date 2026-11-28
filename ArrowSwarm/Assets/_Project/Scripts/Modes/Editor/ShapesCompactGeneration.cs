namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Builds compact versions of the existing Shapes levels using the same silhouettes and rules.</summary>
    public static class ShapesCompactGeneration
    {
        public const int MinimumArrows = 30;
        public const int MaximumArrows = 40;
        public const int MaximumSide = 26;
        private const int ScoringAttempts = 128;
        private const int MaxAttempts = 1024;

        /// <summary>Returns the expected authored color for one cell of the compact silhouette.</summary>
        public static Color Sample(int index, int x, int y, int width, int height)
        {
            var tiles = ShapesCompactLayout.Get(index);
            if (width != tiles.GetLength(0) || height != tiles.GetLength(1))
                throw new ArgumentException("Unexpected compact Shapes dimensions.");
            return tiles[x, y];
        }

        /// <summary>Creates one validated in-memory candidate without editing the original level.</summary>
        public static PuzzleLevel Create(int index, PuzzleLevel original)
        {
            var tiles = ShapesCompactLayout.Get(index);
            int width = tiles.GetLength(0), height = tiles.GetLength(1);
            var mask = new bool[width, height];
            int filled = 0;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                mask[x, y] = tiles[x, y].a > .5f;
                if (mask[x, y]) filled++;
            }

            var arrows = SelectArrows(index, tiles, width, height, filled);
            DenseCampaignVerification.AssertCoverage(arrows, width, height, mask);

            var level = ScriptableObject.CreateInstance<PuzzleLevel>();
            try
            {
                level.Author(GameModeId.Shapes, original != null ? original.Title : DenseShapeLibrary.Name(index),
                    width, height, arrows, original != null ? original.WallColors : null,
                    original != null ? original.TurnBudget : 0, original != null ? original.SourceImage : null);
                var solution = PuzzleSolver.Solve(level);
                if (!solution.Solvable) throw new InvalidOperationException(level.Title + ": " + solution.Error);
                return level;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(level);
                throw;
            }
        }

        private static List<PuzzleArrowData> SelectArrows(int index, Color[,] tiles, int width, int height, int filled)
        {
            // Broad painted regions can carry more interlocking paths than a narrow silhouette.
            int target = Mathf.Clamp(Mathf.RoundToInt(30f + index / 14f + filled / 52f), 32, 39);
            if (index == 0) target = MinimumArrows;
            List<PuzzleArrowData> best = null;
            float bestScore = float.NegativeInfinity;
            // Some branching silhouettes have few removable leaf paths. Give those extra
            // seeds only if the usual scored pass found no valid board.
            for (int attempt = 0; attempt < MaxAttempts && (attempt < ScoringAttempts || best == null); attempt++)
            {
                int seed = 49999 + index * 7919 + attempt * 104729;
                int length = Mathf.Clamp(Mathf.RoundToInt(1.45f * filled / target) + attempt % 9 - 3, 3, 24);
                var candidate = new ShapesBrushPaths(tiles, seed).Draw(length);
                if (candidate != null && candidate.Count > MaximumArrows)
                    JoinShortPaths(candidate, target, width, height);
                if (candidate == null || candidate.Count < MinimumArrows || candidate.Count > MaximumArrows) continue;
                var metrics = ShapesDifficultyMetrics.Analyze(candidate, width, height);
                if (!metrics.Solvable || metrics.DirectionCount != 4 || metrics.DependencyLayers < 3 ||
                    metrics.InitialLegalRatio > .55f) continue;
                float score = -Mathf.Abs(candidate.Count - target) * 4f - metrics.ShortArrowRatio * 18f -
                    Mathf.Abs(metrics.InitialLegalRatio - Mathf.Lerp(.40f, .24f, index / 49f)) * 35f +
                    metrics.InwardRatio * 12f + metrics.DependencyLayers * .35f + PaintFidelity(candidate, tiles) * 150f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = candidate;
            }
            if (best == null)
                throw new InvalidOperationException("Shapes " + (index + 1) + " has no valid compact path layout.");
            return best;
        }

        // A complex patch of paint can leave several short fragments. Extend their tails
        // without moving the original head or painting across an adjacent color boundary.
        private static void JoinShortPaths(List<PuzzleArrowData> paths, int target, int width, int height)
        {
            while (paths.Count > target)
            {
                int remove = -1, keep = -1, shortest = int.MaxValue;
                PuzzleArrowData best = null;
                for (int i = 0; i < paths.Count; i++)
                {
                    var front = paths[i];
                    var tail = front.Points[front.Points.Count - 1];
                    for (int j = 0; j < paths.Count; j++)
                    {
                        var back = paths[j];
                        int length = front.Points.Count + back.Points.Count;
                        if (i == j || length >= shortest || front.Color != back.Color) continue;
                        bool reverse = (tail - back.Head).sqrMagnitude != 1;
                        if (reverse && (tail - back.Points[back.Points.Count - 1]).sqrMagnitude != 1) continue;
                        var joined = new List<Vector2Int>(length);
                        joined.AddRange(front.Points);
                        for (int k = 0; k < back.Points.Count; k++)
                            joined.Add(back.Points[reverse ? back.Points.Count - 1 - k : k]);
                        var stroke = new PuzzleArrowData(joined, front.Direction, front.Color);
                        paths[i] = stroke;
                        paths.RemoveAt(j);
                        bool solvable = DenseDependencyGraph.Analyze(paths, width, height).Solvable;
                        paths.Insert(j, back);
                        paths[i] = front;
                        if (!solvable) continue;
                        shortest = length;
                        keep = i; remove = j; best = stroke;
                    }
                }
                if (best == null) break;
                paths[keep] = best;
                paths.RemoveAt(remove);
            }
        }

        private static float PaintFidelity(List<PuzzleArrowData> arrows, Color[,] cells)
        {
            var expected = new Dictionary<Color32, int>();
            var correct = new Dictionary<Color32, int>();
            foreach (var arrow in arrows)
            foreach (var p in arrow.Points)
            {
                Color32 ink = cells[p.x, p.y];
                expected.TryGetValue(ink, out int total);
                expected[ink] = total + 1;
                if (!ink.Equals((Color32)arrow.Color)) continue;
                correct.TryGetValue(ink, out int matches);
                correct[ink] = matches + 1;
            }
            float sum = 0;
            foreach (var region in expected)
                if (correct.TryGetValue(region.Key, out int matches)) sum += (float)matches / region.Value;
            return sum / expected.Count;
        }
    }
}
