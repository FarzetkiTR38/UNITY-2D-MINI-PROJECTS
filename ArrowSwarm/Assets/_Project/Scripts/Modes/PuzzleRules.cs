namespace ArrowSwarm.Modes
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Pure point/edge collision and wall rules; contains no game services or scene state.</summary>
    public static class PuzzleRules
    {
        /// <summary>Reports the first occupied point on a head ray, including self obstruction.</summary>
        public static float ObstacleDistance(PuzzleLevel level, bool[] removed, int index)
        {
            var arrow = level.Arrows[index];
            var point = arrow.Head + arrow.Direction;
            int distance = 1;
            while (Inside(level, point))
            {
                for (int j = 0; j < level.Arrows.Count; j++)
                {
                    if (removed[j]) continue;
                    var path = level.Arrows[j].Points;
                    for (int k = j == index ? 1 : 0; k < path.Count; k++)
                        if (path[k] == point) return distance;
                }
                point += arrow.Direction; distance++;
            }
            return float.PositiveInfinity;
        }

        public static bool Inside(PuzzleLevel level, Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < level.Width && p.y < level.Height;
        public static int WallId(Vector2Int direction, int orientation) => ((direction.x == 0 ? 0 : 1) + orientation) & 1;

        /// <summary>The north, east, south and west sides are ordered clockwise.</summary>
        public static int WallSide(Vector2Int direction) => direction.y > 0 ? 0 : direction.x > 0 ? 1 : direction.y < 0 ? 2 : 3;

        /// <summary>Returns the color currently occupying a board side.</summary>
        public static int WallId(PuzzleLevel level, int side, int orientation)
        {
            int origin = (side - orientation) & 3;
            int colors = level.WallColors.Length;
            if (colors == 2) return origin & 1;
            if (colors == 3 && origin >= 2) return origin == 2 ? 0 : 2;
            return origin;
        }

        /// <summary>Two opposite pairs repeat after a half turn. Three or four colors require a full turn.</summary>
        public static int RotationPeriod(PuzzleLevel level) => level.Mode != GameModeId.ColorShift ? 1 :
            level.WallColors.Length == 2 ? 2 : 4;

        /// <summary>Wraps a clockwise or counterclockwise quarter turn over the level's distinct orientations.</summary>
        public static int Rotate(PuzzleLevel level, int orientation, int direction) =>
            (orientation + (direction > 0 ? 1 : -1)) & (RotationPeriod(level) - 1);

        public static bool MatchesWall(PuzzleLevel level, int index, int orientation) => level.Mode != GameModeId.ColorShift ||
            level.Arrows[index].ColorId == WallId(level, WallSide(level.Arrows[index].Direction), orientation);

        /// <summary>A removable arrow has an unobstructed ray and the matching wall.</summary>
        public static bool CanRemove(PuzzleLevel level, bool[] removed, int index, int orientation) =>
            !removed[index] && MatchesWall(level, index, orientation) && float.IsPositiveInfinity(ObstacleDistance(level, removed, index));

        /// <summary>Defense's natural-neck rule: one unit edge directly behind the head continues its firing direction.</summary>
        public static bool HasNaturalNeck(PuzzleArrowData arrow) => arrow != null && arrow.Points != null &&
            arrow.Points.Count >= 2 && Mathf.Abs(arrow.Direction.x) + Mathf.Abs(arrow.Direction.y) == 1 &&
            arrow.Head - arrow.Points[1] == arrow.Direction;

        /// <summary>Rejects malformed paths before they reach the runtime or solver.</summary>
        public static string Validate(PuzzleLevel level)
        {
            if (level == null) return "Missing level.";
            if (level.Mode == GameModeId.Defense || level.Width < 2 || level.Height < 2 || level.Arrows == null || level.Arrows.Count == 0) return "Invalid mode, bounds or empty puzzle.";
            if (level.Mode == GameModeId.ColorShift &&
                (level.WallColors == null || level.WallColors.Length < 2 || level.WallColors.Length > 4 ||
                 new HashSet<Color>(level.WallColors).Count != level.WallColors.Length))
                return "Two to four distinct wall colors required.";
            var occupied = new HashSet<Vector2Int>();
            foreach (var arrow in level.Arrows)
            {
                if (arrow == null || arrow.Points == null || arrow.Points.Count < 2 || Mathf.Abs(arrow.Direction.x) + Mathf.Abs(arrow.Direction.y) != 1) return "Invalid arrow path/direction.";
                if (!HasNaturalNeck(arrow)) return "Head direction must continue one unit of straight neck behind the head.";
                if (level.Mode == GameModeId.ColorShift &&
                    (arrow.ColorId < 0 || arrow.ColorId >= level.WallColors.Length)) return "Invalid wall color key.";
                for (int i = 0; i < arrow.Points.Count; i++)
                {
                    var p = arrow.Points[i];
                    if (!Inside(level, p) || !occupied.Add(p)) return "Off-board or overlapping path point.";
                    if (i > 0) { var delta = p - arrow.Points[i - 1]; if (Mathf.Abs(delta.x) + Mathf.Abs(delta.y) != 1) return "Paths must use unit orthogonal segments."; }
                }
            }
            return null;
        }
    }
}
