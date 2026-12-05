namespace ArrowSwarm.Data
{
    using System;
    using System.Collections.Generic;
    using ArrowSwarm.Modes;
    using UnityEngine;

    /// <summary>Only durable campaign progress goes into the Play Games snapshot.</summary>
    [Serializable]
    internal sealed class PlayGamesProgress
    {
        private const int SchemaVersion = 1;
        public int version;
        public bool tutorialCompleted;
        public Campaign defense, shapes, colorShift;

        internal static PlayGamesProgress Capture(PlayerData player) => new PlayGamesProgress
        {
            version = SchemaVersion,
            tutorialCompleted = player.isTutorialCompleted,
            defense = Campaign.Merge(new Campaign { highest = player.highestLevel, stars = player.levelStars }, null),
            shapes = player.GetModeProgress(GameModeId.Shapes).CaptureForCloud(),
            colorShift = player.GetModeProgress(GameModeId.ColorShift).CaptureForCloud()
        };

        internal static PlayGamesProgress Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            var data = JsonUtility.FromJson<PlayGamesProgress>(json);
            if (data == null || data.version != SchemaVersion || data.defense?.IsValid != true ||
                data.shapes?.IsValid != true || data.colorShift?.IsValid != true)
                throw new InvalidOperationException("Unsupported campaign save format.");
            return data;
        }

        internal static PlayGamesProgress Merge(PlayGamesProgress a, PlayGamesProgress b) => new PlayGamesProgress
        {
            version = SchemaVersion,
            tutorialCompleted = (a?.tutorialCompleted ?? false) || (b?.tutorialCompleted ?? false),
            defense = Campaign.Merge(a?.defense, b?.defense),
            shapes = Campaign.Merge(a?.shapes, b?.shapes),
            colorShift = Campaign.Merge(a?.colorShift, b?.colorShift)
        };

        internal bool HasProgress => tutorialCompleted || defense.HasProgress || shapes.HasProgress || colorShift.HasProgress;

        internal void Apply(PlayerData player)
        {
            if (defense.highest > player.highestLevel) player.currentLevel = defense.highest;
            player.highestLevel = defense.highest;
            player.levelStars = defense.stars;
            player.GetModeProgress(GameModeId.Shapes).ApplyFromCloud(shapes);
            player.GetModeProgress(GameModeId.ColorShift).ApplyFromCloud(colorShift);
            player.isTutorialCompleted = tutorialCompleted;
        }

        /// <summary>Canonical union of the best result for every level and the farthest unlock.</summary>
        [Serializable]
        internal sealed class Campaign
        {
            public int highest;
            public List<LevelStarData> stars;
            internal bool HasProgress => highest > 1 || stars.Count > 0;
            internal bool IsValid => highest >= 1 && stars != null &&
                stars.TrueForAll(entry => entry.level >= 1 && entry.stars >= 1 && entry.stars <= 3);

            internal static Campaign Merge(Campaign a, Campaign b)
            {
                var byLevel = new SortedDictionary<int, int>();
                AddResults(byLevel, a?.stars);
                AddResults(byLevel, b?.stars);
                var merged = new Campaign
                {
                    highest = Math.Max(1, Math.Max(a?.highest ?? 1, b?.highest ?? 1)),
                    stars = new List<LevelStarData>(byLevel.Count)
                };
                foreach (var pair in byLevel)
                    merged.stars.Add(new LevelStarData { level = pair.Key, stars = pair.Value });
                return merged;
            }

            private static void AddResults(SortedDictionary<int, int> results, List<LevelStarData> stars)
            {
                if (stars == null) return;
                foreach (var entry in stars)
                {
                    if (entry.level < 1 || entry.stars < 1 || entry.stars > 3) continue;
                    if (!results.TryGetValue(entry.level, out int previous) || entry.stars > previous)
                        results[entry.level] = entry.stars;
                }
            }
        }
    }
}
