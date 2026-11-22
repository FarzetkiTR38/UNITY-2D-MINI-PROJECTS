namespace ArrowSwarm.UI
{
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using ArrowSwarm.Localization;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>One shop row: shows the store price (or OWNED) on its buy pill and starts the purchase. Styling is authored.</summary>
    public class ShopProductRow : MonoBehaviour
    {
        /// <summary>Which configured product this row sells.</summary>
        public enum ProductKind { RemoveAds, StarterPack }

        [SerializeField] private ProductKind _product;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TextMeshProUGUI _priceText;

        private void Awake() { if (_buyButton != null) _buyButton.onClick.AddListener(Buy); }

        private void OnEnable()
        {
            StoreManager.OnChanged += Refresh;
            StoreManager.OnPurchaseFinished += HandlePurchaseFinished;
            Refresh();
        }

        private void OnDisable()
        {
            StoreManager.OnChanged -= Refresh;
            StoreManager.OnPurchaseFinished -= HandlePurchaseFinished;
        }

        private string ProductId
        {
            get
            {
                var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
                if (config == null) return null;
                return _product == ProductKind.StarterPack ? config.StarterPackProductId : config.RemoveAdsProductId;
            }
        }

        /// <summary>Updates price/owned state from the store.</summary>
        public void Refresh()
        {
            var store = StoreManager.HasInstance ? StoreManager.Instance : null;
            string id = ProductId;
            bool owned = store != null && id != null && store.Owns(id);
            string price = store?.PriceText(id);
            if (_priceText != null)
                _priceText.text = owned ? Text("shop_owned", "OWNED") : !string.IsNullOrEmpty(price) ? price : "…";
            if (_buyButton != null) _buyButton.interactable = !owned && !string.IsNullOrEmpty(price);
        }

        private void Buy()
        {
            AudioManager.Instance?.PlayButtonClick();
            string id = ProductId;
            if (id == null || !StoreManager.HasInstance) return;
            if (_buyButton != null) _buyButton.interactable = false;
            StoreManager.Instance.Buy(id);
        }

        private void HandlePurchaseFinished(string productId, bool success) => Refresh();

        private static string Text(string key, string fallback) =>
            LocalizationManager.HasInstance ? LocalizationManager.Instance.GetText(key, fallback) : fallback;
    }
}
