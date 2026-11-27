namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.UI;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>Verifies the Defense campaign in the native player loop and records representative Game View frames.</summary>
    public static partial class DefenseThemesVerification
    {
        private const int LevelsPerTheme = 5;
        private static readonly string[] ExpectedIds =
        {
            "ice", "grove", "cherry", "sunflower", "orchard", "bamboo", "lemon", "lotus", "mist",
            "maple", "cactus", "lagoon", "glacier", "orchid", "toy", "tea", "cocoa", "waffle",
            "porcelain", "paper", "jade", "marble", "paint", "quilt", "music", "stained",
            "clock", "aurora", "circuit", "magnet", "rocket"
        };

        private static readonly List<string> Checks = new List<string>();
        private static readonly Stack<IEnumerator> Steps = new Stack<IEnumerator>();
        private static UiRollout01NativeFrameRunner _runner;
        private static VerificationScope _scope;
        private static Func<bool> _wait;
        private static string _folder;
        private static double _deadline;

        /// <summary>Reports the current level or final outcome without exposing player data.</summary>
        public static string Status { get; private set; } = "Idle";

        /// <summary>Loads 1–161 with the saved dark preference and checks repeat selection.</summary>
        public static void BeginSweep(string folder) => Begin(folder, ThemeMode.Dark, Sweep());

        /// <summary>Captures the palette boundary and the first live portal exit in the chosen preference.</summary>
        public static void BeginBoundary(string folder, bool dark) =>
            Begin(folder, dark ? ThemeMode.Dark : ThemeMode.Light, CaptureBoundaryAndSpawn());

        /// <summary>Captures unobstructed themed portals just before the first mob spawns.</summary>
        public static void BeginPortalReview(string folder, bool dark, int lastTheme = 31)
        {
            if (lastTheme < 1 || lastTheme > ExpectedIds.Length) throw new ArgumentOutOfRangeException(nameof(lastTheme));
            Begin(folder, dark ? ThemeMode.Dark : ThemeMode.Light, CapturePortalReview(lastTheme));
        }

        /// <summary>Captures the first live level for each selected one-based theme index.</summary>
        public static void BeginCaptures(string folder, bool dark, int firstTheme = 1, int lastTheme = 31, int stride = 1)
        {
            if (firstTheme < 1 || firstTheme > lastTheme || lastTheme > ExpectedIds.Length || stride < 1)
                throw new ArgumentOutOfRangeException(nameof(firstTheme), "Select a valid theme range and stride.");
            Begin(folder, dark ? ThemeMode.Dark : ThemeMode.Light, CaptureThemes(firstTheme, lastTheme, stride));
        }

        /// <summary>Records a native short sequence from a single selected theme before the first mob spawns.</summary>
        public static void BeginMotion(string folder, bool dark, int themeIndex = 1)
        {
            if (themeIndex < 1 || themeIndex > ExpectedIds.Length) throw new ArgumentOutOfRangeException(nameof(themeIndex));
            Begin(folder, dark ? ThemeMode.Dark : ThemeMode.Light, CaptureThemes(themeIndex, themeIndex, 1, true));
        }

        /// <summary>Cancels the active run and restores its scoped player and editor state.</summary>
        public static void Cancel()
        {
            if (_scope != null) Finish("ABORT: cancelled", returnToMenu: true);
        }

        private static void Begin(string folder, ThemeMode mode, IEnumerator work)
        {
            if (_scope != null) throw new InvalidOperationException("A Defense theme verification is already running.");
            if (!Application.isPlaying || !DataManager.HasInstance || !GameManager.HasInstance ||
                SceneManager.GetActiveScene().name != "MainMenuScene" || GameManager.Instance.CurrentState != GameState.Menu ||
                (SceneTransitionManager.HasInstance && SceneTransitionManager.Instance.IsTransitioning))
                throw new InvalidOperationException("Start from the initialized, idle main menu in Play Mode.");
            if (string.IsNullOrWhiteSpace(folder))
                throw new ArgumentException("A fresh capture folder is required.", nameof(folder));
            _folder = System.IO.Path.GetFullPath(folder);
            Directory.CreateDirectory(_folder);
            if (File.Exists(System.IO.Path.Combine(_folder, "verification.txt")))
                throw new InvalidOperationException("Choose a fresh capture folder to preserve previous evidence.");

            Checks.Clear();
            Steps.Clear();
            _wait = null;
            _deadline = EditorApplication.timeSinceStartup + 420;
            _scope = new VerificationScope(mode);
            try
            {
                Steps.Push(Run(work));
                _runner = UiRollout01NativeFrameRunner.Begin(Tick);
                EditorApplication.update += Pump;
                EditorApplication.playModeStateChanged += ModeChanged;
                AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
                Status = "Loading native Defense GameScene";
            }
            catch
            {
                Finish("ABORT: setup failed", returnToMenu: false);
                throw;
            }
        }

        private static IEnumerator Run(IEnumerator work)
        {
            yield return SceneReady();
            Check(GameManager.Instance.CurrentState == GameState.Playing, "GameScene entered the existing Defense Playing state");
            yield return work;
            _scope.CheckGameConfiguration();
        }

        private static Func<bool> SceneReady()
        {
            SceneManager.LoadScene("GameScene");
            return () => SceneManager.GetActiveScene().name == "GameScene" &&
                LevelManager.HasInstance && LevelManager.Instance.CurrentLevelData.IsValid &&
                GameManager.Instance.CurrentState == GameState.Playing &&
                (!SceneTransitionManager.HasInstance || !SceneTransitionManager.Instance.IsTransitioning);
        }

        private static void Pump()
        {
            if (EditorApplication.timeSinceStartup > _deadline)
                Finish("FAIL: timeout while " + Status, returnToMenu: Application.isPlaying);
            else
                EditorApplication.QueuePlayerLoopUpdate();
        }

        private static void Tick()
        {
            try
            {
                if (_wait != null)
                {
                    if (!_wait()) return;
                    _wait = null;
                }
                while (Steps.Count > 0)
                {
                    var step = Steps.Peek();
                    if (!step.MoveNext())
                    {
                        (Steps.Pop() as IDisposable)?.Dispose();
                        continue;
                    }
                    if (step.Current is IEnumerator child) { Steps.Push(child); continue; }
                    _wait = step.Current as Func<bool>;
                    return;
                }
                Finish("PASS: Defense themes", returnToMenu: true);
            }
            catch (Exception error)
            {
                Checks.Add(error.ToString());
                Finish("FAIL: " + error.Message, returnToMenu: true);
            }
        }

        private static void ModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode && _scope != null)
                Finish("ABORT: Play Mode exited", returnToMenu: false);
        }

        private static void BeforeReload()
        {
            if (_scope != null) Finish("ABORT: assembly reload", returnToMenu: false);
        }

        private static void Finish(string outcome, bool returnToMenu)
        {
            EditorApplication.update -= Pump;
            EditorApplication.playModeStateChanged -= ModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeReload;
            _runner?.End(immediate: false);
            _runner = null;
            _wait = null;
            try
            {
                while (Steps.Count > 0) (Steps.Pop() as IDisposable)?.Dispose();
                if (Application.isPlaying && LevelManager.HasInstance) LevelManager.Instance.CleanupLevel();
            }
            catch (Exception error) { outcome += " / CLEANUP: " + error.Message; }
            try { _scope?.Dispose(); }
            catch (Exception error) { outcome += " / RESTORE: " + error.Message; }
            finally { _scope = null; }
            if (returnToMenu && Application.isPlaying && SceneManager.GetActiveScene().name == "GameScene")
            {
                GameManager.Instance.SetState(GameState.Menu);
                SceneManager.LoadScene("MainMenuScene");
            }
            Status = outcome;
            File.WriteAllText(System.IO.Path.Combine(_folder, "verification.txt"),
                outcome + Environment.NewLine + string.Join(Environment.NewLine, Checks) + Environment.NewLine);
            Debug.Log("[ArrowSwarm] " + outcome + " (" + _folder + ")");
        }

        private static void Check(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            Checks.Add("PASS: " + description);
        }
    }
}
