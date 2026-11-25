namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.IO;
    using System.Text;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Shapes revision 5: a real difficulty curve. Simple objects come first on small grids (big, easy-to-tap arrows,
    /// many free openings), animals follow on gradually larger grids with more arrows and deeper dependencies.
    /// Levels are regenerated in memory and published in place only when all 50 validate (same GUIDs, so the catalog
    /// and saved progress stay valid). Previews and a report go to Captures/Shapes1125/R5.
    /// </summary>
    public static class ShapesRevision5Authoring
    {
        private const string Folder = "Captures/Shapes1125/R5";

        /// <summary>Library index for each level (simple objects first, then animals).</summary>
        private static readonly int[] Order =
        {
            0, 44, 35, 37, 39, 4, 42, 45, 46, 43, 38, 47, 36, 48, 40,
            1, 2, 41, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20,
            21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 49
        };

        /// <summary>Grid long side per level number (1-based).</summary>
        public static int LongSide(int n) =>
            n <= 1 ? 8 : n == 2 ? 9 : n <= 4 ? 10 : n <= 6 ? 11 : n <= 9 ? 12 : n <= 13 ? 13 : n <= 16 ? 14 :
            n <= 22 ? 15 : n <= 30 ? 16 : n <= 40 ? 17 : 18;

        /// <summary>Arrow count, opening difficulty and layout limits per level number (1-based).</summary>
        public static ShapesRevision4Generation.Tuning Tune(int n)
        {
            int side = LongSide(n);
            int target = Mathf.RoundToInt(6f + (n - 1) * 1f);
            float t = (n - 1) / 49f;
            return new ShapesRevision4Generation.Tuning
            {
                TargetArrows = target,
                MinArrows = Mathf.Max(4, Mathf.RoundToInt(target * .6f)),
                MaxArrows = Mathf.RoundToInt(target * 1.5f) + 4,
                MaxLengths = side <= 10 ? new[] { 3, 4, 5 } : side <= 13 ? new[] { 4, 5, 6 } : new[] { 5, 6, 8, 10 },
                DesiredLegalRatio = Mathf.Lerp(.65f, .30f, t),
                LayerCap = 2 + n / 6,
                Title = DenseShapeLibrary.Name(Order[n - 1])
            };
        }

        [MenuItem("Arrow Swarm/Puzzles/Preview Revision 5 Shapes")]
        public static string PreviewOnly() => Run(false);

        [MenuItem("Arrow Swarm/Puzzles/Build Revision 5 Shapes (difficulty curve)")]
        public static string Publish() => Run(true);

        private static string Run(bool publish)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            if (Order.Length != DenseShapeLibrary.Count) throw new InvalidOperationException("Order must list every shape once.");
            var report = new StringBuilder();
            var candidates = new PuzzleLevel[Order.Length];
            var originals = new PuzzleLevel[Order.Length];
            try
            {
                for (int i = 0; i < Order.Length; i++)
                {
                    int n = i + 1;
                    originals[i] = AssetDatabase.LoadAssetAtPath<PuzzleLevel>(ModeAuthoringUtility.Data + "Shapes_" + n + ".asset");
                    if (originals[i] == null) throw new InvalidOperationException("Missing Shapes_" + n);
                    var tuning = Tune(n);
                    int side = LongSide(n);
                    string line = null;
                    for (int relax = 0; relax < 2 && candidates[i] == null; relax++)
                    {
                        if (relax == 1)
                        {
                            // Thin shapes (crowns, anchors) need a wider arrow range; keep the target so the curve holds.
                            tuning.MinArrows = 4; tuning.MaxArrows = tuning.TargetArrows * 3 + 6;
                            tuning.MaxLengths = new[] { 3, 4, 5, 6, 8, 10 };
                        }
                        foreach (int delta in new[] { 0, 1, -1, 2, 3 })
                        {
                            try { candidates[i] = ShapesRevision4Generation.CreateTuned(Order[i], tuning, side + delta, out line); line = (relax > 0 ? "relaxed " : "") + "res " + (side + delta) + " " + line; break; }
                            catch (InvalidOperationException) { }
                        }
                    }
                    if (candidates[i] == null) throw new InvalidOperationException(tuning.Title + " failed at every resolution");
                    string error = PuzzleRules.Validate(candidates[i]);
                    if (error != null || !PuzzleSolver.Solve(candidates[i]).Solvable) throw new InvalidOperationException(tuning.Title + ": " + (error ?? "unsolvable"));
                    ShapesRevision4Preview.Write(candidates[i], Folder + "/s" + n.ToString("00") + ".png", 24);
                    report.AppendLine(n.ToString("00") + " " + tuning.Title + " | " + line);
                }
                for (int i = 0; publish && i < candidates.Length; i++)
                {
                    EditorUtility.CopySerialized(candidates[i], originals[i]);
                    originals[i].name = "Shapes_" + (i + 1);
                    EditorUtility.SetDirty(originals[i]);
                }
                if (publish) AssetDatabase.SaveAssets();
                report.Insert(0, "Shapes revision 5 " + (publish ? "published " : "preview ") + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n");
            }
            finally
            {
                foreach (var candidate in candidates) if (candidate != null) UnityEngine.Object.DestroyImmediate(candidate);
            }
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "/report.txt", report.ToString());
            Debug.Log("[ArrowSwarm] " + report);
            return report.ToString();
        }
    }
}
