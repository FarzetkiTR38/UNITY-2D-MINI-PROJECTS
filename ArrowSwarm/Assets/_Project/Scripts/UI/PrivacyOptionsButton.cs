namespace ArrowSwarm.UI
{
    using ArrowSwarm.Ads;
    using ArrowSwarm.Audio;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Settings entry for Google's privacy options form. Visible only where consent rules require it (EEA/UK),
    /// so other players never see it. Layout and styling are authored on the button in the prefab.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PrivacyOptionsButton : MonoBehaviour
    {
        [SerializeField] private GameObject _visibilityRoot;

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(Open);
        }

        private void OnEnable()
        {
            AdConsent.OnConsentUpdated += Refresh;
            Refresh();
        }

        private void OnDisable() => AdConsent.OnConsentUpdated -= Refresh;

        private void Refresh()
        {
            bool show = AdConsent.PrivacyOptionsRequired;
            if (_visibilityRoot != null && _visibilityRoot != gameObject) { _visibilityRoot.SetActive(show); return; }
            // Stay active (so consent updates still reach us) but take no space and draw nothing when hidden.
            _button.interactable = show;
            foreach (var g in GetComponentsInChildren<Graphic>(true)) g.enabled = show;
            var layout = GetComponent<LayoutElement>();
            if (layout != null) layout.ignoreLayout = !show;
        }

        private void Open()
        {
            AudioManager.Instance?.PlayButtonClick();
            AdConsent.ShowPrivacyOptions(this);
        }
    }
}
