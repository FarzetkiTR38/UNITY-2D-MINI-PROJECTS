namespace ArrowSwarm.Core.Editor
{
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine.SceneManagement;

    /// <summary>
    /// Editor-only: pressing Play in a game scene (GameScene, MainMenuScene) starts from BootScene, exactly like a
    /// device, so managers never race a half-initialized board. After Play the editor returns to the open scene.
    /// Test and preview scenes outside the build list (e.g. MapTestScene) still start directly.
    /// Toggle with ArrowSwarm > Play From BootScene.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromBootScene
    {
        private const string MenuPath = "ArrowSwarm/Play From BootScene";
        private const string PrefKey = "ArrowSwarm.PlayFromBootScene";
        private const string BootScenePath = "Assets/_Project/Scenes/BootScene.unity";

        static PlayFromBootScene()
        {
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
            EditorApplication.delayCall += () => Menu.SetChecked(MenuPath, Enabled);
        }

        /// <summary>Whether Play redirects game scenes to BootScene (on by default, stored per machine).</summary>
        public static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set { EditorPrefs.SetBool(PrefKey, value); Menu.SetChecked(MenuPath, value); }
        }

        [MenuItem(MenuPath, priority = 0)]
        private static void Toggle() => Enabled = !Enabled;

        private static void HandlePlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode) MapSceneController.SetEditorTestLaunch(false);
            if (change != PlayModeStateChange.ExitingEditMode) return;
            var active = SceneManager.GetActiveScene();
            MapSceneController.SetEditorTestLaunch(MapSceneController.IsTestScene(active));
            EditorSceneManager.playModeStartScene = ShouldRedirect(active)
                ? AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScenePath) : null;
        }

        /// <summary>Redirects only scenes listed in the build settings, so standalone test scenes keep working.</summary>
        public static bool ShouldRedirect(Scene active)
        {
            if (!Enabled || !active.IsValid() || active.path == BootScenePath ||
                MapSceneController.IsTestScene(active)) return false;
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled && scene.path == active.path) return true;
            return false;
        }
    }
}
