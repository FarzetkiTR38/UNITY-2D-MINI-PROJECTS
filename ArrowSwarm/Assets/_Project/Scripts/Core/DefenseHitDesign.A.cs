namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Authored hit designs for the lake, planted landscapes, and desert.</summary>
    internal static partial class DefenseHitDesign
    {
        /// <summary>Resolves the visual and motion design for the first ten new themes.</summary>
        internal static HitLook GroupA(string id)
        {
            // Each group specifies the terrain origin, then size, rise, and drift in 1080-wide reference pixels.
            switch (id)
            {
                case "ice":
                    // A cool glint runs inward from the lower-left ice shelf.
                    return new HitLook("Buz Kıyısında Parıltı", Shape.Flake, Motion.Glide,
                        new Color32(224, 255, 253, 255), new Color32(45, 166, 220, 255),
                        .14f, 1, 26f, 14f, 171f, 5, .62f);
                case "cherry":
                    // The lower-right blossoms shed a few gently drifting petals.
                    return new HitLook("Uçuşan Kiraz Çiçekleri", Shape.Petal, Motion.Glide,
                        new Color32(255, 220, 225, 255), new Color32(221, 87, 144, 255),
                        .84f, -1, 28f, 32f, 112f, 9, .86f);
                case "sunflower":
                    // Bright seeds pop from the flower cluster in a springy arc.
                    return new HitLook("Sıçrayan Ayçiçeği Çekirdekleri", Shape.Seed, Motion.Hop,
                        new Color32(255, 226, 96, 255), new Color32(191, 113, 34, 255),
                        .13f, 1, 24f, 28f, 126f, 7, .64f);
                case "orchard":
                    // Rosy fruit glints briefly circle the branches at the lower right.
                    return new HitLook("Elma Dallarında Işıltı", Shape.Heart, Motion.Orbit,
                        new Color32(255, 145, 116, 255), new Color32(186, 43, 58, 255),
                        .82f, -1, 26f, 24f, 92f, 5, .72f);
                case "bamboo":
                    // Thin green cane slivers rise above the right-hand foliage.
                    return new HitLook("Yükselen Bambu Kıymıkları", Shape.Bar, Motion.Rise,
                        new Color32(204, 244, 129, 255), new Color32(82, 174, 97, 255),
                        .85f, -1, 25f, 30f, 108f, 6, .73f);
                case "lemon":
                    // Zest sparks flash once against the shaded leaves by the right fruit cluster.
                    return new HitLook("Limon Kıvılcımları", Shape.Star, Motion.Flash,
                        new Color32(255, 250, 161, 255), new Color32(245, 190, 35, 255),
                        .82f, -1, 30f, 23f, 101f, 6, .51f);
                case "lotus":
                    // A small sequence of curved mint ripples spreads between the lily pads.
                    return new HitLook("Nilüferler Arasında Halkalar", Shape.Arc, Motion.Ripple,
                        new Color32(210, 255, 222, 255), new Color32(73, 220, 183, 255),
                        .17f, 1, 37f, 12f, 91f, 4, .91f);
                case "mist":
                    // Pale air ribbons peel away from the fog bank in short pulses.
                    return new HitLook("Çayırda Sis Dalgası", Shape.Wave, Motion.Pulse,
                        new Color32(228, 240, 251, 255), new Color32(149, 189, 215, 255),
                        .81f, -1, 36f, 16f, 138f, 5, .84f);
                case "maple":
                    // Rust and orange leaves roll once into the warm clearing.
                    return new HitLook("Savrulan Akçaağaç Yaprakları", Shape.Leaf, Motion.Spin,
                        new Color32(255, 154, 74, 255), new Color32(190, 68, 37, 255),
                        .15f, 1, 28f, 29f, 106f, 7, .83f);
                case "cactus":
                    // Tiny jade needles sparkle upward beside the red cactus bloom.
                    return new HitLook("Kaktüs İğnelerinde Parıltı", Shape.Shard, Motion.Rise,
                        new Color32(214, 238, 137, 255), new Color32(91, 153, 71, 255),
                        .84f, -1, 21f, 33f, 94f, 8, .59f);
                default:
                    return null;
            }
        }
    }
}
