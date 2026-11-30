namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using UnityEditor;
    using UnityEngine;

    /// <summary>Audits the unpacked levels through the same indexed catalog used by the player.</summary>
    public static partial class ShapesRevision3Verification
    {
        /// <summary>Verifies geometry, natural head direction, occupancy and two independent solvers for the full catalog.</summary>
        public static string VerifyExpansionCatalog(string evidence = ExpansionFolder)
        {
            if (Application.isPlaying) throw new InvalidOperationException("Verify the catalog in Edit Mode.");
            var catalog = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>(ShapesCatalogPath);
            Require(catalog != null && catalog.Count == 1000, "expected 1,000 Shapes");
            Require(!catalog.Get(0) && !catalog.Get(1001), "out-of-range lookup must return null");
            var rows = new JArray(); var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var layouts = new HashSet<string>();
            int tapCount = 0;
            for (int number = 1; number <= catalog.Count; number++)
            {
                var level = catalog.Get(number);
                try
                {
                    Require(level != null, "missing Shapes " + number);
                    Require(!string.IsNullOrWhiteSpace(level.Title) && names.Add(level.Title),
                        "missing or duplicate title at " + number + " " + level.Title);
                    Require(layouts.Add(DenseCampaignVerification.GeometrySignature(level)),
                        "duplicate geometry at " + number + " " + level.Title);
                    Analyze(level, number);
                    foreach (var arrow in level.Arrows)
                        Require(arrow.Points.Count >= 2 && arrow.Direction == arrow.Points[0] - arrow.Points[1],
                            "unnatural arrow head in Shapes " + number);
                    var solved = PuzzleSolver.Solve(level);
                    Require(solved.Solvable && solved.Steps.Count == level.Arrows.Count && solved.RequiredTurns == 0,
                        "incomplete normal-arrow solution at " + number);
                    var difficulty = ShapesDifficultyMetrics.Analyze(level.Arrows, level.Width, level.Height);
                    Require(difficulty.Solvable && difficulty.DirectionCount == 4 && difficulty.DependencyLayers >= 2,
                        "insufficient directional dependencies at " + number);
                    tapCount += solved.Steps.Count;
                    rows.Add(new JObject
                    {
                        ["level"] = number, ["title"] = level.Title, ["width"] = level.Width, ["height"] = level.Height,
                        ["arrows"] = level.Arrows.Count, ["cells"] = difficulty.CoveredCells,
                        ["initial_legal"] = difficulty.InitialLegal, ["depth"] = difficulty.DependencyLayers
                    });
                }
                finally { if (number > catalog.AuthoredCount) catalog.ReleaseExpanded(number); }
            }
            Directory.CreateDirectory(evidence);
            File.WriteAllText(evidence + "/catalog.json", rows.ToString(Formatting.None));
            return "PASS: independently solved " + rows.Count + " catalog levels, " + tapCount + " normal arrows.";
        }
    }
}
