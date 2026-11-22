namespace ArrowSwarm.Arrow
{
    using UnityEngine;

    /// <summary>Sparkle trail authored on the arrow prefab; it emits by distance, so only a flying rainbow leaves sparkles.</summary>
    public partial class ArrowVisuals
    {
        [Header("Rainbow")]
        [SerializeField] private ParticleSystem _rainbowSparkles;

        /// <summary>Starts or stops the sparkle trail with rainbow mode.</summary>
        private void SetRainbowSparkles(bool on)
        {
            if (_rainbowSparkles == null) return;
            if (on) { if (!_rainbowSparkles.isPlaying) _rainbowSparkles.Play(true); }
            else StopRainbowSparkles();
        }

        private void StopRainbowSparkles()
        {
            if (_rainbowSparkles != null) _rainbowSparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
