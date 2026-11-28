namespace ArrowSwarm.Core
{
    using System;
    using System.Threading.Tasks;
    using ArrowSwarm.Ads;
    using ArrowSwarm.Utils;
    using Unity.Services.Analytics;
    using Unity.Services.Core;
    using UnityEngine;

    /// <summary>
    /// Unity Analytics funnel for difficulty tuning: level_start / level_complete / level_fail / level_quit with mode,
    /// level, attempt and duration, plus revive_used. Collection starts only after ad consent allows it; events
    /// raised earlier in the session are dropped. Event schemas must exist in the Unity Dashboard (see Docs).
    /// </summary>
    public partial class GameAnalytics : Singleton<GameAnalytics>
    {
        private bool _collecting;
        private bool _starting;

        private string _mode;
        private int _level;
        private int _attempt;
        private float _startTime;
        private bool _open;

        protected override void OnSingletonAwake()
        {
            if (MapSceneController.IsTestSession) return;
            AdConsent.OnCanCollect += StartCollection;
            if (AdConsent.CanCollect) StartCollection();
            SubscribeDefense();
            SubscribePuzzle();
        }

        protected override void OnDestroy()
        {
            AdConsent.OnCanCollect -= StartCollection;
            UnsubscribeDefense();
            UnsubscribePuzzle();
            base.OnDestroy();
        }

        private async void StartCollection()
        {
            if (_collecting || _starting || MapSceneController.IsTestSession) return;
            _starting = true;
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                AnalyticsService.Instance.StartDataCollection();
                _collecting = true;
            }
            catch (Exception error) { Debug.LogWarning("[ArrowSwarm] Analytics start failed: " + error.Message); }
            finally { _starting = false; }
        }

        /// <summary>Opens a level attempt (closing an unfinished previous one as a quit).</summary>
        private void BeginLevel(string mode, int level)
        {
            if (_open) EndLevel("level_quit", 0);
            _mode = mode; _level = level; _startTime = Time.realtimeSinceStartup; _open = true;
            string key = "ArrowSwarm_Attempts_" + mode + "_" + level;
            _attempt = PlayerPrefs.GetInt(key, 0) + 1;
            PlayerPrefs.SetInt(key, _attempt);
            Send("level_start", null);
        }

        /// <summary>Closes the current attempt with a result event (complete, fail or quit).</summary>
        private void EndLevel(string name, int stars)
        {
            if (!_open) return;
            _open = false;
            Send(name, e => { e["duration_s"] = Mathf.RoundToInt(Time.realtimeSinceStartup - _startTime); if (name == "level_complete") e["stars"] = stars; });
            if (name == "level_complete") PlayerPrefs.DeleteKey("ArrowSwarm_Attempts_" + _mode + "_" + _level);
        }

        private void Send(string name, Action<CustomEvent> extra)
        {
            LogDebug(name + " " + _mode + " L" + _level + " attempt " + _attempt);
            if (!_collecting) return;
            try
            {
                var e = new CustomEvent(name) { ["mode"] = _mode ?? "none", ["level"] = _level, ["attempt"] = _attempt };
                extra?.Invoke(e);
                AnalyticsService.Instance.RecordEvent(e);
            }
            catch (Exception error) { Debug.LogWarning("[ArrowSwarm] Analytics event failed: " + error.Message); }
        }

        private void OnApplicationPause(bool paused) { if (paused && _collecting) AnalyticsService.Instance.Flush(); }

        private void OnApplicationQuit() => EndLevel("level_quit", 0);

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void LogDebug(string message) => Debug.Log("[ArrowSwarm] Analytics: " + message);
    }
}
