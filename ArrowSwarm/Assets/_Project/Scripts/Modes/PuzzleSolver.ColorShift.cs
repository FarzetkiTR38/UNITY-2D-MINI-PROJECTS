namespace ArrowSwarm.Modes
{
    using System.Collections.Generic;
    using System.Numerics;
    using UnityEngine;

    public static partial class PuzzleSolver
    {
        public const int ClockwiseAction = -1;
        public const int CounterclockwiseAction = -2;

        /// <summary>Converts an encoded witness turn to the sign accepted by the frame.</summary>
        public static int TurnDirection(int action) => action == CounterclockwiseAction ? -1 : 1;

        private sealed class SearchStep
        {
            internal BigInteger Remaining;
            internal int Orientation, Turns, TurnAction;
            internal SearchStep Parent;
            internal readonly List<int> Shots = new List<int>();
        }

        private static PuzzleSolution SolveColorShift(PuzzleLevel level, bool[] removed, int orientation, int budget)
        {
            int count = level.Arrows.Count, period = PuzzleRules.RotationPeriod(level);
            orientation &= period - 1;
            var bits = new BigInteger[count];
            var allowed = new BigInteger[period];
            var blockers = new BigInteger[count];
            var occupied = new Dictionary<Vector2Int, int>();
            BigInteger remaining = 0;
            for (int i = 0; i < count; i++)
            {
                bits[i] = BigInteger.One << i;
                if (removed != null && removed[i]) continue;
                remaining |= bits[i];
                foreach (var point in level.Arrows[i].Points) occupied.Add(point, i);
                for (int phase = 0; phase < period; phase++)
                    if (PuzzleRules.MatchesWall(level, i, phase)) allowed[phase] |= bits[i];
            }
            for (int i = 0; i < count; i++)
            {
                if (removed != null && removed[i]) continue;
                var arrow = level.Arrows[i];
                for (var p = arrow.Head + arrow.Direction; PuzzleRules.Inside(level, p); p += arrow.Direction)
                    if (occupied.TryGetValue(p, out int blocker)) blockers[i] |= bits[blocker];
            }

            var queue = new Queue<SearchStep>();
            var best = new HashSet<(BigInteger remaining, int orientation)>();
            Enqueue(new SearchStep { Remaining = remaining, Orientation = orientation });
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current.Remaining.IsZero) return Witness(current);
                if (current.Turns >= budget) continue;
                PushTurn(current, ClockwiseAction);
                if (period > 2) PushTurn(current, CounterclockwiseAction);
            }
            return new PuzzleSolution { Error = "No clearing sequence within the rotation budget." };

            void PushTurn(SearchStep current, int action)
            {
                Enqueue(new SearchStep { Parent = current, TurnAction = action, Turns = current.Turns + 1,
                    Orientation = PuzzleRules.Rotate(level, current.Orientation, TurnDirection(action)), Remaining = current.Remaining });
            }

            void Enqueue(SearchStep state)
            {
                // Taking a legal arrow can only expose more choices. Close all free shots
                // before spending one turn, then visit distinct states in increasing cost.
                bool changed;
                do
                {
                    changed = false;
                    BigInteger candidates = state.Remaining & allowed[state.Orientation];
                    for (int i = 0; i < count && !candidates.IsZero; i++)
                    {
                        if ((candidates & bits[i]).IsZero || !(state.Remaining & blockers[i]).IsZero) continue;
                        candidates ^= bits[i];
                        state.Remaining ^= bits[i];
                        state.Shots.Add(i);
                        changed = true;
                    }
                } while (changed);
                if (best.Add((state.Remaining, state.Orientation))) queue.Enqueue(state);
            }
        }

        private static PuzzleSolution Witness(SearchStep end)
        {
            var chain = new Stack<SearchStep>();
            for (var step = end; step != null; step = step.Parent) chain.Push(step);
            var result = new PuzzleSolution { Solvable = true, RequiredTurns = end.Turns };
            foreach (var step in chain)
            {
                if (step.Parent != null) result.Steps.Add(step.TurnAction);
                result.Steps.AddRange(step.Shots);
            }
            return result;
        }
    }
}
