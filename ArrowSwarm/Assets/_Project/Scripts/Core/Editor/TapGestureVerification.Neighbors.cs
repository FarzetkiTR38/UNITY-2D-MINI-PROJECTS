namespace ArrowSwarm.Core.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using ArrowSwarm.Arrow;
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
        /// <summary>Runs a side-of-midpoint touch regression on live boards in all three modes.</summary>
        [MenuItem("ArrowSwarm/Verification/Arrow Neighbor Tap (Play Mode)")]
        public static void RunNeighbors() => StartVerification(NeighborSteps(), infiniteLives: false);

        private static IEnumerator NeighborSteps()
        {
            yield return DefenseNeighbors();
            yield return PuzzleNeighbors(GameModeId.Shapes, "ShapesScene", 6);
            yield return PuzzleNeighbors(GameModeId.ColorShift, "ColorShiftScene", 4);
            GameManager.Instance.GoToMainMenu();
            yield return WaitFor(() => SceneReady("MainMenuScene"));
        }

        private static IEnumerator DefenseNeighbors()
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
            float finger = NativeFingerTolerance();
            float fraction = NearSideFraction(spacing, finger, TapGesture.ArrowTargetRadius(spacing, finger));
            if (!FindNeighbor(paths, legal, spacing, grid.Origin, fraction, false, out var pair))
            { Check(false, "Defense has an intentionally blocked near-side tap next to a clear path"); yield break; }

            var blocked = arrows[pair.Owner];
            var clear = arrows[pair.Neighbor];
            int lives = GameManager.Instance.CurrentLives, clicks = _clicks;
            yield return NativeTap(pair.Center);
            Check(_clicks == clicks + 1 && _lastClicked == blocked && !_lastClickClear &&
                GameManager.Instance.CurrentLives == lives - 1, "Defense center tap keeps the blocked shot and costs one life");
            yield return WaitFor(() => !blocked.IsBlockedAnimating);
            yield return .2f;
            lives = GameManager.Instance.CurrentLives; clicks = _clicks;
            yield return NativeTap(pair.Edge);
            Check(_clicks == clicks + 1 && _lastClicked == clear && _lastClickClear &&
                GameManager.Instance.CurrentLives == lives, "Defense blocked-side edge tap fires its clear neighbor without costing a life");

            arrows = ArrowSpawner.Instance.ActiveArrows.Where(Selectable).ToArray();
            paths = arrows.Select(arrow => arrow.PathPoints).ToArray();
            legal = arrows.Select(arrow => grid.IsPathClear(arrow.HeadPoint, arrow.HeadDirection)).ToArray();
            if (!FindNeighbor(paths, legal, spacing, grid.Origin, fraction, true, out var twoClear))
            { Check(false, "Defense has two remaining neighboring clear paths"); yield break; }
            clicks = _clicks;
            yield return NativeTap(twoClear.Edge);
            Check(_clicks == clicks + 1 && _lastClicked == arrows[twoClear.Owner] && _lastClickClear,
                "Defense two-clear edge tap keeps the original path");
        }

        private static IEnumerator PuzzleNeighbors(GameModeId mode, string scene, int firstLevel)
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
                float finger = NativeFingerTolerance();
                float radius = TapGesture.ArrowTargetRadius(1f, finger);
                var origin = new Vector2(-(session.Level.Width - 1) * .5f, -(session.Level.Height - 1) * .5f);
                bool ValidPuzzlePair(Vector2 point, int owner, int neighbor) =>
                    (mode != GameModeId.ColorShift || !PuzzleRules.MatchesWall(session.Level, owner, session.Orientation)) &&
                    views[owner].DistanceTo(point) + .001f < views[neighbor].DistanceTo(point) &&
                    views.Where((_, index) => index != owner && index != neighbor).All(view => view.DistanceTo(point) > views[neighbor].DistanceTo(point));
                if (FindNeighbor(paths, legal, 1f, origin, NearSideFraction(1f, finger, radius), false, out pair, ValidPuzzlePair)) break;
            }
            if (pair.Center == pair.Edge)
            { Check(false, mode + " has an intentionally blocked near-side tap next to a clear path"); yield break; }

            int lives = session.Lives, remaining = session.Remaining;
            yield return NativeTap(pair.Center);
            yield return WaitFor(() => !session.HasActiveShots);
            Check(session.Lives == lives - 1 && session.Remaining == remaining,
                mode + " center tap keeps the blocked shot and costs one life (level " + session.LevelNumber + ")");
            lives = session.Lives;
            if (mode == GameModeId.Shapes)
            {
                yield return NativeTap(pair.Center);
                yield return WaitFor(() => !session.HasActiveShots);
                Check(session.Lives == lives && session.Remaining == remaining,
                    "Shapes repeated center tap on the returned arrow costs no life and fires no neighbor");
            }
            yield return NativeTap(pair.Edge);
            yield return WaitFor(() => !session.HasActiveShots);
            bool[] after = (bool[])removedField.GetValue(session);
            Check(after[pair.Neighbor] && !after[pair.Owner] && session.Remaining == remaining - 1 && session.Lives == lives,
                mode + " blocked-side edge tap fires its clear neighbor without costing a life");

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
            yield return NativeTap(pair.Edge);
            after = (bool[])removedField.GetValue(session);
            Check(after[pair.Owner] && !after[pair.Neighbor] && charges > 0 && session.RocketCharges == charges - 1,
                mode + " armed Rocket still targets the original blocked path");
            yield return WaitFor(() => session.Idle);
        }

        private static bool FindNeighbor(IReadOnlyList<Vector2Int>[] paths, bool[] legal, float spacing, Vector2 origin,
            float fraction, bool twoClear, out (int Owner, int Neighbor, Vector2 Center, Vector2 Edge) tap,
            Func<Vector2, int, int, bool> accept = null)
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
                        (accept != null && !accept(edge, entry.Value, neighbor))) continue;
                    tap = (entry.Value, neighbor, center, edge);
                    return true;
                }
            }
            return false;
        }

        private static float NativeFingerTolerance() =>
            TapGesture.ArrowTouchTolerance(UnityEngine.Camera.main.orthographicSize * 2f / Mathf.Max(1f, Screen.height));

        private static float NearSideFraction(float spacing, float finger, float normalRadius) =>
            .5f - Mathf.Max(0f, Mathf.Min(.025f, finger / (spacing * 4f),
                GameManager.Instance.Config.ArrowNeighborBiasCells * .25f, (normalRadius / spacing - .5f) * .5f));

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
