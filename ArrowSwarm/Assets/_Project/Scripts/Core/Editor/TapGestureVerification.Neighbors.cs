namespace ArrowSwarm.Core.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using ArrowSwarm.Arrow;
    using ArrowSwarm.Data;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Mob;
    using ArrowSwarm.Modes;
    using ArrowSwarm.Puzzle;
    using ArrowSwarm.Utils;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.InputSystem.LowLevel;

    /// <summary>Injects native taps near neighboring paths and checks the selected arrow and life count.</summary>
    public static partial class TapGestureVerification
    {
        private const float GapFraction = .21f;
        private const float ShaftFraction = .12f;
        private static string _reviewFolder;

        /// <summary>Runs native touches on the shaft and in the gap between neighboring arrows.</summary>
        [MenuItem("ArrowSwarm/Verification/Arrow Neighbor Tap (Play Mode)")]
        public static void RunNeighbors() => StartVerification(NeighborSteps(null), infiniteLives: false);

        /// <summary>Runs the same checks and writes Game View evidence for the review gallery.</summary>
        public static void RunNeighborReview(string folder, bool dark)
        {
            if (!Application.isPlaying || _routine != null) return;
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "presses.csv"), "case,level,x,y\n");
            string results = Path.Combine(folder, "results.txt");
            if (File.Exists(results)) File.Delete(results);
            _reviewFolder = folder;
            StartVerification(NeighborSteps(folder, dark), infiniteLives: false);
        }

        private static IEnumerator NeighborSteps(string folder, bool dark = false)
        {
            if (folder != null) DataManager.Instance.SetTheme(dark ? ThemeMode.Dark : ThemeMode.Light);
            yield return DefenseNeighbors(folder);
            yield return PuzzleNeighbors(GameModeId.Shapes, "ShapesScene", 6, folder);
            yield return PuzzleNeighbors(GameModeId.ColorShift, "ColorShiftScene", 4, folder);
            GameManager.Instance.GoToMainMenu();
            yield return WaitFor(() => SceneReady("MainMenuScene"));
        }

        private static IEnumerator DefenseNeighbors(string folder)
        {
            GameManager.Instance.StartGame();
            yield return WaitFor(() => SceneReady("GameScene") && GameManager.Instance.CurrentState == GameState.Playing);
            yield return .45f;
            if (!SceneReady("GameScene") || ArrowSpawner.Instance == null)
            { Check(false, "Defense native scene loaded"); yield break; }

            MobSpawner.Instance.StopSpawning();
            foreach (var mob in MobSpawner.Instance.ActiveMobs) if (mob != null) mob.SetFrozen(true);
            var grid = GridManager.Instance;
            var arrows = ArrowSpawner.Instance.ActiveArrows.Where(Selectable).ToArray();
            var paths = arrows.Select(arrow => arrow.PathPoints).ToArray();
            bool[] legal = arrows.Select(arrow => grid.IsPathClear(arrow.HeadPoint, arrow.HeadDirection)).ToArray();
            float spacing = grid.PointSpacing;
            if (!FindNeighbor(paths, legal, spacing, grid.Origin, GapFraction, false, out var pair,
                (center, edge, owner, _) => !arrows.Any(arrow => arrow.Visuals.ContainsPaint(edge)) &&
                    arrows[owner].Visuals.ContainsPaint(Vector2.Lerp(center, edge, ShaftFraction / GapFraction))))
            { Check(false, "Defense has an intentionally blocked near-side tap next to a clear path"); yield break; }

            var blocked = arrows[pair.Owner];
            var clear = arrows[pair.Neighbor];
            Vector2 shaft = Vector2.Lerp(pair.Center, pair.Edge, ShaftFraction / GapFraction);
            int lives = GameManager.Instance.CurrentLives, clicks = _clicks;
            yield return RecordPress(folder, "defense-shaft", shaft, LevelManager.Instance.CurrentParams.Level);
            yield return NativeTap(shaft);
            Check(_clicks == clicks + 1 && _lastClicked == blocked && !_lastClickClear &&
                GameManager.Instance.CurrentLives == lives - 1, "Defense painted shaft selects the blocked arrow and costs one life");
            yield return WaitFor(() => !blocked.IsBlockedAnimating);
            yield return CaptureTouchFrame(folder, "defense-shaft-after");
            clicks = _clicks; lives = GameManager.Instance.CurrentLives;
            yield return NativeTap(shaft);
            Check(_clicks == clicks && GameManager.Instance.CurrentLives == lives,
                "Defense repeated shaft tap fires no neighbor and costs no life");
            yield return .25f;
            lives = GameManager.Instance.CurrentLives; clicks = _clicks;
            yield return RecordPress(folder, "defense-gap", pair.Edge, LevelManager.Instance.CurrentParams.Level);
            yield return NativeTap(pair.Edge);
            Check(_clicks == clicks + 1 && _lastClicked == clear && _lastClickClear &&
                GameManager.Instance.CurrentLives == lives, "Defense deep gap fires its clear neighbor without costing a life");
            yield return WaitFor(() => clear == null || !ArrowSpawner.Instance.ActiveArrows.Contains(clear));
            yield return .5f;
            yield return CaptureTouchFrame(folder, "defense-gap-after");

            arrows = ArrowSpawner.Instance.ActiveArrows.Where(Selectable).ToArray();
            paths = arrows.Select(arrow => arrow.PathPoints).ToArray();
            legal = arrows.Select(arrow => grid.IsPathClear(arrow.HeadPoint, arrow.HeadDirection)).ToArray();
            if (!FindNeighbor(paths, legal, spacing, grid.Origin, .475f, true, out var twoClear))
            { Check(false, "Defense has two remaining neighboring clear paths"); yield break; }
            clicks = _clicks;
            yield return NativeTap(twoClear.Edge);
            Check(_clicks == clicks + 1 && _lastClicked == arrows[twoClear.Owner] && _lastClickClear,
                "Defense two-clear edge tap keeps the original path");
        }

        private static IEnumerator PuzzleNeighbors(GameModeId mode, string scene, int firstLevel, string folder)
        {
            PuzzleLaunch.Preview = true; PuzzleLaunch.PreviewMode = mode; PuzzleLaunch.PreviewLevel = firstLevel;
            GameModeSelection.Load(scene);
            yield return WaitFor(() => SceneReady(scene) && PuzzleSession.Active != null && PuzzleSession.Active.Idle);
            var session = PuzzleSession.Active;
            if (!SceneReady(scene) || session == null || session.Mode != mode || !session.Idle)
            { Check(false, mode + " native scene loaded"); yield break; }

            (int Owner, int Neighbor, Vector2 Center, Vector2 Edge) pair = default;
            var removedField = typeof(PuzzleSession).GetField("_removed", BindingFlags.Instance | BindingFlags.NonPublic);
            var viewsField = typeof(PuzzleSession).GetField("_views", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int level = firstLevel; level <= Mathf.Min(firstLevel + 8, session.LevelCount); level++)
            {
                if (session.LevelNumber != level) session.LoadLevel(level);
                if (!session.Idle) continue;
                var paths = session.Level.Arrows.Select(arrow => (IReadOnlyList<Vector2Int>)arrow.Points).ToArray();
                var removed = (bool[])removedField.GetValue(session);
                bool[] legal = paths.Select((_, index) => PuzzleRules.CanRemove(session.Level, removed, index, session.Orientation)).ToArray();
                var views = (PuzzleArrowView[])viewsField.GetValue(session);
                var origin = new Vector2(-(session.Level.Width - 1) * .5f, -(session.Level.Height - 1) * .5f);
                bool ValidPuzzlePair(Vector2 center, Vector2 point, int owner, int neighbor) =>
                    (mode != GameModeId.ColorShift || !PuzzleRules.MatchesWall(session.Level, owner, session.Orientation)) &&
                    views.All(view => !view.ContainsPaint(point)) &&
                    views[owner].ContainsPaint(Vector2.Lerp(center, point, ShaftFraction / GapFraction)) &&
                    views[owner].DistanceTo(point) < views[neighbor].DistanceTo(point);
                if (FindNeighbor(paths, legal, 1f, origin, GapFraction, false, out pair, ValidPuzzlePair)) break;
            }
            if (pair.Center == pair.Edge)
            { Check(false, mode + " has an intentionally blocked near-side tap next to a clear path"); yield break; }

            string slug = mode == GameModeId.Shapes ? "shapes" : "color-shift";
            Vector2 shaft = Vector2.Lerp(pair.Center, pair.Edge, ShaftFraction / GapFraction);
            int lives = session.Lives, remaining = session.Remaining;
            yield return RecordPress(folder, slug + "-shaft", shaft, session.LevelNumber);
            yield return NativeTap(shaft);
            yield return WaitFor(() => !session.HasActiveShots);
            Check(session.Lives == lives - 1 && session.Remaining == remaining,
                mode + " painted shaft selects the blocked arrow and costs one life (level " + session.LevelNumber + ")");
            yield return CaptureTouchFrame(folder, slug + "-shaft-after");
            lives = session.Lives;
            if (mode == GameModeId.Shapes)
            {
                yield return NativeTap(shaft);
                yield return WaitFor(() => !session.HasActiveShots);
                Check(session.Lives == lives && session.Remaining == remaining,
                    "Shapes repeated center tap on the returned arrow costs no life and fires no neighbor");
            }
            yield return RecordPress(folder, slug + "-gap", pair.Edge, session.LevelNumber);
            yield return NativeTap(pair.Edge);
            yield return WaitFor(() => !session.HasActiveShots);
            bool[] after = (bool[])removedField.GetValue(session);
            Check(after[pair.Neighbor] && !after[pair.Owner] && session.Remaining == remaining - 1 && session.Lives == lives,
                mode + " deep gap fires its clear neighbor without costing a life");
            yield return CaptureTouchFrame(folder, slug + "-gap-after");

            if (mode == GameModeId.Shapes)
            {
                var solution = PuzzleSolver.Solve(session.Level, after, session.Orientation, session.Turns);
                foreach (int step in solution.Steps)
                {
                    if (PuzzleRules.CanRemove(session.Level, after, pair.Owner, session.Orientation)) break;
                    session.Fire(step);
                }
                yield return WaitFor(() => session.Idle);
                yield return NativeTap(pair.Center);
                yield return WaitFor(() => !session.HasActiveShots);
                Check(after[pair.Owner] && session.Lives == lives,
                    "Shapes a previously rejected arrow fires from the same touch point once its path is clear");
            }

            session.Retry();
            yield return NativeTap(pair.Center + (pair.Edge - pair.Center).normalized * .5f);
            Check(((bool[])removedField.GetValue(session))[pair.Neighbor] && session.Lives == session.Config.Lives,
                mode + " exact midpoint tap fires the clear neighbor without costing a life");
            session.Retry();
            int charges = session.RocketCharges;
            session.ToggleRocket();
            yield return NativeTap(Vector2.Lerp(pair.Center, pair.Edge, .475f / GapFraction));
            after = (bool[])removedField.GetValue(session);
            Check(after[pair.Owner] && !after[pair.Neighbor] && charges > 0 && session.RocketCharges == charges - 1,
                mode + " armed Rocket still targets the original blocked path");
            yield return WaitFor(() => session.Idle);
        }

        private static bool FindNeighbor(IReadOnlyList<Vector2Int>[] paths, bool[] legal, float spacing, Vector2 origin,
            float fraction, bool twoClear, out (int Owner, int Neighbor, Vector2 Center, Vector2 Edge) tap,
            Func<Vector2, Vector2, int, int, bool> accept = null)
        {
            tap = default;
            if (fraction >= .5f) return false;
            var owners = new Dictionary<(Vector2Int Start, Vector2Int End), int>();
            for (int owner = 0; owner < paths.Length; owner++)
                for (int step = 1; step < paths[owner].Count; step++)
                {
                    var a = paths[owner][step - 1]; var b = paths[owner][step];
                    owners[a.x < b.x || a.y < b.y ? (a, b) : (b, a)] = owner;
                }
            foreach (var entry in owners)
            {
                if (legal[entry.Value] != twoClear) continue;
                var (a, b) = entry.Key;
                var normal = new Vector2Int(b.y - a.y, a.x - b.x);
                Vector2 center = (a.PointToWorld(spacing, origin) + b.PointToWorld(spacing, origin)) * .5f;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var side = normal * sign;
                    if (!owners.TryGetValue((a + side, b + side), out int neighbor) || neighbor == entry.Value || !legal[neighbor]) continue;
                    Vector2 edge = center + (Vector2)side * (spacing * fraction);
                    Vector3 screen = UnityEngine.Camera.main.WorldToViewportPoint(edge);
                    if (screen.x < .12f || screen.x > .88f || screen.y < .22f || screen.y > .78f ||
                        (accept != null && !accept(center, edge, entry.Value, neighbor))) continue;
                    tap = (entry.Value, neighbor, center, edge);
                    return true;
                }
            }
            return false;
        }

        private static IEnumerator RecordPress(string folder, string name, Vector2 point, int level)
        {
            if (folder == null) yield break;
            Vector3 viewport = UnityEngine.Camera.main.WorldToViewportPoint(point);
            File.AppendAllText(Path.Combine(folder, "presses.csv"), string.Format(CultureInfo.InvariantCulture,
                "{0},{1},{2:F6},{3:F6}\n", name, level, viewport.x, 1f - viewport.y));
            yield return CaptureTouchFrame(folder, name + "-before");
        }

        private static IEnumerator CaptureTouchFrame(string folder, string name)
        {
            if (folder == null) yield break;
            string path = Path.Combine(folder, name + ".png");
            if (File.Exists(path)) File.Delete(path);
            Canvas.ForceUpdateCanvases();
            ScreenCapture.CaptureScreenshot(path);
            yield return WaitFor(() => File.Exists(path) && new FileInfo(path).Length > 1024);
            if (!File.Exists(path)) Check(false, "Missing Game View capture " + name);
        }

        private static IEnumerator NativeTap(Vector2 world)
        {
            Vector2 screen = UnityEngine.Camera.main.WorldToScreenPoint(world);
            int id = ++_touchId; double time = InputState.currentTime;
            Queue(id, UnityEngine.InputSystem.TouchPhase.Began, screen, screen, time);
            yield return .05f;
            Queue(id, UnityEngine.InputSystem.TouchPhase.Ended, screen, screen, time);
            yield return .15f;
        }

        private static bool SceneReady(string scene) => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == scene &&
            (!SceneTransitionManager.HasInstance || !SceneTransitionManager.Instance.IsTransitioning);

        private static IEnumerator WaitFor(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 7f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        }
    }
}
