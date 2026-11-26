namespace ArrowSwarm.Core
{
    using UnityEngine;

    /// <summary>Mob entrance: enemies leave the portal small and grow to full size.</summary>
    public partial class GameConfig
    {
        [Header("Mob Spawn Pop")]
        [SerializeField, Range(0.05f, 1f), Tooltip("Scale (relative to the mob's size) right out of the portal.")]
        private float _mobSpawnStartScale = 0.5f;
        [SerializeField, Min(0f), Tooltip("Seconds to grow to full size. 0 turns the effect off.")]
        private float _mobSpawnGrowDuration = 0.5f;

        /// <summary>Starting scale factor of a freshly spawned mob.</summary>
        public float MobSpawnStartScale => _mobSpawnStartScale;
        /// <summary>Seconds a spawned mob takes to reach full size.</summary>
        public float MobSpawnGrowDuration => _mobSpawnGrowDuration;
    }
}
