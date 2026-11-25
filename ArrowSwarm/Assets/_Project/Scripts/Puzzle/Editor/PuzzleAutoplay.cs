namespace ArrowSwarm.Puzzle.Editor
{
    using System.Collections.Generic;
    using System.IO;
    using System.Reflection;
    using ArrowSwarm.Modes;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Editor test driver: plays the active preview puzzle with legal moves only (optionally one deliberate blocked
    /// shot) and captures start, middle, reveal and result screenshots. Refuses non-preview sessions so player
    /// progress is never written.
    /// </summary>
    public static class PuzzleAutoplay
    {
        private static readonly FieldInfo RemovedField = typeof(PuzzleSession).GetField("_removed", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo FlightField = typeof(PuzzleSession).GetField("_inFlight", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>Last run's log, written to Temp/puzzle_autoplay.txt when finished.</summary>
        public static readonly List<string> Log = new List<string>();

        /// <summary>Starts the driver; returns a status line.</summary>
        public static string Run(string folder, string prefix, float interval = .3f, bool oneBlockedShot = false)
        {
            var session = PuzzleSession.Active;
            if (session == null) return "no puzzle session";
            if (!session.Preview) return "refused: not a preview session";
            Directory.CreateDirectory(folder);
            Log.Clear();
            float next = Time.realtimeSinceStartup + .8f, popupAt = 0f, revealAt = 0f, blockedAt = 0f;
            bool mid = false, reveal = false, revealFull = false, done = false, blockedDone = !oneBlockedShot;
            int start = session.Remaining;
            ScreenCapture.CaptureScreenshot(folder + "/" + prefix + "_start.png");
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                var ps = PuzzleSession.Active;
                if (!EditorApplication.isPlaying || ps == null || done) { Finish(tick, "stopped"); return; }
                float now = Time.realtimeSinceStartup;
                if (ps.Won || ps.Lost)
                {
                    if (!reveal && ps.RevealPlaying && now > next) { reveal = true; revealAt = now; ScreenCapture.CaptureScreenshot(folder + "/" + prefix + "_reveal.png"); Log.Add("reveal frame " + now.ToString("0.00")); }
                    if (reveal && !revealFull && ps.RevealPlaying && now > revealAt + .75f) { revealFull = true; ScreenCapture.CaptureScreenshot(folder + "/" + prefix + "_reveal_full.png"); }
                    if (!ps.RevealPlaying && popupAt == 0f) { popupAt = now; Log.Add("result at " + now.ToString("0.00") + " won=" + ps.Won + " lives=" + ps.Lives); }
                    if (popupAt > 0f && now > popupAt + .8f) { done = true; ScreenCapture.CaptureScreenshot(folder + "/" + prefix + "_result.png"); Finish(tick, "finished"); }
                    return;
                }
                if (blockedAt > 0f && now > blockedAt + .12f) { blockedAt = 0f; ScreenCapture.CaptureScreenshot(folder + "/" + prefix + "_blocked.png"); Log.Add("blocked frame lives " + ps.Lives); }
                if (now < next || !ps.Ready) return;
                next = now + interval;
                var removed = (bool[])RemovedField.GetValue(ps); var flight = (bool[])FlightField.GetValue(ps);
                if (!mid && ps.Remaining <= start / 2) { mid = true; ScreenCapture.CaptureScreenshot(folder + "/" + prefix + "_mid.png"); }
                int pick = -1;
                for (int i = 0; i < removed.Length && pick < 0; i++)
                {
                    if (removed[i] || flight[i]) continue;
                    bool legal = PuzzleRules.CanRemove(ps.Level, removed, i, ps.Orientation);
                    if (!blockedDone && !legal) { pick = i; blockedDone = true; blockedAt = now; next = now + .9f; Log.Add("deliberate blocked shot " + i); }
                    else if (blockedDone && legal) pick = i;
                }
                if (pick < 0) return;
                ps.Fire(pick);
                Log.Add("fire " + pick + " remaining " + ps.Remaining + " lives " + ps.Lives);
                if (ps.Remaining == 0) next = now + .3f;
            };
            EditorApplication.update += tick;
            return "autoplay running on level " + session.LevelNumber + " (" + start + " arrows)";
        }

        private static void Finish(EditorApplication.CallbackFunction tick, string reason)
        {
            EditorApplication.update -= tick;
            Log.Add(reason);
            File.WriteAllText("Temp/puzzle_autoplay.txt", string.Join("\n", Log));
        }
    }
}
