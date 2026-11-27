namespace ArrowSwarm.Core
{
    using UnityEngine;

    internal enum Shape { Dot, Petal, Leaf, Ring, Shard, Star, Diamond, Hex, Bar, Note, Flake, Arc, Heart, Square, Wave, Gear, Bolt, Seed }
    internal enum Motion { Rise, Ripple, Sway, Spin, Glide, Pulse, Hop, Flash, Orbit }

    /// <summary>Scene-local art direction for a successful Defense projectile contact.</summary>
    internal sealed class HitLook
    {
        internal readonly string Name;
        internal readonly Shape Shape;
        internal readonly Motion Motion;
        internal readonly Color Core, Edge;
        internal readonly float Anchor, Direction, Size, Rise, Drift, Life;
        internal readonly int Count;

        internal HitLook(string name, Shape shape, Motion motion, Color core, Color edge, float anchor,
            float direction, float size, float rise, float drift, int count, float life)
        {
            Name = name;
            Shape = shape;
            Motion = motion;
            Core = core;
            Edge = edge;
            Anchor = anchor;
            Direction = direction;
            Size = size;
            Rise = rise;
            Drift = drift;
            Count = count;
            Life = life;
        }

        internal static HitLook ForTheme(string id) =>
            DefenseHitDesign.GroupA(id) ?? DefenseHitDesign.GroupB(id) ?? DefenseHitDesign.GroupC(id);
    }

    internal static partial class DefenseHitGlyph
    {
        /// <summary>Bakes only the current theme's small, antialiased sprite on first use.</summary>
        internal static Sprite Bake(HitLook look)
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = 2f * ((i % size + .5f) / size) - 1f;
                float y = 2f * ((i / size + .5f) / size) - 1f;
                float d = look.Shape <= Shape.Star ? MaskA(look.Shape, x, y) :
                    look.Shape <= Shape.Arc ? MaskB(look.Shape, x, y) : MaskC(look.Shape, x, y);
                var color = Color.Lerp(look.Edge, look.Core, Mathf.Clamp01(.18f + 4f * d + .18f * y));
                color.a = Mathf.Clamp01(.5f + d * size * .45f);
                pixels[i] = color;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
            sprite.name = look.Name;
            return sprite;
        }
    }
}
