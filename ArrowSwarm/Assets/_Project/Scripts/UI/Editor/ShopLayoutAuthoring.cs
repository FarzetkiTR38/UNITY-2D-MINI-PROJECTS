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
    /// Rebuilds the main-menu Shop content (hero Starter Pack card, No Ads card, restore link, status line) from
    /// styles already in MainMenuScene: nav_tile cards and labels from the home buttons, price pills from PLAY.
    /// Re-runnable; only ShopPanel/.../ShopContainer children are replaced.
    /// </summary>
    public static class ShopLayoutAuthoring
    {
        private const string Kit = "Assets/_Project/Art/Sprites/SharedUI/shared_ui_kit.png";
        private const string Atlas = "Assets/_Project/Art/Sprites/SharedUI/shop_badge_atlas.png";
        private const string BulbArt = "Assets/_Project/Art/_FarzetkiArts/ArrowSwarm_Sprites (17).png";
        private const string FreezeArt = "Assets/_Project/Art/_FarzetkiArts/ArrowSwarm_Sprites (16).png";
        private const string AdArt = "Assets/_Project/Art/_FarzetkiArts/PanelObjects/ChatGPT Image 7 Eyl 2026 01_46_02 (7).png";

        [MenuItem("Arrow Swarm/UI/Rebuild Shop Layout")]
        public static void Rebuild()
        {
            var canvas = GameObject.Find("Canvas_MainMenu");
            if (canvas == null) { Debug.LogError("Open MainMenuScene first."); return; }
            var panel = canvas.transform.Find("ShopPanel");
            var board = panel.Find("SafeAreaFit/BoardFrame") as RectTransform;
            var container = board.Find("ShopContainer");
            var art = canvas.transform.Find("ReferenceMainMenu/MenuArt");
            var cardStyle = art.Find("LevelsButton");
            var textStyle = art.Find("LevelsButton/Label").GetComponent<TextMeshProUGUI>();
            var pillStyle = art.Find("PlayButton");
            var pillText = art.Find("PlayButton/Label").GetComponent<TextMeshProUGUI>();

            for (int i = container.childCount - 1; i >= 0; i--) Object.DestroyImmediate(container.GetChild(i).gameObject);

            // Hero card: Starter Pack.
            var starter = Card("Card_Starter", container, new Vector2(0f, 205f), new Vector2(910f, 520f), cardStyle);
            var ribbon = Rect("BestValueRibbon", starter, new Vector2(0f, 258f), new Vector2(340f, 68f));
            var ribbonImage = ribbon.gameObject.AddComponent<Image>();
            ribbonImage.sprite = Sprite(Atlas, "badge_pill"); ribbonImage.type = Image.Type.Sliced;
            ribbonImage.color = new Color(0.96f, 0.27f, 0.34f); ribbonImage.raycastTarget = false;
            var ribbonLabel = Label("Label", ribbon, pillText, "shop_best_value", "BEST VALUE", Vector2.zero, new Vector2(300f, 54f), 34f, false);
            ribbonLabel.fontSizeMin = 20f;
            Label("Title", starter, textStyle, "shop_starter", "STARTER PACK", new Vector2(0f, 165f), new Vector2(840f, 84f), 56f, true);

            Item(starter, new Vector2(-280f, 18f), Sprite(BulbArt, "ArrowSwarm_Sprites (17)_0"), null, textStyle, ShopCountLabel.Item.Tips);
            Plus(starter, new Vector2(-140f, 30f), textStyle);
            Item(starter, new Vector2(0f, 18f), Sprite(FreezeArt, "ArrowSwarm_Sprites (16)_0"), null, textStyle, ShopCountLabel.Item.Freezes);
            Plus(starter, new Vector2(140f, 30f), textStyle);
            NoAdsItem(starter, new Vector2(280f, 18f), textStyle);

            var starterBuy = PricePill(starter, new Vector2(0f, -178f), new Vector2(540f, 124f), pillStyle, pillText, true);
            Wire(starter, ShopProductRow.ProductKind.StarterPack, starterBuy);

            // No Ads card.
            var noAds = Card("Card_NoAds", container, new Vector2(0f, -245f), new Vector2(910f, 300f), cardStyle);
            NoAdsBubble(noAds, new Vector2(-330f, 0f), 170f);
            var title = Label("Title", noAds, textStyle, "shop_remove_ads", "NO ADS", new Vector2(-55f, 46f), new Vector2(330f, 74f), 50f, true);
            title.alignment = TextAlignmentOptions.Left;
            var desc = Label("Desc", noAds, textStyle, "shop_remove_ads_desc", "No ads between levels", new Vector2(-55f, -36f), new Vector2(330f, 80f), 30f, true);
            desc.alignment = TextAlignmentOptions.TopLeft; desc.textWrappingMode = TextWrappingModes.Normal; desc.fontSizeMin = 20f;
            var noAdsBuy = PricePill(noAds, new Vector2(272f, 0f), new Vector2(290f, 116f), pillStyle, pillText, false);
            Wire(noAds, ShopProductRow.ProductKind.RemoveAds, noAdsBuy);

            // Restore as a quiet text link, and the status line.
            var restore = Rect("RestoreLink", container, new Vector2(0f, -470f), new Vector2(720f, 70f));
            var hit = restore.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
            var restoreButton = restore.gameObject.AddComponent<Button>(); restoreButton.targetGraphic = hit; restoreButton.transition = Selectable.Transition.None;
            var restoreLabel = Label("Label", restore, textStyle, "shop_restore", "RESTORE PURCHASES", Vector2.zero, new Vector2(700f, 60f), 32f, true);
            restoreLabel.fontStyle = FontStyles.Underline;
            var status = Label("StatusText", container, textStyle, null, string.Empty, new Vector2(0f, -540f), new Vector2(860f, 70f), 30f, true);

            var shop = panel.GetComponent<ShopUI>();
            var so = new SerializedObject(shop);
            so.FindProperty("_restoreButton").objectReferenceValue = restoreButton;
            so.FindProperty("_statusText").objectReferenceValue = status;
            so.FindProperty("_dialogBox").objectReferenceValue = board;
            so.FindProperty("_canvasGroup").objectReferenceValue = panel.GetComponent<CanvasGroup>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var supporters = canvas.transform.Find("SupportersPanel");
            if (supporters != null && supporters.TryGetComponent<SupportersUI>(out var supportersUi))
            {
                var sso = new SerializedObject(supportersUi);
                sso.FindProperty("_dialogBox").objectReferenceValue = supporters.Find("SafeAreaFit/BoardFrame");
                sso.FindProperty("_canvasGroup").objectReferenceValue = supporters.GetComponent<CanvasGroup>();
                sso.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
            Debug.Log("[ArrowSwarm] Shop layout rebuilt.");
        }

        private static void Item(RectTransform card, Vector2 pos, Sprite icon, string key, TextMeshProUGUI style, ShopCountLabel.Item count)
        {
            var root = Rect(count == ShopCountLabel.Item.Tips ? "Item_Tips" : "Item_Freezes", card, pos, new Vector2(200f, 200f));
            var image = Rect("Icon", root, new Vector2(0f, 26f), new Vector2(128f, 128f)).gameObject.AddComponent<Image>();
            image.sprite = icon; image.preserveAspect = true; image.raycastTarget = false;
            var label = Label("Count", root, style, key, "×5", new Vector2(0f, -66f), new Vector2(190f, 60f), 46f, true);
            label.gameObject.AddComponent<ShopCountLabel>();
            var so = new SerializedObject(label.GetComponent<ShopCountLabel>());
            so.FindProperty("_item").enumValueIndex = (int)count; so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void NoAdsItem(RectTransform card, Vector2 pos, TextMeshProUGUI style)
        {
            var root = Rect("Item_NoAds", card, pos, new Vector2(200f, 200f));
            NoAdsBubble(root, new Vector2(0f, 26f), 128f);
            var label = Label("Label", root, style, "badge_noads", "NO ADS", new Vector2(0f, -66f), new Vector2(200f, 60f), 34f, true);
            label.fontSizeMin = 18f;
        }

        private static void NoAdsBubble(RectTransform parent, Vector2 pos, float size)
        {
            var bubble = Rect("NoAdsIcon", parent, pos, new Vector2(size, size));
            var b = bubble.gameObject.AddComponent<Image>(); b.sprite = Sprite(Kit, "profile_tile"); b.preserveAspect = true; b.raycastTarget = false;
            var ad = Rect("Ad", bubble, new Vector2(0f, 1f), new Vector2(size * 0.48f, size * 0.58f)).gameObject.AddComponent<Image>();
            ad.sprite = Sprite(AdArt, "ChatGPT Image 7 Eyl 2026 01_46_02 (7)_0"); ad.preserveAspect = true; ad.raycastTarget = false;
            var no = Rect("NoSign", bubble, new Vector2(0f, 1f), new Vector2(size * 0.72f, size * 0.72f)).gameObject.AddComponent<Image>();
            no.sprite = Sprite(Atlas, "badge_no_sign"); no.preserveAspect = true; no.raycastTarget = false;
        }

        private static void Plus(RectTransform card, Vector2 pos, TextMeshProUGUI style)
            => Label("Plus", card, style, null, "+", pos, new Vector2(70f, 80f), 64f, true);

        private static RectTransform Card(string name, Transform parent, Vector2 pos, Vector2 size, Transform style)
        {
            var card = Rect(name, parent, pos, size);
            Copy(style.GetComponent<Image>(), card);
            foreach (var c in style.GetComponents<Component>())
                if (c is ThemedUIElement || c is UIThemeCoordinates) Copy(c, card);
            var image = card.GetComponent<Image>(); image.type = Image.Type.Sliced; image.raycastTarget = true;
            card.gameObject.AddComponent<ShopProductRow>();
            return card;
        }

        private static Button PricePill(RectTransform card, Vector2 pos, Vector2 size, Transform style, TextMeshProUGUI textStyle, bool breathe)
        {
            var pill = Rect("BuyButton", card, pos, size);
            Copy(style.GetComponent<Image>(), pill);
            var image = pill.GetComponent<Image>(); image.type = Image.Type.Sliced; image.raycastTarget = true;
            image.pixelsPerUnitMultiplier = image.sprite != null ? image.sprite.rect.height / size.y : 1f;
            var feedback = style.GetComponent<UIButtonFeedback>();
            if (feedback != null)
            {
                Copy(feedback, pill);
                var fso = new SerializedObject(pill.GetComponent<UIButtonFeedback>());
                fso.FindProperty("_targetTransform").objectReferenceValue = pill;
                fso.FindProperty("_enableIdleBreath").boolValue = breathe;
                fso.ApplyModifiedPropertiesWithoutUndo();
            }
            var button = pill.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.transition = Selectable.Transition.None;
            var label = Label("PriceText", pill, textStyle, null, "…", new Vector2(0f, 2f), new Vector2(size.x - 60f, size.y - 26f), size.y * 0.46f, false);
            label.fontSizeMin = 24f;
            return button;
        }

        private static void Wire(RectTransform card, ShopProductRow.ProductKind kind, Button buy)
        {
            var so = new SerializedObject(card.GetComponent<ShopProductRow>());
            so.FindProperty("_product").enumValueIndex = (int)kind;
            so.FindProperty("_buyButton").objectReferenceValue = buy;
            so.FindProperty("_priceText").objectReferenceValue = buy.transform.Find("PriceText").GetComponent<TextMeshProUGUI>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI Label(string name, Transform parent, TextMeshProUGUI style, string key, string text,
            Vector2 pos, Vector2 size, float fontSize, bool themed)
        {
            var rt = Rect(name, parent, pos, size);
            Copy(style, rt);
            if (themed)
                foreach (var c in style.GetComponents<ThemedUIElement>()) Copy(c, rt);
            var tmp = rt.GetComponent<TextMeshProUGUI>();
            tmp.text = text; tmp.alignment = TextAlignmentOptions.Center; tmp.raycastTarget = false;
            tmp.enableAutoSizing = true; tmp.fontSizeMax = fontSize; tmp.fontSizeMin = Mathf.Min(fontSize, 22f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap; tmp.overflowMode = TextOverflowModes.Overflow;
            if (!string.IsNullOrEmpty(key))
            {
                var loc = rt.gameObject.AddComponent<LocalizedText>();
                var so = new SerializedObject(loc); so.FindProperty("_localizationKey").stringValue = key; so.ApplyModifiedPropertiesWithoutUndo();
            }
            return tmp;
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
