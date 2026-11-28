namespace ArrowSwarm.Effects
{
    using System.Collections;
    using ArrowSwarm.Core;
    using ArrowSwarm.Mob;
    using UnityEngine;

    /// <summary>Flashes the classic portal on spawn and finish while its orientation and size stay fixed.</summary>
    public class PortalVisualEffect : MonoBehaviour
    {
        [SerializeField] private float _burstDuration = 0.28f;

        private SpriteRenderer _spriteRenderer;
        private bool _isSpawnPortal = true;
        private bool _isFinishPortal = true;
        private Coroutine _burstCoroutine;
        private Color _originalColor = Color.white;

        /// <summary>
        /// Initializes the portal effect configuration.
        /// </summary>
        public void Initialize(bool isSpawn, bool isFinish)
        {
            _isSpawnPortal = isSpawn;
            _isFinishPortal = isFinish;
        }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer != null)
            {
                _originalColor = _spriteRenderer.color;
            }
        }

        private void OnEnable()
        {
            MobSpawner.OnMobSpawned += HandleMobSpawned;
            GameManager.OnMobReachedFinish += HandleMobReachedFinish;
        }

        private void OnDisable()
        {
            MobSpawner.OnMobSpawned -= HandleMobSpawned;
            GameManager.OnMobReachedFinish -= HandleMobReachedFinish;

            if (_burstCoroutine != null)
            {
                StopCoroutine(_burstCoroutine);
                _burstCoroutine = null;
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _originalColor;
            }
        }

        private void HandleMobSpawned()
        {
            if (!_isSpawnPortal || !gameObject.activeInHierarchy) return;
            TriggerBurst(new Color(1.3f, 1.3f, 1.3f, 1f));
        }

        private void HandleMobReachedFinish()
        {
            if (!_isFinishPortal || !gameObject.activeInHierarchy) return;
            TriggerBurst(new Color(1f, 0.4f, 0.4f, 1f));
        }

        /// <summary>
        /// Triggers a temporary color flash.
        /// </summary>
        public void TriggerBurst(Color flashColor)
        {
            if (_burstCoroutine != null)
            {
                StopCoroutine(_burstCoroutine);
            }
            _burstCoroutine = StartCoroutine(BurstRoutine(flashColor));
        }

        private IEnumerator BurstRoutine(Color flashColor)
        {
            float elapsed = 0f;

            while (elapsed < _burstDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _burstDuration);

                // Match the old flash timing without changing the artwork's size.
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                if (_spriteRenderer != null)
                {
                    _spriteRenderer.color = Color.Lerp(flashColor, _originalColor, ease);
                }

                yield return null;
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _originalColor;
            }
            _burstCoroutine = null;
        }
    }
}
