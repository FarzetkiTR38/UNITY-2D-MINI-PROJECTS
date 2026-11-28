namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>External pages opened from Settings.</summary>
    public partial class GameConfig
    {
        [Header("Links")]
        [SerializeField, Tooltip("Opened by Settings > Policies.")]
        private string _privacyPolicyUrl = "https://farzetkigames.com.tr/arrowswarm/privacy-policy";

        /// <summary>Privacy policy page shown from Settings.</summary>
        public string PrivacyPolicyUrl => _privacyPolicyUrl;
    }
}
