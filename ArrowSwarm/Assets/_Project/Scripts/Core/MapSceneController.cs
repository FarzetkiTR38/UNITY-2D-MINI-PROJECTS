namespace ArrowSwarm.Core
{
    using ArrowSwarm.Data;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Modes;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>Runs the selected campaign and level from the Map Test inspector.</summary>
    [DefaultExecutionOrder(-10000)]
    public partial class MapSceneController : MonoBehaviour
    {
        private const string TestSceneName = "MapTestScene";
#if UNITY_EDITOR
        private const string EditorTestLaunchKey = "ArrowSwarm.MapTest.Launch";
#endif
        private static MapSceneController _activeTest;

        [SerializeField] private MapData[] _mapDataAssets;
        [SerializeField] private int _activeMapIndex;
        [SerializeField, Min(1)] private int _defaultLevel = 1;
        [SerializeField] private bool _enableTutorialTest;
        [SerializeField, Min(-1)] private int _defenseThemeIndex = -1;
        private DefenseThemePresentation _defensePresentation;

        /// <summary>The running Map Test controller, available before gameplay starts.</summary>
        public static MapSceneController ActiveTest
        {
            get
            {
                if (!Application.isPlaying || !IsTestScene(SceneManager.GetActiveScene())) return null;
                if (_activeTest != null) return _activeTest;
                return _activeTest = FindFirstObjectByType<MapSceneController>();
            }
        }

        /// <summary>Whether this is the isolated MapTestScene, even if it is enabled in Build Settings.</summary>
        public static bool IsTestScene(Scene scene) => scene.name == TestSceneName;

        /// <summary>Whether this Play session is isolated, including before the first scene's Awake calls.</summary>
        public static bool IsTestSession
        {
            get
            {
#if UNITY_EDITOR
                if (Application.isPlaying && UnityEditor.SessionState.GetBool(EditorTestLaunchKey, false)) return true;
#endif
                return ActiveTest != null;
            }
        }

#if UNITY_EDITOR
        /// <summary>Records the launch scene across the Play Mode domain reload.</summary>
        public static void SetEditorTestLaunch(bool enabled)
        {
            if (enabled) UnityEditor.SessionState.SetBool(EditorTestLaunchKey, true);
            else UnityEditor.SessionState.EraseBool(EditorTestLaunchKey);
        }
#endif

        /// <summary>Whether the controller's selected campaign is Defense.</summary>
        public bool IsDefensePreview => PreviewMode == GameModeId.Defense;

        /// <summary>Current level selection in the active campaign.</summary>
        public int SelectedLevel => IsDefensePreview ? DefaultLevel : PuzzlePreviewLevel;

        /// <summary>Highest selectable level in the active campaign.</summary>
        public int LastSelectableLevel => IsDefensePreview ? int.MaxValue : PuzzlePreviewLevelCount;

        /// <summary>Whether to start the tutorial when loading a Defense attempt.</summary>
        public bool EnableTutorialTest { get => _enableTutorialTest; set => _enableTutorialTest = value; }

        /// <summary>The active Defense map index.</summary>
        public int ActiveMapIndex
        {
            get => _activeMapIndex;
            set
            {
                _activeMapIndex = Mathf.Clamp(value, 0, Mathf.Max(0, MapCount - 1));
                _defaultLevel = GetDefaultLevelForMapIndex(_activeMapIndex);
            }
        }

        /// <summary>The selected Defense level, independent of the puzzle selection.</summary>
        public int DefaultLevel
        {
            get => _defaultLevel;
            set
            {
                _defaultLevel = Mathf.Max(1, value);
                _activeMapIndex = DifficultyCalculator.GetMapIndex(_defaultLevel);
            }
        }

        /// <summary>The name of the currently selected Defense map.</summary>
        public string MapName => GetActiveMap()?.MapName ?? $"Map {_activeMapIndex + 1}";

        /// <summary>The number of configured Defense maps.</summary>
        public int MapCount => _mapDataAssets?.Length ?? 0;

        /// <summary>Index of the selected Defense appearance, or -1 to follow the level rotation.</summary>
        public int DefenseThemeIndex => _defenseThemeIndex;

        private void Awake()
        {
            if (!IsTestScene(gameObject.scene)) return;
            _activeTest = this;
            if (DataManager.HasInstance) DataManager.Instance.BeginMapTest();
        }

        private void OnEnable() => EnsureMapAssets();

        /// <summary>Provides the first representative level for each Defense map.</summary>
        public static int GetDefaultLevelForMapIndex(int mapIndex) => mapIndex switch
        {
            0 => 1,
            1 => 6,
            2 => 11,
            3 => 16,
            4 => 21,
            5 => 30,
            6 => 26,
            7 => 27,
            8 => 28,
            9 => 29,
            10 => 50,
            11 => 100,
            _ => 1
        };

        /// <summary>Uses the configured map list when the scene has no maps assigned.</summary>
        public void EnsureMapAssets()
        {
            if (GameManager.HasInstance && GameManager.Instance.Config is GameConfig config && config.Maps?.Length > 0)
            {
                _mapDataAssets = config.Maps;
                return;
            }

#if UNITY_EDITOR
            if (MapCount == 0 || _mapDataAssets[0] == null)
                _mapDataAssets = UnityEditor.AssetDatabase
                    .LoadAssetAtPath<GameConfig>("Assets/_Project/ScriptableObjects/GameConfig.asset")?.Maps;
#endif
        }

        /// <summary>Returns the configured map at the given index.</summary>
        public MapData GetMap(int index) => index >= 0 && index < MapCount ? _mapDataAssets[index] : null;

        /// <summary>Returns the map selected by the current Defense level.</summary>
        public MapData GetActiveMap() => GetMap(_activeMapIndex);

        /// <summary>Selects a representative level for the given Defense map.</summary>
        public void SelectMap(int index)
        {
            ActiveMapIndex = index;
            if (IsDefensePreview) RestartCurrentLevel();
        }

        /// <summary>Selects and loads a level in the current campaign.</summary>
        public void LoadLevel(int level)
        {
            if (!IsDefensePreview) { LoadPuzzleLevel(level); return; }
            DefaultLevel = level;
            RestartCurrentLevel();
        }

        /// <summary>Reloads the selected attempt in the current test scene.</summary>
        [ContextMenu("Restart Level")]
        public void RestartCurrentLevel()
        {
            if (IsSwitchingMode) return;
            if (!Application.isPlaying)
            {
                if (IsDefensePreview) FitCameraToPreview();
                return;
            }
            if (IsDefensePreview) LoadDefenseLevel();
            else StartPuzzlePreview();
        }

        /// <summary>Loads the next level in the selected campaign.</summary>
        [ContextMenu("Next Level")]
        public void NextMapLevel()
        {
            if (SelectedLevel < LastSelectableLevel) LoadLevel(SelectedLevel + 1);
        }

        /// <summary>Loads the previous level in the selected campaign.</summary>
        [ContextMenu("Previous Level")]
        public void PreviousMapLevel()
        {
            if (SelectedLevel > 1) LoadLevel(SelectedLevel - 1);
        }

        /// <summary>Switches the Defense appearance independently of the selected map and level.</summary>
        public void SelectDefenseTheme(int index)
        {
            if (_defenseThemeIndex == index) return;
            _defenseThemeIndex = index;
            if (Application.isPlaying && IsDefensePreview && !IsSwitchingMode) LoadDefenseLevel();
        }

        private void LoadDefenseLevel()
        {
            if (!LevelManager.HasInstance) return;
#if UNITY_EDITOR
            if (ActiveTest == this)
            {
                if (_defensePresentation == null) _defensePresentation = MapTestDefenseTheme.Bind(gameObject.scene);
                _defensePresentation?.SetPreviewThemeIndex(_defenseThemeIndex);
            }
#endif
            LevelManager.Instance.LoadLevel(_defaultLevel);
        }
    }
}
