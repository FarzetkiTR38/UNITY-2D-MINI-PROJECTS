namespace ArrowSwarm.Core
{
    using System;
    using UnityEngine;

    /// <summary>What an achievement measures.</summary>
    public enum AchievementType { ComboKills, DefenseLevel, TotalStars, PerfectWins, ShapesLevels, ColorShiftLevels }

    /// <summary>One achievement: local key (also the localization key suffix), Play Games ID and threshold.</summary>
    [Serializable]
    public sealed class AchievementDefinition
    {
        [SerializeField] private string _key;
        [SerializeField, Tooltip("Play Console achievement ID (CgkI...). Placeholder until created.")] private string _playGamesId;
        [SerializeField] private AchievementType _type;
        [SerializeField, Min(1)] private int _target = 1;
        public string Key => _key;
        public string PlayGamesId => _playGamesId;
        public AchievementType Type => _type;
        public int Target => _target;
        public AchievementDefinition(string key, AchievementType type, int target)
        { _key = key; _type = type; _target = target; _playGamesId = "REPLACE_" + key.ToUpperInvariant(); }
    }

    /// <summary>Achievement list and the Play Games switch (off until the Play Games app ID is set up).</summary>
    public partial class GameConfig
    {
        [Header("Achievements")]
        [SerializeField, Tooltip("Report unlocks to Google Play Games (needs play-services-games-v2 and the APP_ID manifest entry).")]
        private bool _playGamesEnabled;
        [SerializeField] private AchievementDefinition[] _achievements =
        {
            new AchievementDefinition("combo_5", AchievementType.ComboKills, 5),
            new AchievementDefinition("combo_10", AchievementType.ComboKills, 10),
            new AchievementDefinition("level_10", AchievementType.DefenseLevel, 10),
            new AchievementDefinition("level_25", AchievementType.DefenseLevel, 25),
            new AchievementDefinition("level_50", AchievementType.DefenseLevel, 50),
            new AchievementDefinition("stars_100", AchievementType.TotalStars, 100),
            new AchievementDefinition("perfect_10", AchievementType.PerfectWins, 10),
            new AchievementDefinition("shapes_10", AchievementType.ShapesLevels, 10),
        };

        /// <summary>Whether unlocks are also sent to Google Play Games.</summary>
        public bool PlayGamesEnabled => _playGamesEnabled;
        /// <summary>All achievements in display order.</summary>
        public AchievementDefinition[] Achievements => _achievements ?? Array.Empty<AchievementDefinition>();
    }
}
