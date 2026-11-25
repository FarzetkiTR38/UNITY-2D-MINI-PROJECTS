namespace ArrowSwarm.UI.Editor
{
    using ArrowSwarm.Localization;
    using TMPro;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEditorInternal;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Rebuilds the bottom of Settings as icon tiles (Shop, Supporters, Policies, and Ad Consent where the law
    /// requires it) in the home nav-tile style. Re-runnable; replaces SettingRow_Extras / SettingRow_Links.
    /// </summary>
    public static class SettingsLinksAuthoring
    {
        private const string Kit = "Assets/_Project/Art/Sprites/SharedUI/shared_ui_kit.png";
        private const string Atlas = "Assets/_Project/Art/Sprites/SharedUI/shop_badge_atlas.png";
        private const string Symbols = "Assets/_Project/Art/Sprites/SharedUI/phase04_symbols.png";
        private const string Star = "Assets/_Project/Art/Sprites/SharedUI/star_gold.png";

        [MenuItem("Arrow Swarm/UI/Rebuild Settings Links")]
        public static void Rebuild()
        {
            var canvas = GameObject.Find("Canvas_MainMenu");
            if (canvas == null) { Debug.LogError("Open MainMenuScene first."); return; }
            var container = canvas.transform.Find("SettingsPanel/SafeAreaFit/BoardFrame/SettingsContainer");
            var art = canvas.transform.Find("ReferenceMainMenu/MenuArt");
            var tileStyle = art.Find("LevelsButton");
            var labelStyle = art.Find("LevelsButton/Label").GetComponent<TextMeshProUGUI>();
            var shopPanel = canvas.transform.Find("ShopPanel").gameObject;
            var supportersPanel = canvas.transform.Find("SupportersPanel").gameObject;

            foreach (var old in new[] { "SettingRow_Extras", "SettingRow_Links" })
            {
                var t = container.Find(old);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            var row = Rect("SettingRow_Links", container, new Vector2(0f, -512f), new Vector2(910f, 196f));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 22f; layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = true;

            var shop = Tile(row, "ShopTile", tileStyle, labelStyle, "settings_shop", "SHOP");
            var bubble = Icon(shop, Sprite(Atlas, "badge_bubble_gold"), new Vector2(0f, 30f), 100f);
            Icon(bubble, Sprite(Kit, "icon_bulb"), new Vector2(-2f, 2f), 62f);
            Link(shop.gameObject.AddComponent<PanelLinkButton>(), shopPanel);

            var supporters = Tile(row, "SupportersTile", tileStyle, labelStyle, "settings_supporters", "SUPPORTERS");
            Icon(supporters, Sprite(Star, "star_gold"), new Vector2(0f, 30f), 100f);
            Link(supporters.gameObject.AddComponent<PanelLinkButton>(), supportersPanel);

            var policies = Tile(row, "PoliciesTile", tileStyle, labelStyle, "settings_policies", "POLICIES");
            Icon(policies, Sprite(Symbols, "lock"), new Vector2(0f, 30f), 104f);
            policies.gameObject.AddComponent<PolicyLinkButton>();

            // Google's privacy options form: shown only where consent rules require it (PrivacyOptionsButton hides it).
            var consent = Tile(row, "AdConsentTile", tileStyle, labelStyle, "settings_ad_consent", "AD CONSENT");
            Icon(consent, Sprite(Symbols, "shield"), new Vector2(0f, 30f), 104f);
            consent.gameObject.AddComponent<PrivacyOptionsButton>();

            EditorSceneManager.MarkSceneDirty(container.gameObject.scene);
            Debug.Log("[ArrowSwarm] Settings links rebuilt.");
        }

        private static RectTransform Tile(RectTransform row, string name, Transform style, TextMeshProUGUI labelStyle, string key, string fallback)
        {
            var tile = Rect(name, row, Vector2.zero, new Vector2(280f, 196f));
            foreach (var c in style.GetComponents<Component>())
                if (c is Image || c is ThemedUIElement || c is UIThemeCoordinates || c is UIButtonFeedback) Copy(c, tile);
            var image = tile.GetComponent<Image>(); image.type = Image.Type.Sliced; image.raycastTarget = true;
            var feedback = tile.GetComponent<UIButtonFeedback>();
            if (feedback != null)
            {
                var so = new SerializedObject(feedback); so.FindProperty("_targetTransform").objectReferenceValue = tile; so.ApplyModifiedPropertiesWithoutUndo();
            }
            var button = tile.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.transition = Selectable.Transition.None;
            var element = tile.gameObject.AddComponent<LayoutElement>(); element.minWidth = 196f; element.preferredWidth = 280f;

            var label = Rect("Label", tile, new Vector2(0f, -58f), new Vector2(250f, 56f));
            Copy(labelStyle, label);
            foreach (var c in labelStyle.GetComponents<ThemedUIElement>()) Copy(c, label);
            var tmp = label.GetComponent<TextMeshProUGUI>();
            tmp.text = fallback; tmp.alignment = TextAlignmentOptions.Center; tmp.raycastTarget = false;
            tmp.enableAutoSizing = true; tmp.fontSizeMax = 34f; tmp.fontSizeMin = 16f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap; tmp.overflowMode = TextOverflowModes.Overflow;
            label.anchorMin = new Vector2(0f, 0.5f); label.anchorMax = new Vector2(1f, 0.5f); label.sizeDelta = new Vector2(-52f, 56f);
            var loc = label.gameObject.AddComponent<LocalizedText>();
            var lso = new SerializedObject(loc); lso.FindProperty("_localizationKey").stringValue = key; lso.ApplyModifiedPropertiesWithoutUndo();
            return tile;
        }

        private static RectTransform Icon(RectTransform parent, Sprite sprite, Vector2 pos, float size)
        {
            var rt = Rect("Icon", parent, pos, new Vector2(size, size));
            var image = rt.gameObject.AddComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            return rt;
        }

        private static void Link(PanelLinkButton link, GameObject target)
        {
            var so = new SerializedObject(link); so.FindProperty("_targetPanel").objectReferenceValue = target; so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private static void Copy(Component source, Component target)
        {
            ComponentUtility.CopyComponent(source);
            ComponentUtility.PasteComponentAsNew(target.gameObject);
        }

        private static Sprite Sprite(string path, string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite && sprite.name == name) return sprite;
            Debug.LogWarning("[ArrowSwarm] Sprite not found: " + path + " / " + name);
            return null;
        }
    }
}
