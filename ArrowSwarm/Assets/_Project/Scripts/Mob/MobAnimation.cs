namespace ArrowSwarm.Mob
{
    using ArrowSwarm.Core;
    using UnityEngine;

    /// <summary>Controls the authored sprite loop across freeze and pooled mob lifetimes.</summary>
    [DisallowMultipleComponent]
    public sealed class MobAnimation : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private string _stateName = "Base Layer.Flutter";

        private int _stateHash;
        private SpriteRenderer _walkRenderer;
        private DefenseTheme _theme;
        private float _walkPhase;
        private int _walkFrame;
        private bool _freezeWalk;

        /// <summary>Whether an authored animation controller is assigned.</summary>
        public bool IsConfigured => _animator != null && _animator.runtimeAnimatorController != null;

        private void Awake()
        {
            _stateHash = Animator.StringToHash(_stateName);
        }

        /// <summary>Starts the sprite loop at a deterministic phase for this mob.</summary>
        public void Initialize(int seed, SpriteRenderer themedRenderer = null, DefenseTheme theme = null)
        {
            // Integer hashing spreads sequential spawn IDs across the loop without shared random state.
            uint phase = unchecked((uint)seed * 2654435761u);
            float normalizedPhase = (phase & 0x00FFFFFFu) / 16777216f;
            if (theme != null && themedRenderer != null && theme.Idle != null)
            {
                if (_animator != null) _animator.enabled = false;
                _theme = theme;
                _walkRenderer = themedRenderer;
                _walkPhase = normalizedPhase;
                _walkFrame = -1;
                _freezeWalk = false;
                UpdateWalkFrame();
                return;
            }

            if (!IsConfigured) return;
            _animator.enabled = true;
            _animator.speed = 1f;
            _animator.Play(_stateHash, 0, normalizedPhase);
            _animator.Update(0f);
        }

        /// <summary>Stops wing motion while frozen, preserving its current animation phase.</summary>
        public void SetFrozen(bool frozen)
        {
            _freezeWalk = frozen;
            if (IsConfigured) _animator.speed = frozen ? 0f : 1f;
        }

        /// <summary>Clears the previous lifetime's speed and frame before returning to the pool.</summary>
        public void ResetAnimation()
        {
            _walkRenderer = null;
            if (_theme != null)
            {
                _theme = null;
                return;
            }
            if (!IsConfigured) return;
            _animator.speed = 1f;
            if (_animator.isActiveAndEnabled)
            {
                _animator.Play(_stateHash, 0, 0f);
                _animator.Update(0f);
            }
            _animator.enabled = false;
        }

        private void Update()
        {
            if (_theme == null || _freezeWalk || _theme.WalkFrames.Count == 0) return;
            _walkPhase = Mathf.Repeat(_walkPhase + Time.deltaTime / Mathf.Max(0.01f, _theme.WalkPeriod), 1f);
            UpdateWalkFrame();
        }

        private void UpdateWalkFrame()
        {
            int count = _theme.WalkFrames.Count;
            int frame = count > 0 ? Mathf.Min((int)(_walkPhase * count), count - 1) : 0;
            if (_walkFrame == frame) return;
            _walkFrame = frame;
            _walkRenderer.sprite = count > 0 && _theme.WalkFrames[frame] != null ? _theme.WalkFrames[frame] : _theme.Idle;
        }

        private void OnDisable()
        {
            ResetAnimation();
        }
    }
}
