using System;
using System.Collections.Generic;

namespace ShapesAuthoring
{
    internal struct Difficulty
    {
        internal int Layers, Open, Directions;
        internal int GroupSize;
        internal bool Complete { get { return Layers != 0; } }
        internal double Score(double progress)
        {
            if (!Complete) return -10000;
            double idealLayers = 5 + 8 * progress;
            double idealOpen = GroupSize * (.42 - .22 * progress);
            return (Directions == 4 ? 0 : -200) - 1.2 * Math.Abs(Layers - idealLayers)
                - 1.35 * Math.Abs(Open - idealOpen);
        }
    }

    // For fixed paths only the two endpoint rays can change. Cache their blocker sets
    // and independently peel all currently free arrows to measure the dependency layers.
    internal sealed class Orientation
    {
        private readonly ulong[,] blockers;
        private readonly int[,] directions;
        private readonly int count;
        internal Orientation(Brush brush, List<int[]> paths)
        {
            count = paths.Count;
            if (count > 63) throw new ArgumentOutOfRangeException("paths");
            blockers = new ulong[count, 2]; directions = new int[count, 2];
            var owners = new ulong[brush.Ink.Length];
            for (int i = 0; i < count; i++) foreach (int cell in paths[i]) owners[cell] = 1UL << i;
            for (int i = 0; i < count; i++) for (int side = 0; side < 2; side++)
            {
                var p = paths[i]; int end = side == 0 ? 0 : p.Length - 1;
                int direction = p[end] - p[end + (side == 0 ? 1 : -1)];
                directions[i, side] = Array.IndexOf(brush.Steps, direction);
                int x = p[end] % brush.Pitch, y = p[end] / brush.Pitch;
                int dx = direction == 1 ? 1 : direction == -1 ? -1 : 0;
                int dy = direction == brush.Pitch ? 1 : direction == -brush.Pitch ? -1 : 0;
                for (x += dx, y += dy; x > 0 && x <= brush.Width && y > 0 && y <= brush.Height; x += dx, y += dy)
                    blockers[i, side] |= owners[y * brush.Pitch + x];
            }
        }

        internal Difficulty Measure(ulong flip)
        {
            ulong alive = (1UL << count) - 1;
            int layer = 0, open = 0, dirs = 0;
            while (alive != 0)
            {
                ulong legal = 0;
                for (int i = 0; i < count; i++)
                {
                    ulong bit = 1UL << i;
                    if ((alive & bit) == 0) continue;
                    int side = (flip & bit) == 0 ? 0 : 1;
                    if (layer == 0) dirs |= 1 << directions[i, side];
                    if ((blockers[i, side] & alive) == 0)
                    { legal |= bit; if (layer == 0) open++; }
                }
                if (legal == 0) return default(Difficulty);
                alive ^= legal; layer++;
            }
            int varieties = 0;
            for (int d = 0; d < 4; d++) if ((dirs & (1 << d)) != 0) varieties++;
            return new Difficulty { Layers = layer, Open = open, Directions = varieties, GroupSize = count };
        }

        internal ulong Optimize(double progress, Random random, out Difficulty result)
        {
            ulong flip = 0; result = Measure(0);
            double score = result.Score(progress);
            // Accept ties to reach a different branch of the acyclic orientation space.
            for (int k = 0; k < count * 3; k++)
            {
                ulong attempt = flip ^ (1UL << random.Next(count));
                var measured = Measure(attempt); double cost = measured.Score(progress);
                if (!measured.Complete || cost < score) continue;
                flip = attempt; result = measured; score = cost;
            }
            return flip;
        }
    }
}
