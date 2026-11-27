namespace ArrowSwarm.Arrow
{
    using System;
    using UnityEngine;
    using MobUnit = ArrowSwarm.Mob.Mob;

    /// <summary>
    /// Counts consecutive kills of one flying arrow. While a lethal hit resolves, <see cref="CurrentKillStep"/>
    /// tells kill listeners (audio) which note of the ladder to play; from the second kill a combo callout is raised.
    /// </summary>
    public static class ArrowCombo
    {
        /// <summary>1-based kill step of the arrow whose lethal hit is resolving now; 0 outside arrow kills.</summary>
        public static int CurrentKillStep { get; private set; }

        /// <summary>Raised from the second consecutive kill of one arrow (world position, kill count).</summary>
        public static event Action<Vector3, int> OnComboReached;

        /// <summary>Signals a damaging contact with a living mob, including lethal hits.</summary>
        public static event Action OnProjectileHit;

        /// <summary>Applies the arrow's damage to the mob and advances the arrow's chain on a kill.</summary>
        public static void Hit(Arrow arrow, MobUnit mob)
        {
            if (arrow == null || mob == null) return;
            int damage = arrow.GetDamage();
            var health = mob.Health;
            if (mob.IsAlive && health != null && damage > 0) OnProjectileHit?.Invoke();
            bool lethal = mob.IsAlive && health != null && health.CurrentHP <= damage;
            if (!lethal) { mob.TakeDamage(damage); return; }

            int step = ++arrow.ComboKills;
            Vector3 position = mob.transform.position;
            CurrentKillStep = step;
            try { mob.TakeDamage(damage); }
            finally { CurrentKillStep = 0; }
            if (step >= 2) OnComboReached?.Invoke(position, step);
        }
    }
}
