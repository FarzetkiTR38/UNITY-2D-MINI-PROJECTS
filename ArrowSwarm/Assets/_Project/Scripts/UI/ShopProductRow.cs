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
            _purchasing = false;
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
            // Stays tappable while prices load so a tap can retry the store connection and explain the wait.
            if (_buyButton != null) _buyButton.interactable = !owned && !_purchasing;
        }

        private bool _purchasing;

        private void Buy()
        {
            AudioManager.Instance?.PlayButtonClick();
            string id = ProductId;
            var store = StoreManager.HasInstance ? StoreManager.Instance : null;
            if (id == null || store == null) return;
            if (string.IsNullOrEmpty(store.PriceText(id)))
            {
                store.Connect();
                Shop?.ShowStatus("shop_unavailable", "Store unavailable right now. Please try again.");
                return;
            }
            _purchasing = true;
            Refresh();
            store.Buy(id);
        }

        private void HandlePurchaseFinished(string productId, bool success)
        {
            if (productId == ProductId && _purchasing)
            {
                _purchasing = false;
                if (success) Shop?.ShowStatus("shop_thanks", "Thank you! Purchase complete.");
                else Shop?.ShowStatus("shop_failed", "Purchase was not completed.");
            }
            Refresh();
        }

        private ShopUI Shop => GetComponentInParent<ShopUI>(true);

        private static string Text(string key, string fallback) =>
            LocalizationManager.HasInstance ? LocalizationManager.Instance.GetText(key, fallback) : fallback;
    }
}
