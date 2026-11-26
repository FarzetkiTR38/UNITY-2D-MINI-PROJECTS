namespace ArrowSwarm.Core
{
#if UNITY_EDITOR
    using TMPro;
    using UnityEngine.UI;
#endif

    /// <summary>Allows MapTest to select an authored theme independently of the level rotation.</summary>
    public sealed partial class DefenseThemePresentation
    {
#if UNITY_EDITOR
        private int _previewThemeIndex = -1;

        /// <summary>Selects the exact catalog theme for the next test attempt. A negative index follows the level.</summary>
        public void SetPreviewThemeIndex(int index) => _previewThemeIndex = index;

        internal void BindPreviewHud(UnityEngine.Camera camera, Image[] frames, Image pause, TMP_Text[] labels)
        {
            _camera = camera;
            _hudFrames = frames;
            _pauseFace = pause;
            _hudLabels = labels;
        }
#endif

        private DefenseTheme ResolveTheme(int level)
        {
            if (_catalog == null) return null;
#if UNITY_EDITOR
            return _catalog.GetTheme(_previewThemeIndex) ?? _catalog.Resolve(level);
#else
            return _catalog.Resolve(level);
#endif
        }
    }
}
