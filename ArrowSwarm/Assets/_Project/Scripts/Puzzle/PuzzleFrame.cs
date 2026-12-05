namespace ArrowSwarm.Puzzle
{
    using System.Collections;
    using ArrowSwarm.Modes;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using UnityEngine;

    /// <summary>Rounded fixed border whose paint flows by a quarter turn, independently of arrows.</summary>
    public sealed partial class PuzzleFrame : MonoBehaviour
    {
        [SerializeField] private LineRenderer[] _walls;
        [Header("Rounded Border")]
        [SerializeField, Min(.01f)] private float _cornerRadius = .8f;
        [SerializeField, Range(2, 24)] private int _cornerSamples = 8;
        [SerializeField, Range(1f, 12f)] private float _samplesPerUnit = 4f;
        [Header("Paint Flow")]
        [Tooltip("Soft transition width in board units; steady wall centers keep their exact logical color.")]
        [SerializeField, Min(.01f)] private float _paintFeather = .35f;
        [SerializeField] private AnimationCurve _flowEasing = AnimationCurve.EaseInOut(0, 0, 1, 1);
        private PuzzleLevel _level;
        private PuzzleConfig _config;
        private ThemeMode _theme;
        private int _generation, _orientation;
        private float _paintOffset, _cornerBlendLength;
        private readonly float[] _wallLengths = new float[4];
        private readonly SpriteRenderer[] _wallSymbols = new SpriteRenderer[4];
        public bool IsAnimating { get; private set; }
        public int VisualOrientation => _orientation;
        public float PaintPhase => _paintOffset;

        private void OnEnable()
        {
            ThemeManager.OnThemeChanged += ApplyTheme;
            ApplyTheme(ThemeManager.CurrentTheme);
        }

        private void OnDisable()
        {
            ThemeManager.OnThemeChanged -= ApplyTheme;
            CancelFlow();
        }

        private void ApplyTheme(ThemeMode theme)
        {
            _theme = theme;
            PaintWalls();
            UpdateWallSymbols();
        }

        /// <summary>Sets level-dependent wall geometry and palette, leaving arrow transforms alone.</summary>
        public void Setup(PuzzleLevel level, PuzzleConfig config)
        {
            _generation++; IsAnimating = false;
            _level = level; _config = config; _orientation = level.InitialOrientation & (PuzzleRules.RotationPeriod(level) - 1);
            _paintOffset = _orientation;
            transform.rotation = Quaternion.identity;
            bool visible = level.Mode == GameModeId.ColorShift;
            if (!visible) { gameObject.SetActive(false); return; }
            float x = (level.Width - 1) * .5f + config.WallOffset;
            float y = (level.Height - 1) * .5f + config.WallOffset;
            BuildRoundedWalls(x, y);
            PlaceWallSymbols(x, y);
            ApplyTheme(ThemeManager.CurrentTheme);
            gameObject.SetActive(true);
        }

        /// <summary>Flows paint clockwise/right or counterclockwise/left. Session gates shots until complete.</summary>
        public IEnumerator Rotate(int direction, float duration)
        {
            if (_level == null || _level.Mode != GameModeId.ColorShift) yield break;
            int generation = ++_generation;
            float from = _paintOffset, to = from + (direction > 0 ? 1f : -1f);
            float elapsed = 0f; duration = Mathf.Max(.01f, duration); IsAnimating = true; UpdateWallSymbols();
            try
            {
                while (elapsed < duration)
                {
                    if (generation != _generation) yield break;
                    elapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(elapsed / duration);
                    float eased = _flowEasing != null ? Mathf.Clamp01(_flowEasing.Evaluate(progress)) : Mathf.SmoothStep(0f, 1f, progress);
                    _paintOffset = Mathf.Lerp(from, to, eased);
                    PaintWalls();
                    yield return null;
                }
                if (generation != _generation) yield break;
                _orientation = PuzzleRules.Rotate(_level, _orientation, direction);
                _paintOffset = _orientation;
                PaintWalls();
            }
            finally { if (generation == _generation) { IsAnimating = false; UpdateWallSymbols(); } }
        }

        private void CancelFlow()
        {
            _generation++; IsAnimating = false; _paintOffset = _orientation;
            PaintWalls();
            UpdateWallSymbols();
        }

        private void PlaceWallSymbols(float x, float y)
        {
            if (_walls == null || _walls.Length < 4) return;
            for (int i = 0; i < 4; i++)
            {
                if (_walls[i] == null) continue;
                var mark = _wallSymbols[i] ?? (_wallSymbols[i] = PuzzleColorMark.Create(transform, _walls[i].sortingOrder + 1));
                mark.transform.localPosition = i == 0 ? new Vector3(0, y) : i == 1 ? new Vector3(x, 0) :
                    i == 2 ? new Vector3(0, -y) : new Vector3(-x, 0);
            }
        }

        private void UpdateWallSymbols()
        {
            if (_level == null || _level.Mode != GameModeId.ColorShift) return;
            for (int side = 0; side < _wallSymbols.Length; side++)
            {
                var mark = _wallSymbols[side];
                if (mark == null) continue;
                mark.enabled = !IsAnimating;
                if (!mark.enabled) continue;
                int id = PuzzleRules.WallId(_level, side, _orientation);
                var hue = _config.ThemeColor(_level.WallColors[id], _theme);
                PuzzleColorMark.Paint(mark, id, hue, _config.WallWidth * .90f);
            }
        }
    }
}
