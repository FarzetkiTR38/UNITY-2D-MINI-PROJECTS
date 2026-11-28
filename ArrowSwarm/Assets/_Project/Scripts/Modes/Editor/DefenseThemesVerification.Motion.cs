namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using ArrowSwarm.Arrow;
    using ArrowSwarm.Core;
    using ArrowSwarm.Mob;
    using UnityEditor;
    using UnityEngine;

    public static partial class DefenseThemesVerification
    {
        private static IEnumerator CapturePortalReview(int lastTheme)
        {
            for (int level = 1; level <= LevelsPerTheme; level++)
                yield return CapturePortalBoard(level, $"classic-{level:D3}.png");
            for (int index = 0; index < lastTheme; index++)
            {
                int level = (index + 1) * LevelsPerTheme + 1;
                yield return CapturePortalBoard(level, $"level-{level:D3}-{ExpectedIds[index]}.png");
            }
        }

        private static IEnumerator CapturePortalBoard(int level, string file)
        {
            Status = "Capturing the clear portal on level " + level;
            LevelManager.Instance.LoadLevel(level);
            yield return NextFrames(2);
            CheckScreenLayout(CheckBoard(level));
            var arrows = ArrowSpawner.Instance.ActiveArrows.Select(arrow => arrow.GetComponent<ArrowVisuals>()).ToArray();
            Check(arrows.Length > 0 && arrows.All(visual => visual != null), "The native grid has its arrow renderers ready");
            yield return (Func<bool>)(() => arrows.All(visual => !visual.IsSpawning));
            Check(MobSpawner.Instance.ActiveMobs.Count == 0, "No mob obscures the entrance in the portal capture");
            var portal = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Single(renderer => renderer.transform.parent?.name == "PathPortalsContainer");
            var camera = UnityEngine.Camera.main;
            Check(Screen.safeArea.Contains(camera.WorldToScreenPoint(portal.bounds.min)) &&
                Screen.safeArea.Contains(camera.WorldToScreenPoint(portal.bounds.max)), "Full portal fits the native safe area");
            yield return CaptureFrame(file);
            if (level != LevelsPerTheme) yield break;

            yield return (Func<bool>)(() => MobSpawner.Instance.ActiveMobs.Count > 0);
            CheckPortalClearance("Classic portal during a real spawn: ");
            Check(portal.color.r > 1f, "The original classic spawn flash still runs");
            yield return CaptureFrame("classic-005-spawn.png");
            float recovery = Time.time + 0.35f;
            yield return (Func<bool>)(() => Time.time >= recovery);
            CheckPortalClearance("Classic portal after its spawn flash: ");
            Check(SameColor(portal.color, Color.white), "The classic spawn flash restores the original tint");
        }

        private static IEnumerator CaptureBoundaryAndSpawn()
        {
            foreach (int level in new[] { 5, 6, 160, 161 })
            {
                Status = "Checking palette boundary and portal on level " + level;
                ArrowSwarm.Core.LevelManager.Instance.LoadLevel(level);
                yield return NextFrames(2);
                CheckScreenLayout(CheckBoard(level));
                if (level <= 6) yield return CheckSpawnPop(level);
                yield return CaptureFrame($"boundary-{level:D3}.png");
                if (level == 5) yield return CheckClassicCorners(level);
            }
        }

        private static IEnumerator CheckSpawnPop(int level)
        {
            yield return (Func<bool>)(() => MobSpawner.Instance.ActiveMobs.Count > 0);
            var mob = MobSpawner.Instance.ActiveMobs[0];
            var root = new SerializedObject(mob).FindProperty("_spawnVisualRoot").objectReferenceValue as Transform;
            Check(root != null, "Spawn animation uses the prefab visual root");
            float initial = root.localScale.x;
            var collider = mob.GetComponent<CircleCollider2D>();
            var actualScale = mob.transform.localScale;
            float colliderRadius = collider.radius;
            Check(initial >= .499f && initial <= .62f, $"Level {level} samples first spawn near half size ({initial:F3})");
            yield return CaptureFrame($"spawn-{level:D3}-start.png");
            bool middle = false;
            float previous = initial;
            float start = Time.time;
            while (root.localScale.x < 1f && Time.time - start < 1f)
            {
                float current = root.localScale.x;
                if (current < previous || current > 1f || mob.transform.localScale != actualScale || collider.radius != colliderRadius)
                    throw new InvalidOperationException("Spawn growth overshot, regressed or affected collision.");
                previous = current;
                CheckPortalClearance("During live spawn: ");
                if (!middle && current >= .72f)
                {
                    middle = true;
                    yield return CaptureFrame($"spawn-{level:D3}-middle.png");
                }
                yield return NextFrames(1);
            }
            Check(middle && Mathf.Approximately(root.localScale.x, 1f) && Time.time - start <= .65f &&
                mob.Movement.CurrentPathDistance > 0f,
                $"Level {level} grows monotonically to full size while leaving the portal, with stable physics");
        }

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
