namespace ArrowSwarm.Modes.Editor
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Chooses distinct pigments and prioritizes varied, long strokes at the campaign's cell size.</summary>
    internal static class ColorShiftBoardStyle
    {
        private static readonly uint[,] Pigments =
        {
            { 0x06B5A1, 0xF148C0, 0xF1A410, 0x4963F8 },
            { 0x138FF0, 0xFA536C, 0x61BE25, 0xBB51E4 },
            { 0x0FB7A0, 0xFF7D22, 0x9650F0, 0xF53E76 },
            { 0x5568F9, 0xE8AC16, 0x199F86, 0xE947B4 },
            { 0xFB5867, 0x1AA9ED, 0xB950EA, 0x68BE20 },
            { 0xAA42F1, 0xED931A, 0x078FB9, 0xE93E82 },
            { 0x339FE5, 0xE537A0, 0xE3A918, 0x16AF62 },
            { 0x04AE98, 0xF65B55, 0x7363F7, 0xE6A719 },
            { 0x6251F2, 0xFE7255, 0x2EB494, 0xE948AD },
            { 0xF04EA0, 0x30ACE3, 0xFA9E17, 0x34AD67 },
            { 0xF1664C, 0x2C84E8, 0x7AB926, 0xA951DE },
            { 0x109FC7, 0xE49918, 0xE8449F, 0x6F58E9 },
        };

        internal static Color[] Palette(int number, int count)
        {
            int progression = (number - 1) / 5;
            int row = (progression * 7 + (number - 1) % 5) % Pigments.GetLength(0);
            var colors = new Color[count];
            for (int i = 0; i < count; i++)
            {
                uint rgb = Pigments[row, i];
                colors[i] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            }
            return colors;
        }

        internal static List<PuzzleArrowData> Draw(Color[,] canvas, int number, int attempt, int seed)
        {
            int profile = (number - 1) % 3;
            int area = canvas.GetLength(0) * canvas.GetLength(1);
            int ideal = (area <= 115 ? 11 : area <= 220 ? 14 : 17) + profile * 2;
            float straight = profile == 0 ? .83f : profile == 1 ? .71f : .99f;
            return new ShapesBrushPaths(canvas, seed, straight, profile == 1 ? 5 : 4, minimumRun: 2)
                .Draw(ideal + attempt % 5 - 2);
        }

        internal static float PaintBalance(int[] painted, int area)
        {
            float uneven = 0f;
            foreach (int cells in painted)
            {
                if (cells == 0) return -1f;
                uneven += Mathf.Abs(cells / (float)area - 1f / painted.Length);
            }
            return 1f - .5f * uneven;
        }

        internal static float FlowScore(List<PuzzleArrowData> paths)
        {
            float longStrokes = 0f, wiggles = 0f;
            foreach (var p in paths)
            {
                if (p.Points.Count >= 9) longStrokes++;
                var previous = p.Points[1] - p.Points[0];
                int run = 1;
                for (int k = 2; k < p.Points.Count; k++)
                {
                    var direction = p.Points[k] - p.Points[k - 1];
                    if (direction == previous) { run++; continue; }
                    if (run == 1 && k > 2) wiggles++;
                    run = 1; previous = direction;
                }
            }
            return (longStrokes - wiggles * .31f) / paths.Count;
        }
    }
}
