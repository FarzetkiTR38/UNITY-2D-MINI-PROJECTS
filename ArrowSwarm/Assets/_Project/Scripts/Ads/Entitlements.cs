namespace ArrowSwarm.Ads
{
    using System;
    using UnityEngine;

    /// <summary>Purchased entitlements that change ad behaviour. Restored from the store on every connection.</summary>
    public static class Entitlements
    {
        private const string NoAdsKey = "ArrowSwarm_NoAds";

        /// <summary>True when Remove Ads or the Starter Pack was bought: interstitials are skipped (rewarded ads stay optional).</summary>
        public static bool AdsRemoved => PlayerPrefs.GetInt(NoAdsKey, 0) == 1;

        /// <summary>Raised when an entitlement changes.</summary>
        public static event Action OnChanged;

        /// <summary>Grants ad removal (idempotent).</summary>
        public static void GrantAdsRemoved()
        {
            if (AdsRemoved) return;
            PlayerPrefs.SetInt(NoAdsKey, 1);
            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }
    }
}
