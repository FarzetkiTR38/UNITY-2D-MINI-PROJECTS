#if UNITY_EDITOR
namespace ArrowSwarm.Core.Editor
{
    using System;
    using ArrowSwarm.Data;
    using ArrowSwarm.Localization;
    using ArrowSwarm.Modes;
    using ArrowSwarm.Modes.Editor;
    using ArrowSwarm.Puzzle;
    using UnityEditor;
    using UnityEngine;

    /// <summary>Provides level, theme and gameplay controls in one inspector.</summary>
    [CustomEditor(typeof(MapSceneController))]
    public sealed class MapSceneControllerEditor : UnityEditor.Editor
    {
        private int _jumpLevel;
        private int _lastSelected;
        private GameModeId _lastMode;

        /// <summary>Repaints while the test's runtime state changes.</summary>
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        /// <summary>Draws campaign and level selection, and live test controls.</summary>
        public override void OnInspectorGUI()
        {
            var controller = (MapSceneController)target;
            if (controller == null) return;

            EditorGUILayout.LabelField("Map Test", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(controller.IsSwitchingMode))
            {
                if (MapSceneController.IsTestScene(controller.gameObject.scene))
                {
                    var mode = (GameModeId)EditorGUILayout.EnumPopup("Game Mode", controller.PreviewMode);
                    if (mode != controller.PreviewMode)
                    {
                        PuzzleEditorPreview.Clear();
                        Edit(controller, "Select test mode", () => controller.SelectPreviewMode(mode));
                    }
                }

                DrawLevel(controller);
                if (controller.IsDefensePreview) DrawDefense(controller);
                else MapPuzzlePreviewInspector.DrawDetails(controller);

                if (Application.isPlaying && MapSceneController.ActiveTest == controller) DrawGameplay(controller);
            }
            if (controller.IsSwitchingMode) EditorGUILayout.HelpBox("Loading gameplay…", MessageType.Info);
        }

        private void DrawLevel(MapSceneController controller)
        {
            int level = controller.SelectedLevel;
            int last = controller.LastSelectableLevel;
            if (_lastSelected != level || _lastMode != controller.PreviewMode)
            {
                _jumpLevel = _lastSelected = level;
                _lastMode = controller.PreviewMode;
            }

            string label = controller.IsDefensePreview ? $"Level {level}" : $"Level {level} / {last}";
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(level <= 1))
                    if (GUILayout.Button("Previous")) Edit(controller, "Previous test level", controller.PreviousMapLevel);
                using (new EditorGUI.DisabledScope(last < 1))
                    if (GUILayout.Button(Application.isPlaying ? "Restart" : "Play"))
                    {
                        if (Application.isPlaying) controller.RestartCurrentLevel();
                        else EditorApplication.isPlaying = true;
                    }
                using (new EditorGUI.DisabledScope(level >= last))
                    if (GUILayout.Button("Next")) Edit(controller, "Next test level", controller.NextMapLevel);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                _jumpLevel = EditorGUILayout.IntField("Jump to Level", _jumpLevel);
                using (new EditorGUI.DisabledScope(_jumpLevel < 1 || _jumpLevel > last))
                    if (GUILayout.Button("Go", GUILayout.Width(54)))
                        Edit(controller, "Jump to test level", () => controller.LoadLevel(_jumpLevel));
            }
        }

        private static void DrawDefense(MapSceneController controller)
        {
            var maps = new string[controller.MapCount];
            for (int i = 0; i < maps.Length; i++)
            {
                var map = controller.GetMap(i);
                maps[i] = map == null ? $"Map {i + 1}" : $"{map.MapName} · {map.GridWidth}×{map.GridHeight}";
            }
            if (maps.Length > 0)
            {
                int current = Mathf.Clamp(controller.ActiveMapIndex, 0, maps.Length - 1);
                int selected = EditorGUILayout.Popup("Defense Map", current, maps);
                if (selected != current)
                    Edit(controller, "Select Defense map", () => controller.SelectMap(selected));
            }

            if (MapSceneController.IsTestScene(controller.gameObject.scene)) DrawDefenseTheme(controller);

            bool tutorial = EditorGUILayout.Toggle("Tutorial", controller.EnableTutorialTest);
            if (tutorial != controller.EnableTutorialTest)
                Edit(controller, "Toggle test tutorial", tutorial ? controller.StartTutorialTest : controller.StopTutorialTest);
            if (!Application.isPlaying && GUILayout.Button("Frame Defense Map")) controller.FitCameraToPreview();
        }

        private static void DrawDefenseTheme(MapSceneController controller)
        {
            var catalog = MapTestDefenseTheme.Catalog;
            if (catalog == null || catalog.Count == 0) return;

            var themes = new string[catalog.Count + 1];
            themes[0] = "Follow level rotation";
            for (int i = 0; i < catalog.Count; i++)
                themes[i + 1] = catalog.GetTheme(i)?.DisplayName ?? $"Theme {i + 1}";
            int current = controller.DefenseThemeIndex >= 0 && controller.DefenseThemeIndex < catalog.Count
                ? controller.DefenseThemeIndex + 1 : 0;
            int theme = EditorGUILayout.Popup("Defense Theme", current, themes);
            if (theme != current)
                Edit(controller, "Select Defense theme", () => controller.SelectDefenseTheme(theme - 1));
        }

        private static void DrawGameplay(MapSceneController controller)
        {
            var game = GameManager.Instance;
            var data = DataManager.Instance;
            var puzzle = PuzzleSession.Active;
            var state = puzzle != null && puzzle.Won ? GameState.Win :
                puzzle != null && puzzle.Lost ? GameState.Lose : game.CurrentState;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Play Mode", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("State", state.ToString());
            var theme = (ThemeMode)EditorGUILayout.EnumPopup("UI Appearance", data.PlayerData.theme);
            if (theme != data.PlayerData.theme) data.SetTheme(theme);
            DrawLanguage();

            int hints = Mathf.Max(0, EditorGUILayout.DelayedIntField("Hint Count", data.PlayerData.tipCount));
            if (hints != data.PlayerData.tipCount) data.SetTipCount(hints);
            if (controller.IsDefensePreview)
            {
                int freezes = Mathf.Max(0, EditorGUILayout.DelayedIntField("Freeze Count", data.FreezeCount));
                if (freezes != data.FreezeCount) data.SetFreezeCount(freezes);
            }

            bool paused = state == GameState.Paused;
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!paused && state != GameState.Playing))
                    if (GUILayout.Button(paused ? "Resume" : "Pause"))
                    {
                        if (puzzle != null) puzzle.Pause(!paused);
                        else if (paused) game.ResumeGame();
                        else game.PauseGame();
                    }
                if (GUILayout.Button("Reset Camera")) controller.FitCameraToPreview();
            }

            if (controller.IsDefensePreview && state == GameState.Playing)
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Test Victory")) controller.TestDefenseWin();
                    if (GUILayout.Button("Test Defeat")) controller.TestDefenseLoss();
                }
        }

        private static void DrawLanguage()
        {
            var localization = LocalizationManager.Instance;
            var languages = localization.AvailableLanguages;
            if (languages == null || languages.Length == 0) return;
            var labels = new string[languages.Length];
            for (int i = 0; i < languages.Length; i++) labels[i] = languages[i].code;
            int current = localization.GetCurrentLanguageIndex();
            int selected = EditorGUILayout.Popup("Language", current, labels);
            if (selected != current) localization.SetLanguage(languages[selected].code);
        }

        private static void Edit(MapSceneController controller, string name, Action action)
        {
            if (!Application.isPlaying) Undo.RecordObject(controller, name);
            action();
            if (!Application.isPlaying) SceneView.RepaintAll();
        }
    }
}
#endif
