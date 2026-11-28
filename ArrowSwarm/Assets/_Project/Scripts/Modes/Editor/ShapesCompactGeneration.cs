namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Builds compact versions of the existing Shapes levels using the same silhouettes and rules.</summary>
    public static class ShapesCompactGeneration
    {
        public const int MinimumArrows = 12;
        public const int MaximumArrows = 36;
        public const int MaximumSide = 21;
        private const int Attempts = 96;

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
            int target = Mathf.Clamp(Mathf.RoundToInt(filled / 8f), 14, 25 + index / 8);
            List<PuzzleArrowData> best = null;
            float bestScore = float.NegativeInfinity;
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                int seed = 49999 + index * 7919 + attempt * 104729;
                int length = Mathf.Clamp(Mathf.CeilToInt(filled / (float)target) + attempt % 4, 5, 18);
                var candidate = new ShapesBrushPaths(tiles, seed).Draw(length);
                if (candidate == null || candidate.Count < MinimumArrows || candidate.Count > MaximumArrows) continue;
                var metrics = ShapesDifficultyMetrics.Analyze(candidate, width, height);
                if (!metrics.Solvable || metrics.DirectionCount != 4 || metrics.DependencyLayers < 3 ||
                    metrics.InitialLegalRatio > .55f) continue;
                float score = -Mathf.Abs(candidate.Count - target) * 2f - metrics.ShortArrowRatio * 15f -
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
