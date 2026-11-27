namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Hit designs for the last ten themes in the Defense rotation.</summary>
    internal static partial class DefenseHitDesign
    {
        internal static HitLook GroupC(string id)
        {
            switch (id)
            {
                // Small chips roll up from the carved stone at the right edge.
                case "marble":
                    return new HitLook("Mermer Teras", Shape.Hex, Motion.Hop,
                        new Color32(255, 249, 230, 255), new Color32(179, 203, 228, 255),
                        .84f, -1, 23f, 18f, 86f, 6, .57f);
                // Broad, low pigment streaks follow the sweep of the painted terrain.
                case "paint":
                    return new HitLook("Suluboya Atölyesi", Shape.Wave, Motion.Sway,
                        new Color32(255, 153, 197, 255), new Color32(102, 232, 226, 255),
                        .16f, 1, 36f, 15f, 126f, 5, .74f);
                // Contrasting embroidered dashes trail out of the stitched border.
                case "quilt":
                    return new HitLook("Yama Dünyası", Shape.Bar, Motion.Glide,
                        new Color32(255, 226, 138, 255), new Color32(232, 158, 245, 255),
                        .83f, -1, 22f, 17f, 107f, 8, .64f);
                // A small ascending run rises from the open music box.
                case "music":
                    return new HitLook("Müzik Kutusu", Shape.Note, Motion.Rise,
                        new Color32(255, 230, 147, 255), new Color32(255, 164, 222, 255),
                        .18f, 1, 29f, 29f, 108f, 5, .79f);
                // Sapphire and rose panes catch the light while turning.
                case "stained":
                    return new HitLook("Vitray Galerisi", Shape.Diamond, Motion.Spin,
                        new Color32(109, 228, 255, 255), new Color32(255, 151, 228, 255),
                        .84f, -1, 32f, 18f, 95f, 5, .67f);
                // Meshing brass cogs unwind at the edge of the workshop.
                case "clock":
                    return new HitLook("Saatçi Dükkânı", Shape.Gear, Motion.Spin,
                        new Color32(255, 219, 136, 255), new Color32(255, 154, 76, 255),
                        .15f, 1, 32f, 19f, 98f, 4, .73f);
                // A soft mint-violet curve stretches out over the mountain.
                case "aurora":
                    return new HitLook("Kuzey Işığı Zirvesi", Shape.Arc, Motion.Sway,
                        new Color32(133, 255, 197, 255), new Color32(177, 170, 255, 255),
                        .16f, 1, 43f, 17f, 139f, 4, .84f);
                // A train of green electrical pulses races along the bottom circuitry.
                case "circuit":
                    return new HitLook("Devre Laboratuvarı", Shape.Bolt, Motion.Flash,
                        new Color32(235, 255, 157, 255), new Color32(38, 242, 210, 255),
                        .84f, -1, 26f, 12f, 142f, 7, .49f);
                // Opposing red and blue poles produce a compact circular field.
                case "magnet":
                    return new HitLook("Mıknatıs Fabrikası", Shape.Ring, Motion.Orbit,
                        new Color32(255, 111, 144, 255), new Color32(121, 219, 255, 255),
                        .19f, 1, 34f, 17f, 86f, 5, .64f);
                // Fine launch sparks rise in a tapered amber trail.
                case "rocket":
                    return new HitLook("Roket Üssü", Shape.Star, Motion.Rise,
                        new Color32(255, 231, 137, 255), new Color32(255, 108, 66, 255),
                        .85f, -1, 23f, 26f, 84f, 9, .57f);
                default:
                    return null;
            }
        }
    }
}
