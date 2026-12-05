using System;
using System.Collections.Generic;

namespace ShapesAuthoring
{
    internal static class PathBudget
    {
        // Join paths only at touching endpoints. Try either arrowhead of the union and
        // retain the result only after re-running the full exit-ray dependency check.
        internal static bool Fit(Brush brush, List<int[]> paths, Random rng)
        {
            if (paths.Count > 63) return false;
            while (paths.Count > 40)
            {
                var options = new List<Join>();
                for (int i = 0; i < paths.Count; i++) for (int j = i + 1; j < paths.Count; j++)
                {
                    var first = paths[i]; var second = paths[j];
                    for (int left = 0; left < 2; left++) for (int right = 0; right < 2; right++)
                    {
                        int a = first[left == 0 ? first.Length - 1 : 0];
                        int b = second[right == 0 ? 0 : second.Length - 1];
                        int gap = Math.Abs(a - b);
                        if (gap != 1 && gap != brush.Pitch) continue;
                        double cost = first.Length + second.Length + rng.NextDouble();
                        if (brush.Ink[a] != brush.Ink[b]) cost += 8;
                        options.Add(new Join { I = i, J = j, Left = left, Right = right, Cost = cost });
                    }
                }
                options.Sort((a, b) => a.Cost.CompareTo(b.Cost));
                bool joined = false;
                foreach (var pair in options)
                {
                    var a = paths[pair.I]; var b = paths[pair.J]; var next = new int[a.Length + b.Length];
                    for (int k = 0; k < a.Length; k++) next[k] = a[pair.Left == 0 ? k : a.Length - 1 - k];
                    for (int k = 0; k < b.Length; k++) next[a.Length + k] = b[pair.Right == 0 ? k : b.Length - 1 - k];
                    paths[pair.I] = next; paths.RemoveAt(pair.J);
                    var graph = new Orientation(brush, paths);
                    if (graph.Measure(0).Complete) joined = true;
                    else if (graph.Measure(1UL << pair.I).Complete) { Array.Reverse(next); joined = true; }
                    if (joined) break;
                    paths[pair.I] = a; paths.Insert(pair.J, b);
                }
                if (!joined) return false;
            }
            while (paths.Count < 30)
            {
                bool split = false;
                var order = new List<int>();
                for (int i = 0; i < paths.Count; i++) if (paths[i].Length >= 4) order.Add(i);
                order.Sort((a,b) => paths[b].Length.CompareTo(paths[a].Length));
                foreach (int i in order)
                {
                    var original = paths[i];
                    for (int option = 0; option < original.Length - 3; option++)
                    {
                        int at = 2 + ((original.Length / 2 - 2 + option) % (original.Length - 3));
                        var a = new int[at]; var b = new int[original.Length - at];
                        Array.Copy(original, a, at); Array.Copy(original, at, b, 0, b.Length);
                        paths[i] = a; paths.Add(b); var graph = new Orientation(brush, paths);
                        ulong second = 1UL << (paths.Count - 1);
                        if (graph.Measure(0).Complete) split = true;
                        else if (graph.Measure(second).Complete) { Array.Reverse(b); split = true; }
                        if (split) break;
                        paths.RemoveAt(paths.Count - 1); paths[i] = original;
                    }
                    if (split) break;
                }
                if (!split) return false;
            }
            return true;
        }

        private struct Join { internal int I, J, Left, Right; internal double Cost; }
    }
}
