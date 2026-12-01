namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.IO;
    using System.Linq;
    using ArrowSwarm.Core;
    using ArrowSwarm.UI;
    using Newtonsoft.Json.Linq;
    using TMPro;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
    using GameCamera = UnityEngine.Camera;

    /// <summary>Authors the gallery theme cycle and its references in the production Defense scene.</summary>
    public static class DefenseThemeAuthoring
    {
        private const string CatalogPath = "Assets/_Project/ScriptableObjects/DefenseThemeCatalog.asset";
        private const string ScenePath = "Assets/_Project/Scenes/GameScene.unity";
        private const string PaletteShader = "ArrowSwarm/UI/DefenseHudPalette";
        private const string BackdropName = "Defense Theme Backdrop";
        private const int LevelsPerTheme = 5;

        /// <summary>Updates the catalog and the existing Defense scene using the imported gallery sources.</summary>
        [MenuItem("Arrow Swarm/Defense/Apply gallery theme catalog")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before authoring Defense theme references.");

            var original = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var activeScene = scene;
            try
            {
                if (scene.isDirty) throw new InvalidOperationException("Defense scene has unsaved work.");
                var camera = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<GameCamera>(true))
                    .Single(item => item.CompareTag("MainCamera"));
                var hud = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<GameHUD>(true)).Single().transform;
                var top = hud.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "TopBar");
                var bottom = hud.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "BottomBar");
                var frames = new[] { Required<Image>(top, "Bg"), Required<Image>(bottom, "Bg") };
                var labels = new[] { Required<TMP_Text>(top, "LevelText"), Required<TMP_Text>(bottom, "ArrowText") };
                var pause = Required<Image>(top, "PauseButton");
                var shader = Shader.Find(PaletteShader);
                if (shader == null || !shader.isSupported)
                    throw new InvalidOperationException($"Defense HUD palette shader '{PaletteShader}' is unavailable.");

                var catalog = WriteCatalog(DefenseThemeArtImport.ReadManifest());
                var presentation = camera.GetComponent<DefenseThemePresentation>();
                if (presentation == null) presentation = camera.gameObject.AddComponent<DefenseThemePresentation>();
                var bindings = new SerializedObject(presentation);
                Ref(bindings, "_catalog", catalog);
                Ref(bindings, "_camera", camera);
                Ref(bindings, "_backdrop", EnsureBackdrop(camera));
                Refs(bindings.FindProperty("_hudFrames"), frames);
                Refs(bindings.FindProperty("_hudLabels"), labels);
                Ref(bindings, "_pauseFace", pause);
                Ref(bindings, "_hudPaletteShader", shader);
                bindings.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(activeScene);
                if (!EditorSceneManager.SaveScene(activeScene))
                    throw new IOException("Could not save the Defense scene.");
                Debug.Log("[ArrowSwarm] Authored the gallery theme cycle and native Defense scene bindings.");
            }
            finally
            {
                if (opened && !activeScene.isDirty) EditorSceneManager.CloseScene(activeScene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
        }

        private static DefenseThemeCatalog WriteCatalog(JArray entries)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DefenseThemeCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<DefenseThemeCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            var asset = new SerializedObject(catalog);
            asset.FindProperty("_levelsPerTheme").intValue = LevelsPerTheme;
            var previous = Enumerable.Range(0, catalog.Count).Select(catalog.GetTheme)
                .Where(theme => theme != null && !string.IsNullOrEmpty(theme.Id)).ToDictionary(theme => theme.Id);
            var themes = asset.FindProperty("_themes");
            themes.arraySize = entries.Count;
            for (int i = 0; i < entries.Count; i++)
            {
                var item = themes.GetArrayElementAtIndex(i);
                previous.TryGetValue((string)entries[i]["id"], out var authored);
                item.FindPropertyRelative("_portalInterior").rectValue = authored != null ? authored.PortalInterior : default;
                item.FindPropertyRelative("_portalInteriorColor").colorValue = authored != null ? authored.PortalInteriorColor : default;
                item.FindPropertyRelative("_rimSoftening").floatValue = authored != null ? authored.RimSoftening : 0f;
                WriteTheme(item, entries[i]);
            }
            asset.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(catalog);
            return catalog;
        }

        private static void WriteTheme(SerializedProperty theme, JToken source)
        {
            string id = (string)source["id"];
            var terrain = AssetDatabase.LoadAssetAtPath<Sprite>((string)source["terrainPath"]);
            if (terrain == null) throw new InvalidDataException($"Missing terrain sprite for {id}.");
            var actors = AssetDatabase.LoadAllAssetsAtPath((string)source["actorsPath"])
                .OfType<Sprite>().ToDictionary(sprite => sprite.name);
            var walk = actors.Values.Where(sprite => sprite.name.StartsWith("walk_", StringComparison.Ordinal))
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
            if (walk.Length != ((JArray)source["walk"]).Count)
                throw new InvalidDataException($"Incomplete walk cycle for {id}.");
            theme.FindPropertyRelative("_id").stringValue = id;
            theme.FindPropertyRelative("_displayName").stringValue = (string)source["trName"];
            theme.FindPropertyRelative("_terrain").objectReferenceValue = terrain;
            theme.FindPropertyRelative("_portal").objectReferenceValue = actors["portal"];
            theme.FindPropertyRelative("_idle").objectReferenceValue = actors["idle"];
            Refs(theme.FindPropertyRelative("_walkFrames"), walk);
            Number(theme, "_walkPeriod", source["period"]);
            Number(theme, "_enemySize", source["enemySize"]);
            Number(theme, "_walkScale", source["walkScale"]);
            theme.FindPropertyRelative("_walkVisibleRadius").floatValue = DefenseSpriteOutline.MaxVisibleRadius(walk);
            Palette(theme, "_ground", source["ground"][1]);
            Palette(theme, "_road", source["road"][0]);
            Palette(theme, "_roadEdge", source["road"][1]);
            Palette(theme, "_roadHighlight", source["road"][2]);
            Palette(theme, "_gridTop", source["grid"][0]);
            Palette(theme, "_gridBottom", source["grid"][1]);
            Palette(theme, "_rim", source["rim"]);
            Palette(theme, "_ink", source["ink"], BrightenHudText);
            Palette(theme, "_hpColor", source["health"], SoftenHighHealth);
        }

        private static SpriteRenderer EnsureBackdrop(GameCamera camera)
        {
            var existing = camera.transform.Find(BackdropName);
            if (existing != null) return existing.GetComponent<SpriteRenderer>();
            var backdrop = new GameObject(BackdropName, typeof(SpriteRenderer));
            backdrop.transform.SetParent(camera.transform, false);
            backdrop.transform.localPosition = Vector3.forward * 10f;
            var renderer = backdrop.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = -300;
            renderer.enabled = false;
            return renderer;
        }

        private static T Required<T>(Transform parent, string name) where T : Component
        {
            var item = parent.Find(name);
            if (item == null || !item.TryGetComponent<T>(out var value))
                throw new InvalidDataException($"Missing {typeof(T).Name} on '{parent.name}/{name}'.");
            return value;
        }

        private static void Ref(SerializedObject asset, string field, UnityEngine.Object value) =>
            asset.FindProperty(field).objectReferenceValue = value;

        private static void Refs(SerializedProperty target, UnityEngine.Object[] values)
        {
            target.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) target.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void Number(SerializedProperty theme, string field, JToken value) =>
            theme.FindPropertyRelative(field).floatValue = (float)value;

        private static void Palette(SerializedProperty theme, string field, JToken value, Func<Color, Color> adjust = null)
        {
            if (!ColorUtility.TryParseHtmlString((string)value, out var color))
                throw new InvalidDataException($"Invalid source color '{value}' for {field}.");
            theme.FindPropertyRelative(field).colorValue = adjust != null ? adjust(color) : color;
        }

        private static Color BrightenHudText(Color ink)
        {
            Color.RGBToHSV(ink, out float hue, out float saturation, out float value);
            return Color.HSVToRGB(hue, saturation, Mathf.Min(value + 0.14f, 0.65f));
        }

        private static Color SoftenHighHealth(Color health)
        {
            Color.RGBToHSV(health, out float hue, out float saturation, out _);
            return Color.HSVToRGB(hue, Mathf.Clamp(saturation * 0.55f, 0.14f, 0.28f), 0.98f);
        }
    }
}
