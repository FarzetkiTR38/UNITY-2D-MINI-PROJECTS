namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Game-feel tuning: light camera shake on life loss and on the rainbow finale.</summary>
    public partial class GameConfig
    {
        [Header("Camera Shake")]
        [SerializeField] private bool _cameraShakeEnabled = true;
        [SerializeField, Min(0f)] private float _lifeLossShakeAmplitude = 0.12f;
        [SerializeField, Min(0f)] private float _lifeLossShakeDuration = 0.28f;
        [SerializeField, Min(0f)] private float _rainbowShakeAmplitude = 0.09f;
        [SerializeField, Min(0f)] private float _rainbowShakeDuration = 0.4f;

        /// <summary>Master switch for camera shake (also follows the player's VFX toggle).</summary>
        public bool CameraShakeEnabled => _cameraShakeEnabled;
        /// <summary>Peak world-space offset when a life is lost.</summary>
        public float LifeLossShakeAmplitude => _lifeLossShakeAmplitude;
        /// <summary>Seconds the life-loss shake lasts.</summary>
        public float LifeLossShakeDuration => _lifeLossShakeDuration;
        /// <summary>Peak world-space offset when the rainbow arrow splits.</summary>
        public float RainbowShakeAmplitude => _rainbowShakeAmplitude;
        /// <summary>Seconds the rainbow shake lasts.</summary>
        public float RainbowShakeDuration => _rainbowShakeDuration;
    }
}
