namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Linq;
    using ArrowSwarm.Arrow;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Effects;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Mob;
    using TMPro;
    using UnityEngine;

    public static partial class DefenseThemesVerification
    {
        /// <summary>Checks real Defense hits and captures a frame showing local damage feedback.</summary>
        public static void BeginHitFeedback(string folder, bool dark, params int[] levels)
        {
            if (levels == null || levels.Length == 0 || levels.Any(level => level < 1))
                throw new ArgumentException("Select at least one positive Defense level.", nameof(levels));
            Begin(folder, dark ? ThemeMode.Dark : ThemeMode.Light, VerifyHitFeedback(levels));
        }

        private static IEnumerator VerifyHitFeedback(int[] levels)
        {
            DataManager.Instance.PlayerData.vfxEnabled = true;
            Time.captureFramerate = 30;

            foreach (int level in levels)
            {
                Status = "Hit feedback: level " + level;
                LevelManager.Instance.LoadLevel(level);
                yield return NextFrames(3);
                CheckScreenLayout(CheckBoard(level));
                yield return (Func<bool>)(() => MobSpawner.Instance.ActiveMobs.Count > 0);

                var presentation = FindPresentation();
                string theme = DefenseThemePresentation.Current?.Id ?? "classic";
                string prefix = "Level " + level + " / " + theme;
                bool captured = false;
                int followThrough = 0;
                for (int frame = 0; frame < 360; frame++)
                {
                    CheckNoLandscapeMotes(presentation);
                    if (captured && ++followThrough >= 30) break;

                    if (!captured && frame % 14 == 0)
                    {
                        var arrow = ArrowSpawner.Instance.ActiveArrows.FirstOrDefault(candidate =>
                            candidate != null && !candidate.IsFired && !candidate.IsBlockedAnimating &&
                            GridManager.Instance.IsPathClear(candidate.HeadPoint, candidate.HeadDirection));
                        arrow?.OnPlayerClick();
                    }

                    if (!captured && HasLocalHitFeedback())
                    {
                        Check(LevelManager.Instance.ArrowsFired > 0, prefix + " fires a legal arrow on the real board");
                        Check(true, prefix + " shows floating damage above a living enemy flashing red after a hit");
                        yield return CaptureFrame("level-" + level.ToString("D3") + "-" + theme + "-hit.png");
                        captured = true;
                    }

                    yield return NextFrames(1);
                }
                Check(captured, prefix + " captured local hit feedback");
                Check(followThrough == 30, prefix + " creates no landscape particles before, during or after impact");
            }
        }

        private static void CheckNoLandscapeMotes(DefenseThemePresentation presentation)
        {
            var renderers = presentation.GetComponentsInChildren<SpriteRenderer>(true);
            if (renderers.Any(renderer => renderer.name == "Defense landscape mote"))
                throw new InvalidOperationException("A projectile hit created a Defense landscape particle.");
        }

        private static bool HasLocalHitFeedback()
        {
            var numbers = FloatingTextManager.Instance.GetComponentsInChildren<FloatingTextItem>();
            foreach (var mob in MobSpawner.Instance.ActiveMobs)
            {
                if (mob == null || !mob.IsAlive || mob.Health.CurrentHP >= mob.Health.MaxHP) continue;
                var visuals = mob.GetComponentInChildren<MobVisuals>();
                if (visuals == null) continue;
                if (!visuals.GetComponentsInChildren<SpriteRenderer>().Any(renderer =>
                    renderer.enabled && renderer.color.r > .85f && renderer.color.g < .3f && renderer.color.b < .3f))
                    continue;

                Vector3 hitPosition = mob.transform.position;
                foreach (var number in numbers)
                {
                    var text = number.GetComponent<TextMeshPro>();
                    var delta = number.transform.position - hitPosition;
                    if (text != null && text.isActiveAndEnabled && text.color.a > .25f &&
                        text.text.Length > 1 && text.text[0] == '-' &&
                        delta.y > 0f && delta.y < 2f && Mathf.Abs(delta.x) < .85f)
                        return true;
                }
            }
            return false;
        }
    }
}
