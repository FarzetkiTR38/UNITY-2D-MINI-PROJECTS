namespace ArrowSwarm.Data
{
    using ArrowSwarm.Modes;

    /// <summary>Mode-aware operations leave all original Defense entry points intact.</summary>
    public partial class DataManager
    {
        /// <summary>Persists menu selection; invalid legacy values default to Defense.</summary>
        public void SelectMode(GameModeId mode)
        {
            if (!System.Enum.IsDefined(typeof(GameModeId), mode)) mode = GameModeId.Defense;
            PlayerData.selectedGameMode = mode;
            NotifyAndSave(false);
        }

        /// <summary>Returns independent unlock progress for the selected campaign.</summary>
        public int GetHighestLevel(GameModeId mode) => mode == GameModeId.Defense
            ? PlayerData.highestLevel : ExpandedProgress(mode).HighestLevel;

        /// <summary>Returns independent current level for the selected campaign.</summary>
        public int GetCurrentLevel(GameModeId mode) => mode == GameModeId.Defense
            ? PlayerData.currentLevel : ExpandedProgress(mode).CurrentLevel;

        /// <summary>Returns the best star record from the specified campaign.</summary>
        public int GetLevelStars(GameModeId mode, int level) => mode == GameModeId.Defense
            ? GetLevelStars(level) : PlayerData.GetModeProgress(mode).GetStars(level);

        /// <summary>Selects an unlocked puzzle level, preserving legacy Defense selection semantics.</summary>
        public void SetCurrentLevel(GameModeId mode, int level)
        {
            if (mode == GameModeId.Defense) { SetCurrentLevel(level); return; }
            ExpandedProgress(mode).Select(level);
            NotifyAndSave();
        }

        /// <summary>Stores a puzzle result, advances its saved selection and refreshes the aggregate leaderboard.</summary>
        public void CompletePuzzleLevel(GameModeId mode, int level, int lives, int levelCount)
        {
            if (mode == GameModeId.Defense) return;
            var progress = PlayerData.GetModeProgress(mode);
            progress.Complete(level, lives, levelCount);
            if (lives > 0 && level < levelCount && progress.CurrentLevel == level && level < progress.HighestLevel)
                progress.Select(level + 1);
            NotifyAndSave();
        }

        private ModeProgress ExpandedProgress(GameModeId mode)
        {
            var progress = PlayerData.GetModeProgress(mode);
            int count = 0;
            // Menu and gameplay serialize these catalog assets, including while their panels are inactive.
            foreach (var catalog in UnityEngine.Resources.FindObjectsOfTypeAll<PuzzleCatalog>())
                if (catalog != null && catalog.Count > 0 && catalog.Get(1) != null && catalog.Get(1).Mode == mode)
                    count = UnityEngine.Mathf.Max(count, catalog.Count);
            progress.ExpandCatalog(count);
            return progress;
        }
    }
}
