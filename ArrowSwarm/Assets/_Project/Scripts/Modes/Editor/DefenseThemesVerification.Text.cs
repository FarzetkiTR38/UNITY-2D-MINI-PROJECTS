namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Linq;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Localization;
    using ArrowSwarm.Mob;
    using ArrowSwarm.UI;
    using TMPro;
    using UnityEditor;
    using UnityEngine;

    public static partial class DefenseThemesVerification
    {
        /// <summary>Records the three health bands together with the themed level and arrow labels.</summary>
        public static void BeginTextReview(string folder, bool dark, bool english = false, bool sample = false) =>
            Begin(folder, dark ? ThemeMode.Dark : ThemeMode.Light, CaptureTextReview(english, sample));

        private static IEnumerator CaptureTextReview(bool english, bool sample)
        {
            if (english) LocalizationManager.Instance.SetLanguage("en", false);
            Time.captureFramerate = 30;
            int[] slots = sample ? new[] { 1, 2, 3, 18, 31 } : Enumerable.Range(1, ExpectedIds.Length).ToArray();
            var classicOutline = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Fonts/Fazo_Font_MobHP.mat");
            foreach (int slot in slots)
            {
                int level = slot * LevelsPerTheme + 1;
                var id = ExpectedIds[slot - 1];
                string prefix = $"Level {level} / {id} ";
                Status = "Checking HUD and health bands on level " + level;
                LevelManager.Instance.LoadLevel(level);
                yield return NextFrames(2);
                var hud = CheckBoard(level);
                CheckScreenLayout(hud);
                var theme = DefenseThemePresentation.Current;
                CheckThemeRendering(theme, prefix);
                CheckTextPalette(hud, theme, english, prefix);

                yield return (Func<bool>)(() => MobSpawner.Instance.ActiveMobs.Count >= 3);
                var mobs = MobSpawner.Instance.ActiveMobs;
                var critical = mobs[0];
                var low = mobs[1];
                var high = mobs[2];
                CheckHealthLabel(high, high.Health.MaxHP, theme.HpColor, prefix + "real spawn uses the high-health theme color");
                foreach (var mob in mobs.Take(3))
                {
                    mob.Health.Initialize(20);
                    mob.Visuals.UpdateHPDisplay(20);
                }
                CheckThresholds(critical, theme, prefix);
                low.TakeDamage(10);
                CheckHealthLabel(low, 10, theme.GetHpColor(0.5f), prefix + "live damage selects the mid-health color");
                CheckHealthLabel(high, 20, theme.HpColor, prefix + "full health retains its authored color");
                CheckHealthColorFamily(high, low, critical, prefix);

                var text = high.GetComponentInChildren<TextMeshPro>();
                var material = text.fontSharedMaterial;
                Check(material != null && material.IsKeywordEnabled("OUTLINE_ON") &&
                    SameColor(material.GetColor(ShaderUtilities.ID_OutlineColor), classicOutline.GetColor(ShaderUtilities.ID_OutlineColor)) &&
                    material.GetFloat(ShaderUtilities.ID_OutlineWidth) > 0f &&
                    material.GetFloat(ShaderUtilities.ID_OutlineWidth) < classicOutline.GetFloat(ShaderUtilities.ID_OutlineWidth) &&
                    low.GetComponentInChildren<TextMeshPro>().fontSharedMaterial == material &&
                    critical.GetComponentInChildren<TextMeshPro>().fontSharedMaterial == material,
                    prefix + "shares the thin dark outline from the classic font material");

                float settled = Time.time + 0.82f;
                yield return (Func<bool>)(() => Time.time >= settled);
                Check(critical.IsAlive && low.IsAlive && high.IsAlive, prefix + "captures all three real enemies after the hit effects settle");
                yield return CaptureFrame($"level-{level:D3}-{id}.png");
            }
        }

        private static void CheckTextPalette(GameHUD hud, DefenseTheme theme, bool english, string prefix)
        {
            Color.RGBToHSV(theme.Ink, out _, out _, out float inkValue);
            Color.RGBToHSV(theme.HpColor, out _, out float hpSaturation, out float hpValue);
            Check(inkValue >= 0.43f && inkValue <= 0.651f && hpValue >= 0.97f && hpSaturation is > 0.13f and < 0.29f,
                prefix + "has a lighter authored HUD ink and pastel high-health fill");
            var bindings = new SerializedObject(hud);
            var levelText = (TMP_Text)bindings.FindProperty("_levelText").objectReferenceValue;
            var arrows = (TMP_Text)bindings.FindProperty("_arrowCountText").objectReferenceValue;
            string language = english ? "en" : "tr";
            Check(LocalizationManager.Instance.CurrentLanguage == language &&
                levelText.text.StartsWith(english ? "Lv." : "Böl.", StringComparison.Ordinal) &&
                arrows.text.StartsWith(english ? "Arrows" : "Oklar", StringComparison.Ordinal) &&
                arrows.text.Contains("0/" + LevelManager.Instance.TotalArrows),
                prefix + "renders the live level and remaining arrows in " + language);
        }

        private static void CheckThresholds(ArrowSwarm.Mob.Mob target, DefenseTheme theme, string prefix)
        {
            Color middle = theme.GetHpColor(0.5f);
            target.TakeDamage(9);
            CheckHealthLabel(target, 11, theme.HpColor, prefix + "55% stays in the full-health color");
            target.TakeDamage(1);
            CheckHealthLabel(target, 10, middle, prefix + "exactly 50% selects the mid-health color");
            target.TakeDamage(5);
            CheckHealthLabel(target, 5, middle, prefix + "exactly 25% selects the mid-health color");
            target.TakeDamage(1);
            CheckHealthLabel(target, 4, theme.GetHpColor(0.2f), prefix + "20% selects the critical-health color");
        }

        private static void CheckHealthColorFamily(ArrowSwarm.Mob.Mob high, ArrowSwarm.Mob.Mob middle, ArrowSwarm.Mob.Mob critical, string prefix)
        {
            Color.RGBToHSV(high.GetComponentInChildren<TextMeshPro>().color, out float highHue, out float highSat, out float highValue);
            Color.RGBToHSV(middle.GetComponentInChildren<TextMeshPro>().color, out float midHue, out float midSat, out float midValue);
            Color.RGBToHSV(critical.GetComponentInChildren<TextMeshPro>().color, out float criticalHue, out float criticalSat, out float criticalValue);
            Check(Mathf.Abs(Mathf.DeltaAngle(highHue * 360f, midHue * 360f)) < 1f &&
                Mathf.Abs(Mathf.DeltaAngle(highHue * 360f, criticalHue * 360f)) < 1f &&
                midSat - highSat > 0.15f && criticalSat - midSat > 0.15f &&
                highValue - midValue > 0.05f && midValue - criticalValue > 0.08f,
                prefix + "all three native labels keep the original hue and step down in brightness with distinct saturation");
        }

        private static void CheckHealthLabel(ArrowSwarm.Mob.Mob target, int expectedHealth, Color expectedColor, string label)
        {
            var text = target.GetComponentInChildren<TextMeshPro>();
            Check(target.IsAlive && target.Health.CurrentHP == expectedHealth && text != null &&
                text.text == expectedHealth.ToString() && SameColor(text.color, expectedColor), label);
        }
    }
}
