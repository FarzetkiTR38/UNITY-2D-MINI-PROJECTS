namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>In-app products. IDs are placeholders until the matching products exist in Play Console.</summary>
    public partial class GameConfig
    {
        [Header("Store (Play Console product IDs)")]
        [SerializeField, Tooltip("Non-consumable: removes interstitial ads.")] private string _removeAdsProductId = "remove_ads";

        /// <summary>Play Console ID of the Remove Ads product.</summary>
        public string RemoveAdsProductId => _removeAdsProductId;
    }
}
