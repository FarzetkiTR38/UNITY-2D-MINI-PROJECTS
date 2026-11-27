namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Projectile-hit artwork for the lagoon through the jade temple.</summary>
    internal static partial class DefenseHitDesign
    {
        /// <summary>Returns the local landscape response for one of the ten themed environments.</summary>
        internal static HitLook GroupB(string id)
        {
            switch (id)
            {
                // Elongated mint rings spread on the shallow water beside the coral.
                case "lagoon":
                    return new HitLook("Mercan Kıyısında Dalgalar", Shape.Ring, Motion.Ripple,
                        new Color32(214, 255, 242, 255), new Color32(65, 223, 209, 255),
                        .23f, 1, 45f, 9f, 20f, 4, .68f);

                // Cold shards shoot inward from the blue ice shelf and vanish quickly.
                case "glacier":
                    return new HitLook("Buz Kıvılcımları", Shape.Shard, Motion.Flash,
                        new Color32(227, 253, 255, 255), new Color32(35, 135, 250, 255),
                        .19f, 1, 23f, 55f, 119f, 6, .46f);

                // Orchid petals drift from the greenhouse flowers with an unhurried sway.
                case "orchid":
                    return new HitLook("Seradan Uçuşan Taç Yapraklar", Shape.Petal, Motion.Sway,
                        new Color32(255, 208, 235, 255), new Color32(233, 91, 187, 255),
                        .21f, 1, 27f, 61f, 130f, 8, .84f);

                // Enamel squares hop away from the wooden toy workbench.
                case "toy":
                    return new HitLook("Sıçrayan Oyuncak Küpleri", Shape.Square, Motion.Hop,
                        new Color32(255, 208, 73, 255), new Color32(57, 174, 227, 255),
                        .78f, -1, 24f, 60f, 122f, 7, .72f);

                // Matcha steam curls over the tea shelf in pale celadon.
                case "tea":
                    return new HitLook("Matcha Buharı", Shape.Wave, Motion.Rise,
                        new Color32(233, 255, 212, 255), new Color32(110, 185, 109, 255),
                        .76f, -1, 34f, 78f, 37f, 4, .91f);

                // Copper-edged cocoa seeds tumble from the ripened pod.
                case "cocoa":
                    return new HitLook("Kakao Çekirdekleri", Shape.Seed, Motion.Spin,
                        new Color32(250, 185, 108, 255), new Color32(137, 64, 36, 255),
                        .18f, 1, 24f, 48f, 156f, 7, .73f);

                // Caramel swirls gleam beside the oven and recede at their source.
                case "waffle":
                    return new HitLook("Karamel Pırıltısı", Shape.Arc, Motion.Pulse,
                        new Color32(255, 236, 147, 255), new Color32(255, 154, 42, 255),
                        .77f, -1, 34f, 24f, 45f, 5, .62f);

                // Fine cobalt strokes circle out from the hand-painted porcelain.
                case "porcelain":
                    return new HitLook("Kobalt Fırça İzleri", Shape.Bar, Motion.Orbit,
                        new Color32(224, 246, 255, 255), new Color32(60, 91, 210, 255),
                        .19f, 1, 26f, 26f, 61f, 6, .70f);

                // A string of warm paper lanterns glides out toward the center of the street.
                case "paper":
                    return new HitLook("Süzülen Kâğıt Fenerler", Shape.Hex, Motion.Glide,
                        new Color32(255, 211, 132, 255), new Color32(237, 89, 54, 255),
                        .81f, -1, 29f, 43f, 147f, 5, .80f);

                // Jade facets light up in a compact fan beside the temple stonework.
                case "jade":
                    return new HitLook("Yeşim Taşının Işığı", Shape.Diamond, Motion.Pulse,
                        new Color32(208, 255, 236, 255), new Color32(36, 194, 135, 255),
                        .21f, 1, 36f, 47f, 70f, 5, .56f);

                default:
                    return null;
            }
        }
    }
}
