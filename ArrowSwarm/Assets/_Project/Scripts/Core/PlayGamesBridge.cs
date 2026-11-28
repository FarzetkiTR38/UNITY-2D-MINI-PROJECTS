namespace ArrowSwarm.Core
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Minimal Google Play Games Services v2 bridge through JNI (no extra plugin): initializes the SDK (v2 signs the
    /// player in automatically) and unlocks achievements. Does nothing unless enabled in GameConfig; any missing
    /// library or ID is caught and logged, so a misconfiguration never breaks the game.
    /// </summary>
    public static class PlayGamesBridge
    {
        private static bool _initialized;

        /// <summary>Initializes Play Games once when enabled.</summary>
        public static void Initialize(GameConfig config)
        {
            if (_initialized || config == null || !config.PlayGamesEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var sdk = new AndroidJavaClass("com.google.android.gms.games.PlayGamesSdk"))
                    sdk.CallStatic("initialize", UnityEngine.Android.AndroidApplication.currentActivity);
                _initialized = true;
            }
            catch (Exception error) { Debug.LogWarning("[ArrowSwarm] Play Games unavailable: " + error.Message); }
#endif
        }

        /// <summary>Unlocks one achievement on Play Games (ignored when disabled or the ID is still a placeholder).</summary>
        public static void Unlock(GameConfig config, AchievementDefinition achievement)
        {
            if (config == null || !config.PlayGamesEnabled || achievement == null) return;
            string id = achievement.PlayGamesId;
            if (string.IsNullOrEmpty(id) || id.StartsWith("REPLACE_", StringComparison.Ordinal)) return;
            Initialize(config);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!_initialized) return;
            try
            {
                using (var games = new AndroidJavaClass("com.google.android.gms.games.PlayGames"))
                using (var client = games.CallStatic<AndroidJavaObject>("getAchievementsClient", UnityEngine.Android.AndroidApplication.currentActivity))
                    client.Call("unlock", id);
            }
            catch (Exception error) { Debug.LogWarning("[ArrowSwarm] Play Games unlock failed: " + error.Message); }
#endif
        }
    }
}
