namespace ArrowSwarm.Data
{
    using System;
    using ArrowSwarm.Core;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Manages saving and loading player data to/from local storage.
    /// Uses PlayerPrefs with JSON serialization.
    /// </summary>
    public partial class DataManager : Singleton<DataManager>
    {
        private const string SAVE_KEY = "ArrowSwarm_PlayerData";
        private const string BACKUP_KEY = "ArrowSwarm_PlayerData_Backup";

        [SerializeField] private bool _autoSaveOnChange = true;

        private PlayerData _playerData;

        /// <summary>
        /// Current player data. Loaded on first access.
        /// </summary>
        public PlayerData PlayerData
        {
            get
            {
                if (_playerData == null)
                {
                    Load();
                }
                return _playerData;
            }
        }

        /// <summary>Event fired when player data changes.</summary>
        public static event Action<PlayerData> OnPlayerDataChanged;

        protected override void OnSingletonAwake()
        {
            if (MapSceneController.IsTestSession)
            {
                BeginMapTest();
                return;
            }
            Load();
            CheckDailyLogin();
        }

        /// <summary>
        /// Saves current player data to local storage.
        /// </summary>
        public void Save()
        {
            if (_mapTestSession || _playerData == null) return;

            string json = JsonUtility.ToJson(_playerData);

            // Back up previous valid save if present before writing new one
            if (PlayerPrefs.HasKey(SAVE_KEY))
            {
                string previous = PlayerPrefs.GetString(SAVE_KEY);
                // Recovery must never replace a healthy backup with the damaged primary.
                if (!string.IsNullOrWhiteSpace(previous) && TryLoadKey(SAVE_KEY) != null)
                {
                    PlayerPrefs.SetString(BACKUP_KEY, previous);
                }
            }

            PlayerPrefs.SetString(SAVE_KEY, json);
            PlayerPrefs.Save();
            LogDebug("Player data saved (and backed up).");
        }

        internal bool CanAutoSave => !_mapTestSession && _autoSaveOnChange && _playerData != null;

        internal bool CanSyncPlayGamesProgress => CanAutoSave;

        internal bool AcceptPlayGamesProgress(string owner, PlayGamesProgress progress)
        {
            if (!CanSyncPlayGamesProgress || string.IsNullOrEmpty(owner)) return false;
            bool newOwner = string.IsNullOrEmpty(_playerData.playGamesProgressOwner);
            if (!newOwner && _playerData.playGamesProgressOwner != owner) return false;
            _playerData.playGamesProgressOwner = owner;
            bool changed = JsonUtility.ToJson(PlayGamesProgress.Capture(_playerData)) != JsonUtility.ToJson(progress);
            if (changed)
            {
                progress.Apply(_playerData);
                NotifyAndSave(false);
            }
            else if (newOwner) Save();
            return true;
        }

        /// <summary>
        /// Loads player data from local storage. Recovers from backup if primary save was damaged.
        /// </summary>
        public void Load()
        {
            if (_mapTestSession) return;
            _playerData = TryLoadKey(SAVE_KEY);

            if (_playerData == null)
            {
                // Primary save missing or corrupted: attempt immediate recovery from backup!
                LogDebug("Primary save missing or damaged. Checking backup save...");
                _playerData = TryLoadKey(BACKUP_KEY);

                if (_playerData != null)
                {
                    Debug.LogWarning("[ArrowSwarm] DataManager: Player progress successfully RESTORED from backup save!");
                    Save(); // Re-persist healthy data to primary slot
                    return;
                }
            }

            if (_playerData == null)
            {
                _playerData = PlayerData.CreateDefault();
                Save();
                LogDebug("No valid save or backup found. Created default player data.");
            }
            else
            {
                LogDebug("Player data loaded.");
            }
        }

        private PlayerData TryLoadKey(string key)
        {
            if (!PlayerPrefs.HasKey(key)) return null;

            string json = PlayerPrefs.GetString(key);
            if (string.IsNullOrWhiteSpace(json)) return null;

            try
            {
                return JsonUtility.FromJson<PlayerData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ArrowSwarm] DataManager: Failed to parse '{key}' ({ex.Message}).");
                return null;
            }
        }

        /// <summary>
        /// Updates the current level and saves.
        /// </summary>
        public void SetCurrentLevel(int level)
        {
            if (_playerData == null) return;
            _playerData.currentLevel = Mathf.Max(0, level);
            if (level > _playerData.highestLevel)
            {
                _playerData.highestLevel = level;
            }
            NotifyAndSave();
        }

        /// <summary>
        /// Directly sets the highest level reached and saves.
        /// </summary>
        public void SetHighestLevel(int highest)
        {
            if (_playerData == null) return;
            _playerData.highestLevel = Mathf.Max(1, highest);
            NotifyAndSave();
        }

        /// <summary>
        /// Gets whether the interactive tutorial has been completed.
        /// </summary>
        public bool IsTutorialCompleted => PlayerData?.isTutorialCompleted ?? false;

        /// <summary>
        /// Sets whether the tutorial is completed and persists changes.
        /// </summary>
        public void SetTutorialCompleted(bool completed)
        {
            if (_playerData == null) return;
            _playerData.isTutorialCompleted = completed;
            NotifyAndSave(false);
            LogDebug($"Tutorial completion status set to: {completed}");
        }

        /// <summary>
        /// Gets the total stars earned across all levels.
        /// </summary>
        public int GetTotalStars()
        {
            return _playerData != null ? _playerData.GetTotalStars() : 0;
        }

        /// <summary>
        /// Unlocks the next level if completed level is at or above highestLevel.
        /// </summary>
        public void UnlockNextLevel(int completedLevel)
        {
            if (_playerData == null) return;
            if (completedLevel >= _playerData.highestLevel)
            {
                _playerData.highestLevel = completedLevel + 1;
                NotifyAndSave();
            }
        }

        public int GetLevelStars(int level)
        {
            if (_playerData == null) return 0;
            return _playerData.GetStarsForLevel(level);
        }

        /// <summary>Records a Defense win and advances the saved selection before the player leaves the result.</summary>
        public void CompleteDefenseLevel(int level, int stars)
        {
            if (_playerData == null || level < 1) return;

            StoreBestDefenseStars(level, stars);
            int nextLevel = level + 1;
            _playerData.highestLevel = Mathf.Max(_playerData.highestLevel, nextLevel);
            if (_playerData.currentLevel == level)
                _playerData.currentLevel = nextLevel;
            NotifyAndSave();
        }

        public void SetLevelStars(int level, int stars)
        {
            if (_playerData == null) return;
            StoreBestDefenseStars(level, stars);
            NotifyAndSave();
        }

        private void StoreBestDefenseStars(int level, int stars)
        {
            if (_playerData.levelStars == null) 
                _playerData.levelStars = new System.Collections.Generic.List<LevelStarData>();

            stars = Mathf.Clamp(stars, 0, 3);
            bool found = false;
            for (int i = 0; i < _playerData.levelStars.Count; i++)
            {
                if (_playerData.levelStars[i].level == level)
                {
                    if (stars > _playerData.levelStars[i].stars)
                    {
                        var data = _playerData.levelStars[i];
                        data.stars = stars;
                        _playerData.levelStars[i] = data;
                    }
                    found = true;
                    break;
                }
            }

            if (!found)
                _playerData.levelStars.Add(new LevelStarData { level = level, stars = stars });
        }

        /// <summary>
        /// Forcefully sets stars for a specific level (0-3) without max comparison.
        /// </summary>
        public void ForceSetLevelStars(int level, int stars)
        {
            if (_playerData == null) return;
            if (_playerData.levelStars == null) 
                _playerData.levelStars = new System.Collections.Generic.List<LevelStarData>();

            stars = Mathf.Clamp(stars, 0, 3);
            bool found = false;
            for (int i = 0; i < _playerData.levelStars.Count; i++)
            {
                if (_playerData.levelStars[i].level == level)
                {
                    var data = _playerData.levelStars[i];
                    data.stars = stars;
                    _playerData.levelStars[i] = data;
                    found = true;
                    break;
                }
            }

            if (!found)
                _playerData.levelStars.Add(new LevelStarData { level = level, stars = stars });

            NotifyAndSave();
        }

        /// <summary>
        /// Sets a specific total star count by distributing across levels (3 per level).
        /// </summary>
        public void SetTotalStarsDirect(int targetTotalStars)
        {
            if (_playerData == null) return;
            if (_playerData.levelStars == null)
                _playerData.levelStars = new System.Collections.Generic.List<LevelStarData>();

            _playerData.levelStars.Clear();
            int remaining = Mathf.Max(0, targetTotalStars);
            int lvl = 1;
            while (remaining > 0)
            {
                int starsForThisLvl = Mathf.Min(3, remaining);
                _playerData.levelStars.Add(new LevelStarData { level = lvl, stars = starsForThisLvl });
                remaining -= starsForThisLvl;
                lvl++;
            }

            NotifyAndSave();
        }

        /// <summary>
        /// Unlocks all levels up to target level with specified stars per level.
        /// </summary>
        public void UnlockLevelsWithStars(int upToLevel, int starsPerLevel = 3)
        {
            if (_playerData == null) return;
            if (_playerData.levelStars == null)
                _playerData.levelStars = new System.Collections.Generic.List<LevelStarData>();

            starsPerLevel = Mathf.Clamp(starsPerLevel, 0, 3);
            for (int lvl = 1; lvl <= upToLevel; lvl++)
            {
                bool found = false;
                for (int i = 0; i < _playerData.levelStars.Count; i++)
                {
                    if (_playerData.levelStars[i].level == lvl)
                    {
                        var data = _playerData.levelStars[i];
                        data.stars = starsPerLevel;
                        _playerData.levelStars[i] = data;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    _playerData.levelStars.Add(new LevelStarData { level = lvl, stars = starsPerLevel });
                }
            }

            if (upToLevel > _playerData.highestLevel)
            {
                _playerData.highestLevel = upToLevel;
            }

            NotifyAndSave();
        }

        /// <summary>
        /// Directly sets the tip token balance.
        /// </summary>
        public void SetTipCount(int tips)
        {
            if (_playerData == null) return;
            _playerData.tipCount = Mathf.Max(0, tips);
            NotifyAndSave(false);
        }

        /// <summary>
        /// Adds or removes tip tokens.
        /// </summary>
        public void ModifyTipCount(int delta)
        {
            if (_playerData == null) return;
            _playerData.tipCount = Mathf.Max(0, _playerData.tipCount + delta);
            NotifyAndSave(false);
        }

        /// <summary>Number of available freeze charges.</summary>
        public int FreezeCount => _playerData != null ? _playerData.freezeCount : 0;

        /// <summary>
        /// Directly sets the freeze skill charge balance.
        /// </summary>
        public void SetFreezeCount(int count)
        {
            if (_playerData == null) return;
            _playerData.freezeCount = Mathf.Max(0, count);
            NotifyAndSave(false);
        }

        /// <summary>
        /// Adds or removes freeze skill charges.
        /// </summary>
        public void ModifyFreezeCount(int delta)
        {
            if (_playerData == null) return;
            _playerData.freezeCount = Mathf.Max(0, _playerData.freezeCount + delta);
            NotifyAndSave(false);
        }

        /// <summary>
        /// Updates audio volume settings.
        /// </summary>
        public void SetVolumes(float music, float sfx)
        {
            if (_playerData == null) return;
            _playerData.musicVolume = Mathf.Clamp01(music);
            _playerData.sfxVolume = Mathf.Clamp01(sfx);
            NotifyAndSave(false);
        }

        /// <summary>
        /// Toggles SFX sound effects on or off.
        /// </summary>
        public void SetSFXEnabled(bool enabled)
        {
            if (_playerData == null) return;
            _playerData.sfxEnabled = enabled;
            if (enabled && _playerData.sfxVolume <= 0.05f) _playerData.sfxVolume = 1.0f;
            NotifyAndSave(false);
        }

        /// <summary>
        /// Toggles VFX particle effects on or off.
        /// </summary>
        public void SetVFXEnabled(bool enabled)
        {
            if (_playerData == null) return;
            _playerData.vfxEnabled = enabled;
            NotifyAndSave(false);
        }

        /// <summary>
        /// Toggles vibration/haptics on or off.
        /// </summary>
        public void SetVibrationEnabled(bool enabled)
        {
            if (_playerData == null) return;
            bool turnedOn = enabled && !_playerData.vibrationEnabled;
            _playerData.vibrationEnabled = enabled;
            NotifyAndSave(false);
            // Turning vibration on previews it so the player feels the setting work.
            if (turnedOn) ArrowSwarm.Core.HapticManager.TriggerMedium();
        }

        /// <summary>
        /// Sets the current selected language and synchronizes the profile country code.
        /// </summary>
        public void SetLanguage(string language)
        {
            if (_playerData == null || string.IsNullOrEmpty(language)) return;
            string normalizedLang = ArrowSwarm.Localization.LocalizationManager.NormalizeLanguageCode(language);
            _playerData.selectedLanguage = normalizedLang;
            _playerData.playerCountry = ArrowSwarm.Localization.LocalizationManager.GetCountryCodeForLanguage(normalizedLang);
            NotifyAndSave(false);
        }

        /// <summary>
        /// Sets the visual theme mode and saves.
        /// </summary>
        public void SetTheme(ThemeMode theme)
        {
            if (_playerData == null) return;
            _playerData.theme = theme;
            NotifyAndSave(false);
        }

        /// <summary>
        /// Sets the player display name and saves.
        /// </summary>
        public void SetPlayerName(string name)
        {
            if (_playerData == null || string.IsNullOrWhiteSpace(name)) return;
            _playerData.playerName = name.Trim();
            NotifyAndSave();
        }

        /// <summary>
        /// Sets the player profile (name and country), synchronizes language, and persists.
        /// </summary>
        public void SetPlayerProfile(string name, string country, bool markSetupCompleted = true)
        {
            if (_playerData == null) return;
            if (!string.IsNullOrWhiteSpace(name)) _playerData.playerName = name.Trim();
            if (!string.IsNullOrWhiteSpace(country))
            {
                string normalizedLang = ArrowSwarm.Localization.LocalizationManager.GetLanguageCodeForCountry(country);
                _playerData.playerCountry = ArrowSwarm.Localization.LocalizationManager.GetCountryCodeForLanguage(normalizedLang);
                _playerData.selectedLanguage = normalizedLang;
            }
            if (markSetupCompleted) _playerData.isProfileSetupCompleted = true;
            NotifyAndSave();
        }

        /// <summary>
        /// Sets whether the profile setup modal has been completed.
        /// </summary>
        public void SetProfileSetupCompleted(bool completed)
        {
            if (_playerData == null) return;
            _playerData.isProfileSetupCompleted = completed;
            NotifyAndSave(false);
        }

        /// <summary>
        /// Deletes all saved data and resets to default.
        /// </summary>
        public void DeleteAllData()
        {
            if (!_mapTestSession)
            {
                PlayerPrefs.DeleteKey(SAVE_KEY);
                PlayerPrefs.DeleteKey(BACKUP_KEY);
                PlayerPrefs.DeleteKey(DefenseBoardStore.PreferenceKey);
                if (LevelManager.HasInstance) LevelManager.Instance.ClearSavedBoard();
            }
            _playerData = PlayerData.CreateDefault();
            Save();
            OnPlayerDataChanged?.Invoke(_playerData);
            LogDebug("All player data deleted and reset.");
        }

        private void CheckDailyLogin()
        {
            if (_playerData == null) return;
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (_playerData.lastDailyLoginDate != today)
            {
                _playerData.lastDailyLoginDate = today;
                _playerData.tipCount += 1; // Daily login bonus
                Save();
                LogDebug($"Daily login bonus! Tips: {_playerData.tipCount}");
            }
        }

        /// <summary>
        /// Fires OnPlayerDataChanged, saves player data and marks score/profile changes for leaderboard synchronization.
        /// </summary>
        public void NotifyAndSave() => NotifyAndSave(true);

        /// <summary>Saves local preferences without replacing the pending state of an actual score/profile change.</summary>
        private void NotifyAndSave(bool synchronizeLeaderboard)
        {
            OnPlayerDataChanged?.Invoke(_playerData);
            if (!_mapTestSession && _autoSaveOnChange)
            {
                // Persist unsent progress even before the first intentional leaderboard opening.
                if (synchronizeLeaderboard) PlayerPrefs.SetInt("ArrowSwarm_PendingCloudSync", 1);
                Save();
                if (synchronizeLeaderboard && LeaderboardManager.HasInstance)
                {
                    _ = LeaderboardManager.Instance.SubmitScoreAsync(_playerData.highestLevel, _playerData.GetTotalStars());
                }
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void LogDebug(string message)
        {
            Debug.Log($"[ArrowSwarm] DataManager: {message}");
        }
    }
}
