namespace ArrowSwarm.UI
{
    using System.Collections;
    using System.Collections.Generic;
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using ArrowSwarm.Localization;
    using TMPro;
    using UnityEngine;

    /// <summary>HUD toast for newly unlocked achievements; queues several and shows each briefly. Styling is authored.</summary>
    public class AchievementToast : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField, Min(0.1f)] private float _showSeconds = 2.2f;
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.25f;

        private readonly Queue<AchievementDefinition> _queue = new Queue<AchievementDefinition>();
        private Coroutine _routine;

        private void Awake() { if (_group != null) _group.alpha = 0f; }
        private void OnEnable() => AchievementManager.OnUnlocked += Enqueue;
        private void OnDisable() { AchievementManager.OnUnlocked -= Enqueue; _routine = null; if (_group != null) _group.alpha = 0f; }

        private void Enqueue(AchievementDefinition achievement)
        {
            _queue.Enqueue(achievement);
            if (_routine == null && isActiveAndEnabled) _routine = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            while (_queue.Count > 0)
            {
                var achievement = _queue.Dequeue();
                var loc = LocalizationManager.HasInstance ? LocalizationManager.Instance : null;
                if (_titleText != null) _titleText.text = loc != null ? loc.GetText("ach_unlocked", "ACHIEVEMENT UNLOCKED!") : "ACHIEVEMENT UNLOCKED!";
                if (_nameText != null) _nameText.text = loc != null ? loc.GetText("ach_" + achievement.Key, achievement.Key) : achievement.Key;
                AudioManager.Instance?.PlayStarEarn(2);
                yield return Fade(0f, 1f);
                yield return new WaitForSecondsRealtime(_showSeconds);
                yield return Fade(1f, 0f);
            }
            _routine = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _fadeSeconds)
            {
                if (_group != null) { _group.alpha = Mathf.Lerp(from, to, t); _group.transform.localScale = Vector3.one * Mathf.Lerp(to > from ? 0.85f : 1f, to > from ? 1f : 0.95f, t); }
                yield return null;
            }
            if (_group != null) { _group.alpha = to; _group.transform.localScale = Vector3.one; }
        }
    }
}
