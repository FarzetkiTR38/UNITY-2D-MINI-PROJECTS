namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Random = System.Random;

    /// <summary>Draws short, freely turning strokes into the painted cells, peeling the shape from visible exits.</summary>
    internal sealed class ShapesBrushPaths
    {
        private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        private readonly Color[,] _ink;
        private readonly bool[,] _free;
        private readonly int _width, _height;
        private readonly Random _random;
        private readonly float _straightBias;
        private readonly int _bendLimit, _minimumRun;

        internal ShapesBrushPaths(Color[,] ink, int seed, float straightBias = .65f, int bendLimit = 3, int minimumRun = 0)
        {
            _ink = ink;
            _width = ink.GetLength(0);
            _height = ink.GetLength(1);
            _free = new bool[_width, _height];
            _random = new Random(seed);
            _straightBias = straightBias;
            _bendLimit = bendLimit;
            _minimumRun = minimumRun;
        }

        internal List<PuzzleArrowData> Draw(int idealLength)
        {
            int remaining = 0;
            for (int y = 0; y < _height; y++)
            for (int x = 0; x < _width; x++)
                if (_free[x, y] = _ink[x, y].a > .5f) remaining++;

            var arrows = new List<PuzzleArrowData>();
            var starts = new List<(Vector2Int point, Vector2Int direction)>();
            while (remaining > 0)
            {
                FindExits(starts);
                List<Vector2Int> best = null;
                float bestScore = float.NegativeInfinity;
                int attempts = Mathf.Min(40, starts.Count * 3);
                for (int n = 0; n < attempts; n++)
                {
                    var start = starts[_random.Next(starts.Count)];
                    int desired = Mathf.Max(3, idealLength + _random.Next(-2, 4));
                    var stroke = Trace(start.point, start.direction, desired, out float inkError);
                    if (!OrphansNeighbor(stroke))
                    {
                        float score = stroke.Count * .8f - inkError * 4f + (float)_random.NextDouble() * 3f;
                        if (score > bestScore) { best = stroke; bestScore = score; }
                    }
                    Mark(stroke, true);
                }
                if (best == null) return null;
                Mark(best, false);
                remaining -= best.Count;
                arrows.Add(new PuzzleArrowData(best, best[0] - best[1], StrokeColor(best)));
            }
            return arrows;
        }

        private void FindExits(List<(Vector2Int point, Vector2Int direction)> starts)
        {
            starts.Clear();
            for (int y = 0; y < _height; y++)
            for (int x = 0; x < _width; x++)
            {
                var head = new Vector2Int(x, y);
                if (!_free[x, y]) continue;
                foreach (var direction in Directions)
                {
                    if (!Available(head - direction)) continue;
                    var ray = head + direction;
                    while (Inside(ray) && !_free[ray.x, ray.y]) ray += direction;
                    if (!Inside(ray)) starts.Add((head, direction));
                }
            }
        }

        private List<Vector2Int> Trace(Vector2Int head, Vector2Int direction, int length, out float inkError)
        {
            var points = new List<Vector2Int>(length) { head, head - direction };
            Mark(points, false);
            var last = -direction;
            var ink = _ink[head.x, head.y];
            inkError = InkDistance(ink, _ink[points[1].x, points[1].y]);
            int bends = 0, run = 1;
            while (points.Count < length)
            {
                float best = float.NegativeInfinity;
                var step = Vector2Int.zero;
                var end = points[points.Count - 1];
                foreach (var candidate in Directions)
                {
                    var next = end + candidate;
                    if (!Available(next) || bends == _bendLimit && candidate != last) continue;
                    float difference = InkDistance(ink, _ink[next.x, next.y]);
                    if (difference > .28f && points.Count >= 3) continue;
                    float bias = candidate == last ? _straightBias + (run < _minimumRun ? .38f : 0f) : 0f;
                    float score = (float)_random.NextDouble() + bias - difference * 3;
                    if (score > best) { best = score; step = candidate; }
                }
                if (step == Vector2Int.zero) break;
                var point = end + step;
                points.Add(point);
                _free[point.x, point.y] = false;
                inkError += InkDistance(ink, _ink[point.x, point.y]);
                if (step != last) { bends++; run = 1; }
                else run++;
                last = step;
            }
            return points;
        }

        private bool OrphansNeighbor(List<Vector2Int> stroke)
        {
            foreach (var p in stroke)
            foreach (var dir in Directions)
            {
                var q = p + dir;
                if (Available(q) && !Available(q + Vector2Int.left) && !Available(q + Vector2Int.right) &&
                    !Available(q + Vector2Int.up) && !Available(q + Vector2Int.down)) return true;
            }
            return false;
        }

        private Color StrokeColor(List<Vector2Int> points)
        {
            // Use the most common exact paint from the stroke; a contour cell cannot recolor its entire shaft.
            var counts = new Dictionary<Color32, int>();
            Color result = _ink[points[0].x, points[0].y];
            int maximum = 0;
            foreach (var p in points)
            {
                Color32 color = _ink[p.x, p.y];
                counts.TryGetValue(color, out int count);
                counts[color] = ++count;
                if (count > maximum) { result = color; maximum = count; }
            }
            return result;
        }

        private static float InkDistance(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
        private bool Inside(Vector2Int p) => p.x >= 0 && p.x < _width && p.y >= 0 && p.y < _height;
        private bool Available(Vector2Int p) => Inside(p) && _free[p.x, p.y];
        private void Mark(List<Vector2Int> points, bool value)
        {
            foreach (var p in points) _free[p.x, p.y] = value;
        }
    }
}
