namespace ArrowSwarm.Mob
{
    using System.Collections;
    using ArrowSwarm.Core;
    using UnityEngine;

    /// <summary>Portal entrance: the mob appears small and springs to full size (GameConfig &gt; Mob Spawn Pop).</summary>
    public partial class Mob
    {
        private Coroutine _spawnPop;

        private void StartSpawnPop(float fullScale)
        {
            StopSpawnPop();
            var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
            if (config == null || config.MobSpawnGrowDuration <= 0f || !isActiveAndEnabled) return;
            _spawnPop = StartCoroutine(SpawnPop(fullScale, config.MobSpawnStartScale, config.MobSpawnGrowDuration, config.MobSpawnOvershoot));
        }

        private void StopSpawnPop()
        {
            if (_spawnPop != null) StopCoroutine(_spawnPop);
            _spawnPop = null;
        }

        private IEnumerator SpawnPop(float fullScale, float startScale, float duration, float overshoot)
        {
            transform.localScale = Vector3.one * (fullScale * startScale);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float k = EaseOutBack(elapsed / duration, overshoot);
                transform.localScale = Vector3.one * (fullScale * Mathf.LerpUnclamped(startScale, 1f, k));
                yield return null;
            }
            transform.localScale = Vector3.one * fullScale;
            _spawnPop = null;
        }

        /// <summary>Ease-out-back: overshoots past 1 and settles; overshoot 0 is a plain cubic ease-out.</summary>
        private static float EaseOutBack(float t, float overshoot)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        }
    }
}
