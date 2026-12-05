namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Globalization;
    using System.IO;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Puzzle;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>Exercises actual frame turns and taps in ColorShiftScene with an isolated player record.</summary>
    public static partial class ColorShiftUnityReview
    {
        private const string Folder = "Captures/ColorShiftFlow";
        private static readonly WaitForEndOfFrame GameViewRendered = new WaitForEndOfFrame();
        private static QualityUIVerificationState _scope;
        private static Coroutine _job;
        private static bool _previousPreview, _background;
        private static int _lastPreviewLevel, _fps, _vsync;
        private static GameModeId _lastPreviewMode;
        private static float _captureDelta;
        private static PuzzleConfig _config, _originalConfig;
        private static PuzzleSession _session;
        public static string Status { get; private set; } = "Idle";

        /// <summary>Starts an interval from the gameplay catalog. The full run saves two frames per board.</summary>
        public static void Begin(int first = 1, int last = 1000)
        {
            if (_scope != null || !Application.isPlaying || !DataManager.HasInstance)
                throw new InvalidOperationException("Start from an isolated, booted Play Mode session.");
            if (first < 1 || last > ColorShiftCampaignGeneration.Count || first > last)
                throw new ArgumentOutOfRangeException(nameof(first));
            Directory.CreateDirectory(Folder + "/screens");
            Directory.CreateDirectory(Folder + "/proof");
            _scope = new QualityUIVerificationState();
            _previousPreview = PuzzleLaunch.Preview; _lastPreviewMode = PuzzleLaunch.PreviewMode;
            _lastPreviewLevel = PuzzleLaunch.PreviewLevel;
            _fps = Application.targetFrameRate; _background = Application.runInBackground;
            _vsync = QualitySettings.vSyncCount; _captureDelta = Time.captureDeltaTime;
            Application.targetFrameRate = 500; Application.runInBackground = true;
            QualitySettings.vSyncCount = 0; Time.captureDeltaTime = 1f / 60f;
            PuzzleLaunch.Preview = true; PuzzleLaunch.PreviewMode = GameModeId.ColorShift; PuzzleLaunch.PreviewLevel = first;
            EditorApplication.playModeStateChanged += PlayChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            Status = "Starting Color Shift " + first + "–" + last;
            try { _job = GameManager.Instance.StartCoroutine(Guard(Run(first, last))); }
            catch (Exception error) { Finish("FAIL: " + error); }
        }

        /// <summary>Pauses verification and restores the user's data and editor settings.</summary>
        public static void Stop()
        {
            if (_scope == null) return;
            if (_job != null && GameManager.HasInstance) GameManager.Instance.StopCoroutine(_job);
            Finish("ABORT: " + Status);
        }

        private static IEnumerator Guard(IEnumerator routine)
        {
            yield return null;
            while (true)
            {
                bool next;
                try { next = routine.MoveNext(); }
                catch (Exception error) { Debug.LogException(error); Finish("FAIL: " + error.Message); yield break; }
                if (!next) { Finish("PASS: " + Status); yield break; }
                yield return routine.Current;
            }
        }

        private static IEnumerator Run(int first, int last)
        {
            SceneManager.LoadScene("ColorShiftScene");
            float deadline = Time.realtimeSinceStartup + 30f;
            while (PuzzleSession.Active == null || PuzzleSession.Active.Mode != GameModeId.ColorShift ||
                   PuzzleSession.Active.Level == null)
            {
                Check(Time.realtimeSinceStartup < deadline, "Color Shift scene did not initialize");
                yield return null;
            }
            _session = PuzzleSession.Active;
            Check(_session.Preview && _session.LevelCount == 1000, "expected preview and 1000 campaign levels");
            _originalConfig = _session.Config;
            _config = UnityEngine.Object.Instantiate(_originalConfig);
            _config.hideFlags = HideFlags.HideAndDontSave;
            var settings = new SerializedObject(_config);
            settings.FindProperty("_speed").floatValue = 8000f;
            settings.FindProperty("_rotationDuration").floatValue = .01f;
            settings.FindProperty("_maximumFlightDuration").floatValue = .01f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            SetConfig(_config);
            var frame = UnityEngine.Object.FindFirstObjectByType<PuzzleFrame>();
            var player = DataManager.Instance.PlayerData;
            string save = PlayerPrefs.GetString("ArrowSwarm_PlayerData", "");
            string proofKey = AssetDatabase.GetAssetDependencyHash("Assets/_Project/Scenes/ColorShiftScene.unity").ToString();
            for (int number = first; number <= last; number++)
            {
                string proof = Path.Combine(Folder, "proof", number.ToString("D4") + ".csv");
                if (File.Exists(proof) && File.ReadAllText(proof).StartsWith(proofKey + ",", StringComparison.Ordinal) &&
                    File.Exists(ScreenPath(number, ThemeMode.Light)) && File.Exists(ScreenPath(number, ThemeMode.Dark))) continue;
                Status = "Color Shift " + number + "/" + last;
                _session.LoadLevel(number);
                var level = _session.Level;
                var solution = PuzzleSolver.Solve(level);
                Check(solution.Solvable && _session.Lives == 3, Status + " invalid entry");
                foreach (var theme in new[] { ThemeMode.Light, ThemeMode.Dark })
                {
                    player.theme = theme; ThemeManager.Instance.ApplyTheme(theme);
                    Canvas.ForceUpdateCanvases();
                    yield return null;
                    yield return GameViewRendered;
                    Check(ThemeManager.VisualTheme == theme && _session.Remaining == level.Arrows.Count, Status + " theme/screenshot");
                    VerifyFrame(frame, _session); Capture(number, theme);
                }
                int shots = 0;
                foreach (int action in solution.Steps)
                {
                    Check(_session.Ready && !_session.Lost, Status + " invalid move");
                    if (action < 0)
                    {
                        int direction = PuzzleSolver.TurnDirection(action);
                        int target = PuzzleRules.Rotate(level, _session.Orientation, direction);
                        _session.Rotate(direction);
                        Check(_session.Orientation == target, Status + " directional rotation");
                    }
                    else
                    {
                        var head = level.Arrows[action].Head;
                        var tap = new Vector2(head.x - (level.Width - 1) * .5f, head.y - (level.Height - 1) * .5f);
                        _session.Tap(tap);
                        Check(_session.Remaining == level.Arrows.Count - ++shots, Status + " rejected shot " + action);
                    }
                    for (int waited = 0; !_session.Ready && !_session.Won && !_session.Lost; waited++)
                    { Check(waited < 120, Status + " timed out waiting for a move"); yield return null; }
                    if (action < 0) VerifyFrame(frame, _session);
                }
                Check(_session.Won && _session.Lives == 3 && _session.Remaining == 0 && !_session.HasActiveShots &&
                    _session.Turns == level.TurnBudget - solution.RequiredTurns && _session.RocketCharges == _config.RocketCharges &&
                    save == PlayerPrefs.GetString("ArrowSwarm_PlayerData", ""), Status + " victory or save check");
                File.WriteAllText(proof, string.Join(",", proofKey, number.ToString(CultureInfo.InvariantCulture),
                    level.WallColors.Length, shots, solution.RequiredTurns));
            }
            Status = $"native Color Shift playthroughs and screenshots {first}–{last}";
        }

        private static void SetConfig(PuzzleConfig config)
        {
            var session = new SerializedObject(_session);
            session.FindProperty("_config").objectReferenceValue = config;
            session.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlayChanged(PlayModeStateChange state)
        { if (state == PlayModeStateChange.ExitingPlayMode) Stop(); }

        private static void Finish(string result)
        {
            EditorApplication.playModeStateChanged -= PlayChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Stop;
            if (_session != null && _originalConfig != null) SetConfig(_originalConfig);
            if (_config != null) UnityEngine.Object.Destroy(_config);
            _session = null; _config = null; _originalConfig = null; _job = null;
            Application.targetFrameRate = _fps; Application.runInBackground = _background;
            QualitySettings.vSyncCount = _vsync; Time.captureDeltaTime = _captureDelta;
            PuzzleLaunch.Preview = _previousPreview; PuzzleLaunch.PreviewMode = _lastPreviewMode;
            PuzzleLaunch.PreviewLevel = _lastPreviewLevel;
            _scope.Dispose();
            Check(_scope.IsRestored(), "player state cleanup");
            _scope = null;
            if (ThemeManager.HasInstance) ThemeManager.Instance.ApplyCurrentTheme();
            ReleaseCapture();
            Status = result;
            File.WriteAllText(Path.Combine(Folder, "runtime-verification.txt"), result + "\n");
            Debug.Log("[ArrowSwarm] " + result);
        }

        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
