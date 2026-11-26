namespace ArrowSwarm.Camera
{
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using UnityEngine;

    /// <summary>
    /// Decaying camera shake layered on top of the controller's own position: the previous frame's offset
    /// is removed before a new one is added, so panning and level framing are never disturbed.
    /// </summary>
    public partial class CameraController
    {
        private Vector3 _shakeOffset;
        private Vector3 _shakeWrittenPosition;
        private float _shakeAmplitude;
        private float _shakeDuration;
        private float _shakeElapsed;
        private int _lastShakeLives = -1;
        private const float MaxShakeStep = 1f / 30f;

        private void OnEnable()
        {
            if (!RegisterActiveCamera()) return;
            // Lives are usually set up before this camera subscribes; start from the current value.
            _lastShakeLives = GameManager.HasInstance ? GameManager.Instance.CurrentLives : -1;
            GameManager.OnLivesChanged += HandleShakeLivesChanged;
            ArrowSwarm.Arrow.Arrow.OnArrowFiredEvent += HandleShakeArrowFired;
        }

        private void OnDisable()
        {
            GameManager.OnLivesChanged -= HandleShakeLivesChanged;
            ArrowSwarm.Arrow.Arrow.OnArrowFiredEvent -= HandleShakeArrowFired;
            ClearShake();
            UnregisterActiveCamera();
        }

        /// <summary>Starts (or strengthens) a shake with the given peak offset and length.</summary>
        public void Shake(float amplitude, float duration)
        {
            var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
            if (config != null && !config.CameraShakeEnabled) return;
            if (DataManager.HasInstance && DataManager.Instance.PlayerData != null && !DataManager.Instance.PlayerData.vfxEnabled) return;
            if (amplitude <= 0f || duration <= 0f) return;
            float remaining = _shakeDuration > 0f ? _shakeAmplitude * (1f - _shakeElapsed / _shakeDuration) : 0f;
            if (amplitude < remaining) return;
            _shakeAmplitude = amplitude; _shakeDuration = duration; _shakeElapsed = 0f;
        }

        private void HandleShakeLivesChanged(int lives)
        {
            bool lost = _lastShakeLives >= 0 && lives < _lastShakeLives;
            _lastShakeLives = lives;
            var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
            if (lost && config != null) Shake(config.LifeLossShakeAmplitude, config.LifeLossShakeDuration);
        }

        private void HandleShakeArrowFired(ArrowSwarm.Arrow.Arrow arrow)
        {
            var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
            if (arrow != null && arrow.IsRainbow && config != null) Shake(config.RainbowShakeAmplitude, config.RainbowShakeDuration);
        }

        private void LateUpdate()
        {
            // Remove last frame's offset only if nobody moved the camera since; an external write is the new base.
            if (_shakeOffset != Vector3.zero)
            {
                if ((transform.position - _shakeWrittenPosition).sqrMagnitude < 1e-8f) transform.position -= _shakeOffset;
                _shakeOffset = Vector3.zero;
            }
            if (_shakeDuration <= 0f) return;
            // A hitch (ad load, background frame) must not swallow the whole shake in one frame.
            _shakeElapsed += Mathf.Min(Time.unscaledDeltaTime, MaxShakeStep);
            if (_shakeElapsed >= _shakeDuration) { _shakeDuration = 0f; return; }
            float decay = 1f - _shakeElapsed / _shakeDuration;
            float strength = _shakeAmplitude * decay * decay;
            float t = _shakeElapsed * 38f;
            _shakeOffset = new Vector3((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f, 0f) * strength;
            transform.position += _shakeOffset;
            _shakeWrittenPosition = transform.position;
        }

        private void ClearShake()
        {
            if (_shakeOffset != Vector3.zero && (transform.position - _shakeWrittenPosition).sqrMagnitude < 1e-8f) transform.position -= _shakeOffset;
            _shakeOffset = Vector3.zero; _shakeDuration = 0f;
        }
    }
}
