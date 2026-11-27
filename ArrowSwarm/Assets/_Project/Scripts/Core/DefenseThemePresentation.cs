namespace ArrowSwarm.Core
{
    using System;
    using ArrowSwarm.Data;
    using ArrowSwarm.UI;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Streams the selected Defense appearance onto authored scene bindings.</summary>
    [DisallowMultipleComponent]
    public sealed partial class DefenseThemePresentation : MonoBehaviour
    {
        [SerializeField] private DefenseThemeCatalog _catalog;
        [SerializeField] private UnityEngine.Camera _camera;
        [SerializeField] private SpriteRenderer _backdrop;
        [SerializeField] private Image[] _hudFrames = Array.Empty<Image>();
        [SerializeField] private Image _pauseFace;
        [SerializeField] private TMP_Text[] _hudLabels = Array.Empty<TMP_Text>();
        [SerializeField] private Shader _hudPaletteShader;

        private static readonly int RimPalette = Shader.PropertyToID("_RimPalette");
        private static readonly int InkPalette = Shader.PropertyToID("_InkPalette");
        private static readonly int PauseArtwork = Shader.PropertyToID("_PauseArtwork");
        private static readonly int DarkFill = Shader.PropertyToID("_DarkFill");
        private static DefenseThemePresentation _active;
        private DefenseTheme _theme;
        private Material _frameMaterial;
        private Material _pauseMaterial;
        private Material _hpMaterial;
        private Material[] _originalFrameMaterials;
        private Material _originalPauseMaterial;
        private Color[] _originalLabelColors;
        private bool _hudDirty;
        private Vector3 _lastBackdropScale;

        /// <summary>Appearance of the current Defense attempt, or null outside its scene.</summary>
        public static DefenseTheme Current => _active != null ? _active._theme : null;

        /// <summary>Notifies persistent Defense world renderers when the scene releases its appearance.</summary>
        public static event Action OnThemeCleared;

        /// <summary>Inspector-authored level rotation used by this scene.</summary>
        public DefenseThemeCatalog Catalog => _catalog;

        /// <summary>Reuses the classic dark HP outline at a thinner width on themed tracks.</summary>
        public static Material GetHealthMaterial(Material original)
        {
            if (_active == null || original == null) return original;
            if (_active._hpMaterial == null)
            {
                _active._hpMaterial = new Material(original) { name = "Defense HP Outline" };
                _active._hpMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.18f);
                _active._hpMaterial.DisableKeyword("UNDERLAY_ON");
            }
            return _active._hpMaterial;
        }

        private void OnEnable()
        {
            _active = this;
            _originalFrameMaterials = new Material[_hudFrames.Length];
            _originalLabelColors = new Color[_hudLabels.Length];
            for (int i = 0; i < _hudFrames.Length; i++)
                if (_hudFrames[i] != null) _originalFrameMaterials[i] = _hudFrames[i].material;
            for (int i = 0; i < _hudLabels.Length; i++)
                if (_hudLabels[i] != null) _originalLabelColors[i] = _hudLabels[i].color;
            if (_pauseFace != null) _originalPauseMaterial = _pauseFace.material;
            Arrow.ArrowCombo.OnProjectileHit += OnLandscapeHit;
            LevelManager.OnLevelLoading += ApplyLevel;
            ThemeManager.OnThemeChanged += OnGlobalThemeChanged;
        }

        private void OnDisable()
        {
            Arrow.ArrowCombo.OnProjectileHit -= OnLandscapeHit;
            ResetSpores();
            LevelManager.OnLevelLoading -= ApplyLevel;
            ThemeManager.OnThemeChanged -= OnGlobalThemeChanged;
            if (_active != this) return;
            _active = null;
            ClearTheme();
        }

        private void ClearTheme()
        {
            if (_theme == null) return;
            _theme = null;
            if (_backdrop != null)
            {
                _backdrop.enabled = false;
                _backdrop.sprite = null;
            }
            for (int i = 0; i < _hudFrames.Length; i++)
                if (_hudFrames[i] != null) RestoreFrame(_hudFrames[i], _originalFrameMaterials[i]);
            if (_pauseFace != null) RestoreFrame(_pauseFace, _originalPauseMaterial);
            for (int i = 0; i < _hudLabels.Length; i++)
                if (_hudLabels[i] != null) RestoreLabel(_hudLabels[i], _originalLabelColors[i]);
            OnThemeCleared?.Invoke();
        }

        private void OnDestroy()
        {
            SelectHitDesign(null);
            ReleaseSporeArt();
            if (_frameMaterial != null) Destroy(_frameMaterial);
            if (_pauseMaterial != null) Destroy(_pauseMaterial);
            if (_hpMaterial != null) Destroy(_hpMaterial);
        }

        private void ApplyLevel(int level)
        {
            ResetSpores();
            var nextTheme = ResolveTheme(level);
            SelectHitDesign(nextTheme?.Id);
            bool paletteChanged = (_theme == null) != (nextTheme == null);
            if (nextTheme == null) ClearTheme();
            else _theme = nextTheme;
            if (paletteChanged && ThemeManager.HasInstance) ThemeManager.Instance.ApplyCurrentTheme();
            if (_theme == null) return;
            if (_camera != null) _camera.backgroundColor = _theme.Ground;
            if (_backdrop != null)
            {
                _backdrop.sprite = _theme.Terrain;
                _backdrop.enabled = _theme.Terrain != null;
                ScaleBackdrop();
            }
            _hudDirty = true;
        }

        private void OnGlobalThemeChanged(ThemeMode mode)
        {
            if (_theme == null) return;
            if (_camera != null) _camera.backgroundColor = _theme.Ground;
            _hudDirty = true;
        }

        private void LateUpdate()
        {
            if (_theme == null) return;
            ScaleBackdrop();
            if (_activeSpores > 0) UpdateSpores();
            if (!_hudDirty) return;
            _hudDirty = false;
            ApplyHud();
        }

        private void ScaleBackdrop()
        {
            if (_camera == null || _backdrop == null || _backdrop.sprite == null) return;
            Vector3 size = _backdrop.sprite.bounds.size;
            float viewHeight = _camera.orthographicSize * 2f;
            float scale = Mathf.Max(viewHeight / size.y, viewHeight * _camera.aspect / size.x);
            Vector3 target = new Vector3(scale, scale, 1f);
            if (target == _lastBackdropScale) return;
            _lastBackdropScale = target;
            _backdrop.transform.localScale = target;
        }

        private void ApplyHud()
        {
            if (_hudPaletteShader != null)
            {
                if (_frameMaterial == null) _frameMaterial = MakeMaterial("Defense HUD Frame", false);
                if (_pauseMaterial == null) _pauseMaterial = MakeMaterial("Defense Pause Artwork", true);
                ApplyPalette(_frameMaterial);
                ApplyPalette(_pauseMaterial);
                foreach (Image frame in _hudFrames)
                    if (frame != null) frame.material = _frameMaterial;
                if (_pauseFace != null) _pauseFace.material = _pauseMaterial;
            }
            Color ink = _theme.Ink;
            foreach (TMP_Text label in _hudLabels)
            {
                if (label == null) continue;
                ink.a = label.color.a;
                label.color = ink;
            }
        }
        private Material MakeMaterial(string name, bool pause)
        {
            var material = new Material(_hudPaletteShader) { name = name };
            material.SetFloat(PauseArtwork, pause ? 1f : 0f);
            return material;
        }

        private void ApplyPalette(Material material)
        {
            Color.RGBToHSV(_theme.Rim, out float rimHue, out float rimSat, out _);
            Color.RGBToHSV(_theme.Ink, out float inkHue, out float inkSat, out _);
            material.SetVector(RimPalette, new Vector4(rimHue, rimSat, 0f, 0f));
            material.SetVector(InkPalette, new Vector4(inkHue, inkSat, 0f, 0f));
            material.SetFloat(DarkFill, 0f);
        }

        private static void RestoreFrame(Image frame, Material material)
        {
            frame.material = material;
            if (frame.TryGetComponent<ThemedUIElement>(out var binding)) binding.ApplyCurrentTheme();
        }

        private static void RestoreLabel(TMP_Text label, Color color)
        {
            label.color = color;
            if (label.TryGetComponent<ThemedUIElement>(out var binding)) binding.ApplyCurrentTheme();
        }
    }
}
