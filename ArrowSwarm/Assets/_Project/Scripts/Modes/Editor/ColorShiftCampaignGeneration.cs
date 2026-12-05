namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Creates variation in board proportions, dependency chains and rotations while capping cell density.</summary>
    internal static class ColorShiftCampaignGeneration
    {
        internal const int Count = 1000;
        internal const int ThreeColorIntro = 101;
        internal const int FourColorIntro = 351;

        internal static PuzzleLevel Create(int number, string title, HashSet<string> used = null)
        {
            int paletteSize = ColorCount(number);
            var palette = ColorShiftBoardStyle.Palette(number, paletteSize);
            Dimensions(number, out int width, out int height);
            var canvas = new Color[width, height];
            for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) canvas[x, y] = Color.white;
            int desiredTurns = number < 10 ? 1 : 2 + number / 145;
            int initial = number <= ThreeColorIntro ? 0 : number % (paletteSize == 2 ? 2 : 4);
            int arrowsTarget = Mathf.Clamp(Mathf.RoundToInt(width * height / (number < 100 ? 10f : 12f)), 10, 30);
            PuzzleLevel best = null;
            float score = float.NegativeInfinity;
            for (int attempt = 0; attempt < 80 && (attempt < 16 || best == null); attempt++)
            {
                int seed = 24171 + number * 6151 + attempt * 104729;
                var paths = ColorShiftBoardStyle.Draw(canvas, number, attempt, seed);
                if (paths == null || paths.Count > 43) continue;
                var graph = DenseDependencyGraph.Analyze(paths, width, height);
                if (!graph.Solvable || graph.DirectionCount < 4 || graph.InwardHeads == 0) continue;
                var level = ScriptableObject.CreateInstance<PuzzleLevel>();
                try
                {
                    level.Author(GameModeId.ColorShift, title, width, height, paths, palette, 20, orientation: initial);
                    int phases = Mathf.Min(graph.MaximumDepth, desiredTurns + 1);
                    // A later phase may require a half-turn. This keeps longer, less crowded
                    // routes challenging when their geometry needs fewer dependency layers.
                    int halfTurns = paletteSize > 2 ? Mathf.Clamp(desiredTurns - phases + 1, 0, phases - 1) : 0;
                    int direction = (number + attempt / 4) % 4 < 2 ? 1 : -1;
                    var painted = new int[paletteSize];
                    for (int i = 0; i < paths.Count; i++)
                    {
                        var path = paths[i];
                        int phase = (graph.Depths[i] - 1) * phases / graph.MaximumDepth;
                        int quarterTurns = phase + phase * halfTurns / Mathf.Max(1, phases - 1);
                        int color = PuzzleRules.WallId(level, PuzzleRules.WallSide(path.Direction), initial + direction * quarterTurns);
                        paths[i] = new PuzzleArrowData(path.Points, path.Direction, palette[color], color);
                        painted[color] += path.Points.Count;
                    }
                    float balance = ColorShiftBoardStyle.PaintBalance(painted, width * height);
                    if (balance < 0f) continue;
                    var solution = PuzzleSolver.Solve(level);
                    if (!solution.Solvable || solution.RequiredTurns == 0) continue;
                    int opening = Opening(level);
                    if (opening == 0) continue;
                    float value = -Mathf.Abs(desiredTurns - solution.RequiredTurns) * 14f -
                        Mathf.Abs(arrowsTarget - paths.Count) * 1.1f + graph.MaximumDepth * .35f +
                        Mathf.Abs(.32f - opening / (float)paths.Count) * -7f + balance * 12f +
                        ColorShiftBoardStyle.FlowScore(paths) * 18f;
                    if (value <= score || (used != null && used.Contains(DenseCampaignVerification.GeometrySignature(level)))) continue;
                    int slack = number <= 10 ? 2 : number <= 350 ? 1 : 0;
                    level.Author(GameModeId.ColorShift, title, width, height, paths, palette,
                        solution.RequiredTurns + slack, orientation: initial);
                    if (best != null) UnityEngine.Object.DestroyImmediate(best);
                    best = level; score = value;
                }
                finally { if (best != level) UnityEngine.Object.DestroyImmediate(level); }
            }
            if (best == null) throw new InvalidOperationException("Unable to author Color Shift " + number);
            return best;
        }

        private static int Opening(PuzzleLevel level)
        {
            int count = 0;
            var removed = new bool[level.Arrows.Count];
            for (int i = 0; i < removed.Length; i++)
                if (PuzzleRules.CanRemove(level, removed, i, level.InitialOrientation)) count++;
            return count;
        }

        private static int ColorCount(int number)
        {
            if (number < ThreeColorIntro || number % 12 == 0) return 2;
            return number < FourColorIntro || number % 7 == 0 ? 3 : 4;
        }

        private static void Dimensions(int number, out int width, out int height)
        {
            int band = (number - 1) % 7;
            width = number <= 12 ? 10 : number <= 100 ? 11 + band % 3 :
                number <= 300 ? 13 + band % 3 : number <= 600 ? 15 + band % 3 : 17 + band % 3;
            height = number <= 5 ? 10 : width + (band < 2 ? 0 : band < 5 ? 1 : -2);
            if (band >= 5) (width, height) = (height, width);
        }
    }
}
