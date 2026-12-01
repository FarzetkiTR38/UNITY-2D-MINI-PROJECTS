namespace ArrowSwarm.Core
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Selects the Defense appearance independently of gameplay maps and progression.</summary>
    [CreateAssetMenu(fileName = "DefenseThemeCatalog", menuName = "ArrowSwarm/Defense Theme Catalog")]
    public sealed class DefenseThemeCatalog : ScriptableObject
    {
        [SerializeField, Min(1)] private int _levelsPerTheme = 5;
        [SerializeField, Min(0)] private int _classicLevels = 5;
        [SerializeField] private DefenseTheme[] _themes = Array.Empty<DefenseTheme>();

        /// <summary>Number of authored themes in rotation order.</summary>
        public int Count => _themes.Length;

        /// <summary>Returns the theme at the given catalog index, or null when it is outside the catalog.</summary>
        public DefenseTheme GetTheme(int index) => index >= 0 && index < Count ? _themes[index] : null;

        /// <summary>Returns the appearance for a one-based level, wrapping after the last batch.</summary>
        public DefenseTheme Resolve(int level)
        {
            if (_themes.Length == 0 || level <= _classicLevels) return null;
            int batch = (level - _classicLevels - 1) / Mathf.Max(1, _levelsPerTheme);
            return _themes[batch % _themes.Length];
        }
    }

    /// <summary>Authoring data for one background, track, HUD palette and actor set.</summary>
    [Serializable]
    public sealed class DefenseTheme
    {
        // The approved preview measures actors in the 473px level-11 reference frame.
        private const float ReferenceUnitsPerPixel = 0.018f;

        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Sprite _terrain;
        [SerializeField] private Sprite _portal;
        [SerializeField] private Rect _portalInterior;
        [SerializeField] private Color _portalInteriorColor;
        [SerializeField] private Sprite _idle;
        [SerializeField] private Sprite[] _walkFrames = Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _walkPeriod = 0.48f;
        [SerializeField, Min(1f)] private float _enemySize = 45f;
        [SerializeField, Min(1f)] private float _walkScale = 1f;
        [SerializeField, Min(0f)] private float _walkVisibleRadius;
        [SerializeField] private Color _ground;
        [SerializeField] private Color _road;
        [SerializeField] private Color _roadEdge;
        [SerializeField] private Color _roadHighlight;
        [SerializeField] private Color _gridTop;
        [SerializeField] private Color _gridBottom;
        [SerializeField] private Color _rim;
        [SerializeField, Range(0f, 1f)] private float _rimSoftening;
        [SerializeField] private Color _ink;
        [SerializeField] private Color _hpColor;

        /// <summary>Stable source-gallery identifier.</summary>
        public string Id => _id;
        /// <summary>Source-gallery name kept for asset authoring.</summary>
        public string DisplayName => _displayName;
        /// <summary>Screen-cover landscape sprite.</summary>
        public Sprite Terrain => _terrain;
        /// <summary>Static portal frame.</summary>
        public Sprite Portal => _portal;
        /// <summary>Optional backing rectangle in normalized portal sprite coordinates.</summary>
        public Rect PortalInterior => _portalInterior;
        /// <summary>Theme color of the opaque backing behind a transparent opening.</summary>
        public Color PortalInteriorColor => _portalInteriorColor;
        /// <summary>Front-facing character portrait and static fallback.</summary>
        public Sprite Idle => _idle;
        /// <summary>Walk cycle in authored frame order.</summary>
        public IReadOnlyList<Sprite> WalkFrames => _walkFrames;
        /// <summary>Seconds per walk cycle.</summary>
        public float WalkPeriod => _walkPeriod;
        /// <summary>Base character size before existing mob and map scaling.</summary>
        public float EnemyWorldSize => _enemySize * ReferenceUnitsPerPixel;
        /// <summary>Walk frame envelope size relative to the tight portrait.</summary>
        public float WalkScale => _walkScale;
        /// <summary>Maximum visible walking radius as a fraction of the authored frame width.</summary>
        public float WalkVisibleRadius => _walkVisibleRadius;
        /// <summary>Camera fallback color.</summary>
        public Color Ground => _ground;
        /// <summary>Track base color.</summary>
        public Color Road => _road;
        /// <summary>Track outer border color.</summary>
        public Color RoadEdge => _roadEdge;
        /// <summary>Track inside border color.</summary>
        public Color RoadHighlight => _roadHighlight;
        /// <summary>Top of the board gradient.</summary>
        public Color GridTop => _gridTop;
        /// <summary>Bottom of the board gradient.</summary>
        public Color GridBottom => _gridBottom;
        /// <summary>Accent for the existing HUD chrome.</summary>
        public Color Rim => _rim;
        /// <summary>Amount of value and chroma reduction for the colored HUD border.</summary>
        public float RimSoftening => _rimSoftening;
        /// <summary>Foreground for the live HUD captions.</summary>
        public Color Ink => _ink;
        /// <summary>Theme color of the enemy health indicator above half health.</summary>
        public Color HpColor => _hpColor;

        /// <summary>Deepens the authored health color within the same hue as the enemy takes damage.</summary>
        public Color GetHpColor(float ratio)
        {
            if (ratio > 0.5f) return _hpColor;

            Color.RGBToHSV(_hpColor, out float hue, out float saturation, out float value);
            bool critical = ratio < 0.25f;
            float tint = Mathf.Lerp(saturation, 1f, critical ? 0.66f : 0.38f);
            Color color = Color.HSVToRGB(hue, tint, value * (critical ? 0.80f : 0.93f));
            color.a = _hpColor.a;
            return color;
        }

        /// <summary>Converts a logical art box size to a uniform SpriteRenderer scale.</summary>
        public static float Fit(Sprite sprite, float worldSize)
        {
            Vector3 size = sprite.bounds.size;
            return worldSize / Mathf.Max(size.x, size.y);
        }
    }
}
