namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Silhouettes for flame, stitching, water and workshop effects.</summary>
    internal static partial class DefenseHitGlyph
    {
        private static readonly Vector2[] BoltOutline =
        {
            new Vector2(-.12f, .85f),
            new Vector2(.53f, .85f),
            new Vector2(.14f, .20f),
            new Vector2(.59f, .20f),
            new Vector2(-.45f, -.88f),
            new Vector2(-.18f, -.14f),
            new Vector2(-.59f, -.14f)
        };

        internal static float MaskC(Shape shape, float x, float y)
        {
            switch (shape)
            {
                case Shape.Heart:
                    return HeartDistance(x, y);
                case Shape.Square:
                    var box = new Vector2(Mathf.Abs(x) - .59f, Mathf.Abs(y) - .59f);
                    return .13f - Vector2.Max(Vector2.zero, box).magnitude - Mathf.Min(0f, Mathf.Max(box.x, box.y));
                case Shape.Wave:
                    float center = .27f * Mathf.Sin(x * 4.25f);
                    return Mathf.Min(.89f - Mathf.Abs(x), .24f - Mathf.Abs(y - center) - Mathf.Abs(x) * .09f);
                case Shape.Gear:
                    float radius = new Vector2(x, y).magnitude;
                    float angle = Mathf.Atan2(y, x);
                    float tooth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.05f, .52f, Mathf.Cos(angle * 8f)));
                    return Mathf.Min(radius - .27f, .62f + .20f * tooth - radius);
                case Shape.Bolt:
                    return OutlineDistance(BoltOutline, new Vector2(x, y));
                case Shape.Seed:
                    var seed = new Vector2(.82f * x + .57f * y, -.57f * x + .82f * y);
                    return (1f - new Vector2(seed.x / .83f, seed.y / .38f).magnitude) * .38f;
                default:
                    return -1f;
            }
        }

        private static float HeartDistance(float x, float y)
        {
            var point = new Vector2(Mathf.Abs(x), y + .60f);
            point *= .72f;
            if (point.y + point.x > 1f)
                return .353553f - Vector2.Distance(point, new Vector2(.25f, .75f));

            var fold = Vector2.one * .5f * Mathf.Max(point.x + point.y, 0f);
            var notch = point - new Vector2(0f, 1f);
            return -Mathf.Sqrt(Mathf.Min(notch.sqrMagnitude, (point - fold).sqrMagnitude)) *
                Mathf.Sign(point.x - point.y);
        }

        private static float OutlineDistance(Vector2[] outline, Vector2 point)
        {
            float nearest = float.MaxValue;
            bool inside = false;
            for (int index = 0; index < outline.Length; index++)
            {
                Vector2 a = outline[index];
                Vector2 b = outline[(index + 1) % outline.Length];
                Vector2 edge = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude);
                nearest = Mathf.Min(nearest, (point - a - t * edge).sqrMagnitude);
                if ((a.y > point.y) != (b.y > point.y) && point.x < a.x + (point.y - a.y) * edge.x / edge.y)
                    inside = !inside;
            }

            return Mathf.Sqrt(nearest) * (inside ? 1f : -1f);
        }
    }
}
