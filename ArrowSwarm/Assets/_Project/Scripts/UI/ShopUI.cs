namespace ArrowSwarm.UI
{
    using System.Collections;
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using ArrowSwarm.Localization;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Shop panel: product rows, Restore Purchases, a short status line, and back/close navigation.</summary>
    public class ShopUI : MonoBehaviour, IAnimatedMenuPanel
    {
        [Header("Pop-in")]
        [SerializeField] private RectTransform _dialogBox;
        [SerializeField] private CanvasGroup _canvasGroup;
        private readonly MenuPanelTransition _transition = new MenuPanelTransition();

        [SerializeField] private Button _backButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _restoreButton;
        [Tooltip("Panel opened by back/close; empty returns to the main menu.")]
        [SerializeField] private GameObject _returnPanel;
        [Tooltip("Optional line for store feedback (unavailable, thanks, restoring).")]
        [SerializeField] private TextMeshProUGUI _statusText;
        [SerializeField] private float _statusSeconds = 3f;

        private Coroutine _statusRoutine;

        private void Awake()
        {
            if (_backButton != null) _backButton.onClick.AddListener(Return);
            if (_closeButton != null) _closeButton.onClick.AddListener(Return);
            if (_restoreButton != null) _restoreButton.onClick.AddListener(Restore);
        }

        private void OnEnable()
        {
            if (_statusText != null) _statusText.text = string.Empty;
            if (StoreManager.HasInstance) StoreManager.Instance.Connect();
        }

        private void OnDisable() => _transition.Reset(this);

        /// <summary>Activates the shop with the shared menu pop-in.</summary>
        public void Show()
        {
            gameObject.SetActive(true);
            _transition.Open(this, _dialogBox, _canvasGroup);
        }

        /// <summary>Plays the pop-out, then deactivates.</summary>
        public bool CloseAnimated(System.Action onClosed) => _transition.Close(this, _dialogBox, _canvasGroup, onClosed);

        /// <summary>Shows a localized status message for a few seconds.</summary>
        public void ShowStatus(string key, string fallback)
        {
            if (_statusText == null) return;
            _statusText.text = LocalizationManager.HasInstance ? LocalizationManager.Instance.GetText(key, fallback) : fallback;
            if (_statusRoutine != null) StopCoroutine(_statusRoutine);
            if (isActiveAndEnabled) _statusRoutine = StartCoroutine(ClearStatusLater());
        }

        private IEnumerator ClearStatusLater()
        {
            yield return new WaitForSecondsRealtime(_statusSeconds);
            if (_statusText != null) _statusText.text = string.Empty;
            _statusRoutine = null;
        }

        private void Restore()
        {
            AudioManager.Instance?.PlayButtonClick();
            ShowStatus("shop_restoring", "Checking your purchases…");
            if (StoreManager.HasInstance) StoreManager.Instance.Restore();
        }

        private void Return()
        {
            AudioManager.Instance?.PlayButtonClick();
            var menu = FindFirstObjectByType<MainMenuUI>();
            if (menu == null) { gameObject.SetActive(false); return; }
            if (_returnPanel != null) menu.OpenPanel(_returnPanel); else menu.BackToMain();
        }
    }
}
