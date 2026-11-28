namespace ArrowSwarm.Puzzle
{
    using ArrowSwarm.Data;
    using ArrowSwarm.Modes;
    using UnityEngine;

    /// <summary>Soft single-ink imprint of the complete Shapes puzzle on its existing board material.</summary>
    public sealed partial class PuzzleBoardSurface
    {
        [Header("Shapes Silhouette")]
        [SerializeField] private Color _lightSilhouetteTint;
        [SerializeField] private Color _darkSilhouetteTint;
        [Tooltip("How much of the shape's own arrow palette to mix into the board's silhouette ink.")]
        [SerializeField, Range(0f, 1f)] private float _shapeInkInfluence;

        private static readonly int SilhouetteMask = Shader.PropertyToID("_SilhouetteMask");
        private static readonly int SilhouetteTint = Shader.PropertyToID("_SilhouetteTint");
        private Texture2D _silhouetteMask;
        private Color _levelInk, _previousTint;

        private void PrepareSilhouette(PuzzleLevel level)
        {
            // Empty border keeps tips and cutouts round, including shapes touching the grid edges.
            int width = level.Width + 2, height = level.Height + 2;
            if (_silhouetteMask == null)
            {
                _silhouetteMask = new Texture2D(width, height, TextureFormat.Alpha8, false, true)
                {
                    name = "Shapes occupancy",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
            }
            else if (_silhouetteMask.width != width || _silhouetteMask.height != height)
                _silhouetteMask.Reinitialize(width, height);

            var pixels = _silhouetteMask.GetRawTextureData<byte>();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = 0;
            int count = 0;
            Color sum = Color.clear;
            foreach (var arrow in level.Arrows)
            {
                foreach (var point in arrow.Points)
                    pixels[(point.y + 1) * width + point.x + 1] = 255;
                sum += arrow.Color * arrow.Points.Count;
                count += arrow.Points.Count;
            }
            _levelInk = sum / Mathf.Max(1, count);
            _silhouetteMask.Apply(false, false);
            _cardProperties.SetTexture(SilhouetteMask, _silhouetteMask);
            _previousTint.a = -1f;
        }

        private void UpdateSilhouetteTint(ThemeMode theme)
        {
            var session = PuzzleSession.Active;
            if (session == null || _displayedLevel == null) return;
            Color tint = theme == ThemeMode.Dark ? _darkSilhouetteTint : _lightSilhouetteTint;
            Color levelColor = session.Config.ThemeColor(_levelInk, theme);
            Color ink = Color.Lerp(tint, levelColor, _shapeInkInfluence);
            ink.a = tint.a * session.Remaining / Mathf.Max(1, _displayedLevel.Arrows.Count);
            if (_previousTint == ink) return;
            _previousTint = ink;
            _cardProperties.SetColor(SilhouetteTint, ink);
            _innerCard.SetPropertyBlock(_cardProperties);
        }

        private void OnDestroy()
        {
            if (_silhouetteMask == null) return;
            if (Application.isPlaying) Destroy(_silhouetteMask);
            else DestroyImmediate(_silhouetteMask);
        }
    }
}
