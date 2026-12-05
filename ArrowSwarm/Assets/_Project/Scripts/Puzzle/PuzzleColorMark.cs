namespace ArrowSwarm.Puzzle
{
    using UnityEngine;

    /// <summary>Shares four small, high-contrast match symbols between arrow tips and frame exits.</summary>
    internal static class PuzzleColorMark
    {
        private const int Size = 24;
        private static readonly Sprite[] Marks = new Sprite[4];

        internal static SpriteRenderer Create(Transform parent, int order)
        {
            var child = new GameObject("Exit Symbol");
            child.transform.SetParent(parent, false);
            var mark = child.AddComponent<SpriteRenderer>();
            mark.sortingOrder = order;
            return mark;
        }

        internal static void Paint(SpriteRenderer mark, int id, Color onColor, float width)
        {
            if (Marks[0] == null) Build();
            mark.sprite = Marks[id];
            Color linear = onColor.linear;
            float luminance = linear.r * .2126f + linear.g * .7152f + linear.b * .0722f;
            mark.color = luminance >= .20f ? new Color(.045f, .065f, .11f) : Color.white;
            mark.transform.localScale = new Vector3(width, width, 1f);
        }

        private static void Build()
        {
            var atlas = new Texture2D(Size, Size * Marks.Length, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                name = "Color Shift Exit Symbols", hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[Size * Size * Marks.Length];
            for (int mark = 0; mark < Marks.Length; mark++)
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = Mathf.Abs((x + .5f) / Size * 2f - 1f);
                float dy = Mathf.Abs((y + .5f) / Size * 2f - 1f);
                float distance = mark switch
                {
                    0 => Mathf.Sqrt(dx * dx + dy * dy) - .69f,
                    1 => dx + dy - .93f,
                    2 => Mathf.Max(Mathf.Abs(dx - .37f) - .18f, dy - .69f),
                    _ => Mathf.Min(Mathf.Max(dx - .22f, dy - .81f), Mathf.Max(dx - .81f, dy - .22f))
                };
                pixels[(mark * Size + y) * Size + x] = new Color32(255, 255, 255,
                    (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(.5f - distance * Size * .5f)));
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(false, true);
            for (int i = 0; i < Marks.Length; i++)
            {
                Marks[i] = Sprite.Create(atlas, new Rect(0, i * Size, Size, Size), new Vector2(.5f, .5f), Size,
                    0, SpriteMeshType.FullRect);
                Marks[i].hideFlags = HideFlags.HideAndDontSave;
            }
        }
    }
}
