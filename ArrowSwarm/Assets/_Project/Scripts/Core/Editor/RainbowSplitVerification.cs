namespace ArrowSwarm.Core.Editor
{
    using System;
    using System.Collections;
    using System.Text;
    using ArrowSwarm.Arrow;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Mob;
    using ArrowSwarm.Modes.Editor;
    using UnityEditor;
    using UnityEngine;
    using DebugManager = ArrowSwarm.Debug.DebugManager;

    /// <summary>
    /// Play Mode check for the rainbow split: lets mobs spread around the loop, fires every arrow,
    /// and verifies the last arrow splits into two rainbow copies that clear the whole path
    /// before the win. Saves frames to Captures/RainbowSplit. Player data is restored.
    /// </summary>
    public static class RainbowSplitVerification
    {
        private static IEnumerator _routine;
        private static float _waitUntil;
        private static QualityUIVerificationState _data;
        private static string _debugJson;
        private static readonly StringBuilder Log = new StringBuilder();
        private static int _failures;

        /// <summary>Seconds mobs walk before the finale; long enough to fill the whole loop.</summary>
        public static float SpreadSeconds = 30f;

        /// <summary>Runs the check; Play Mode must already be active.</summary>
        [MenuItem("ArrowSwarm/Verification/Rainbow Split (Play Mode)")]
        public static void Run()
        {
            if (!Application.isPlaying || _routine != null) return;
            Log.Length = 0; _failures = 0;
            _data = new QualityUIVerificationState();
            var debug = DebugManager.Instance; _debugJson = JsonUtility.ToJson(debug);
            // Mobs walk the whole loop during the setup, so keep lives topped up.
            const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(DebugManager).GetField("_infiniteLives", Flags).SetValue(debug, true);
            System.IO.Directory.CreateDirectory("Captures/RainbowSplit");
            _routine = Steps();
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (Time.realtimeSinceStartup < _waitUntil) return;
            try
            {
                if (_routine.MoveNext())
                {
                    if (_routine.Current is float seconds) _waitUntil = Time.realtimeSinceStartup + seconds;
                    return;
                }
                Finish(null);
            }
            catch (Exception error) { Finish(error); }
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) _failures++;
            Log.AppendLine((condition ? "  PASS " : "  FAIL ") + label);
        }

        private static int AliveMobs()
        {
            int alive = 0;
            foreach (var mob in MobSpawner.Instance.ActiveMobs)
                if (mob != null && mob.gameObject.activeInHierarchy && mob.IsAlive) alive++;
            return alive;
        }

        private static int MovingRainbows()
        {
            int count = 0;
            foreach (var arrow in ArrowSpawner.Instance.ActiveArrows)
            {
                if (arrow == null || !arrow.IsRainbow || !arrow.IsFired) continue;
                var movement = arrow.GetComponent<ArrowMovement>();
                if (movement != null && movement.IsMoving) count++;
            }
            return count;
        }

        private static IEnumerator Steps()
        {
            // Start from the menu like a player (enter Play Mode from BootScene); reuse an open board otherwise.
            var game = GameManager.Instance;
            if (!ArrowSpawner.HasInstance || ArrowSpawner.Instance.RemainingArrows < 2) game.StartGame();
            float ready = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < ready && (game.CurrentState != GameState.Playing || ArrowSpawner.Instance.RemainingArrows < 2))
                yield return 0.25f;

            var spawner = ArrowSpawner.Instance;
            while (game.CurrentState == GameState.Playing && spawner.RemainingArrows > 1)
            {
                foreach (var arrow in spawner.ActiveArrows)
                {
                    if (arrow == null || arrow.IsFired || arrow.IsBlockedAnimating) continue;
                    if (!GridManager.Instance.IsPathClear(arrow.HeadPoint, arrow.HeadDirection)) continue;
                    arrow.OnPlayerClick();
                    break;
                }
                yield return 0.12f;
            }
            // Earlier arrows sweep the loop too; let fresh mobs spread around most of it before the finale.
            yield return SpreadSeconds;

            Arrow last = null;
            foreach (var arrow in spawner.ActiveArrows) if (arrow != null && !arrow.IsFired) last = arrow;
            Check(last != null && last.IsRainbow, "last arrow is rainbow");
            if (last == null) yield break;

            int before = AliveMobs();
            Check(before >= 3, "mobs on the loop before the finale (" + before + ")");
            float fireTime = Time.time;
            last.OnPlayerClick();

            int maxRainbows = 0, lastAlive = before;
            int shot = 0;
            float[] shots = { 0.25f, 0.6f, 1.0f, 1.5f };
            while (game.CurrentState == GameState.Playing && Time.time - fireTime < 15f)
            {
                maxRainbows = Mathf.Max(maxRainbows, MovingRainbows());
                lastAlive = AliveMobs();
                if (shot < shots.Length && Time.time - fireTime >= shots[shot])
                {
                    ScreenCapture.CaptureScreenshot("Captures/RainbowSplit/frame_" + shot + ".png");
                    shot++;
                }
                yield return 0.02f;
            }

            Check(maxRainbows == 2, "last arrow split into two rainbow arrows (" + maxRainbows + ")");
            Check(game.CurrentState == GameState.Win, "level won after both halves finished (" + (Time.time - fireTime).ToString("F2") + " s)");
            Check(lastAlive == 0, "arrows themselves cleared every mob before the win (" + lastAlive + " left of " + before + ")");

            int leftovers = 0;
            foreach (var arrow in spawner.ActiveArrows)
            {
                var line = arrow != null ? arrow.GetComponentInChildren<LineRenderer>() : null;
                if (line != null && line.enabled && line.positionCount >= 2) leftovers++;
            }
            Check(leftovers == 0, "no finished arrow body left on the path (" + leftovers + ")");

            var listed = new System.Collections.Generic.HashSet<Arrow>(spawner.ActiveArrows);
            int strays = 0;
            foreach (var arrow in UnityEngine.Object.FindObjectsByType<Arrow>(FindObjectsSortMode.None))
                if (!listed.Contains(arrow)) strays++;
            Check(strays == 0, "no stray arrows outside the board's list (" + strays + ")");
        }

        private static void Finish(Exception error)
        {
            EditorApplication.update -= Tick;
            _routine = null;
            if (error != null) { _failures++; Log.AppendLine("  ERROR " + error); }
            if (DebugManager.HasInstance) JsonUtility.FromJsonOverwrite(_debugJson, DebugManager.Instance);
            _data?.Dispose();
            bool restored = _data != null && _data.IsRestored(); _data = null;
            string summary = "[ArrowSwarm] RainbowSplitVerification " + (_failures == 0 ? "PASSED" : "FAILED (" + _failures + ")") +
                " (data restored " + restored + ")\n" + Log;
            if (_failures == 0) UnityEngine.Debug.Log(summary); else UnityEngine.Debug.LogError(summary);
        }
    }
}
