namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using UnityEditor;
    using UnityEngine;

    public static partial class ColorShiftCampaignAuthoring
    {
        /// <summary>Audits the saved catalog and independently replays all solver actions.</summary>
        public static string Verify()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>(CatalogPath);
            if (catalog == null || catalog.Count != ColorShiftCampaignGeneration.Count || catalog.Get(0) != null ||
                catalog.Get(catalog.Count + 1) != null) throw new InvalidDataException("Incorrect catalog bounds.");
            var shapes = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>(ModeAuthoringUtility.Data + "ShapesCatalog.asset");
            if (shapes.Count != 1000 || shapes.Get(1000).Mode != GameModeId.Shapes) throw new InvalidDataException("Shapes catalog regression.");
            shapes.ReleaseExpanded(1000);
            VerifyShortestLeftTurn();
            var layouts = new HashSet<string>();
            var csv = new StringBuilder("level,colors,width,height,arrows,budget,required_turns,left_turns,depth\n");
            int shots = 0, left = 0;
            for (int number = 1; number <= catalog.Count; number++)
            {
                var level = catalog.Get(number);
                try
                {
                    if (!layouts.Add(DenseCampaignVerification.GeometrySignature(level)) || level.CoverageMask.Count != level.Width * level.Height)
                        throw new InvalidDataException("Repeated or incomplete board at " + number);
                    var solution = Replay(level);
                    var graph = DenseDependencyGraph.Analyze(level.Arrows, level.Width, level.Height);
                    int leftTurns = solution.Steps.FindAll(action => action == PuzzleSolver.CounterclockwiseAction).Count;
                    shots += level.Arrows.Count; left += leftTurns;
                    csv.AppendFormat(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},{6},{7},{8}\n",
                        number, level.WallColors.Length, level.Width, level.Height, level.Arrows.Count,
                        level.TurnBudget, solution.RequiredTurns, leftTurns, graph.MaximumDepth);
                }
                finally { catalog.ReleaseExpanded(number); }
            }
            Directory.CreateDirectory(Report);
            File.WriteAllText(Path.Combine(Report, "catalog.csv"), csv.ToString());
            return $"PASS: 1000 unique levels, {shots} shots, {left} left turns in exact witnesses.";
        }

        private static PuzzleSolution Replay(PuzzleLevel level)
        {
            var solution = PuzzleSolver.Solve(level);
            if (!solution.Solvable || solution.RequiredTurns <= 0) throw new InvalidDataException("Unsolvable Color Shift puzzle " + level.Title);
            int[] baseSides = level.WallColors.Length == 2 ? new[] { 0, 1, 0, 1 } :
                level.WallColors.Length == 3 ? new[] { 0, 1, 0, 2 } : new[] { 0, 1, 2, 3 };
            var remaining = new HashSet<Vector2Int>();
            foreach (var arrow in level.Arrows) foreach (var p in arrow.Points) remaining.Add(p);
            int turns = 0, phase = level.InitialOrientation;
            foreach (int action in solution.Steps)
            {
                if (action < 0)
                {
                    turns++;
                    if (action == -1) phase++;
                    else if (action == -2) phase--;
                    else throw new InvalidDataException("Unknown turn action.");
                    continue;
                }
                var arrow = level.Arrows[action];
                int side = arrow.Direction == Vector2Int.up ? 0 : arrow.Direction == Vector2Int.right ? 1 :
                    arrow.Direction == Vector2Int.down ? 2 : 3;
                if (baseSides[(side - phase) & 3] != arrow.ColorId || arrow.Color != level.WallColors[arrow.ColorId] ||
                    !remaining.Contains(arrow.Head))
                    throw new InvalidDataException("Witness hits the wrong exit on " + level.Title);
                for (var p = arrow.Head + arrow.Direction; p.x >= 0 && p.y >= 0 && p.x < level.Width && p.y < level.Height; p += arrow.Direction)
                    if (remaining.Contains(p)) throw new InvalidDataException("Witness hits another arrow on " + level.Title);
                foreach (var p in arrow.Points) remaining.Remove(p);
            }
            if (remaining.Count != 0 || turns != solution.RequiredTurns || turns > level.TurnBudget)
                throw new InvalidDataException("Incomplete witness on " + level.Title);
            return solution;
        }

        private static void VerifyShortestLeftTurn()
        {
            var level = ScriptableObject.CreateInstance<PuzzleLevel>();
            try
            {
                var path = new List<Vector2Int> { Vector2Int.up, Vector2Int.zero };
                level.Author(GameModeId.ColorShift, "Left turn fixture", 2, 2,
                    new List<PuzzleArrowData> { new PuzzleArrowData(path, Vector2Int.up, Color.blue, 1) },
                    new[] { Color.red, Color.blue, Color.yellow, Color.green }, 1);
                var solution = Replay(level);
                if (solution.RequiredTurns != 1 || solution.Steps[0] != PuzzleSolver.CounterclockwiseAction ||
                    PuzzleSolver.Solve(level, turns: 0).Solvable) throw new InvalidDataException("Directional hint or budget regression.");
            }
            finally { UnityEngine.Object.DestroyImmediate(level); }
        }
    }
}
