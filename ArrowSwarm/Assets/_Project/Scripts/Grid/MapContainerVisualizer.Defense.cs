namespace ArrowSwarm.Grid
{
    using ArrowSwarm.Core;
    using ArrowSwarm.Path;
    using UnityEngine;

    /// <summary>Renders the catalog track and grid over the existing map coordinates.</summary>
    public partial class MapContainerVisualizer
    {
        private DefenseTheme _defenseTheme;
        private Sprite _defenseGridSprite;
        private SpriteRenderer _roadEdge;
        private SpriteRenderer _roadHighlight;
        private SpriteRenderer _road;
        private SpriteRenderer _roadGridTrim;

        /// <summary>Visible outside edge of the current themed track.</summary>
        public SpriteRenderer DefenseRoadEdge => _roadEdge;

        private void BuildDefenseLayers(DefenseTheme theme, Vector2 center, Vector2 innerSize, float trackWidth)
        {
            if (_defenseTheme != theme)
            {
                ReleaseDefenseGridSprite();
                _defenseTheme = theme;
                _defenseGridSprite = CreateDefenseGridSprite(theme);
            }

            if (_outerContainerRenderer != null) _outerContainerRenderer.enabled = false;
            if (_rimRenderer != null) _rimRenderer.enabled = false;
            if (_shadowRenderer != null) _shadowRenderer.enabled = false;
            if (_trailRoot != null) _trailRoot.gameObject.SetActive(false);

            EnsureCardLayer(ref _innerGridRenderer, "Layer3_InnerGridCard", center,
                innerSize, Color.white, _layer3SortingOrder, 28f);
            _innerGridRenderer.sprite = _defenseGridSprite;
            DrawDefenseTrack(theme, center, innerSize, trackWidth);
        }

        private void DrawDefenseTrack(DefenseTheme theme, Vector2 center, Vector2 innerSize, float width)
        {
            // Nested cards keep the track continuous at the portal and the rim the same width around corners.
            float radius = PathManager.Instance.CornerRadius + width * 0.5f;
            Vector2 outerSize = innerSize + Vector2.one * (width * 2f);
            float rim = width * 0.036f;
            EnsureRoadCard(ref _roadEdge, "DefenseRoadEdge", theme.RoadEdge, _layer2SortingOrder - 2,
                center, outerSize, radius);
            EnsureRoadCard(ref _roadHighlight, "DefenseRoadHighlight", theme.RoadHighlight, _layer2SortingOrder - 1,
                center, outerSize - Vector2.one * rim, radius - rim * 0.5f);
            EnsureRoadCard(ref _road, "DefenseRoad", theme.Road, _layer2SortingOrder,
                center, outerSize - Vector2.one * (2f * rim), radius - rim);
            EnsureRoadCard(ref _roadGridTrim, "DefenseRoadGridTrim", theme.RoadHighlight, _layer2SortingOrder + 1,
                center, innerSize + Vector2.one * (rim * 2f), 0.18f + rim);
        }

        private void EnsureRoadCard(ref SpriteRenderer renderer, string name, Color color, int sortingOrder,
            Vector2 center, Vector2 size, float radius)
        {
            const float spriteRadius = 40f;
            const float pixelsPerUnit = 100f;
            float scale = radius * pixelsPerUnit / spriteRadius;
            EnsureCardLayer(ref renderer, name, center, size / scale, color, sortingOrder, spriteRadius);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void ClearDefenseLayers()
        {
            if (_defenseTheme == null) return;
            if (_innerGridRenderer != null)
            {
                _innerGridRenderer.enabled = false;
                _innerGridRenderer.sprite = null;
            }
            _roadEdge.enabled = _roadHighlight.enabled = _road.enabled = _roadGridTrim.enabled = false;
            ReleaseDefenseGridSprite();
        }

        private void ReleaseDefenseGridSprite()
        {
            _defenseTheme = null;
            if (_defenseGridSprite == null) return;
            Destroy(_defenseGridSprite.texture);
            Destroy(_defenseGridSprite);
            _defenseGridSprite = null;
        }

        private static Sprite CreateDefenseGridSprite(DefenseTheme theme)
        {
            const int size = 128;
            const float radius = 18f;
            const float half = size * 0.5f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Defense Grid " + theme.Id,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                Color32 color = Color.Lerp(theme.GridBottom, theme.GridTop, y / (size - 1f));
                float dy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float distance = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude - radius;
                    color.a = (byte)(255f * Mathf.Clamp01(0.5f - distance));
                    pixels[y * size + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
