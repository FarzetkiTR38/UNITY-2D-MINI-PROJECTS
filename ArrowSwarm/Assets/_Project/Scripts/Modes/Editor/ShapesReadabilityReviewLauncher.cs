namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.IO;
    using System.Reflection;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using ArrowSwarm.Marketing.Editor;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>Runs the isolated Shapes Game View review beside the approved proposal.</summary>
    [InitializeOnLoad]
    internal static class ShapesReadabilityReviewLauncher
    {
        private const string Key = "ArrowSwarm.ShapesReadabilityReview";
        private const string Folder = "Captures/ShapesReadability";
        private const string Evidence = Folder + "/editor-verification.txt";
        private const string Boot = "Assets/_Project/Scenes/BootScene.unity";
        private const BindingFlags ViewAccess = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static bool _started;
        private static double _bootDeadline;

        static ShapesReadabilityReviewLauncher() => EditorApplication.playModeStateChanged += PlayModeChanged;

        [MenuItem("Arrow Swarm/Puzzles/Review Shapes Silhouettes in Game View")]
        private static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Key, false))
                throw new InvalidOperationException("The Shapes review needs an idle editor.");
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Evidence, ShapesRevision3Verification.VerifyExpansionCatalog(Folder) + Environment.NewLine);
            File.WriteAllText(Folder + "/runtime-catalog-sha256.txt",
                ShapesRevision3Verification.ExpansionPackageHash() + Environment.NewLine);
            MarketingCapture.Arm();
            var start = EditorSceneManager.playModeStartScene;
            SessionState.SetString(Key + ".start", start == null ? "" : AssetDatabase.GetAssetPath(start));
            SessionState.SetBool(Key, true);
            try
            {
                SelectGameView(remember: true);
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Boot);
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
                _bootDeadline = EditorApplication.timeSinceStartup + 60;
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
                    string scene = SceneManager.GetActiveScene().name;
                    if (EditorApplication.timeSinceStartup > _bootDeadline)
                        throw new TimeoutException($"Shapes verification is still at {scene}, {Screen.width}x{Screen.height}.");
                    if (scene == "BootScene" || !DataManager.HasInstance || !GameManager.HasInstance ||
                        GameManager.Instance.CurrentState == GameState.Loading) return;
                    SelectGameView(remember: false);
                    if (Screen.width != 1080 || Screen.height != 1920) return;
                    ShapesRevision3Verification.BeginExpansion(evidence: Folder, verifyBothThemes: true);
                    _started = true;
                }
                string result = ShapesRevision3Verification.Status;
                if (result.StartsWith("PASS:", StringComparison.Ordinal) || result.StartsWith("FAIL:", StringComparison.Ordinal) ||
                    result.StartsWith("ABORT:", StringComparison.Ordinal)) Exit(result);
            }
            catch (Exception error) { Exit("FAIL: " + error); }
        }

        private static void Exit(string result)
        {
            EditorApplication.update -= Update;
            File.AppendAllText(Evidence, result + Environment.NewLine);
            EditorApplication.isPlaying = false;
        }

        private static void Restore()
        {
            EditorApplication.update -= Update;
            try { MarketingCapture.Recover(); }
            finally
            {
                string path = SessionState.GetString(Key + ".start", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                int previousSize = SessionState.GetInt(Key + ".viewSize", -1);
                if (previousSize >= 0)
                {
                    var view = GameView(out var size);
                    size.SetValue(view, previousSize);
                }
                SessionState.EraseInt(Key + ".viewSize");
                SessionState.SetBool(Key, false);
            }
        }

        private static EditorWindow GameView(out PropertyInfo size)
        {
            var type = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView", true);
            size = type.GetProperty("selectedSizeIndex", ViewAccess);
            return EditorWindow.GetWindow(type);
        }

        private static void SelectGameView(bool remember)
        {
            var view = GameView(out var size);
            if (remember) SessionState.SetInt(Key + ".viewSize", (int)size.GetValue(view));
            var sizesType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSizes", true);
            var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { GameViewSizeGroupType.Android });
            var labels = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
            int selected = Array.FindIndex(labels, label => label.Contains("1080x1920") || label.Contains("1080 x 1920"));
            if (selected < 0) throw new InvalidOperationException("Select a 1080×1920 Android Game View size.");
            if ((int)size.GetValue(view) != selected) size.SetValue(view, selected);
            view.Focus();
        }
    }
}
