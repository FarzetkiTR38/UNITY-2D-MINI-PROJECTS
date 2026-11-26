namespace ArrowSwarm.Mob
{
    using ArrowSwarm.Core;
    using TMPro;
    using UnityEngine;

    /// <summary>Manages mob sprites, HP, damage feedback, freeze tint, and facing direction.</summary>
    public partial class MobVisuals : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private SpriteRenderer[] _additionalRenderers;
        [SerializeField] private TextMeshPro _hpText;
        [SerializeField] private Sprite[] _mobVariants;
        [SerializeField] private float _flashDuration = 0.4f;

        private Vector3 _originalLocalPosition;
        private Vector3 _originalLocalScale;
        private Vector3 _currentLocalScale;
        private bool _originalFlipX;
        private Sprite _originalSprite;
        private Material _originalHpMaterial;
        private DefenseTheme _theme;
        private MobHealth _health;
        private Mob _mob;
        private MobAnimation _animation;
        private bool _isShaking;
        private bool _isFrozen;
        private Coroutine _flashCoroutine;

        private Color RestingTint => _isFrozen ? new Color(0.45f, 0.85f, 1f, 1f) : Color.white;

        private void Awake()
        {
            _health = GetComponent<MobHealth>();
            _mob = GetComponent<Mob>();
            _animation = GetComponent<MobAnimation>();
            if (_hpText != null) _originalHpMaterial = _hpText.fontSharedMaterial;
            if (_spriteRenderer == null) _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_spriteRenderer == null) return;
            _originalLocalPosition = _spriteRenderer.transform.localPosition;
            _currentLocalScale = _originalLocalScale = _spriteRenderer.transform.localScale;
            _originalFlipX = _spriteRenderer.flipX;
            _originalSprite = _spriteRenderer.sprite;
        }

        /// <summary>Sets up the authored animation or legacy sprite variant and initial HP.</summary>
        public void Initialize(int hp, float mobScale = 1f)
        {
            StopDamageFlash();
            ResetHpText();
            _isFrozen = false;
            _theme = DefenseThemePresentation.Current;
            if (_spriteRenderer != null)
            {
                _currentLocalScale = _originalLocalScale;
                if (_theme != null && _theme.Idle != null)
                {
                    bool walking = _animation != null && _theme.WalkFrames.Count > 0 && _theme.WalkFrames[0] != null;
                    var frame = walking ? _theme.WalkFrames[0] : _theme.Idle;
                    float size = _theme.EnemyWorldSize * (walking ? _theme.WalkScale : 1f);
                    _currentLocalScale *= DefenseTheme.Fit(frame, size);
                    var path = Path.PathManager.Instance;
                    if (path != null)
                    {
                        Vector2 extents = frame.bounds.extents;
                        Vector2 envelope = Vector2.Scale(extents, _currentLocalScale) * mobScale;
                        // Keep the complete posed silhouette inside the lane even during hit squash.
                        _currentLocalScale *= Mathf.Min(1f, path.LaneHalfWidth / (envelope.magnitude * 1.22f));
                    }
                    _spriteRenderer.sprite = frame;
                }
                else if ((_animation == null || !_animation.IsConfigured) &&
                    _mobVariants != null && _mobVariants.Length > 0)
                {
                    _spriteRenderer.sprite = _mobVariants[Random.Range(0, _mobVariants.Length)];
                }
                _spriteRenderer.sortingOrder = 20;
                _spriteRenderer.transform.localPosition = _theme != null ? Vector3.zero : _originalLocalPosition;
                _spriteRenderer.transform.localScale = _currentLocalScale;
                _spriteRenderer.flipX = _theme == null && _originalFlipX;
            }
            SetVariantVisibility(_theme == null || _theme.Idle == null);
            ApplyTint(RestingTint);
            _animation?.Initialize(_mob != null ? _mob.MobId : GetInstanceID(), _spriteRenderer, _theme);

            if (_hpText != null)
            {
                if (_theme != null) _hpText.fontSharedMaterial = DefenseThemePresentation.GetHealthMaterial(_originalHpMaterial);
                MeshRenderer hpRenderer = _hpText.GetComponent<MeshRenderer>();
                if (hpRenderer != null) hpRenderer.sortingOrder = 25;
            }
            UpdateHPDisplay(hp);
            if (_health != null)
            {
                _health.OnDamageTaken -= HandleDamageTaken;
                _health.OnDamageTaken += HandleDamageTaken;
            }
        }

        /// <summary>Updates the HP text display.</summary>
        public void UpdateHPDisplay(int currentHP)
        {
            if (_hpText != null) _hpText.SetText("{0}", currentHP);
            ApplyHpColor(currentHP);
        }

        /// <summary>Applies freeze tint and pauses the authored sprite animation.</summary>
        public void SetFrozen(bool frozen)
        {
            _isFrozen = frozen;
            _animation?.SetFrozen(frozen);
            if (!_isShaking) ApplyTint(RestingTint);
        }

        /// <summary>Plays the death visual effect.</summary>
        public void PlayDeathEffect()
        {
            if (ArrowSwarm.Effects.ParticleManager.HasInstance)
            {
                ArrowSwarm.Effects.ParticleManager.Instance.SpawnMobDeathEffect(transform.position);
            }
        }

        /// <summary>Resets animation and damage feedback before this mob returns to its pool.</summary>
        public void ResetVisuals()
        {
            StopDamageFlash();
            ResetHpText();
            _isFrozen = false;
            _animation?.ResetAnimation();
            if (_spriteRenderer != null)
            {
                if (_theme != null) _spriteRenderer.sprite = _originalSprite;
                _spriteRenderer.transform.localPosition = _originalLocalPosition;
                _spriteRenderer.transform.localScale = _currentLocalScale = _originalLocalScale;
                _spriteRenderer.flipX = _originalFlipX;
            }
            if (_theme != null && _hpText != null) _hpText.fontSharedMaterial = _originalHpMaterial;
            _theme = null;
            SetVariantVisibility(true);
            ApplyTint(RestingTint);
            if (_health != null) _health.OnDamageTaken -= HandleDamageTaken;
        }

        /// <summary>Updates the facing direction of the mob sprite.</summary>
        public void UpdateFacingDirection(Vector2 direction)
        {
            if (_theme != null || _spriteRenderer == null || direction == Vector2.zero) return;
            if (direction.x < -0.1f) _spriteRenderer.flipX = true;
            else if (direction.x > 0.1f) _spriteRenderer.flipX = false;
        }

        private void SetVariantVisibility(bool visible)
        {
            if (_additionalRenderers == null) return;
            foreach (var renderer in _additionalRenderers)
                if (renderer != null) renderer.forceRenderingOff = !visible;
        }
    }
}
