namespace ArrowSwarm.Core
{
    using System;
    using UnityEngine;

    /// <summary>Native vibration: VibratorManager (API 31+), predefined effects (API 29+), one-shots and waveforms.</summary>
    public partial class HapticManager
    {
        private const int EffectClick = 0, EffectTick = 2;
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _effectClass;
        private static int _apiLevel = -1;
        private static bool _initialized;
#endif

        private static void InitializeNativeHaptics()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_initialized && _vibrator != null) return;
            _initialized = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _apiLevel = version.GetStatic<int>("SDK_INT");
                AndroidJavaObject activity = UnityEngine.Android.AndroidApplication.currentActivity;
                if (activity == null)
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                        activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                if (_apiLevel >= 31)
                {
                    using (var manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                        _vibrator = manager?.Call<AndroidJavaObject>("getDefaultVibrator");
                }
                if (_vibrator == null) _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (_vibrator != null && !_vibrator.Call<bool>("hasVibrator")) { _vibrator.Dispose(); _vibrator = null; }
                if (_apiLevel >= 26) _effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                Debug.Log($"[ArrowSwarm] Haptics ready: api {_apiLevel}, vibrator {(_vibrator != null)}");
            }
            catch (Exception ex) { Debug.LogWarning($"[ArrowSwarm] HapticManager Android init warning: {ex.Message}"); }
#endif
        }

        /// <summary>Plays a predefined effect when supported, otherwise the given one-shot.</summary>
        private static void PlayEffect(int effectId, long fallbackMs, int fallbackAmplitude)
        {
            LogDebug($"effect {effectId} (fallback {fallbackMs} ms)");
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_apiLevel >= 29 && Ready())
            {
                try
                {
                    using (var effect = _effectClass.CallStatic<AndroidJavaObject>("createPredefined", effectId)) _vibrator.Call("vibrate", effect);
                    return;
                }
                catch (Exception ex) { Debug.LogWarning($"[ArrowSwarm] Haptic effect error: {ex.Message}"); }
            }
#endif
            PlayOneShot(fallbackMs, fallbackAmplitude);
        }

        private static void PlayOneShot(long milliseconds, int amplitude)
        {
            LogDebug($"one-shot {milliseconds} ms @ {amplitude}");
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (Ready())
                {
                    if (_effectClass != null)
                        using (var effect = _effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, Mathf.Clamp(amplitude, 1, 255)))
                            _vibrator.Call("vibrate", effect);
                    else _vibrator.Call("vibrate", milliseconds);
                    return;
                }
            }
            catch (Exception ex) { Debug.LogWarning($"[ArrowSwarm] Haptic one-shot error: {ex.Message}"); }
            Handheld.Vibrate();
#elif UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        private static void PlayPattern(long[] timings, int[] amplitudes)
        {
            LogDebug($"pattern x{timings.Length}");
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (Ready())
                {
                    if (_effectClass != null)
                        using (var effect = _effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1))
                            _vibrator.Call("vibrate", effect);
                    else _vibrator.Call("vibrate", timings, -1);
                    return;
                }
            }
            catch (Exception ex) { Debug.LogWarning($"[ArrowSwarm] Haptic pattern error: {ex.Message}"); }
            Handheld.Vibrate();
#elif UNITY_IOS
            Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool Ready()
        {
            if (_vibrator == null) { _initialized = false; InitializeNativeHaptics(); }
            return _vibrator != null;
        }
#endif
    }
}
