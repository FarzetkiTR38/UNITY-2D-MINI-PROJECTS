namespace ArrowSwarm.UI
{
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Shop panel (opened from Settings): product rows, Restore Purchases, and back/close to Settings.</summary>
    public class ShopUI : MonoBehaviour
    {
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _restoreButton;
        [SerializeField] private GameObject _returnPanel;

        private void Awake()
        {
            if (_backButton != null) _backButton.onClick.AddListener(Return);
            if (_closeButton != null) _closeButton.onClick.AddListener(Return);
            if (_restoreButton != null) _restoreButton.onClick.AddListener(Restore);
        }

        private void OnEnable()
        {
            if (StoreManager.HasInstance) StoreManager.Instance.Connect();
        }

        private void Restore()
        {
            AudioManager.Instance?.PlayButtonClick();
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
