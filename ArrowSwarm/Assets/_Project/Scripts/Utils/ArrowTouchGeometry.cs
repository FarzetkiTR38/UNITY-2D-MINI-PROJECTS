namespace ArrowSwarm.Utils
{
    using UnityEngine;

    /// <summary>Shared geometry for direct arrow hits and the gaps between adjacent arrows.</summary>
    internal static class ArrowTouchGeometry
    {
        internal static Vector2 ClosestOnSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            float t = Vector2.Dot(point - start, segment) / Mathf.Max(1e-8f, segment.sqrMagnitude);
            return start + segment * Mathf.Clamp01(t);
        }

        internal static bool IsBetweenNeighbors(Vector2 point, Vector2 owner, Vector2 neighbor, float spacing)
        {
            Vector2 across = neighbor - owner;
            float lengthSquared = across.sqrMagnitude;
            float projection = Vector2.Dot(point - owner, across);
            float maxDistance = spacing * 1.001f;
            return lengthSquared <= maxDistance * maxDistance && projection > 0f && projection < lengthSquared;
        }

        internal static bool ContainsStroke(LineRenderer line, Vector2 point)
        {
            if (line == null || !line.enabled || line.positionCount < 2 || !ContainsXY(line.bounds, point)) return false;
            float radius = Mathf.Max(line.startWidth, line.endWidth) * .5f;
            Vector2 previous = StrokePoint(line, 0);
            for (int i = 1; i < line.positionCount; i++)
            {
                Vector2 next = StrokePoint(line, i);
                if ((point - ClosestOnSegment(point, previous, next)).sqrMagnitude <= radius * radius) return true;
                previous = next;
            }
            return false;
        }

        internal static bool ContainsHead(SpriteRenderer head, Vector2 point)
        {
            if (head == null || !head.enabled || head.sprite == null || !ContainsXY(head.bounds, point)) return false;
            Sprite sprite = head.sprite;
            Bounds bounds = sprite.bounds;
            Vector2 local = head.transform.InverseTransformPoint(point);
            float x = Mathf.InverseLerp(bounds.min.x, bounds.max.x, local.x);
            float y = Mathf.InverseLerp(bounds.min.y, bounds.max.y, local.y);
            if (local.x < bounds.min.x || local.x > bounds.max.x || local.y < bounds.min.y || local.y > bounds.max.y)
                return false;
            // Both heads are triangles. Sample the source alpha when available to include their painted edges.
            Texture2D texture = sprite.texture;
            if (texture == null || !texture.isReadable || sprite.packed) return Mathf.Abs(x - .5f) <= (1f - y) * .5f;
            Rect rect = sprite.rect;
            float u = Mathf.Clamp(rect.x + x * rect.width, rect.xMin + .5f, rect.xMax - .5f) / texture.width;
            float v = Mathf.Clamp(rect.y + y * rect.height, rect.yMin + .5f, rect.yMax - .5f) / texture.height;
            return texture.GetPixelBilinear(u, v).a >= .5f;
        }

        private static Vector2 StrokePoint(LineRenderer line, int index)
        {
            Vector3 point = line.GetPosition(index);
            return line.useWorldSpace ? point : line.transform.TransformPoint(point);
        }

        private static bool ContainsXY(Bounds bounds, Vector2 point) =>
            point.x >= bounds.min.x && point.x <= bounds.max.x && point.y >= bounds.min.y && point.y <= bounds.max.y;
    }
}
