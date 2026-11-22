namespace ArrowSwarm.Core
{
    using ArrowSwarm.Data;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Mobile vibration for game events. Android uses the device-tuned predefined effects
    /// (tick/click/heavy click) where available, which stay crisp on every motor; very short
    /// low-amplitude one-shots are imperceptible on many phones. Controlled by the Vibration toggle.
    /// </summary>
    public partial class HapticManager : Singleton<HapticManager>
    {
        protected override void OnSingletonAwake()
        {
            InitializeNativeHaptics();
            SubscribeEvents();
        }

        private void Start() => SubscribeEvents();

        private void SubscribeEvents()
        {
            UnsubscribeEvents();
            GameManager.OnArrowFired += TriggerLight;
            GameManager.OnWrongClick += TriggerWarning;
            GameManager.OnMobReachedFinish += TriggerHeavy;
            GameManager.OnLevelWon += TriggerSuccess;
        }

        private void UnsubscribeEvents()
        {
            GameManager.OnArrowFired -= TriggerLight;
            GameManager.OnWrongClick -= TriggerWarning;
            GameManager.OnMobReachedFinish -= TriggerHeavy;
            GameManager.OnLevelWon -= TriggerSuccess;
        }

        protected override void OnDestroy()
        {
            UnsubscribeEvents();
            base.OnDestroy();
        }

        private static bool IsHapticEnabled()
        {
            if (DataManager.HasInstance && DataManager.Instance.PlayerData != null)
                return DataManager.Instance.PlayerData.vibrationEnabled;
            return true;
        }

        /// <summary>Crisp tick (firing an arrow, button clicks).</summary>
        public static void TriggerLight() { if (IsHapticEnabled()) PlayEffect(EffectTick, 30, 140); }

        /// <summary>Medium click (arrow impact, settings preview).</summary>
        public static void TriggerMedium() { if (IsHapticEnabled()) PlayEffect(EffectClick, 45, 200); }

        /// <summary>Heavy pulse (an enemy reaches the portal, level lost).</summary>
        public static void TriggerHeavy() { if (IsHapticEnabled()) PlayOneShot(110, 255); }

        /// <summary>Double pulse (tapping a blocked arrow).</summary>
        public static void TriggerWarning()
        {
            if (IsHapticEnabled()) PlayPattern(new long[] { 0, 45, 60, 45 }, new[] { 0, 220, 0, 220 });
        }

        /// <summary>Rising celebration (level won).</summary>
        public static void TriggerSuccess()
        {
            if (IsHapticEnabled()) PlayPattern(new long[] { 0, 40, 50, 60, 50, 110 }, new[] { 0, 150, 0, 210, 0, 255 });
        }

        /// <summary>Custom vibration: duration in ms and amplitude 1-255.</summary>
        public static void TriggerCustom(long milliseconds, int amplitude = 180)
        {
            if (IsHapticEnabled()) PlayOneShot(milliseconds, amplitude);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void LogDebug(string message) => Debug.Log($"[ArrowSwarm] [Haptic] {message}");
    }
}
