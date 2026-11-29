namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.IO;
    using System.Reflection;
    using ArrowSwarm.Core;
    using ArrowSwarm.Marketing.Editor;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>Runs the Color Shift catalog and Game View review without using live player services.</summary>
    [InitializeOnLoad]
    internal static class ColorShiftReviewLauncher
    {
        private const string Key = "ArrowSwarm.ColorShiftReview";
        private const string Evidence = "Captures/ColorShiftFlow/editor-verification.txt";
        private const string BootScene = "Assets/_Project/Scenes/BootScene.unity";
        private const BindingFlags ViewAccess = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static EditorWindow _view;
        private static PropertyInfo _size;
        private static bool _started;
        private static double _deadline;

        static ColorShiftReviewLauncher() => EditorApplication.playModeStateChanged += PlayModeChanged;

        [MenuItem("Arrow Swarm/Puzzles/Review 1000 Color Shift Levels")]
        private static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Key, false))
                throw new InvalidOperationException("The review needs an idle editor.");
            Directory.CreateDirectory(Path.GetDirectoryName(Evidence));
            File.WriteAllText(Evidence, ColorShiftCampaignAuthoring.Verify() + Environment.NewLine);
            MarketingCapture.Arm();
            try
            {
                var previous = EditorSceneManager.playModeStartScene;
                SessionState.SetString(Key + ".start", previous == null ? "" : AssetDatabase.GetAssetPath(previous));
                SelectGameView();
                SessionState.SetBool(Key, true);
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScene);
                EditorApplication.isPlaying = true;
            }
            catch { Restore(); throw; }
        }

        private static void PlayModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                _started = false;
                _deadline = EditorApplication.timeSinceStartup + 60;
                EditorApplication.update += Update;
            }
            else if (change == PlayModeStateChange.EnteredEditMode) Restore();
        }

        private static void Update()
        {
            try
            {
                if (!_started)
                {
                    if (EditorApplication.timeSinceStartup > _deadline)
                        throw new TimeoutException("Color Shift verification did not reach the menu.");
                    if (SceneManager.GetActiveScene().name != "MainMenuScene" || !GameManager.HasInstance) return;
                    SelectGameView(rememberSize: false);
                    ColorShiftUnityReview.Begin();
                    _started = true;
                    return;
                }
                string result = ColorShiftUnityReview.Status;
                if (result.StartsWith("PASS:", StringComparison.Ordinal) || result.StartsWith("FAIL:", StringComparison.Ordinal) ||
                    result.StartsWith("ABORT:", StringComparison.Ordinal))
                    Exit(result);
            }
            catch (Exception error) { Exit("FAIL: " + error); }
        }

        private static void Exit(string result)
        {
            EditorApplication.update -= Update;
            File.AppendAllText(Evidence, result + Environment.NewLine);
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }

        private static void Restore()
        {
            EditorApplication.update -= Update;
            MarketingCapture.Recover();
            string path = SessionState.GetString(Key + ".start", "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            GetView();
            int previous = SessionState.GetInt(Key + ".viewSize", -1);
            if (previous >= 0) _size.SetValue(_view, previous);
            SessionState.EraseInt(Key + ".viewSize");
            SessionState.SetBool(Key, false);
        }

        private static void GetView()
        {
            var type = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView", true);
            _view = EditorWindow.GetWindow(type);
            _size = type.GetProperty("selectedSizeIndex", ViewAccess);
        }

        private static void SelectGameView(bool rememberSize = true)
        {
            GetView();
            if (rememberSize) SessionState.SetInt(Key + ".viewSize", (int)_size.GetValue(_view));
            var sizesType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSizes", true);
            var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { GameViewSizeGroupType.Android });
            var labels = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
            int selected = Array.FindIndex(labels, label => label.Contains("1080x1920") || label.Contains("1080 x 1920"));
            if (selected < 0) throw new InvalidOperationException("Select a 1080×1920 Android Game View size.");
            _size.SetValue(_view, selected);
            _view.Focus();
        }
    }
}
