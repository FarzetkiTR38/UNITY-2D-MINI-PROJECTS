namespace ArrowSwarm.Core
{
    using System.Collections.Generic;
    using ArrowSwarm.Ads;
    using ArrowSwarm.Data;
    using UnityEngine;
    using UnityEngine.Purchasing;

    /// <summary>Starter Pack: a non-consumable that removes interstitials and grants tips and freezes once per device.</summary>
    public partial class StoreManager
    {
        private const string StarterGrantedKey = "ArrowSwarm_StarterGranted";

        partial void AddExtraProducts(List<ProductDefinition> products)
        {
            if (Config != null) products.Add(new ProductDefinition(Config.StarterPackProductId, ProductType.NonConsumable));
        }

        partial void OwnsExtra(string productId, ref bool owned)
        {
            if (Config != null && productId == Config.StarterPackProductId) owned = PlayerPrefs.GetInt(StarterGrantedKey, 0) == 1;
        }

        partial void GrantExtra(string productId)
        {
            var config = Config;
            if (config == null || productId != config.StarterPackProductId) return;
            Entitlements.GrantAdsRemoved();
            if (PlayerPrefs.GetInt(StarterGrantedKey, 0) == 1) return;
            PlayerPrefs.SetInt(StarterGrantedKey, 1);
            PlayerPrefs.Save();
            if (!DataManager.HasInstance) return;
            DataManager.Instance.ModifyTipCount(config.StarterPackTips);
            DataManager.Instance.ModifyFreezeCount(config.StarterPackFreezes);
        }
    }
}
