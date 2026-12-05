namespace ArrowSwarm.Modes
{
    using System;
    using System.Collections.Generic;
    using ArrowSwarm.Data;
    using UnityEngine;

    /// <summary>Independent campaign progress; old saves safely start at level one.</summary>
    [Serializable]
    public sealed class ModeProgress
    {
        [SerializeField] private int _currentLevel = 1;
        [SerializeField] private int _highestLevel = 1;
        [SerializeField] private List<LevelStarData> _stars = new List<LevelStarData>();
        public int CurrentLevel => Mathf.Max(1, _currentLevel);
        public int HighestLevel => Mathf.Max(1, _highestLevel);
        public int TotalStars
        {
            get { int total = 0; if (_stars != null) foreach (var item in _stars) total += item.stars; return total; }
        }

        /// <summary>Returns the best result recorded for a campaign level.</summary>
        public int GetStars(int level)
        {
            if (_stars != null) foreach (var item in _stars) if (item.level == level) return item.stars;
            return 0;
        }

        /// <summary>Selects an already unlocked level without unlocking any other level.</summary>
        public void Select(int level) => _currentLevel = Mathf.Clamp(level, 1, HighestLevel);

        internal PlayGamesProgress.Campaign CaptureForCloud() =>
            PlayGamesProgress.Campaign.Merge(new PlayGamesProgress.Campaign { highest = HighestLevel, stars = _stars }, null);

        internal void ApplyFromCloud(PlayGamesProgress.Campaign campaign)
        {
            if (campaign.highest > HighestLevel) _currentLevel = campaign.highest;
            _highestLevel = campaign.highest;
            _stars = campaign.stars;
        }

        /// <summary>Unlocks newly appended entries only after the contiguous completed prefix; preserves best stars and valid selection.</summary>
        public bool ExpandCatalog(int levelCount)
        {
            if (levelCount < 1) return false;
            int highest = Mathf.Clamp(HighestLevel, 1, levelCount);
            // Only a completed current frontier can unlock another level during migration.
            if (highest < levelCount && GetStars(highest) > 0)
            {
                var completed = new HashSet<int>();
                foreach (var item in _stars) if (item.stars > 0) completed.Add(item.level);
                int next = 1;
                while (next < levelCount && completed.Contains(next)) next++;
                highest = Mathf.Max(highest, next);
            }
            int current = Mathf.Clamp(CurrentLevel, 1, highest);
            bool changed = _highestLevel != highest || _currentLevel != current;
            _highestLevel = highest; _currentLevel = current;
            return changed;
        }

        /// <summary>Records a personal best once and unlocks at most the following catalog entry.</summary>
        public void Complete(int level, int lives, int levelCount)
        {
            ExpandCatalog(levelCount);
            if (level < 1 || level > levelCount || lives < 1 || level > HighestLevel) return;
            if (_stars == null) _stars = new List<LevelStarData>();
            int best = Mathf.Clamp(lives, 1, 3);
            int index = _stars.FindIndex(item => item.level == level);
            if (index < 0) _stars.Add(new LevelStarData { level = level, stars = best });
            else if (best > _stars[index].stars) _stars[index] = new LevelStarData { level = level, stars = best };
            _highestLevel = Mathf.Clamp(Mathf.Max(HighestLevel, level + 1), 1, levelCount);
        }
    }
}
