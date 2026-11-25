namespace ArrowSwarm.Puzzle
{
    using System.Collections;
    using System.Collections.Generic;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Modes;
    using UnityEngine;

    /// <summary>
    /// Shapes board art: a faint mosaic of the shape under the arrows, a flash on cells an arrow leaves, and a
    /// colour-wave reveal of the finished picture when the board is cleared. Purely visual.
    /// </summary>
    public sealed class ShapeSilhouette : MonoBehaviour
    {
        [SerializeField] private Sprite _cellSprite;
        [Tooltip("Unlit sprite material (the arrow heads' material) so tiles keep their true colour without 2D lights.")]
        [SerializeField] private Material _cellMaterial;
        [SerializeField] private int _sortingOrder = -5;
        [SerializeField, Range(.5f, 1f)] private float _cellScale = .9f;
        [Header("Ghost")]
        [SerializeField, Range(0f, 1f)] private float _lightGhostAlpha = .2f;
        [SerializeField, Range(0f, 1f)] private float _darkGhostAlpha = .26f;
        [Header("Clear Flash")]
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = .7f;
        [SerializeField, Min(.01f)] private float _flashSeconds = .45f;
        [Header("Sparkles")]
        [SerializeField] private Sprite _sparkleSprite;
        [SerializeField, Min(.05f)] private float _sparkleSeconds = .38f;
        [SerializeField, Min(.1f)] private float _sparkleSize = 1.8f;
        [SerializeField, Range(0, 24)] private int _revealSparkles = 10;
        [Header("Reveal")]
        [SerializeField, Min(0f)] private float _waveSeconds = .55f;
        [SerializeField, Min(.01f)] private float _cellPopSeconds = .28f;
        [SerializeField, Min(0f)] private float _pulseSeconds = .4f;
        [SerializeField, Min(1f)] private float _pulseScale = 1.035f;
        [SerializeField, Min(0f)] private float _holdSeconds = .45f;

        private readonly List<SpriteRenderer> _cells = new List<SpriteRenderer>();
        private readonly Dictionary<Vector2Int, int> _byCell = new Dictionary<Vector2Int, int>();
        private Vector2Int[] _coords = new Vector2Int[0];
        private Color[] _rawColors = new Color[0];
        private float[] _flash = new float[0];
        private int _count, _width, _height;
        private PuzzleConfig _config;
        private bool _flashing, _revealed;

        private float GhostAlpha => ThemeManager.IsDark ? _darkGhostAlpha : _lightGhostAlpha;

        private void OnEnable() => ThemeManager.OnThemeChanged += HandleTheme;
        private void OnDisable() => ThemeManager.OnThemeChanged -= HandleTheme;

        /// <summary>Builds the mosaic for a level (cell union of every arrow), reusing pooled tiles.</summary>
        public void Setup(PuzzleLevel level, PuzzleConfig config)
        {
            StopAllCoroutines();
            transform.localScale = Vector3.one;
            _config = config; _revealed = false; _flashing = false;
            for (int i = 0; i < _sparkles.Count; i++) { _sparkleAge[i] = _sparkleSeconds; _sparkles[i].gameObject.SetActive(false); }
            _byCell.Clear();
            bool shapes = level != null && level.Mode == GameModeId.Shapes;
            var coords = new List<Vector2Int>(); var colors = new List<Color>();
            if (shapes)
                foreach (var arrow in level.Arrows)
                    foreach (var cell in arrow.Points)
                        if (!_byCell.ContainsKey(cell)) { _byCell[cell] = coords.Count; coords.Add(cell); colors.Add(arrow.Color); }
            _count = coords.Count; _coords = coords.ToArray(); _rawColors = colors.ToArray(); _flash = new float[_count];
            _width = shapes ? level.Width : 0; _height = shapes ? level.Height : 0;
            var origin = new Vector3(-(_width - 1) * .5f, -(_height - 1) * .5f, 0f);
            while (_cells.Count < _count) _cells.Add(CreateCell(_cells.Count));
            for (int i = 0; i < _cells.Count; i++)
            {
                bool active = i < _count;
                _cells[i].gameObject.SetActive(active);
                if (!active) continue;
                _cells[i].transform.localPosition = origin + new Vector3(_coords[i].x, _coords[i].y, 0f);
                _cells[i].transform.localScale = Vector3.one * _cellScale;
                Paint(i, GhostAlpha);
            }
        }

        /// <summary>Briefly brightens the cells a launched arrow just vacated and twinkles at its head.</summary>
        public void OnArrowCleared(PuzzleArrowData arrow)
        {
            if (arrow == null || _revealed) return;
            foreach (var cell in arrow.Points) if (_byCell.TryGetValue(cell, out int i)) _flash[i] = 1f;
            _flashing = true;
            Sparkle(arrow.Head, Color.white, 1f);
        }

        private readonly List<SpriteRenderer> _sparkles = new List<SpriteRenderer>();
        private readonly List<float> _sparkleAge = new List<float>();
        private readonly List<float> _sparkleScale = new List<float>();

        /// <summary>Plays one short twinkle centred on a grid cell (respects the player's VFX toggle).</summary>
        public void Sparkle(Vector2Int cell, Color tint, float scale)
        {
            if (_sparkleSprite == null) return;
            if (DataManager.HasInstance && DataManager.Instance.PlayerData != null && !DataManager.Instance.PlayerData.vfxEnabled) return;
            int slot = _sparkleAge.FindIndex(age => age >= _sparkleSeconds);
            if (slot < 0)
            {
                var go = new GameObject("Sparkle") { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = _sparkleSprite; r.sortingOrder = 40;
                if (_cellMaterial != null) r.sharedMaterial = _cellMaterial;
                _sparkles.Add(r); _sparkleAge.Add(0f); _sparkleScale.Add(1f);
                slot = _sparkles.Count - 1;
            }
            var origin = new Vector3(-(_width - 1) * .5f, -(_height - 1) * .5f, 0f);
            _sparkles[slot].transform.localPosition = origin + new Vector3(cell.x, cell.y, 0f);
            _sparkles[slot].color = tint;
            _sparkles[slot].gameObject.SetActive(true);
            _sparkleAge[slot] = 0f; _sparkleScale[slot] = scale;
        }

        private void UpdateSparkles()
        {
            for (int i = 0; i < _sparkles.Count; i++)
            {
                if (_sparkleAge[i] >= _sparkleSeconds) continue;
                _sparkleAge[i] += Time.deltaTime;
                float p = Mathf.Clamp01(_sparkleAge[i] / _sparkleSeconds);
                var t = _sparkles[i].transform;
                t.localScale = Vector3.one * (_sparkleSize * _sparkleScale[i] * Mathf.Sin(p * Mathf.PI));
                t.localRotation = Quaternion.Euler(0f, 0f, 90f * p);
                if (p >= 1f) _sparkles[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Colour wave from the top-left, a pop per tile, then a gentle pulse of the whole picture.</summary>
        public IEnumerator Reveal()
        {
            if (_count == 0) yield break;
            _revealed = true; _flashing = false;
            float span = Mathf.Max(1f, _width + _height - 2f), ghost = GhostAlpha;
            float total = _waveSeconds + _cellPopSeconds;
            for (float t = 0f; t < total + Time.deltaTime; t += Time.deltaTime)
            {
                for (int i = 0; i < _count; i++)
                {
                    float delay = (_coords[i].x + (_height - 1 - _coords[i].y)) / span * _waveSeconds;
                    float p = Mathf.Clamp01((t - delay) / _cellPopSeconds);
                    Paint(i, Mathf.Lerp(ghost, 1f, p));
                    _cells[i].transform.localScale = Vector3.one * (_cellScale * (1f + .18f * Mathf.Sin(p * Mathf.PI)));
                }
                yield return null;
            }
            for (int i = 0; i < _count; i++) { Paint(i, 1f); _cells[i].transform.localScale = Vector3.one * _cellScale; }
            for (int k = 0; k < _revealSparkles; k++) Sparkle(_coords[Random.Range(0, _count)], Color.white, Random.Range(.8f, 1.4f));
            for (float t = 0f; t < _pulseSeconds; t += Time.deltaTime)
            {
                transform.localScale = Vector3.one * Mathf.Lerp(1f, _pulseScale, Mathf.Sin(t / _pulseSeconds * Mathf.PI));
                yield return null;
            }
            transform.localScale = Vector3.one;
            if (_holdSeconds > 0f) yield return new WaitForSeconds(_holdSeconds);
        }

        private void Update()
        {
            UpdateSparkles();
            if (!_flashing) return;
            bool any = false; float ghost = GhostAlpha, step = Time.deltaTime / _flashSeconds;
            for (int i = 0; i < _count; i++)
            {
                if (_flash[i] <= 0f) continue;
                _flash[i] = Mathf.Max(0f, _flash[i] - step);
                Paint(i, Mathf.Lerp(ghost, _flashAlpha, _flash[i] * _flash[i]));
                any |= _flash[i] > 0f;
            }
            _flashing = any;
        }

        private void HandleTheme(ThemeMode theme)
        {
            float alpha = _revealed ? 1f : GhostAlpha;
            for (int i = 0; i < _count; i++) Paint(i, alpha);
        }

        private void Paint(int i, float alpha)
        {
            Color c = _config != null ? _config.ThemeColor(_rawColors[i], ThemeManager.CurrentTheme) : _rawColors[i];
            c.a = alpha;
            _cells[i].color = c;
        }

        private SpriteRenderer CreateCell(int index)
        {
            var go = new GameObject("Cell " + index) { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = _cellSprite;
            if (_cellMaterial != null) renderer.sharedMaterial = _cellMaterial;
            renderer.sortingOrder = _sortingOrder;
            return renderer;
        }
    }
}
