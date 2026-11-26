namespace ArrowSwarm.Core
{
    using System;
    using System.Collections.Generic;
    using ArrowSwarm.Data;
    using ArrowSwarm.Modes;
    using ArrowSwarm.Puzzle;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Tracks achievements locally (per device) and, when enabled in GameConfig, mirrors unlocks to Google Play Games.
    /// Unlocks raise <see cref="OnUnlocked"/> for the in-game toast; already unlocked ones are re-reported on launch
    /// so Play Games catches up after it is switched on.
    /// </summary>
    public class AchievementManager : Singleton<AchievementManager>
    {
        private const string Prefix = "ArrowSwarm_Ach_";
        private const string PerfectKey = "ArrowSwarm_AchPerfectWins";

        private int _defenseLevel;
        private PuzzleSession _session;
        private int _sessionVersion = int.MinValue;

        /// <summary>Raised on the Unity thread when an achievement unlocks for the first time.</summary>
        public static event Action<AchievementDefinition> OnUnlocked;

        /// <summary>Whether an achievement with this key is unlocked on this device.</summary>
        public static bool IsUnlocked(string key) => PlayerPrefs.GetInt(Prefix + key, 0) == 1;

        protected override void OnSingletonAwake()
        {
            ArrowSwarm.Arrow.ArrowCombo.OnComboReached += HandleCombo;
            LevelManager.OnLevelLoading += HandleLevelLoading;
            GameManager.OnLevelWon += HandleDefenseWon;
            PuzzleSession.OnChanged += HandlePuzzleChanged;
            PlayGamesBridge.Initialize(Config);
            foreach (var def in Config?.Achievements ?? Array.Empty<AchievementDefinition>())
                if (IsUnlocked(def.Key)) PlayGamesBridge.Unlock(Config, def);
        }

        protected override void OnDestroy()
        {
            ArrowSwarm.Arrow.ArrowCombo.OnComboReached -= HandleCombo;
            LevelManager.OnLevelLoading -= HandleLevelLoading;
            GameManager.OnLevelWon -= HandleDefenseWon;
            PuzzleSession.OnChanged -= HandlePuzzleChanged;
            base.OnDestroy();
        }

        private static GameConfig Config => GameManager.HasInstance ? GameManager.Instance.Config : null;

        private void HandleCombo(Vector3 position, int count)
        {
            if (MapSceneController.ActiveTest == null) Evaluate(AchievementType.ComboKills, count);
        }
        private void HandleLevelLoading(int level) => _defenseLevel = level;

        private void HandleDefenseWon()
        {
            if (MapSceneController.ActiveTest != null) return;
            Evaluate(AchievementType.DefenseLevel, _defenseLevel);
            if (GameManager.HasInstance && Mathf.Clamp(GameManager.Instance.CurrentLives, 0, 3) >= 3)
            {
                int perfect = PlayerPrefs.GetInt(PerfectKey, 0) + 1;
                PlayerPrefs.SetInt(PerfectKey, perfect);
                Evaluate(AchievementType.PerfectWins, perfect);
            }
            EvaluateStars();
        }

        private void HandlePuzzleChanged()
        {
            var session = PuzzleSession.Active;
            if (session == null || session.Preview || !session.Won) return;
            if (session == _session && session.AttemptVersion == _sessionVersion) return;
            _session = session; _sessionVersion = session.AttemptVersion;
            var type = session.Mode == GameModeId.Shapes ? AchievementType.ShapesLevels : AchievementType.ColorShiftLevels;
            Evaluate(type, session.LevelNumber);
            EvaluateStars();
        }

        private void EvaluateStars()
        {
            if (DataManager.HasInstance && DataManager.Instance.PlayerData != null)
                Evaluate(AchievementType.TotalStars, DataManager.Instance.PlayerData.GetTotalStars());
        }

        /// <summary>Unlocks every achievement of this type whose target the new value reaches.</summary>
        private void Evaluate(AchievementType type, int value)
        {
            var config = Config;
            if (config == null) return;
            foreach (var def in config.Achievements)
            {
                if (def == null || def.Type != type || value < def.Target || IsUnlocked(def.Key)) continue;
                PlayerPrefs.SetInt(Prefix + def.Key, 1);
                PlayerPrefs.Save();
                PlayGamesBridge.Unlock(config, def);
                Debug.Log("[ArrowSwarm] Achievement unlocked: " + def.Key);
                OnUnlocked?.Invoke(def);
            }
        }
    }
}
