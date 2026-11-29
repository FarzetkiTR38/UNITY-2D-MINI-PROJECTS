using System;
using System.Collections.Generic;

namespace ShapesAuthoring
{
    // Remove visible brush strokes in legal play order. A one-cell sentinel around the
    // painting makes local path/leaf tests cheap even on long, thin silhouettes.
    internal sealed class Brush
    {
        internal readonly int Width, Height, Pitch, CellCount;
        internal readonly int[] Ink, Steps;
        private readonly bool[] free;
        private readonly int[] choiceHead, choiceNeck, scratch, winner;
        private readonly int[] colors;
        private readonly Random random;
        private int choiceCount;

        internal Brush(string[] rows, int paletteSize, Random rng)
        {
            Width = rows[0].Length; Height = rows.Length; Pitch = Width + 2;
            Steps = new[] { 1, Pitch, -1, -Pitch }; random = rng;
            Ink = new int[(Height + 2) * Pitch]; free = new bool[Ink.Length];
            for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++)
            {
                char cell = rows[Height - 1 - y][x];
                if (cell == '.') continue;
                int index = (y + 1) * Pitch + x + 1;
                Ink[index] = cell - '0' + 1; free[index] = true; CellCount++;
            }
            choiceHead = new int[2 * (Width + Height)]; choiceNeck = new int[choiceHead.Length];
            scratch = new int[CellCount]; winner = new int[CellCount]; colors = new int[paletteSize + 1];
        }

        internal List<int[]> Peel(int desired, int variant)
        {
            var paths = new List<int[]>();
            int remaining = CellCount;
            while (remaining != 0)
            {
                FindHeads();
                if (choiceCount == 0) return null;
                double best = double.NegativeInfinity;
                int bestCount = 0;
                int expected = Math.Max(3, (int)Math.Round((double)remaining / Math.Max(1, desired - paths.Count)));
                int length = Math.Min(24, Math.Max(3, expected + 1 + variant));
                int attempts = Math.Min(24, choiceCount * 3);
                for (int i = 0; i < attempts; i++)
                {
                    int option = random.Next(choiceCount);
                    int count = Trace(choiceHead[option], choiceNeck[option], Math.Max(2, length + random.Next(-2, 4)));
                    if (!Orphans(count))
                    {
                        int ink = Dominant(scratch, count);
                        double score = count * .9 - (count - colors[ink]) * 2.9 + random.NextDouble() * 3.5;
                        if (score > best) { best = score; bestCount = count; Array.Copy(scratch, winner, count); }
                    }
                    for (int j = 0; j < count; j++) free[scratch[j]] = true;
                }
                if (bestCount == 0) return null;
                var path = new int[bestCount]; Array.Copy(winner, path, bestCount);
                foreach (int pos in path) free[pos] = false;
                remaining -= bestCount; paths.Add(path);
            }
            return paths;
        }

        internal int Dominant(int[] path, int count)
        {
            Array.Clear(colors, 0, colors.Length);
            int best = 0;
            for (int i = 0; i < count; i++)
            {
                int color = Ink[path[i]];
                colors[color]++;
                if (colors[color] > colors[best]) best = color;
            }
            return best;
        }

        private void Edge(int start, int step, int count)
        {
            for (int i = 0; i < count; i++, start += step)
            {
                if (!free[start]) continue;
                if (free[start + step])
                {
                    choiceHead[choiceCount] = start; choiceNeck[choiceCount++] = step;
                }
                return;
            }
        }

        private void FindHeads()
        {
            choiceCount = 0;
            for (int y = 1; y <= Height; y++)
            {
                Edge(y * Pitch + 1, 1, Width); Edge(y * Pitch + Width, -1, Width);
            }
            for (int x = 1; x <= Width; x++)
            {
                Edge(Pitch + x, Pitch, Height); Edge(Height * Pitch + x, -Pitch, Height);
            }
        }

        private int Trace(int head, int step, int length)
        {
            int count = 2, last = head + step, changes = 0;
            scratch[0] = head; scratch[1] = last; free[head] = free[last] = false;
            while (count < length)
            {
                double best = double.NegativeInfinity; int selected = 0;
                foreach (int direction in Steps)
                {
                    int next = last + direction;
                    if (!free[next] || (changes >= 4 && direction != step)) continue;
                    double affinity = Ink[next] == Ink[head] ? 1.6 : 0;
                    double score = affinity + (direction == step ? .40 : 0) + random.NextDouble();
                    if (score > best) { best = score; selected = direction; }
                }
                if (selected == 0) break;
                if (selected != step) changes++;
                step = selected; last += step; scratch[count++] = last; free[last] = false;
            }
            return count;
        }

        private bool Orphans(int count)
        {
            for (int i = 0; i < count; i++) foreach (int step in Steps)
            {
                int neighbor = scratch[i] + step;
                if (free[neighbor] && !free[neighbor + 1] && !free[neighbor - 1] &&
                    !free[neighbor + Pitch] && !free[neighbor - Pitch]) return true;
            }
            return false;
        }
    }
}
