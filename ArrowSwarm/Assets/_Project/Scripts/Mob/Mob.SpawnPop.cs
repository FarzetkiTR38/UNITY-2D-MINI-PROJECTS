namespace ArrowSwarm.Mob
{
    using System.Collections;
    using ArrowSwarm.Core;
    using UnityEngine;

    /// <summary>Grows the rendered mob as it emerges while its gameplay collider stays full size.</summary>
    public partial class Mob
    {
        [SerializeField] private Transform _spawnVisualRoot;
        private Coroutine _spawnPop;

        private void StartSpawnPop()
        {
            StopSpawnPop();
            var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
            if (_spawnVisualRoot == null || config == null || config.MobSpawnGrowDuration <= 0f || !isActiveAndEnabled) return;
            _spawnPop = StartCoroutine(SpawnPop(config.MobSpawnStartScale, config.MobSpawnGrowDuration));
        }

        private void StopSpawnPop()
        {
            if (_spawnPop != null) StopCoroutine(_spawnPop);
            _spawnPop = null;
            if (_spawnVisualRoot != null) _spawnVisualRoot.localScale = Vector3.one;
        }

        private IEnumerator SpawnPop(float startScale, float duration)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                _spawnVisualRoot.localScale = Vector3.one * Mathf.SmoothStep(startScale, 1f, elapsed / duration);
                yield return null;
            }
            _spawnVisualRoot.localScale = Vector3.one;
            _spawnPop = null;
        }
    }
}
