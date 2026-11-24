namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Master ad switch, e.g. for an ad-free closed test.</summary>
    public partial class GameConfig
    {
        [Header("Ads")]
        [SerializeField, Tooltip("Off: the ad SDK never starts and no ad is requested (not even test ads). " +
            "Rewarded actions grant their reward instantly and interstitials are skipped. Turn on for release.")]
        private bool _adsEnabled = true;

        /// <summary>Whether ads (rewarded and interstitial) are active.</summary>
        public bool AdsEnabled => _adsEnabled;
    }
}
