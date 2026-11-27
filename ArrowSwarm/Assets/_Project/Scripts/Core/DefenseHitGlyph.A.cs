namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Hand-shaped silhouettes for the lake, blossom, autumn and crystal effects.</summary>
    internal static partial class DefenseHitGlyph
    {
        private static readonly Vector2[] MapleOutline =
        {
            new Vector2(0f, .87f),
            new Vector2(.19f, .32f),
            new Vector2(.39f, .51f),
            new Vector2(.38f, .16f),
            new Vector2(.82f, .35f),
            new Vector2(.65f, -.03f),
            new Vector2(.79f, -.09f),
            new Vector2(.37f, -.33f),
            new Vector2(.42f, -.48f),
            new Vector2(.08f, -.42f),
            new Vector2(.06f, -.78f),
            new Vector2(-.07f, -.78f),
            new Vector2(-.08f, -.42f),
            new Vector2(-.44f, -.47f),
            new Vector2(-.38f, -.32f),
            new Vector2(-.78f, -.08f),
            new Vector2(-.65f, -.02f),
            new Vector2(-.82f, .33f),
            new Vector2(-.38f, .16f),
            new Vector2(-.40f, .49f),
            new Vector2(-.18f, .31f)
        };

        private static readonly Vector2[] CrystalOutline =
        {
            new Vector2(.29f, .89f),
            new Vector2(.49f, .20f),
            new Vector2(.04f, -.68f),
            new Vector2(-.39f, -.83f),
            new Vector2(-.40f, -.24f),
            new Vector2(-.14f, .49f)
        };

        private static readonly Vector2[] ZestOutline =
        {
            new Vector2(0f, .89f),
            new Vector2(.19f, .25f),
            new Vector2(.83f, .07f),
            new Vector2(.22f, -.16f),
            new Vector2(0f, -.75f),
            new Vector2(-.20f, -.17f),
            new Vector2(-.77f, .07f),
            new Vector2(-.21f, .23f)
        };

        /// <summary>Returns positive interior distance for one of the authored silhouettes.</summary>
        internal static float MaskA(Shape shape, float x, float y)
        {
            switch (shape)
            {
                case Shape.Dot:
                    return .72f - Mathf.Sqrt(x * x + y * y);
                case Shape.Petal:
                    return BlossomPetal(x, y);
                case Shape.Leaf:
                    return PolygonEdge(x, y, MapleOutline);
                case Shape.Ring:
                    float waterRadius = Mathf.Sqrt(x * x + 3.3f * y * y);
                    return (.12f - Mathf.Abs(waterRadius - .68f)) * .65f;
                case Shape.Shard:
                    return PolygonEdge(x, y, CrystalOutline);
                case Shape.Star:
                    return PolygonEdge(x, y, ZestOutline);
                default:
                    return -1f;
            }
        }

        private static float BlossomPetal(float x, float y)
        {
            float across = .866f * x - .5f * y;
            float along = .5f * x + .866f * y;
            float width = Mathf.Lerp(.25f, .56f, Mathf.InverseLerp(-.66f, .37f, along));
            float ellipse = (1f - Mathf.Sqrt(across * across / (width * width) + along * along / .69f)) * .53f;
            float notchX = across - .08f;
            float notchY = along - .83f;
            float notch = Mathf.Sqrt(notchX * notchX + notchY * notchY) - .19f;
            return Mathf.Min(ellipse, notch);
        }

        private static float PolygonEdge(float x, float y, Vector2[] outline)
        {
            var point = new Vector2(x, y);
            float closestEdge = float.PositiveInfinity;
            bool inside = false;
            for (int i = 0, previous = outline.Length - 1; i < outline.Length; previous = i++)
            {
                Vector2 start = outline[previous];
                Vector2 end = outline[i];
                Vector2 edge = end - start;
                float projection = Mathf.Clamp01(Vector2.Dot(point - start, edge) / edge.sqrMagnitude);
                closestEdge = Mathf.Min(closestEdge, (point - start - projection * edge).sqrMagnitude);

                if ((start.y > y) != (end.y > y) && x < start.x + (y - start.y) * edge.x / edge.y)
                    inside = !inside;
            }

            float distance = Mathf.Sqrt(closestEdge);
            return inside ? distance : -distance;
        }
    }
}
