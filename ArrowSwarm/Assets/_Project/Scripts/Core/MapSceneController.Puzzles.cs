namespace ArrowSwarm.Core
{
    using System.Collections;
    using System.Collections.Generic;
    using ArrowSwarm.Modes;
    using ArrowSwarm.Puzzle;
    using ArrowSwarm.UI;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.SceneManagement;

    /// <summary>Hosts the authored puzzle boards inside the map test session.</summary>
    public partial class MapSceneController
    {
        [SerializeField] private GameModeId _previewMode = GameModeId.Defense;
        [SerializeField, Min(1)] private int _puzzleLevel = 1;

        private readonly List<GameObject> _hiddenDefenseRoots = new List<GameObject>();
        private readonly Dictionary<GameModeId, int> _practicePuzzleLevels = new Dictionary<GameModeId, int>();
        private GameObject _puzzleRoot;
        private Scene _puzzleSource;
        private string _loadingPuzzlePath;

        /// <summary>Mode selected for the map test session.</summary>
        public GameModeId PreviewMode => _previewMode;

        /// <summary>Selected level for the current puzzle mode.</summary>
        public int PuzzlePreviewLevel => GetHostedPuzzle() is PuzzleSession session ? session.LevelNumber : _puzzleLevel;

        /// <summary>Number of entries in the current puzzle's actual campaign catalog.</summary>
        public int PuzzlePreviewLevelCount => GetHostedPuzzle()?.LevelCount ?? GetPreviewCatalog()?.Count ?? 0;

        /// <summary>Whether the previous board is being removed and the chosen board mounted.</summary>
        public bool IsSwitchingMode { get; private set; }

        /// <summary>Switches the practice board and remembers each mode's last level during Play.</summary>
        public void SelectPreviewMode(GameModeId mode)
        {
            if (!IsTestScene(gameObject.scene) || _previewMode == mode || IsSwitchingMode ||
                (mode != GameModeId.Defense && mode != GameModeId.Shapes && mode != GameModeId.ColorShift)) return;
            if (Application.isPlaying && ActiveTest != this) return;
            if (_previewMode != GameModeId.Defense) _practicePuzzleLevels[_previewMode] = PuzzlePreviewLevel;
            _previewMode = mode;
            if (mode != GameModeId.Defense)
                _puzzleLevel = _practicePuzzleLevels.TryGetValue(mode, out int previous) ? previous : 1;
            if (Application.isPlaying) StartCoroutine(SwitchPracticeBoard());
        }

        /// <summary>Sets the selected puzzle level using the campaign's real bounds.</summary>
        public void LoadPuzzleLevel(int level)
        {
            if (!IsTestScene(gameObject.scene) || _previewMode == GameModeId.Defense) return;
            int count = PuzzlePreviewLevelCount;
            _puzzleLevel = count > 0 ? Mathf.Clamp(level, 1, count) : Mathf.Max(1, level);
            if (!Application.isPlaying || IsSwitchingMode) return;
            if (GetHostedPuzzle() is PuzzleSession session) session.LoadLevel(_puzzleLevel);
            else StartPuzzlePreview();
        }

        /// <summary>Starts or retries the current puzzle without replacing MapTestScene.</summary>
        public void StartPuzzlePreview()
        {
            if (ActiveTest != this || _previewMode == GameModeId.Defense || IsSwitchingMode) return;
            if (GetHostedPuzzle() is PuzzleSession session) session.Retry();
            else StartCoroutine(SwitchPracticeBoard());
        }

        /// <summary>Gets the catalog for the Inspector and the pre-mount level selector.</summary>
        public PuzzleCatalog GetPreviewCatalog()
        {
            if (GetHostedPuzzle() is PuzzleSession session) return session.Catalog;
#if UNITY_EDITOR
            if (_previewMode != GameModeId.Defense)
            {
                string name = _previewMode == GameModeId.Shapes ? "ShapesCatalog" : "ColorShiftCatalog";
                return UnityEditor.AssetDatabase.LoadAssetAtPath<PuzzleCatalog>(
                    $"Assets/_Project/ScriptableObjects/Puzzles/{name}.asset");
            }
#endif
            return null;
        }

        internal bool IsHostedPuzzle(PuzzleSession session) => session != null && _puzzleRoot != null &&
            session.Mode == _previewMode && session.transform.IsChildOf(_puzzleRoot.transform);

        internal int GetHostedPuzzleStartLevel(int count) => Mathf.Clamp(_puzzleLevel, 1, Mathf.Max(1, count));

        private PuzzleSession GetHostedPuzzle() => IsHostedPuzzle(PuzzleSession.Active) ? PuzzleSession.Active : null;

        private IEnumerator SwitchPracticeBoard()
        {
            IsSwitchingMode = true;
            Time.timeScale = 1f;
            GameManager.Instance.SetState(GameState.Loading);
            if (_puzzleRoot != null)
            {
                _puzzleRoot.SetActive(false);
                Destroy(_puzzleRoot);
                _puzzleRoot = null;
                yield return null;
            }

            if (_previewMode != GameModeId.Defense)
            {
                string name = _previewMode == GameModeId.Shapes ? "ShapesScene" : "ColorShiftScene";
                _loadingPuzzlePath = $"Assets/_Project/Scenes/{name}.unity";
                int buildIndex = SceneUtility.GetBuildIndexByScenePath(_loadingPuzzlePath);
                if (buildIndex >= 0 && !SceneManager.GetSceneByPath(_loadingPuzzlePath).isLoaded)
                {
                    if (LevelManager.HasInstance) LevelManager.Instance.CleanupLevel();
                    HideDefenseRoots();
                    _puzzleSource = default;
                    SceneManager.sceneLoaded += MountPuzzleRoots;
                    try
                    {
                        string path = _loadingPuzzlePath;
                        var load = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Additive);
                        load.completed += _ =>
                        {
                            if (this != null) return;
                            var abandoned = SceneManager.GetSceneByPath(path);
                            if (abandoned.isLoaded) SceneManager.UnloadSceneAsync(abandoned);
                        };
                        yield return load;
                    }
                    finally
                    {
                        SceneManager.sceneLoaded -= MountPuzzleRoots;
                    }
                    if (_puzzleSource.isLoaded) yield return SceneManager.UnloadSceneAsync(_puzzleSource);
                    _puzzleSource = default;
                    _loadingPuzzlePath = null;
                }

                if (GetHostedPuzzle() != null)
                {
                    IsSwitchingMode = false;
                    yield break;
                }
                Debug.LogError($"[ArrowSwarm] MapSceneController: Could not mount {name} for practice.");
                if (_puzzleRoot != null)
                {
                    _puzzleRoot.SetActive(false);
                    Destroy(_puzzleRoot);
                    _puzzleRoot = null;
                }
                _previewMode = GameModeId.Defense;
            }

            foreach (var root in _hiddenDefenseRoots)
                if (root != null) root.SetActive(true);
            _hiddenDefenseRoots.Clear();
            ThemeManager.Instance?.ApplyCurrentTheme();
            IsSwitchingMode = false;
            LoadDefenseLevel();
        }

        private void HideDefenseRoots()
        {
            if (_hiddenDefenseRoots.Count > 0) return;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (!root.activeSelf || root == gameObject) continue;
                if (!root.TryGetComponent<ArrowSwarm.Camera.CameraController>(out _) &&
                    !root.TryGetComponent<EventSystem>(out _) && !root.TryGetComponent<GameHUD>(out _) &&
                    !root.TryGetComponent<OverlayManager>(out _) &&
                    !root.TryGetComponent<DefenseThemePresentation>(out _)) continue;
                _hiddenDefenseRoots.Add(root);
                root.SetActive(false);
            }
        }

        private void MountPuzzleRoots(Scene source, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Additive || source.path != _loadingPuzzlePath) return;
            _puzzleSource = source;
            _puzzleRoot = new GameObject($"{_previewMode} Practice Board");
            SceneManager.MoveGameObjectToScene(_puzzleRoot, gameObject.scene);
            foreach (var root in source.GetRootGameObjects())
            {
                SceneManager.MoveGameObjectToScene(root, gameObject.scene);
                root.transform.SetParent(_puzzleRoot.transform, worldPositionStays: true);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= MountPuzzleRoots;
            if (_puzzleRoot != null) Destroy(_puzzleRoot);
        }
    }
}
