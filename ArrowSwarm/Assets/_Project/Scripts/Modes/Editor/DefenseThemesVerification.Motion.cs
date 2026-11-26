namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using ArrowSwarm.Core;
    using ArrowSwarm.Mob;
    using UnityEngine;

    public static partial class DefenseThemesVerification
    {
        private static bool MobReady(SpriteRenderer portal)
        {
            if (!MobSpawner.HasInstance || MobSpawner.Instance.ActiveMobs.Count == 0) return false;
            var mob = MobSpawner.Instance.ActiveMobs[0];
            var frames = DefenseThemePresentation.Current.WalkFrames;
            var body = mob.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(renderer =>
                renderer.enabled && frames.Contains(renderer.sprite));
            return body != null &&
                mob.Movement.CurrentPathDistance > portal.bounds.extents.x + body.bounds.extents.x + 0.35f;
        }

        private static IEnumerator RecordMotion()
        {
            const int frames = 28;
            const float interval = 0.12f;
            string folder = System.IO.Path.Combine(_folder, "motion");
            Directory.CreateDirectory(folder);
            var timings = new List<string> { "frame,time_seconds,active_mobs,lead_distance" };
            float start = Time.time;
            bool sawEmpty = false, sawWalking = false;
            for (int i = 0; i < frames; i++)
            {
                float next = start + i * interval;
                yield return (Func<bool>)(() => Time.time >= next);
                var active = MobSpawner.Instance.ActiveMobs;
                float lead = active.Count == 0 ? 0f : active[0].Movement.CurrentPathDistance;
                sawEmpty |= active.Count == 0;
                sawWalking |= lead > 0.3f;
                timings.Add(FormattableString.Invariant($"{i},{Time.time - start:F4},{active.Count},{lead:F4}"));
                string path = System.IO.Path.Combine(folder, string.Format(CultureInfo.InvariantCulture, "frame-{0:D3}.png", i));
                if (File.Exists(path)) throw new InvalidOperationException("Refusing to overwrite " + path);
                int frame = Time.frameCount;
                ScreenCapture.CaptureScreenshot(path);
                yield return (Func<bool>)(() => Time.frameCount > frame && File.Exists(path) && new FileInfo(path).Length > 0);
            }
            File.WriteAllLines(System.IO.Path.Combine(folder, "frames.csv"), timings);
            Check(sawEmpty && sawWalking, "Recorded 28 timestamped native frames through portal emergence and movement");
        }
    }
}
