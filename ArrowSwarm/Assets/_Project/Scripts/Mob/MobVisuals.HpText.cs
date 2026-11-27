namespace ArrowSwarm.Mob
{
    using System.Collections;
    using UnityEngine;

    /// <summary>HP number feedback: colour follows the remaining health (yellow to red) and punches on each hit.</summary>
    public partial class MobVisuals
    {
        [Header("HP Number")]
        [SerializeField] private Gradient _hpColorByRatio = DefaultHpGradient();
        [SerializeField, Min(1f)] private float _hpPunchScale = 1.45f;
        [SerializeField, Min(0.01f)] private float _hpPunchDuration = 0.2f;

        private Vector3 _hpBaseScale = Vector3.zero;
        private Coroutine _hpPunchRoutine;

        private static Gradient DefaultHpGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.25f, 0.22f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.5f),
                        new GradientColorKey(new Color(1f, 0.86f, 0.28f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        /// <summary>Uses the classic health palette with explicit warning bands on themed boards.</summary>
        private void ApplyHpColor(int currentHP)
        {
            if (_hpText == null || _hpColorByRatio == null) return;
            int max = _health != null && _health.MaxHP > 0 ? _health.MaxHP : Mathf.Max(1, currentHP);
            float ratio = Mathf.Clamp01((float)currentHP / max);
            if (_theme != null && ratio > 0.5f)
            {
                _hpText.color = _theme.HpColor;
                return;
            }

            float palettePosition = _theme == null ? ratio : ratio < 0.25f ? 0f : 0.5f;
            _hpText.color = _hpColorByRatio.Evaluate(palettePosition);
        }

        private void PunchHpText()
        {
            if (_hpText == null || !gameObject.activeInHierarchy) return;
            if (_hpBaseScale == Vector3.zero) _hpBaseScale = _hpText.transform.localScale;
            if (_hpPunchRoutine != null) StopCoroutine(_hpPunchRoutine);
            _hpPunchRoutine = StartCoroutine(HpPunch());
        }

        private IEnumerator HpPunch()
        {
            var target = _hpText.transform;
            for (float t = 0f; t < _hpPunchDuration; t += Time.deltaTime)
            {
                float k = t / _hpPunchDuration;
                float scale = Mathf.Lerp(_hpPunchScale, 1f, 1f - (1f - k) * (1f - k));
                target.localScale = _hpBaseScale * scale;
                yield return null;
            }
            target.localScale = _hpBaseScale;
            _hpPunchRoutine = null;
        }

        private void ResetHpText()
        {
            if (_hpPunchRoutine != null) StopCoroutine(_hpPunchRoutine);
            _hpPunchRoutine = null;
            if (_hpText != null && _hpBaseScale != Vector3.zero) _hpText.transform.localScale = _hpBaseScale;
        }
    }
}
