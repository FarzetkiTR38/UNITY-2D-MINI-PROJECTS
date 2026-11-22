namespace ArrowSwarm.Effects
{
    using System.Collections;
    using ArrowSwarm.Arrow;
    using ArrowSwarm.Core;
    using UnityEngine;

    /// <summary>
    /// Rainbow finale presentation: when the last (rainbow) arrow fires, the board behind arrows and mobs dims
    /// and a localized "LAST ARROW!" banner pops in. Both clear when the rainbow flights end or the level ends.
    /// The dim is a world sprite sorted above the board and grid dots but below arrows, portal and mobs.
    /// </summary>
    public class RainbowFinaleFX : MonoBehaviour
    {
        [Header("Dim (world, behind arrows)")]
        [SerializeField] private SpriteRenderer _dim;
        [SerializeField, Range(0f, 1f)] private float _dimAlpha = 0.38f;
        [SerializeField, Min(0.01f)] private float _fadeInSeconds = 0.25f;
        [SerializeField, Min(0.01f)] private float _fadeOutSeconds = 0.45f;
        [SerializeField, Min(0.1f)] private float _maxHoldSeconds = 4f;

        [Header("Banner (HUD)")]
        [SerializeField] private CanvasGroup _banner;
        [SerializeField, Min(1f)] private float _bannerPunchScale = 1.35f;
        [SerializeField, Min(0.1f)] private float _bannerHoldSeconds = 1.1f;

        private Coroutine _routine;

        private void Awake() => HideImmediate();

        private void OnEnable()
        {
            Arrow.OnArrowFiredEvent += HandleArrowFired;
            LevelManager.OnLevelLoading += HandleLevelLoading;
        }

        private void OnDisable()
        {
            Arrow.OnArrowFiredEvent -= HandleArrowFired;
            LevelManager.OnLevelLoading -= HandleLevelLoading;
            HideImmediate();
        }

        private void HandleLevelLoading(int level) => HideImmediate();

        private void HandleArrowFired(Arrow arrow)
        {
            if (arrow == null || !arrow.IsRainbow || !isActiveAndEnabled) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            FitDimToCamera();
            float start = Time.unscaledTime;
            for (float t = 0f; t < 1f; t = Mathf.Min(1f, (Time.unscaledTime - start) / _fadeInSeconds))
            {
                SetDim(t * _dimAlpha);
                SetBanner(t, Mathf.Lerp(_bannerPunchScale, 1f, t * t));
                yield return null;
            }
            SetDim(_dimAlpha); SetBanner(1f, 1f);

            float bannerUntil = Time.unscaledTime + _bannerHoldSeconds;
            float holdUntil = Time.unscaledTime + _maxHoldSeconds;
            bool bannerOut = false;
            while (Time.unscaledTime < holdUntil && RainbowStillFlying())
            {
                if (!bannerOut && Time.unscaledTime >= bannerUntil) { bannerOut = true; StartCoroutine(FadeBanner()); }
                yield return null;
            }
            if (!bannerOut) StartCoroutine(FadeBanner());

            start = Time.unscaledTime;
            for (float t = 0f; t < 1f; t = Mathf.Min(1f, (Time.unscaledTime - start) / _fadeOutSeconds))
            {
                SetDim((1f - t) * _dimAlpha);
                yield return null;
            }
            SetDim(0f);
            if (_dim != null) _dim.enabled = false;
            _routine = null;
        }

        private IEnumerator FadeBanner()
        {
            float start = Time.unscaledTime;
            for (float t = 0f; t < 1f; t = Mathf.Min(1f, (Time.unscaledTime - start) / _fadeOutSeconds))
            {
                SetBanner(1f - t, 1f + t * 0.08f);
                yield return null;
            }
            SetBanner(0f, 1f);
        }

        private static bool RainbowStillFlying()
        {
            if (!GameManager.HasInstance || GameManager.Instance.CurrentState != GameState.Playing) return false;
            if (!ArrowSpawner.HasInstance) return false;
            foreach (var arrow in ArrowSpawner.Instance.ActiveArrows)
            {
                if (arrow == null || !arrow.IsRainbow || !arrow.IsFired) continue;
                var movement = arrow.GetComponent<ArrowMovement>();
                if (movement != null && movement.IsMoving) return true;
            }
            return false;
        }

        private void FitDimToCamera()
        {
            if (_dim == null) return;
            var cam = UnityEngine.Camera.main;
            if (cam == null || _dim.sprite == null) return;
            // Generous cover so pans and shake never reveal an edge.
            float height = cam.orthographicSize * 2f * 1.6f, width = height * Mathf.Max(cam.aspect, 0.3f) * 1.6f;
            Vector2 size = _dim.sprite.bounds.size;
            _dim.transform.localScale = new Vector3(width / Mathf.Max(size.x, 0.0001f), height / Mathf.Max(size.y, 0.0001f), 1f);
            _dim.enabled = true;
        }

        private void SetDim(float alpha)
        {
            if (_dim == null) return;
            var color = _dim.color; color.a = alpha; _dim.color = color;
        }

        private void SetBanner(float alpha, float scale)
        {
            if (_banner == null) return;
            _banner.alpha = alpha;
            _banner.transform.localScale = Vector3.one * scale;
        }

        private void HideImmediate()
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            SetDim(0f);
            if (_dim != null) _dim.enabled = false;
            SetBanner(0f, 1f);
        }
    }
}
