namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections;
    using System.Globalization;
    using System.Linq;
    using ArrowSwarm.Arrow;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Grid;
    using ArrowSwarm.Mob;
    using ArrowSwarm.Path;
    using ArrowSwarm.Tutorial;
    using ArrowSwarm.UI;
    using TMPro;
    using UnityEditor;
    using UnityEngine;

    public static partial class DefenseThemesVerification
    {
        private static IEnumerator Sweep()
        {
            var catalog = FindPresentation().Catalog;
            int cycleSize = ExpectedIds.Length * LevelsPerTheme;
            Check(catalog.Count == ExpectedIds.Length, "The authored rotation contains exactly 31 themes");
            for (int level = 1; level <= cycleSize * 2; level++) CheckSelection(catalog, level);
            CheckSelection(catalog, int.MaxValue);
            for (int level = 6; level <= cycleSize + 5; level += LevelsPerTheme)
                CheckSpriteImports(catalog.Resolve(level));

            for (int level = 1; level <= cycleSize + 6; level++)
            {
                Status = "Checking actual Defense level " + level;
                LevelManager.Instance.LoadLevel(level);
                yield return NextFrames(1);
                CheckBoard(level);
            }
            // Loading the same level again must keep the theme and use an ordinary new attempt.
            LevelManager.Instance.LoadLevel(cycleSize + 6);
            yield return NextFrames(1);
            CheckBoard(cycleSize + 6);
            Check(ThemeMatches(DefenseThemePresentation.Current, ExpectedIds[0]), "Retry at 161 retains Kutup Gölü");
            yield return CheckFirstLaunch();
        }

        private static IEnumerator CaptureThemes(int first, int last, int stride, bool motion = false)
        {
            for (int themeIndex = first; themeIndex <= last; themeIndex += stride)
            {
                int level = themeIndex * LevelsPerTheme + 1;
                Status = "Capturing Defense " + level + " / " + ExpectedIds[themeIndex - 1];
                LevelManager.Instance.LoadLevel(level);
                yield return NextFrames(2);
                var hud = CheckBoard(level);
                CheckScreenLayout(hud);
                var portal = FindRenderer(DefenseThemePresentation.Current.Portal);
                Check(portal != null, "Theme portal is present before mobs spawn");
                if (motion) yield return RecordMotion();
                yield return (Func<bool>)(() => MobReady(portal));
                yield return CheckMobAndCapture(level);
                if (themeIndex == first)
                {
                    CheckPauseControl(hud);
                    yield return NextFrames(2);
                }
            }
        }

        private static DefenseThemePresentation FindPresentation()
        {
            var presentation = UnityEngine.Object.FindFirstObjectByType<DefenseThemePresentation>();
            Check(presentation != null && presentation.Catalog != null, "GameScene holds an authored Defense theme catalog");
            return presentation;
        }

        private static void CheckSelection(DefenseThemeCatalog catalog, int level)
        {
            var theme = catalog.Resolve(level);
            if (level <= 5)
            {
                Check(theme == null, "Classic level " + level + " does not resolve to gallery art");
                return;
            }
            string expected = ExpectedIds[((level - 6) / LevelsPerTheme) % ExpectedIds.Length];
            Check(ThemeMatches(theme, expected), "Catalog level " + level + " selects " + expected);
            Check(theme.Terrain != null && theme.Portal != null && theme.Idle != null &&
                theme.WalkFrames != null && theme.WalkFrames.Count >= 2 && theme.WalkFrames.All(frame => frame != null) &&
                theme.WalkFrames.Distinct().Count() >= 2 && theme.WalkPeriod > 0f,
                "Catalog level " + level + " has terrain, portal, and multiple authored walking poses");
        }

        private static bool ThemeMatches(DefenseTheme theme, string expected) =>
            theme != null && string.Equals(theme.Id, expected, StringComparison.Ordinal);

        private static void CheckSpriteImports(DefenseTheme theme)
        {
            var actors = theme.Portal.texture;
            Check(actors == theme.Idle.texture && theme.WalkFrames.All(sprite => sprite.texture == actors),
                theme.Id + " uses one texture for all actor sprites");
            foreach (var texture in new[] { theme.Terrain.texture, actors })
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                var android = importer?.GetPlatformTextureSettings("Android");
                Check(importer != null && !importer.isReadable && !importer.mipmapEnabled && android != null &&
                    android.overridden && android.format.ToString().StartsWith("ASTC_", StringComparison.Ordinal),
                    theme.Id + " uses compressed Android imports without mipmaps or Read/Write for " + texture.name);
            }
        }

        private static GameHUD CheckBoard(int level)
        {
            string prefix = "Level " + level + " ";
            string expected = level <= 5 ? null : ExpectedIds[((level - 6) / LevelsPerTheme) % ExpectedIds.Length];
            var theme = DefenseThemePresentation.Current;
            Check(expected == null ? theme == null : ThemeMatches(theme, expected),
                prefix + "GameScene selects " + (expected ?? "classic"));
            Check(ThemeManager.IsDark == (theme == null && ThemeManager.CurrentTheme == ThemeMode.Dark),
                prefix + "shows the saved palette only on a classic board");
            var manager = LevelManager.Instance;
            var data = manager.CurrentLevelData;
            var config = GameManager.Instance.Config;
            var grid = GridManager.Instance;
            var path = PathManager.Instance;
            Check(data.Level == level && data.IsValid && data.Map == config.GetMapForLevel(level) &&
                manager.ArrowsFired == 0 && data.ArrowPlacements.Count == ArrowSpawner.Instance.ActiveArrows.Count &&
                GameManager.Instance.CurrentState == GameState.Playing && GameManager.Instance.CurrentLives == config.MaxLives,
                prefix + "loads the original generated map, arrows, lives and Playing state");
            Check(grid.Width == data.Map.GridWidth && grid.Height == data.Map.GridHeight &&
                Mathf.Approximately(grid.PointSpacing, data.Map.PointSpacing),
                prefix + "retains the original grid dimensions and spacing");
            CheckRoute(grid, path, prefix);
            if (theme != null) CheckTrackAndGrid(theme, prefix);

            var hud = UnityEngine.Object.FindFirstObjectByType<GameHUD>();
            Check(hud != null && hud.TopPanelRect != null && hud.BottomPanelRect != null &&
                hud.TopPanelRect.gameObject.activeInHierarchy && hud.BottomPanelRect.gameObject.activeInHierarchy &&
                UnityEngine.Object.FindFirstObjectByType<PuzzleHUD>() == null,
                prefix + "has both native Defense HUD bars");
            var state = new SerializedObject(hud);
            var title = state.FindProperty("_levelText").objectReferenceValue as TMP_Text;
            Check(title != null && title.text.EndsWith(level.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal),
                prefix + "has the live level number in the original TMP title");
            return hud;
        }

        private static void CheckRoute(GridManager grid, PathManager path, string prefix)
        {
            const float tolerance = 0.0001f;
            float mapScale = DifficultyCalculator.GetMapScaleFactor(grid.Width, grid.Height);
            Vector2 min = grid.Origin - Vector2.one * ((0.5f + 0.6f * mapScale) * grid.PointSpacing);
            Vector2 max = -min;
            var expected = new[] { new Vector2(min.x, max.y), max, new Vector2(max.x, min.y), min, new Vector2(min.x, max.y) };
            bool themed = DefenseThemePresentation.Current != null;
            float sharpLength = 4f * (max.x + max.y);
            Check(path != null && (themed
                    ? path.Waypoints.Count > expected.Length && path.TotalPathLength < sharpLength
                        && path.TotalPathLength > sharpLength * .96f
                    : path.Waypoints.Count == expected.Length && Mathf.Abs(path.TotalPathLength - sharpLength) < tolerance) &&
                Vector2.Distance(path.SpawnPoint, expected[0]) < tolerance &&
                Vector2.Distance(path.FinishPoint, expected[0]) < tolerance,
                prefix + "uses the correct loop geometry and preserves spawn and finish points");
            if (themed) return;
            for (int i = 0; i < expected.Length; i++)
            {
                if (Vector2.Distance(path.Waypoints[i], expected[i]) >= tolerance)
                    throw new InvalidOperationException(prefix + "changed path waypoint " + i);
            }
        }

        private static Func<bool> NextFrames(int count)
        {
            int frame = Time.frameCount;
            return () => Time.frameCount >= frame + count;
        }

        private static IEnumerator CheckFirstLaunch()
        {
            Status = "Checking first-run Level 1 tutorial";
            var player = DataManager.Instance.PlayerData;
            bool completed = player.isTutorialCompleted;
            player.isTutorialCompleted = false;
            try
            {
                LevelManager.Instance.LoadLevel(1);
                yield return NextFrames(2);
                var tutorial = TutorialManager.Instance;
                Check(tutorial != null && tutorial.IsTutorialActive &&
                    DefenseThemePresentation.Current == null,
                    "Fresh player starts the original Level 1 tutorial on the classic board");
                var point = GridManager.Instance.GetPoint(tutorial.CurrentTargetGridPos);
                var target = point?.OccupyingArrow;
                Check(target != null && GridManager.Instance.IsPathClear(target.HeadPoint, target.HeadDirection),
                    "Level 1 tutorial retains its legal native target arrow");
            }
            finally
            {
                player.isTutorialCompleted = completed;
                if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive)
                    TutorialManager.Instance.EndTutorialSilently();
            }
        }
    }
}
