namespace ArrowSwarm.Modes
{
    using System.Collections.Generic;

    /// <summary>Deterministic solution witness. Negative actions are quarter turns.</summary>
    public sealed class PuzzleSolution
    {
        public bool Solvable { get; internal set; }
        public int RequiredTurns { get; internal set; }
        public List<int> Steps { get; } = new List<int>();
        public string Error { get; internal set; }
    }

    /// <summary>
    /// Solves Shapes directly and searches both rotation directions for Color Shift.
    /// </summary>
    public static partial class PuzzleSolver
    {
        /// <summary>Proves a remaining state within the available turns and returns safe hint actions.</summary>
        public static PuzzleSolution Solve(PuzzleLevel level, bool[] removed = null, int orientation = -1, int turns = -1)
        {
            var result = new PuzzleSolution { Error = PuzzleRules.Validate(level) };
            if (result.Error != null) return result;
            if (removed != null && removed.Length != level.Arrows.Count) { result.Error = "State length mismatch."; return result; }
            if (level.Mode == GameModeId.ColorShift)
                return SolveColorShift(level, removed, orientation < 0 ? level.InitialOrientation : orientation,
                    turns < 0 ? level.TurnBudget : turns);
            var cleared = removed != null ? (bool[])removed.Clone() : new bool[level.Arrows.Count];
            int remaining = 0;
            foreach (bool item in cleared) if (!item) remaining++;
            while (remaining > 0)
            {
                int before = remaining;
                for (int i = 0; i < cleared.Length; i++)
                    if (PuzzleRules.CanRemove(level, cleared, i, 0))
                    { cleared[i] = true; remaining--; result.Steps.Add(i); }
                if (remaining == before)
                { result.Error = "No clearing sequence."; return result; }
            }
            result.Solvable = true;
            return result;
        }
    }
}
