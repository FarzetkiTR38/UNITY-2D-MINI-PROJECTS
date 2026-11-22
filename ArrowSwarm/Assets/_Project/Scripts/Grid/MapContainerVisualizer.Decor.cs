namespace ArrowSwarm.Grid
{
    using System.Collections.Generic;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Board depth and path detail: a soft drop shadow and a rim under the inner grid card, and a dashed
    /// trail along the middle of the mob channel. All procedural and themed; sprites are cached.
    /// </summary>
    public partial class MapContainerVisualizer
    {
        [Header("Board Depth")]
        [SerializeField] private Color _shadowColor = new Color(0.35f, 0.25f, 0.12f, 0.16f);
        [SerializeField] private Color _darkShadowColor = new Color(0f, 0f, 0f, 0.45f);
        [SerializeField] private Color _rimColor = new Color(0.86f, 0.80f, 0.71f, 1f);
        [SerializeField] private Color _darkRimColor = new Color(0.20f, 0.25f, 0.40f, 1f);
        [SerializeField, Tooltip("Shadow offset in grid spacing units.")] private float _shadowOffset = 0.14f;
        [SerializeField, Tooltip("Rim thickness in grid spacing units.")] private float _rimThickness = 0.07f;
        [SerializeField] private int _shadowSortingOrder = -11;
        [SerializeField] private int _rimSortingOrder = -10;

        [Header("Path Trail")]
        [SerializeField] private Color _trailColor = new Color(0.80f, 0.74f, 0.64f, 0.75f);
        [SerializeField] private Color _darkTrailColor = new Color(0.22f, 0.27f, 0.42f, 0.85f);
        [SerializeField, Tooltip("Dash length in grid spacing units.")] private float _dashLength = 0.26f;
        [SerializeField, Tooltip("Gap between dashes in grid spacing units.")] private float _dashGap = 0.22f;
        [SerializeField, Tooltip("Dash thickness in grid spacing units.")] private float _dashThickness = 0.08f;
        [SerializeField] private int _trailSortingOrder = -8;

        private static readonly Dictionary<float, Sprite> CardSprites = new Dictionary<float, Sprite>();
        private static Sprite _dashSprite;
        private SpriteRenderer _shadowRenderer;
        private SpriteRenderer _rimRenderer;
        private readonly List<SpriteRenderer> _dashes = new List<SpriteRenderer>();
        private int _activeDashes;
        private Transform _trailRoot;

        private static Sprite GetCardSprite(float cornerRadius)
        {
            if (!CardSprites.TryGetValue(cornerRadius, out var sprite) || sprite == null)
                CardSprites[cornerRadius] = sprite = ProceduralSpriteUtility.CreateRoundedRectangleSprite(256, 256, cornerRadius, Color.white);
            return sprite;
        }

        private void BuildDecor(Vector2 center, Vector2 innerSize, float spacing, bool isDark)
        {
            float rim = _rimThickness * spacing * 2f;
            EnsureCardLayer(ref _shadowRenderer, "Layer3_Shadow", center + new Vector2(0f, -_shadowOffset * spacing),
                innerSize + new Vector2(rim, rim), isDark ? _darkShadowColor : _shadowColor, _shadowSortingOrder, 34f);
            EnsureCardLayer(ref _rimRenderer, "Layer3_Rim", center, innerSize + new Vector2(rim, rim),
                isDark ? _darkRimColor : _rimColor, _rimSortingOrder, 30f);
            BuildTrail(spacing, isDark);
        }

        private void BuildTrail(float spacing, bool isDark)
        {
            _activeDashes = 0;
            var path = ArrowSwarm.Path.PathManager.HasInstance ? ArrowSwarm.Path.PathManager.Instance.Waypoints : null;
            if (path != null && path.Count >= 2)
            {
                if (_dashSprite == null) _dashSprite = ProceduralSpriteUtility.CreateRoundedRectangleSprite(64, 64, 30f, Color.white);
                if (_trailRoot == null)
                {
                    var existing = transform.Find("PathTrail");
                    _trailRoot = existing != null ? existing : new GameObject("PathTrail").transform;
                    _trailRoot.SetParent(transform, false);
                }
                float dash = _dashLength * spacing, step = (_dashLength + _dashGap) * spacing, thick = _dashThickness * spacing;
                Color color = isDark ? _darkTrailColor : _trailColor;
                for (int i = 0; i < path.Count - 1; i++)
                {
                    Vector2 a = path[i], b = path[i + 1];
                    float length = Vector2.Distance(a, b);
                    if (length < 0.001f) continue;
                    Vector2 dir = (b - a) / length;
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    // Start half a gap in so dashes never pile up on the corners.
                    for (float d = _dashGap * spacing * 0.5f; d + dash <= length; d += step)
                        PlaceDash(a + dir * (d + dash * 0.5f), angle, new Vector2(dash, thick), color);
                }
            }
            for (int i = _activeDashes; i < _dashes.Count; i++) if (_dashes[i] != null) _dashes[i].gameObject.SetActive(false);
        }

        private void PlaceDash(Vector2 position, float angle, Vector2 size, Color color)
        {
            SpriteRenderer dash;
            if (_activeDashes < _dashes.Count && _dashes[_activeDashes] != null) dash = _dashes[_activeDashes];
            else
            {
                var go = new GameObject("Dash");
                go.transform.SetParent(_trailRoot, false);
                dash = go.AddComponent<SpriteRenderer>();
                dash.sprite = _dashSprite;
                dash.drawMode = SpriteDrawMode.Sliced;
                if (_activeDashes < _dashes.Count) _dashes[_activeDashes] = dash; else _dashes.Add(dash);
            }
            _activeDashes++;
            dash.gameObject.SetActive(true);
            dash.transform.SetPositionAndRotation(new Vector3(position.x, position.y, 0f), Quaternion.Euler(0f, 0f, angle));
            dash.size = size;
            dash.color = color;
            dash.sortingOrder = _trailSortingOrder;
        }

        private void ApplyDecorColors(bool isDark)
        {
            if (_shadowRenderer != null) _shadowRenderer.color = isDark ? _darkShadowColor : _shadowColor;
            if (_rimRenderer != null) _rimRenderer.color = isDark ? _darkRimColor : _rimColor;
            Color trail = isDark ? _darkTrailColor : _trailColor;
            for (int i = 0; i < _activeDashes && i < _dashes.Count; i++) if (_dashes[i] != null) _dashes[i].color = trail;
        }
    }
}
