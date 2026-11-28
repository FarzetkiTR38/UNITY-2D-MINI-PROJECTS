namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Starter Pack product: tips + freezes + no interstitial ads, bought once.</summary>
    public partial class GameConfig
    {
        [Header("Store: Starter Pack")]
        [SerializeField, Tooltip("Non-consumable Play Console product ID.")] private string _starterPackProductId = "starter_pack";
        [SerializeField, Min(0)] private int _starterPackTips = 5;
        [SerializeField, Min(0)] private int _starterPackFreezes = 5;

        /// <summary>Play Console ID of the Starter Pack product.</summary>
        public string StarterPackProductId => _starterPackProductId;
        /// <summary>Tips granted by the Starter Pack.</summary>
        public int StarterPackTips => _starterPackTips;
        /// <summary>Freezes granted by the Starter Pack.</summary>
        public int StarterPackFreezes => _starterPackFreezes;
    }
}
