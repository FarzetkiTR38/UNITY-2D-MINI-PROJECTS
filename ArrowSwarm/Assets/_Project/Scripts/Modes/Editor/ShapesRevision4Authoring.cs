namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.IO;
    using System.Text;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Publishes Shapes revision 4 in place: every level is regenerated, validated and solved in memory first; only
    /// when all 50 pass are the existing assets overwritten (same GUIDs, so catalog and saved progress stay valid).
    /// Writes flat previews and a report to Captures/Improvements2026_11/ShapesR4.
    /// </summary>
    public static class ShapesRevision4Authoring
    {
        private static readonly int[] Resolutions = { 22, 20, 24, 18 };
        private const string Folder = "Captures/Improvements2026_11/ShapesR4";

        /// <summary>Regenerates and publishes all 50 Shapes levels; returns the report text.</summary>
        [MenuItem("Arrow Swarm/Puzzles/Build Revision 4 Shapes")]
        public static string Publish()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            var report = new StringBuilder();
            var candidates = new PuzzleLevel[DenseShapeLibrary.Count];
            var originals = new PuzzleLevel[candidates.Length];
            try
            {
                for (int i = 0; i < candidates.Length; i++)
                {
                    originals[i] = AssetDatabase.LoadAssetAtPath<PuzzleLevel>(ModeAuthoringUtility.Data + "Shapes_" + (i + 1) + ".asset");
                    if (originals[i] == null) throw new InvalidOperationException("Missing Shapes_" + (i + 1));
                    string line = null;
                    foreach (int resolution in Resolutions)
                    {
                        try { candidates[i] = ShapesRevision4Generation.Create(i, originals[i], resolution, out line); line = "res " + resolution + " " + line; break; }
                        catch (InvalidOperationException) { }
                    }
                    if (candidates[i] == null) throw new InvalidOperationException(DenseShapeLibrary.Name(i) + " failed at every resolution");
                    string error = PuzzleRules.Validate(candidates[i]);
                    if (error != null || !PuzzleSolver.Solve(candidates[i]).Solvable) throw new InvalidOperationException(DenseShapeLibrary.Name(i) + ": " + (error ?? "unsolvable"));
                    ShapesRevision4Preview.Write(candidates[i], Folder + "/s" + (i + 1).ToString("00") + ".png", 20);
                    report.AppendLine((i + 1).ToString("00") + " " + DenseShapeLibrary.Name(i) + " | " + line);
                }
                for (int i = 0; i < candidates.Length; i++)
                {
                    EditorUtility.CopySerialized(candidates[i], originals[i]);
                    originals[i].name = "Shapes_" + (i + 1);
                    EditorUtility.SetDirty(originals[i]);
                }
                AssetDatabase.SaveAssets();
                report.Insert(0, "Shapes revision 4 published " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n");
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
