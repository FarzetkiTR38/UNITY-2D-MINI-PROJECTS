namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Puzzle;
    using Newtonsoft.Json.Linq;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>Resumable light/dark Game View review with normal-arrow victories on each catalog entry.</summary>
    public static partial class ShapesRevision3Verification
    {
        private const string ExpansionFolder = "Captures/Shapes1000";
        private const string ShapesCatalogPath = "Assets/_Project/ScriptableObjects/Puzzles/ShapesCatalog.asset";
        private static string _expansionEvidence;
        private static bool _expansionRunning;
        private static bool _verifyBothThemes, _lightWon;
        private static int _lastNumber;
        private static string _proofKey;
        private static JObject _expandedMetrics;
        private static Coroutine _captureJob;
        private static readonly WaitForEndOfFrame Rendered = new WaitForEndOfFrame();

        /// <summary>Plays the selected interval through the actual puzzle scene. Only matching, completed proofs are reused.</summary>
        public static void BeginExpansion(int first = 1, int last = 1000, bool resume = true,
            string evidence = ExpansionFolder, bool verifyBothThemes = false)
        {
            if (_running || !Application.isPlaying || !DataManager.HasInstance)
                throw new InvalidOperationException("Use a booted, isolated Play Mode session.");
            var catalog = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>(ShapesCatalogPath);
            if (catalog == null || first < 1 || last < first || last > catalog.Count)
                throw new ArgumentOutOfRangeException(nameof(last), "Requested interval is outside the live Shapes catalog.");
            _expansionEvidence = evidence;
            _verifyBothThemes = verifyBothThemes;
            _lightWon = false;
            Directory.CreateDirectory(evidence + "/records");
            Directory.CreateDirectory(evidence + "/screens");
            _proofKey = ExpansionFingerprint();
            _lastNumber = last;
            _allowResume = resume;
            _level = first;
            SkipVerified();
            if (_level > last) { Status = "PASS: existing Unity playthroughs " + first + "–" + last; return; }

            Snapshot();
            _expansionRunning = _running = _compactCapture = _initializing = true;
            _stage = 0; _captureJob = null;
            Status = "Opening Shapes Preview, level " + _level;
            _deadline = EditorApplication.timeSinceStartup + 120;
            EditorApplication.update += TickExpansion;
            EditorApplication.playModeStateChanged += ExpansionPlayChanged;
            AssemblyReloadEvents.beforeAssemblyReload += InterruptExpansion;
            PuzzleLaunch.Preview = true; PuzzleLaunch.PreviewMode = GameModeId.Shapes; PuzzleLaunch.PreviewLevel = _level;
            try { SceneManager.LoadScene("ShapesScene"); }
            catch (Exception e) { EndExpansion("FAIL: " + e.Message); throw; }
        }

        private static void TickExpansion()
        {
            try
            {
                Require(Application.isPlaying && EditorApplication.timeSinceStartup < _deadline, "stalled: " + Status);
                var s = PuzzleSession.Active;
                if (s == null || s.Mode != GameModeId.Shapes || s.Level == null) return;
                Require(s.Preview && s.LevelNumber == _level && !s.Lost, "unexpected runtime state at level " + _level);
                if (_initializing)
                {
                    Accelerate(s); _initializing = false;
                    // Only the cloned test config is accelerated; shots still traverse the production coroutine.
                    var clone = new SerializedObject(_testConfig);
                    clone.FindProperty("_speed").floatValue = 900;
                    clone.FindProperty("_maximumFlightDuration").floatValue = .045f;
                    clone.ApplyModifiedPropertiesWithoutUndo();
                    _settleUntil = EditorApplication.timeSinceStartup + .35;
                }
                if (_stage == 0)
                {
                    if (EditorApplication.timeSinceStartup < _settleUntil) return;
                    _metrics = Analyze(s.Level, _level);
                    _solution = PuzzleSolver.Solve(s.Level);
                    Require(_solution.Solvable && _solution.Steps.Count == s.Remaining, "incomplete catalog witness");
                    Require(s.Remaining == s.Level.Arrows.Count && s.Lives == 3, "initial board is not untouched");
                    _step = 0; _stage = 1;
                    _captureJob = s.StartCoroutine(CaptureBothThemes(s));
                    Status = "Capturing Shapes " + _level + "/" + _lastNumber;
                    return;
                }
                if (_stage == 1) return;
                if (_stage == 2)
                {
                    if (_verifyBothThemes && !_lightWon) SetTheme(ThemeMode.Light);
                    while (_step < _solution.Steps.Count)
                    {
                        int action = _solution.Steps[_step++]; var head = s.Level.Arrows[action].Head;
                        var world = new Vector2(head.x - (s.Level.Width - 1) * .5f, head.y - (s.Level.Height - 1) * .5f);
                        int before = s.Remaining; s.Tap(world);
                        Require(s.Remaining == before - 1, s.Level.Title + " rejected a normal tap on arrow " + action);
                    }
                    _peakShots = ActiveShotCount(s);
                    _stage = 3; Status = "Settling Shapes " + _level + "/" + _lastNumber; return;
                }
                if (!s.Won) return;
                Require(s.Lives == 3 && !s.HasActiveShots && s.Remaining == 0 && _peakShots >= 2 &&
                    s.RocketCharges == s.Config.RocketCharges, "normal taps did not produce a clean win");
                VerifyNoSaveWrites();
                if (_verifyBothThemes && !_lightWon)
                {
                    _lightWon = true;
                    SetTheme(ThemeMode.Dark);
                    s.LoadLevel(_level);
                    Require(!s.Won && s.Remaining == _solution.Steps.Count, "could not restart the board for Dark");
                    _step = 0;
                    _stage = 2;
                    return;
                }
                _metrics.SetResult(_peakShots, _step);
                _expandedMetrics = JObject.Parse(_metrics.Json());
                _expandedMetrics["light_capture"] = ScreenPath(_level, "light");
                _expandedMetrics["dark_capture"] = ScreenPath(_level, "dark");
                _expandedMetrics["proof"] = _proofKey; _expandedMetrics["result"] = "PASS";
                if (_verifyBothThemes) _expandedMetrics["played_themes"] = new JArray("light", "dark");
                SaveRecord(_level, _expandedMetrics);
                _level++; SkipVerified();
                if (_level > _lastNumber) { EndExpansion("PASS: Unity playthroughs through " + _lastNumber); return; }
                s.LoadLevel(_level);
                _lightWon = false;
                _stage = 0; _deadline = EditorApplication.timeSinceStartup + 120;
            }
            catch (Exception error) { EndExpansion("FAIL: level " + _level + ": " + error.Message); Debug.LogException(error); }
        }

        private static void ExpansionPlayChanged(PlayModeStateChange state)
        { if (state == PlayModeStateChange.ExitingPlayMode) InterruptExpansion(); }
        private static void InterruptExpansion() => EndExpansion("ABORT: interrupted at Shapes " + _level);
        private static void EndExpansion(string result)
        {
            if (!_expansionRunning) return;
            _expansionRunning = _running = false;
            EditorApplication.update -= TickExpansion;
            EditorApplication.playModeStateChanged -= ExpansionPlayChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= InterruptExpansion;
            if (_captureJob != null && PuzzleSession.Active != null) PuzzleSession.Active.StopCoroutine(_captureJob);
            _captureJob = null;
            ReleaseScreenBuffers();
            try { Restore(); } catch (Exception error) { result += " / RESTORE FAILED: " + error.Message; }
            Status = result;
            File.WriteAllText(_expansionEvidence + "/runtime-verification.txt", result + Environment.NewLine);
            Debug.Log("[ArrowSwarm] " + result);
        }
    }
}
