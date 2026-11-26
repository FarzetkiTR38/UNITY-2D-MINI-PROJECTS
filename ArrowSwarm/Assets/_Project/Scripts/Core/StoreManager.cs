namespace ArrowSwarm.Core
{
    using System;
    using System.Collections.Generic;
    using ArrowSwarm.Ads;
    using ArrowSwarm.Utils;
    using UnityEngine;
    using UnityEngine.Purchasing;

    /// <summary>
    /// Unity IAP 5 store. Remove Ads is a non-consumable that turns interstitials off; further products plug in
    /// through the partial hooks. Grants on the pending order and then confirms it; owned products are restored
    /// from the store on each connection.
    /// </summary>
    public partial class StoreManager : Singleton<StoreManager>
    {
        private StoreController _store;
        private bool _connecting;

        /// <summary>Raised when prices, ownership or availability change (UI refresh).</summary>
        public static event Action OnChanged;
        /// <summary>Raised when a purchase finishes (product id, success).</summary>
        public static event Action<string, bool> OnPurchaseFinished;

        /// <summary>True once products were fetched from the store.</summary>
        public bool Ready { get; private set; }

        private static GameConfig Config => GameManager.HasInstance ? GameManager.Instance.Config : null;

        protected override void OnSingletonAwake() => Connect();

        /// <summary>Connects to the default store and fetches both products (safe to call again after a failure).</summary>
        public async void Connect()
        {
            if (_connecting || Ready || MapSceneController.IsTestSession || Config == null) return;
            _connecting = true;
            try
            {
                _store = UnityIAPServices.StoreController();
                _store.OnStoreConnected += () =>
                {
                    var products = new List<ProductDefinition> { new ProductDefinition(Config.RemoveAdsProductId, ProductType.NonConsumable) };
                    AddExtraProducts(products);
                    _store.FetchProducts(products);
                };
                _store.OnStoreDisconnected += failure => { Ready = false; Debug.LogWarning("[ArrowSwarm] Store disconnected: " + failure.message); OnChanged?.Invoke(); };
                _store.OnProductsFetched += products => { Ready = true; _store.FetchPurchases(); OnChanged?.Invoke(); };
                _store.OnProductsFetchFailed += failure => Debug.LogWarning("[ArrowSwarm] Store products unavailable: " + failure.FailureReason);
                _store.OnPurchasesFetched += HandleExistingOrders;
                _store.OnPurchasesFetchFailed += failure => Debug.LogWarning("[ArrowSwarm] Store purchases unavailable: " + failure.message);
                _store.OnPurchaseDeferred += deferred => Debug.Log("[ArrowSwarm] Purchase pending approval: " + FirstProduct(deferred));
                _store.OnPurchasePending += HandlePending;
                _store.OnPurchaseFailed += failed => { string id = FirstProduct(failed); Debug.LogWarning("[ArrowSwarm] Purchase failed: " + id + " " + failed.FailureReason); OnPurchaseFinished?.Invoke(id, false); };
                await _store.Connect();
            }
            catch (Exception error) { Debug.LogWarning("[ArrowSwarm] Store connection failed: " + error.Message); }
            finally { _connecting = false; }
        }

        /// <summary>Localized price from the store, or null before products are fetched.</summary>
        public string PriceText(string productId) => Ready ? _store.GetProductById(productId)?.metadata?.localizedPriceString : null;

        /// <summary>Whether this non-consumable is owned on this device.</summary>
        public bool Owns(string productId)
        {
            var config = Config;
            if (config == null) return false;
            bool owned = productId == config.RemoveAdsProductId && Entitlements.AdsRemoved;
            OwnsExtra(productId, ref owned);
            return owned;
        }

        /// <summary>Starts the store purchase flow for a product.</summary>
        public void Buy(string productId)
        {
            if (!Ready) { Connect(); OnPurchaseFinished?.Invoke(productId, false); return; }
            var product = _store.GetProductById(productId);
            if (product == null || !product.availableToPurchase) { OnPurchaseFinished?.Invoke(productId, false); return; }
            _store.PurchaseProduct(product);
        }

        /// <summary>Re-reads owned purchases from the store (Android restores automatically; also used by the Restore button).</summary>
        public void Restore()
        {
            if (!Ready) { Connect(); return; }
            _store.FetchPurchases();
            _store.RestoreTransactions((ok, message) => { if (!ok) Debug.Log("[ArrowSwarm] Restore: " + message); });
        }

        private void HandlePending(PendingOrder order)
        {
            string id = FirstProduct(order);
            Grant(id);
            _store.ConfirmPurchase(order);
            OnPurchaseFinished?.Invoke(id, true);
            OnChanged?.Invoke();
        }

        private void HandleExistingOrders(Orders orders)
        {
            foreach (var order in orders.ConfirmedOrders) Grant(FirstProduct(order));
            foreach (var order in orders.PendingOrders) { Grant(FirstProduct(order)); _store.ConfirmPurchase(order); }
            OnChanged?.Invoke();
        }

        /// <summary>Applies a product's rewards; the Starter Pack items are granted once.</summary>
        private void Grant(string productId)
        {
            var config = Config;
            if (config == null || string.IsNullOrEmpty(productId)) return;
            if (productId == config.RemoveAdsProductId) Entitlements.GrantAdsRemoved();
            GrantExtra(productId);
        }

        partial void AddExtraProducts(List<ProductDefinition> products);
        partial void OwnsExtra(string productId, ref bool owned);
        partial void GrantExtra(string productId);

        private static string FirstProduct(Order order)
        {
            if (order?.CartOrdered == null) return null;
            foreach (var item in order.CartOrdered.Items()) return item?.Product?.definition?.id;
            return null;
        }
    }
}
