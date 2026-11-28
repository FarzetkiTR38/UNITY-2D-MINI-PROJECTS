namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Samples painted silhouettes at playable cell pitch, retaining thin subject details.</summary>
    internal static class ShapesCompactLayout
    {
        private const int ProbeSteps = 192;
        private static readonly Color[][,] Layouts = new Color[DenseShapeLibrary.Count][,];

        internal static Color[,] Get(int index)
        {
            if (index < 0 || index >= DenseShapeLibrary.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return Layouts[index] ?? (Layouts[index] = index == 0 ? Heart() : Rasterize(index));
        }

        // The cleft and the single-cell tip give the introductory heart a clear silhouette on a phone.
        private static Color[,] Heart()
        {
            string[] rows = {
                "....RRRR.....RRRR....", "..RPPPPRR...RRRRRRR..", ".RPPPPPRRR.RRRRRRRRR.",
                ".RPPPPPRRR.RRRRRRRSS.", "RPPPPPRRRRRRRRRRRRRSS", "RPPPPRRRRRRRRRRRRRRSS",
                "RRRRRRRRRRRRRRRRRRRSS", "RRRRRRRRRRRRRRRRRRSSS", ".RRRRRRRRRRRRRRRRSSS.",
                "..RRRRRRRRRRRRRRSSS..", "...RRRRRRRRRRRRSSS...", "....RRRRRRRRRRSSS....",
                ".....RRRRRRRRSSS.....", "......RRRRRRSSS......", ".......RRRSSSS.......",
                "........RRSSS........", ".........RSS.........", "..........S.........."
            };
            var cells = new Color[rows[0].Length, rows.Length];
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                Color32 color;
                switch (rows[y][x])
                {
                    case 'R': color = new Color32(229, 69, 110, 255); break;
                    case 'P': color = new Color32(255, 136, 163, 255); break;
                    case 'S': color = new Color32(185, 53, 98, 255); break;
                    default: continue;
                }
                cells[x, rows.Length - 1 - y] = color;
            }
            return cells;
        }

        private static Color[,] Rasterize(int index)
        {
            var min = new Vector2(1, 1);
            var max = new Vector2(-1, -1);
            for (int y = 0; y <= ProbeSteps; y++)
            for (int x = 0; x <= ProbeSteps; x++)
            {
                var p = new Vector2(2f * x / ProbeSteps - 1f, 2f * y / ProbeSteps - 1f);
                if (DenseShapeLibrary.Sample(index, p.x, p.y).a <= .5f) continue;
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            var span = max - min;
            if (span.x <= 0 || span.y <= 0)
                throw new InvalidOperationException("Empty compact Shapes source " + (index + 1));

            var center = (min + max) * .5f;
            int longSide = GridLongSide(index);
            float pitch = Mathf.Max(span.x, span.y) / longSide;
            int width = Mathf.Min(longSide, Mathf.CeilToInt(span.x / pitch));
            int height = Mathf.Min(longSide, Mathf.CeilToInt(span.y / pitch));
            var tiles = new Color[width, height];
            int left = width, right = -1, bottom = height, top = -1;
            var inks = new Dictionary<Color32, int>();
            float verticalOffset = VerticalTileOffset(index);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = center.x + (x + .5f - width * .5f) * pitch;
                float v = center.y + (y + .5f - height * .5f + verticalOffset) * pitch;
                var color = SampleTile(index, u, v, pitch, inks);
                if (color.a <= .5f) continue;
                tiles[x, y] = color;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }
            // Tiny disconnected samples of a diagonal edge cannot form a two-cell arrow.
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if ((x == 0 || tiles[x - 1, y].a == 0) && (x + 1 == width || tiles[x + 1, y].a == 0) &&
                    (y == 0 || tiles[x, y - 1].a == 0) && (y + 1 == height || tiles[x, y + 1].a == 0))
                    tiles[x, y] = Color.clear;
            if (right < left || top < bottom)
                throw new InvalidOperationException("Compact sampling lost Shapes level " + (index + 1));
            var trimmed = new Color[right - left + 1, top - bottom + 1];
            for (int y = bottom; y <= top; y++)
            for (int x = left; x <= right; x++)
                trimmed[x - left, y - bottom] = tiles[x, y];
            return trimmed;
        }

        private static Color SampleTile(int index, float u, float v, float pitch, Dictionary<Color32, int> inks)
        {
            // The center retains small colored details such as eyes. Edge tiles can fill in only
            // when most of the footprint lies within the original silhouette.
            var center = DenseShapeLibrary.Sample(index, u, v);
            if (center.a > .5f) return center;
            inks.Clear();
            int filled = 0, highest = 0;
            var majority = Color.clear;
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                if (x == 0 && y == 0) continue;
                var ink = DenseShapeLibrary.Sample(index, u + x * pitch / 3f, v + y * pitch / 3f);
                if (ink.a <= .5f) continue;
                filled++;
                inks.TryGetValue((Color32)ink, out int count);
                inks[(Color32)ink] = ++count;
                if (count <= highest) continue;
                highest = count;
                majority = ink;
            }
            return filled >= 5 ? majority : Color.clear;
        }

        // Fractional tile alignment keeps the sunflower stem and anchor crossbar continuous.
        private static float VerticalTileOffset(int index) => index == 38 ? -.1f : index == 42 ? .2f : 0f;

        private static int GridLongSide(int index)
        {
            // Keep broad, densely filled faces compact. Slender bodies need more
            // samples to separate pairs of legs, fins or the holes in a handle.
            switch (index)
            {
                case 31: // Lily Frog
                case 32: // Bamboo Panda
                    return 19;
                case 49: // Royal Peacock
                    return 18;
                case 11: // Emerald Turtle
                case 13: // Sunset Crab
                case 23: // Ruby Ladybug
                    return 20;
                case 36: // Golden Pineapple
                    return 21;
                case 48: // Meadow Windmill
                    return 21;
                case 4:  // Starlight Rocket
                case 12: // Blue Whale
                case 17: // Coral Seahorse
                case 28: // Coral Flamingo
                case 38: // Summer Sunflower
                case 42: // Ocean Anchor
                case 46: // Triple Scoop
                    return 24;
                case 16: // Pearl Swan
                case 24: // Azure Dragonfly
                case 27: // Emerald Dragon
                case 40: // Royal Crown
                case 43: // Sunburst Guitar
                case 47: // Porcelain Teapot
                    return 23;
                default:
                    return index < 10 ? 19 : 21;
            }
        }
    }
}
