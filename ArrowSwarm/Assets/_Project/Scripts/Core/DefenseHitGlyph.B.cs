namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Silhouettes for geometric, painted, and winter projectile effects.</summary>
    internal static partial class DefenseHitGlyph
    {
        /// <summary>Measures the signed edge of a glyph at a normalized point.</summary>
        internal static float MaskB(Shape shape, float x, float y)
        {
            switch (shape)
            {
                case Shape.Diamond:
                    return (.91f - Mathf.Abs(x) - 1.07f * Mathf.Abs(y)) * .68f;
                case Shape.Hex:
                    return Mathf.Min(.67f - Mathf.Abs(x), .82f - Mathf.Abs(y) - .65f * Mathf.Abs(x));
                case Shape.Bar:
                    return PaintedEllipse(x, y - .15f * x, .91f, .19f);
                case Shape.Note:
                    return Quaver(x, y);
                case Shape.Flake:
                    return IceFlake(x, y);
                case Shape.Arc:
                    return Mathf.Min(.14f - Mathf.Abs(new Vector2(x, y).magnitude - .65f),
                        .53f - x + .16f * y);
                default:
                    return -1f;
            }
        }

        private static float PaintedEllipse(float x, float y, float horizontalRadius, float verticalRadius)
        {
            float normalized = new Vector2(x / horizontalRadius, y / verticalRadius).magnitude;
            return (1f - normalized) * Mathf.Min(horizontalRadius, verticalRadius);
        }

        private static float Quaver(float x, float y)
        {
            float head = PaintedEllipse(x + .22f, y + .52f + .22f * x, .39f, .25f);
            float stem = Mathf.Min(.075f - Mathf.Abs(x - .11f), .62f - Mathf.Abs(y - .1f));
            float flag = PaintedEllipse(x - .30f, y - .68f + .65f * x, .31f, .12f);
            return Mathf.Max(head, Mathf.Max(stem, flag));
        }

        private static float IceFlake(float x, float y)
        {
            const float sector = Mathf.PI / 3f;
            float angle = Mathf.Repeat(Mathf.Atan2(y, x) + sector * .5f, sector) - sector * .5f;
            float radius = new Vector2(x, y).magnitude;
            float along = radius * Mathf.Cos(angle);
            float sideways = Mathf.Abs(radius * Mathf.Sin(angle));
            float arm = Mathf.Min(.078f - sideways, .90f - along);
            float branch = Mathf.Min(.083f - Mathf.Abs(along - .51f - sideways * .87f),
                .30f - sideways);
            return Mathf.Max(arm, branch);
        }
    }
}
