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

        private static readonly Color32[][] Palettes =
        {
            new Color32[] { new Color32(24, 128, 182, 255), new Color32(218, 66, 106, 255), new Color32(208, 142, 24, 255), new Color32(126, 83, 196, 255) },
            new Color32[] { new Color32(32, 151, 127, 255), new Color32(192, 64, 114, 255), new Color32(215, 144, 38, 255), new Color32(79, 97, 209, 255) },
            new Color32[] { new Color32(37, 133, 169, 255), new Color32(207, 82, 82, 255), new Color32(188, 143, 32, 255), new Color32(132, 73, 178, 255) },
            new Color32[] { new Color32(39, 147, 131, 255), new Color32(202, 74, 111, 255), new Color32(206, 151, 33, 255), new Color32(102, 85, 181, 255) },
        };

        internal static PuzzleLevel Create(int number, string title, HashSet<string> used = null)
        {
            int paletteSize = ColorCount(number);
            var palette = new Color[paletteSize];
            for (int i = 0; i < paletteSize; i++) palette[i] = Palettes[(number / 25) % Palettes.Length][i];
            Dimensions(number, out int width, out int height);
            var mask = new bool[width, height];
            for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) mask[x, y] = true;
            int desiredTurns = number < 10 ? 1 : 2 + number / 145;
            int initial = number <= ThreeColorIntro ? 0 : number % (paletteSize == 2 ? 2 : 4);
            int arrowsTarget = Mathf.Min(41, 10 + width * height / 11);
            PuzzleLevel best = null;
            float score = float.NegativeInfinity;
            for (int attempt = 0; attempt < 36; attempt++)
            {
                int seed = 24171 + number * 6151 + attempt * 104729;
                int maxLength = width * height <= 100 ? 8 : width * height <= 195 ? 12 : 16;
                var paths = DenseTilePaths.Generate(width, height, mask, (x, y) => Color.white, seed, 4, maxLength);
                if (paths.Count > 52) continue;
                var graph = DenseDependencyGraph.Analyze(paths, width, height);
                if (!graph.Solvable || graph.DirectionCount < 4 || graph.InwardHeads == 0) continue;
                var level = ScriptableObject.CreateInstance<PuzzleLevel>();
                try
                {
                    level.Author(GameModeId.ColorShift, title, width, height, paths, palette, 20, orientation: initial);
                    int phases = Mathf.Min(graph.MaximumDepth, desiredTurns + 1);
                    int direction = number % 4 < 2 ? 1 : -1, colorsUsed = 0;
                    for (int i = 0; i < paths.Count; i++)
                    {
                        var path = paths[i];
                        int phase = (graph.Depths[i] - 1) * phases / graph.MaximumDepth;
                        int color = PuzzleRules.WallId(level, PuzzleRules.WallSide(path.Direction), initial + direction * phase);
                        paths[i] = new PuzzleArrowData(path.Points, path.Direction, palette[color], color);
                        colorsUsed |= 1 << color;
                    }
                    if (colorsUsed != (1 << paletteSize) - 1) continue;
                    var solution = PuzzleSolver.Solve(level);
                    if (!solution.Solvable || solution.RequiredTurns == 0) continue;
                    int opening = Opening(level);
                    if (opening == 0) continue;
                    float value = -Mathf.Abs(desiredTurns - solution.RequiredTurns) * 14f -
                        Mathf.Abs(arrowsTarget - paths.Count) * .9f + graph.MaximumDepth * .85f +
                        graph.InwardHeads * .13f - Mathf.Abs(.35f - opening / (float)paths.Count) * 8f;
                    if (value <= score || (used != null && used.Contains(DenseCampaignVerification.GeometrySignature(level)))) continue;
                    int slack = number <= 10 ? 2 : number <= 350 ? 1 : 0;
                    level.Author(GameModeId.ColorShift, title, width, height, paths, palette,
                        solution.RequiredTurns + slack, orientation: initial);
                    if (best != null) UnityEngine.Object.DestroyImmediate(best);
                    best = level; score = value;
                    if (attempt >= 4 && solution.RequiredTurns >= desiredTurns && Mathf.Abs(paths.Count - arrowsTarget) <= 5) break;
                    if (attempt >= 7 && desiredTurns <= 2) break;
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
            if (number <= 18) { width = 8; height = number <= 5 ? 8 : 10; }
            else if (number <= 100) { width = 10; height = number % 3 == 1 ? 10 : 12; }
            else if (number <= 220) { width = 12; height = number % 3 == 1 ? 12 : 14; }
            else if (number <= 425) { width = 14; height = number % 3 == 1 ? 12 : 16; }
            else if (number <= 625) { width = 16; height = number % 3 == 1 ? 14 : 16; }
            else { width = 18; height = number % 3 == 1 ? 16 : 18; }
            if (number > 18 && number % 3 == 0) (width, height) = (height, width);
        }
    }
}
