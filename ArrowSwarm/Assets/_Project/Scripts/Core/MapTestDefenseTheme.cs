#if UNITY_EDITOR
namespace ArrowSwarm.Core
{
    using System.Linq;
    using ArrowSwarm.UI;
    using TMPro;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
    using GameCamera = UnityEngine.Camera;

    /// <summary>Connects the authored Defense appearance to the editable MapTest scene for this play session.</summary>
    public static class MapTestDefenseTheme
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Core/MapTestDefenseTheme.prefab";

        /// <summary>Returns the catalog referenced by the test presentation prefab.</summary>
        public static DefenseThemeCatalog Catalog => LoadPresentation()?.Catalog;

        /// <summary>Creates the presentation under the scene camera and connects the scene's real HUD.</summary>
        public static DefenseThemePresentation Bind(Scene scene)
        {
            if (!Application.isPlaying || !scene.isLoaded) return null;

            var roots = scene.GetRootGameObjects();
            var camera = roots.SelectMany(root => root.GetComponentsInChildren<GameCamera>(true))
                .FirstOrDefault(item => item.CompareTag("MainCamera"));
            if (camera == null)
            {
                Debug.LogError("[ArrowSwarm] MapTestScene is missing its main camera for Defense themes.");
                return null;
            }

            var presentation = camera.GetComponentInChildren<DefenseThemePresentation>(true);
            if (presentation != null) return presentation;

            var prefab = LoadPresentation();
            if (prefab == null || prefab.Catalog == null)
            {
                Debug.LogError("[ArrowSwarm] MapTestScene is missing its Defense theme prefab or catalog.");
                return null;
            }

            var hud = roots.SelectMany(root => root.GetComponentsInChildren<GameHUD>(true)).FirstOrDefault();
            var bars = hud != null ? hud.GetComponentsInChildren<RectTransform>(true) : null;
            var top = bars?.FirstOrDefault(rect => rect.name == "TopBar");
            var bottom = bars?.FirstOrDefault(rect => rect.name == "BottomBar");
            var frames = new[] { Child<Image>(top, "Bg"), Child<Image>(bottom, "Bg") };
            var labels = new[] { Child<TMP_Text>(top, "LevelText"), Child<TMP_Text>(bottom, "ArrowText") };

            presentation = Object.Instantiate(prefab, camera.transform, false);
            presentation.BindPreviewHud(camera, frames, Child<Image>(top, "PauseButton"), labels);
            presentation.gameObject.SetActive(true);
            return presentation;
        }

        private static DefenseThemePresentation LoadPresentation() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)?.GetComponent<DefenseThemePresentation>();

        private static T Child<T>(Transform parent, string name) where T : Component =>
            parent?.Find(name)?.GetComponent<T>();
    }
}
#endif
