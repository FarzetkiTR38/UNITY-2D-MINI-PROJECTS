namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEngine;

    /// <summary>Reads the visible silhouettes from the source atlas without making runtime textures readable.</summary>
    internal static class DefenseSpriteOutline
    {
        internal static Dictionary<Sprite, Vector2[]> Read(IReadOnlyList<Sprite> frames)
        {
            var atlas = new Texture2D(2, 2);
            try
            {
                var texture = frames[0].texture;
                if (!ImageConversion.LoadImage(atlas, File.ReadAllBytes(AssetDatabase.GetAssetPath(texture))))
                    throw new InvalidDataException("Could not read the source atlas: " + texture.name);
                var pixels = atlas.GetPixels32();
                var sourceScale = new Vector2((float)atlas.width / texture.width, (float)atlas.height / texture.height);
                return frames.Distinct().ToDictionary(frame => frame,
                    frame => ReadOutline(frame, pixels, atlas.width, atlas.height, sourceScale));
            }
            finally { UnityEngine.Object.DestroyImmediate(atlas); }
        }

        internal static float MaxVisibleRadius(IReadOnlyList<Sprite> frames) => Read(frames).Max(pair =>
            pair.Value.Max(point => point.magnitude) / Mathf.Max(pair.Key.bounds.size.x, pair.Key.bounds.size.y));

        private static Vector2[] ReadOutline(Sprite sprite, Color32[] pixels, int stride, int height, Vector2 sourceScale)
        {
            const byte minimumAlpha = 48;
            Rect rect = sprite.rect;
            int xMin = Mathf.Clamp(Mathf.CeilToInt(rect.xMin * sourceScale.x - .5f), 0, stride - 1);
            int xMax = Mathf.Clamp(Mathf.FloorToInt(rect.xMax * sourceScale.x - .5f), xMin, stride - 1);
            int yMin = Mathf.Clamp(Mathf.CeilToInt(rect.yMin * sourceScale.y - .5f), 0, height - 1);
            int yMax = Mathf.Clamp(Mathf.FloorToInt(rect.yMax * sourceScale.y - .5f), yMin, height - 1);
            Vector2 pivot = rect.position + sprite.pivot;
            var points = new List<Vector2>();
            for (int y = yMin; y <= yMax; y++)
            {
                int first = xMin;
                int last = xMax;
                int row = y * stride;
                while (first <= last && pixels[row + first].a < minimumAlpha) first++;
                if (first > last) continue;
                while (pixels[row + last].a < minimumAlpha) last--;
                float localY = ((y + .5f) / sourceScale.y - pivot.y) / sprite.pixelsPerUnit;
                points.Add(new Vector2(((first + .5f) / sourceScale.x - pivot.x) / sprite.pixelsPerUnit, localY));
                if (last > first)
                    points.Add(new Vector2(((last + .5f) / sourceScale.x - pivot.x) / sprite.pixelsPerUnit, localY));
            }
            if (points.Count == 0) throw new InvalidOperationException("Empty sprite footprint: " + sprite.name);
            return points.ToArray();
        }
    }
}
