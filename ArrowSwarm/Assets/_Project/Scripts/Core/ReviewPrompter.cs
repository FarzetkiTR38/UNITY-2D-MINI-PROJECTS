namespace ArrowSwarm.Core
{
    using System.Collections;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Asks Google Play for the in-app review card once: after the first 3-star Defense win at or beyond
    /// <see cref="MinimumLevel"/>, a moment after the result appears, so players rate the game while enjoying it.
    /// Google may still decide not to show it (quota); the game never depends on the outcome.
    /// </summary>
    public class ReviewPrompter : Singleton<ReviewPrompter>
    {
        /// <summary>First Defense level eligible for the prompt.</summary>
        public const int MinimumLevel = 10;
        private const string PromptedKey = "ArrowSwarm_ReviewPrompted";
        private const float DelaySeconds = 1.6f;

        private int _level;

        /// <summary>Whether the prompt was already requested on this device.</summary>
        public static bool AlreadyPrompted => PlayerPrefs.GetInt(PromptedKey, 0) == 1;

        protected override void OnSingletonAwake()
        {
            LevelManager.OnLevelLoading += HandleLevelLoading;
            GameManager.OnLevelWon += HandleLevelWon;
        }

        protected override void OnDestroy()
        {
            LevelManager.OnLevelLoading -= HandleLevelLoading;
            GameManager.OnLevelWon -= HandleLevelWon;
            base.OnDestroy();
        }

        private void HandleLevelLoading(int level) => _level = level;

        private void HandleLevelWon()
        {
            if (MapSceneController.ActiveTest != null || AlreadyPrompted || _level < MinimumLevel || !GameManager.HasInstance) return;
            var game = GameManager.Instance;
            // Same rule as the result panel: stars = remaining lives, capped at three.
            if (Mathf.Clamp(game.CurrentLives, 0, 3) < 3) return;
            PlayerPrefs.SetInt(PromptedKey, 1);
            PlayerPrefs.Save();
            StartCoroutine(RequestAfterDelay());
        }

        private IEnumerator RequestAfterDelay()
        {
            yield return new WaitForSecondsRealtime(DelaySeconds);
            LogDebug("Requesting Play in-app review (level " + _level + ")");
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.farzetkigames.arrowswarm.review.PlayReviewBridge"))
                    bridge.CallStatic("requestReview", UnityEngine.Android.AndroidApplication.currentActivity);
            }
            catch (System.Exception error) { Debug.LogWarning("[ArrowSwarm] In-app review unavailable: " + error.Message); }
#endif
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void LogDebug(string message) => Debug.Log("[ArrowSwarm] Review: " + message);
    }
}
