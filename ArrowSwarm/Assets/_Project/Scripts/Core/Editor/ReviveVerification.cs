namespace ArrowSwarm.Core.Editor
{
    using System;
    using System.Collections;
    using System.Text;
    using ArrowSwarm.Ads;
    using ArrowSwarm.Mob;
    using ArrowSwarm.Modes.Editor;
    using ArrowSwarm.UI;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Play Mode check for the rewarded-ad continue: loses a Defense attempt, continues it,
    /// and verifies mobs were cleared, spawning restarted, lives refilled and the limit holds.
    /// Player data and the ad provider are restored afterwards.
    /// </summary>
    public static class ReviveVerification
    {
        private static IEnumerator _routine;
        private static float _waitUntil;
        private static QualityUIVerificationState _data;
        private static readonly StringBuilder Log = new StringBuilder();
        private static int _failures;

        /// <summary>Runs the check; Play Mode must be active in a Defense level.</summary>
        [MenuItem("ArrowSwarm/Verification/Revive With Ad (Play Mode)")]
        public static void Run()
        {
            if (!Application.isPlaying || _routine != null) return;
            Log.Length = 0; _failures = 0;
            _data = new QualityUIVerificationState();
            _routine = Steps();
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (Time.realtimeSinceStartup < _waitUntil) return;
            try
            {
                if (_routine.MoveNext())
                {
                    if (_routine.Current is float seconds) _waitUntil = Time.realtimeSinceStartup + seconds;
                    return;
                }
                Finish(null);
            }
            catch (Exception error) { Finish(error); }
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) _failures++;
            Log.AppendLine((condition ? "  PASS " : "  FAIL ") + label);
        }

        private static void LoseAllLives(GameManager game)
        {
            int guard = 10;
            while (game.CurrentState == GameState.Playing && guard-- > 0) game.HandleMobReachedFinish();
        }

        private static IEnumerator Steps()
        {
            var game = GameManager.Instance;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline &&
                   (game.CurrentState != GameState.Playing || MobSpawner.Instance.ActiveMobs.Count < 2)) yield return 0.25f;
            Check(MobSpawner.Instance.ActiveMobs.Count >= 2, "mobs on the path before the loss (" + MobSpawner.Instance.ActiveMobs.Count + ")");

            var ads = new FakeAds();
            AdManager.Instance.SetAdService(ads);
            var panel = UnityEngine.Object.FindFirstObjectByType<GameOverUI>(FindObjectsInactive.Include);
            var group = panel.GetComponent<CanvasGroup>();
            var revive = panel.transform.Find("DialogBox/ButtonsContainer/ReviveBtn").GetComponent<Button>();

            LoseAllLives(game);
            yield return 0.8f;
            Check(game.CurrentState == GameState.Lose, "attempt lost");
            Check(panel.gameObject.activeInHierarchy && revive.gameObject.activeInHierarchy, "Game Over shows the continue button");

            revive.onClick.Invoke();
            Check(ads.Pending != null && !group.interactable, "ad requested, panel locked while it plays");
            ads.Complete(false);
            yield return 0.2f;
            Check(game.CurrentState == GameState.Lose && group.interactable && revive.gameObject.activeSelf, "skipped ad keeps the Game Over panel");

            revive.onClick.Invoke();
            ads.Complete(true);
            yield return 0.8f;
            Check(game.CurrentState == GameState.Playing, "state back to Playing");
            Check(!panel.gameObject.activeInHierarchy, "Game Over panel closed");
            Check(game.CurrentLives == game.Config.MaxLives, "lives refilled to " + game.CurrentLives);
            Check(MobSpawner.Instance.SpawnedCount <= 1, "mobs cleared, spawn restarted from the first wave (spawned " + MobSpawner.Instance.SpawnedCount + ")");

            yield return 2.5f;
            Check(MobSpawner.Instance.ActiveMobs.Count > 0, "spawning resumed (" + MobSpawner.Instance.ActiveMobs.Count + " mobs)");

            LoseAllLives(game);
            yield return 0.8f;
            Check(game.CurrentState == GameState.Lose, "second loss");
            Check(panel.gameObject.activeInHierarchy && !revive.gameObject.activeSelf, "continue button hidden after the limit");
            Check(!game.TryRevive(), "extra continue refused");
        }

        private sealed class FakeAds : IAdService
        {
            public Action<bool> Pending { get; private set; }
            public void Complete(bool success) { var callback = Pending; Pending = null; callback?.Invoke(success); }
            public bool IsAdReady() => true;
            public bool IsInterstitialAdReady() => false;
            public void ShowRewardedAd(Action<bool> callback) { Pending = callback; }
            public void ShowInterstitialAd(Action callback) => callback?.Invoke();
        }

        private static void Finish(Exception error)
        {
            EditorApplication.update -= Tick;
            _routine = null;
            if (error != null) { _failures++; Log.AppendLine("  ERROR " + error); }
            if (LevelManager.HasInstance) LevelManager.Instance.CleanupLevel();
            if (AdManager.HasInstance) AdManager.Instance.SetAdService(null);
            _data?.Dispose();
            bool restored = _data != null && _data.IsRestored(); _data = null;
            string summary = "[ArrowSwarm] ReviveVerification " + (_failures == 0 ? "PASSED" : "FAILED (" + _failures + ")") +
                " (data restored " + restored + ")\n" + Log;
            if (_failures == 0) Debug.Log(summary); else Debug.LogError(summary);
        }
    }
}
