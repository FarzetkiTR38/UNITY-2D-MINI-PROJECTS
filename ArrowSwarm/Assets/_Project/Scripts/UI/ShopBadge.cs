namespace ArrowSwarm.UI
{
    using ArrowSwarm.Ads;
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Main-menu shop shortcut (Starter Pack / Remove Ads). Opens the Shop panel, hides itself once its offer is
    /// owned, and idles with a light bob, pulse ring, shine sweep, sparkle and alert nudge. Visuals are authored in
    /// the scene; this only moves the assigned parts on unscaled time.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ShopBadge : MonoBehaviour
    {
        public enum Offer { StarterPack, RemoveAds }

        [SerializeField] private Offer _offer;
        [SerializeField] private GameObject _shopPanel;

        [Header("Animated Parts (optional)")]
        [SerializeField] private RectTransform _body;
        [SerializeField] private RectTransform _ring;
        [SerializeField] private Graphic _ringGraphic;
        [SerializeField] private RectTransform _shine;
        [SerializeField] private RectTransform _sparkle;
        [SerializeField] private Graphic _sparkleGraphic;
        [SerializeField] private RectTransform _alertDot;
        [SerializeField] private RectTransform _spinIcon;

        [Header("Motion")]
        [Tooltip("Offsets this badge's cycles so neighbouring badges do not move in sync (0-1).")]
        [SerializeField, Range(0f, 1f)] private float _phase;
        [SerializeField] private float _bobHeight = 8f;
        [SerializeField] private float _bobPeriod = 3f;
        [SerializeField] private float _ringPeriod = 2.4f;
        [SerializeField] private float _ringGrowth = 0.45f;
        [SerializeField] private float _shinePeriod = 4f;
        [SerializeField] private float _sparklePeriod = 2.6f;
        [SerializeField] private float _nudgePeriod = 4f;
        [SerializeField] private float _spinPeriod = 7f;

        private Vector2 _bodyRest;
        private float _shineTravel;
        private float _ringAlpha = 1f;
        private float _sparkleAlpha = 1f;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OpenShop);
            if (_body != null) _bodyRest = _body.anchoredPosition;
            if (_ringGraphic != null) _ringAlpha = _ringGraphic.color.a;
            if (_sparkleGraphic != null) _sparkleAlpha = _sparkleGraphic.color.a;
            if (_shine != null && _shine.parent is RectTransform area)
                _shineTravel = (area.rect.width + _shine.rect.width) * 0.75f;
        }

        private void OnEnable()
        {
            Entitlements.OnChanged += RefreshVisibility;
            StoreManager.OnChanged += RefreshVisibility;
            RefreshVisibility();
        }

        private void OnDisable()
        {
            Entitlements.OnChanged -= RefreshVisibility;
            StoreManager.OnChanged -= RefreshVisibility;
        }

        /// <summary>True when the offer behind this badge is already owned on this device.</summary>
        public bool IsOwned()
        {
            if (Entitlements.AdsRemoved && _offer == Offer.RemoveAds) return true;
            if (_offer == Offer.RemoveAds) return false;
            if (!StoreManager.HasInstance || !GameManager.HasInstance || GameManager.Instance.Config == null) return false;
            return StoreManager.Instance.Owns(GameManager.Instance.Config.StarterPackProductId);
        }

        private void RefreshVisibility()
        {
            if (IsOwned()) gameObject.SetActive(false);
        }

        private void OpenShop()
        {
            AudioManager.Instance?.PlayButtonClick();
            var menu = FindFirstObjectByType<MainMenuUI>();
            if (menu != null && _shopPanel != null) menu.OpenPanel(_shopPanel);
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (_body != null)
                _body.anchoredPosition = _bodyRest + new Vector2(0f, Mathf.Sin((t / _bobPeriod + _phase) * Mathf.PI * 2f) * _bobHeight);

            if (_ring != null)
            {
                float u = Cycle(t, _ringPeriod);
                _ring.localScale = Vector3.one * (1f + _ringGrowth * u);
                if (_ringGraphic != null) SetAlpha(_ringGraphic, _ringAlpha * (1f - u));
            }

            if (_shine != null)
            {
                // Rests off to the left for most of the cycle, then sweeps across the bubble.
                float u = Mathf.InverseLerp(0.6f, 0.9f, Cycle(t, _shinePeriod));
                var p = _shine.anchoredPosition;
                p.x = Mathf.Lerp(-_shineTravel, _shineTravel, u);
                _shine.anchoredPosition = p;
            }

            if (_sparkle != null)
            {
                float u = Cycle(t, _sparklePeriod);
                float s = Mathf.Sin(u * Mathf.PI);
                _sparkle.localScale = Vector3.one * (0.2f + 0.8f * s);
                _sparkle.localRotation = Quaternion.Euler(0f, 0f, 45f * u);
                if (_sparkleGraphic != null) SetAlpha(_sparkleGraphic, _sparkleAlpha * s);
            }

            if (_alertDot != null)
            {
                float u = Cycle(t, _nudgePeriod);
                float scale = 1f, angle = 0f;
                if (u > 0.8f && u <= 0.86f) { float k = (u - 0.8f) / 0.06f; scale = Mathf.Lerp(1f, 1.25f, k); angle = Mathf.Lerp(0f, -10f, k); }
                else if (u > 0.86f && u <= 0.92f) { float k = (u - 0.86f) / 0.06f; scale = Mathf.Lerp(1.25f, 1.1f, k); angle = Mathf.Lerp(-10f, 8f, k); }
                else if (u > 0.92f) { float k = (u - 0.92f) / 0.08f; scale = Mathf.Lerp(1.1f, 1f, k); angle = Mathf.Lerp(8f, 0f, k); }
                _alertDot.localScale = Vector3.one * scale;
                _alertDot.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (_spinIcon != null)
                _spinIcon.localRotation = Quaternion.Euler(0f, 0f, -360f * Cycle(t, _spinPeriod));
        }

        private float Cycle(float time, float period) => period <= 0f ? 0f : Mathf.Repeat(time / period + _phase, 1f);

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            var c = graphic.color;
            c.a = alpha;
            graphic.color = c;
        }
    }
}
