namespace ArrowSwarm.Puzzle
{
    using ArrowSwarm.Data;
    using ArrowSwarm.Modes;
    using UnityEngine;

    /// <summary>Paints the subject's color regions under its arrows on the existing board material.</summary>
    public sealed partial class PuzzleBoardSurface
    {
        [Header("Shapes Silhouette")]
        [SerializeField] private Color _lightSilhouetteTint;
        [SerializeField] private Color _darkSilhouetteTint;
        [Tooltip("How much of the shape's own arrow palette to mix into the board's silhouette ink.")]
        [SerializeField, Range(0f, 1f)] private float _shapeInkInfluence;

        private static readonly int SilhouetteMask = Shader.PropertyToID("_SilhouetteMask");
        private static readonly int SilhouetteOpacity = Shader.PropertyToID("_SilhouetteOpacity");
        private Texture2D _silhouetteMask;
        private ThemeMode _maskTheme;
        private bool _needsPaint;
        private float _previousOpacity;

        private void PrepareSilhouette(PuzzleLevel level)
        {
            // Empty border keeps tips and cutouts round, including shapes touching the grid edges.
            int width = level.Width + 2, height = level.Height + 2;
            if (_silhouetteMask == null)
            {
                _silhouetteMask = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
                {
                    name = "Shapes occupancy",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
            }
            else if (_silhouetteMask.width != width || _silhouetteMask.height != height)
                _silhouetteMask.Reinitialize(width, height);

            _cardProperties.SetTexture(SilhouetteMask, _silhouetteMask);
            _needsPaint = true;
            _previousOpacity = -1f;
        }

        private void UpdateSilhouetteTint(ThemeMode theme)
        {
            var session = PuzzleSession.Active;
            if (session == null || _displayedLevel == null) return;
            Color tint = theme == ThemeMode.Dark ? _darkSilhouetteTint : _lightSilhouetteTint;
            if (_needsPaint || _maskTheme != theme)
            {
                PaintSilhouette(session.Config, theme, tint);
                _needsPaint = false;
                _maskTheme = theme;
            }
            float opacity = tint.a * session.Remaining / Mathf.Max(1, _displayedLevel.Arrows.Count);
            if (_previousOpacity == opacity) return;
            _previousOpacity = opacity;
            _cardProperties.SetFloat(SilhouetteOpacity, opacity);
            _innerCard.SetPropertyBlock(_cardProperties);
        }

        private void PaintSilhouette(PuzzleConfig config, ThemeMode theme, Color tint)
        {
            var pixels = _silhouetteMask.GetRawTextureData<Color32>();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = default;
            int width = _silhouetteMask.width;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            foreach (var arrow in _displayedLevel.Arrows)
            {
                var ink = Color.Lerp(tint, config.ThemeColor(arrow.Color, theme), _shapeInkInfluence);
                if (linear) ink = ink.linear;
                ink.a = 1f;
                Color32 pixel = ink;
                foreach (var point in arrow.Points)
                    pixels[(point.y + 1) * width + point.x + 1] = pixel;
            }
            _silhouetteMask.Apply(false, false);
        }

        private void OnDestroy()
        {
            if (_silhouetteMask == null) return;
            if (Application.isPlaying) Destroy(_silhouetteMask);
            else DestroyImmediate(_silhouetteMask);
        }
    }
}
