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
                CheckThresholds(critical, theme.HpColor, prefix);
                low.TakeDamage(low.Health.MaxHP - low.Health.MaxHP / 2);
                CheckHealthLabel(low, low.Health.MaxHP / 2, new Color(1f, 0.55f, 0.15f),
                    prefix + "live damage changes the second enemy to classic orange");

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

        private static void CheckThresholds(ArrowSwarm.Mob.Mob target, Color healthy, string prefix)
        {
            var orange = new Color(1f, 0.55f, 0.15f);
            target.Health.Initialize(20);
            target.Visuals.UpdateHPDisplay(20);
            target.TakeDamage(9);
            CheckHealthLabel(target, 11, healthy, prefix + "55% stays in the theme color");
            target.TakeDamage(1);
            CheckHealthLabel(target, 10, orange, prefix + "exactly 50% is orange");
            target.TakeDamage(5);
            CheckHealthLabel(target, 5, orange, prefix + "exactly 25% is orange");
            target.TakeDamage(1);
            CheckHealthLabel(target, 4, new Color(1f, 0.25f, 0.22f), prefix + "20% is red");
        }

        private static void CheckHealthLabel(ArrowSwarm.Mob.Mob target, int expectedHealth, Color expectedColor, string label)
        {
            var text = target.GetComponentInChildren<TextMeshPro>();
            Check(target.IsAlive && target.Health.CurrentHP == expectedHealth && text != null &&
                text.text == expectedHealth.ToString() && SameColor(text.color, expectedColor), label);
        }
    }
}
