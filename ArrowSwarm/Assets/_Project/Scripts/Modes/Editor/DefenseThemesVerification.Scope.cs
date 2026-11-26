namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Localization;
    using ArrowSwarm.UI;
    using UnityEditor;
    using UnityEngine;
    using DebugManager = ArrowSwarm.Debug.DebugManager;

    public static partial class DefenseThemesVerification
    {
        /// <summary>Contains all test-only presentation, timing, and player data changes.</summary>
        private sealed class VerificationScope : IDisposable
        {
            private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            private readonly QualityDataSnapshot _data;
            private readonly Dictionary<UnityEngine.Object, string> _configuration = new Dictionary<UnityEngine.Object, string>();
            private readonly DebugManager _debug;
            private readonly string _debugState;
            private readonly string _language;
            private readonly bool _background;
            private readonly bool _openLevels;
            private readonly float _timeScale;
            private readonly UnityEngine.Random.State _random;
            private readonly int _captureFramerate;
            private readonly GameAnalytics _analytics;
            private readonly AudioManager _audio;
            private readonly int _nextGameplayTrack;
            private readonly MethodInfo _restoreAnalytics;
            private bool _analyticsSuspended;
            private bool _disposed;

            /// <summary>Clones the active player and snapshots the shared game configuration.</summary>
            internal VerificationScope(ThemeMode mode)
            {
                _debug = DebugManager.HasInstance ? DebugManager.Instance : null;
                _debugState = _debug != null ? JsonUtility.ToJson(_debug) : null;
                _language = LocalizationManager.Instance.CurrentLanguage;
                _background = Application.runInBackground;
                _openLevels = MainMenuUI.OpenLevelsOnLoad;
                _timeScale = Time.timeScale;
                _captureFramerate = Time.captureFramerate;
                _random = UnityEngine.Random.state;
                _audio = AudioManager.HasInstance ? AudioManager.Instance : null;
                if (_audio != null)
                    _nextGameplayTrack = (int)typeof(AudioManager).GetField("_nextGameplayTrack", PrivateInstance).GetValue(_audio);
                _analytics = GameAnalytics.HasInstance ? GameAnalytics.Instance : null;
                _restoreAnalytics = typeof(GameAnalytics).GetMethod("SubscribeDefense", PrivateInstance);
                var suspendAnalytics = typeof(GameAnalytics).GetMethod("UnsubscribeDefense", PrivateInstance);
                if (_analytics != null && (_restoreAnalytics == null || suspendAnalytics == null))
                    throw new InvalidOperationException("The Defense analytics isolation methods are unavailable.");
                GameConfig config = GameManager.Instance.Config;
                _configuration.Add(config, EditorJsonUtility.ToJson(config));
                foreach (var map in config.Maps)
                {
                    if (map != null && !_configuration.ContainsKey(map))
                        _configuration.Add(map, EditorJsonUtility.ToJson(map));
                }

                var data = DataManager.Instance;
                _data = new QualityDataSnapshot(data);
                try
                {
                    var clone = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(data.PlayerData));
                    clone.isProfileSetupCompleted = true;
                    clone.isTutorialCompleted = true;
                    clone.currentLevel = 1;
                    clone.theme = mode;
                    _data.SetData(clone);
                    if (_analytics != null)
                    {
                        // Native attempts run their real game events. Do not write analytics attempt prefs or send test events.
                        suspendAnalytics.Invoke(_analytics, null);
                        _analyticsSuspended = true;
                    }
                    if (_debug != null)
                    {
                        var debug = new SerializedObject(_debug);
                        debug.FindProperty("_useDebugLevel").boolValue = false;
                        debug.FindProperty("_showArrowDirections").boolValue = false;
                        debug.FindProperty("_showDebugInfo").boolValue = false;
                        debug.FindProperty("_gameSpeedMultiplier").floatValue = 1f;
                        debug.ApplyModifiedPropertiesWithoutUndo();
                    }
                    Application.runInBackground = true;
                    MainMenuUI.OpenLevelsOnLoad = false;
                    Time.timeScale = 1f;
                    Time.captureFramerate = 0;
                    UnityEngine.Random.InitState(155031);
                    LocalizationManager.Instance.SetLanguage("tr", false);
                    ThemeManager.Instance.ApplyCurrentTheme();
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            /// <summary>Checks that production maps and gameplay tuning were only read.</summary>
            internal void CheckGameConfiguration()
            {
                foreach (var item in _configuration)
                    Check(item.Key != null && EditorJsonUtility.ToJson(item.Key) == item.Value,
                        "Configuration asset unchanged in the native session: " + item.Key.name);
            }

            /// <summary>Restores the original data, language, preferences, debug state, and timing.</summary>
            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                Time.captureFramerate = _captureFramerate;
                Time.timeScale = _timeScale;
                Application.runInBackground = _background;
                MainMenuUI.OpenLevelsOnLoad = _openLevels;
                UnityEngine.Random.state = _random;
                if (_debug != null) JsonUtility.FromJsonOverwrite(_debugState, _debug);
                _data.Dispose();
                _data.VerifyRestored(Checks);
                if (_audio != null)
                    typeof(AudioManager).GetField("_nextGameplayTrack", PrivateInstance).SetValue(_audio, _nextGameplayTrack);
                if (_analyticsSuspended && _analytics != null)
                {
                    _restoreAnalytics.Invoke(_analytics, null);
                    Checks.Add("PASS: Defense analytics hooks suspended during fixtures and restored without changing attempt counters");
                }
                if (LocalizationManager.HasInstance) LocalizationManager.Instance.SetLanguage(_language, false);
                if (ThemeManager.HasInstance) ThemeManager.Instance.ApplyCurrentTheme();
            }
        }
    }
}
