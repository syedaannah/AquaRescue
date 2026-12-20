using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// One-click editor builder: creates the 4 UpgradeData assets, ShopManager.prefab,
// ShopItemUI.prefab, ShopPanel.prefab, adds a Shop button to MainMenuPanel, and saves the scene.
public static class ShopAndUpgradesSetup
{
    const string ConfigFolder = "Assets/Config";
    const string UpgradesFolder = "Assets/Config/Upgrades";
    const string PrefabsFolder = "Assets/Prefabs";
    const string ShopManagerPrefabPath = "Assets/Prefabs/ShopManager.prefab";
    const string ShopItemPrefabPath = "Assets/Prefabs/ShopItemUI.prefab";
    const string ShopPanelPrefabPath = "Assets/Prefabs/ShopPanel.prefab";

    static readonly Color BackdropColor = new Color(0.02f, 0.06f, 0.12f, 0.88f);
    static readonly Color FrameColor = new Color(0.07f, 0.14f, 0.22f, 0.98f);
    static readonly Color ItemBgColor = new Color(0.11f, 0.20f, 0.31f, 1f);
    static readonly Color AccentColor = new Color(0.55f, 0.36f, 0.96f, 1f);
    static readonly Color GemPillColor = new Color(0.55f, 0.36f, 0.96f, 0.22f);
    static readonly Color GemTextColor = new Color(0.84f, 0.76f, 1f, 1f);
    static readonly Color SubTextColor = new Color(0.70f, 0.81f, 0.92f, 1f);
    static readonly Color PrimaryBtn = new Color(0.05f, 0.65f, 0.91f, 1f);
    static readonly Color ShopBtnColor = new Color(0.45f, 0.29f, 0.86f, 1f);
    static readonly Color SecondaryBtn = new Color(1f, 1f, 1f, 0.15f);

    struct UpgradeSpec
    {
        public string FileName;
        public string Id;
        public string DisplayName;
        public string Description;
        public int GemCost;
        public float Growth;
        public int MaxLevel;
        public UpgradeEffectType EffectType;
        public float ValuePerLevel;

        public UpgradeSpec(string fileName, string id, string displayName, string description,
                           int gemCost, float growth, int maxLevel, UpgradeEffectType effectType, float valuePerLevel)
        {
            FileName = fileName;
            Id = id;
            DisplayName = displayName;
            Description = description;
            GemCost = gemCost;
            Growth = growth;
            MaxLevel = maxLevel;
            EffectType = effectType;
            ValuePerLevel = valuePerLevel;
        }
    }

    static readonly UpgradeSpec[] Specs =
    {
        new UpgradeSpec("Upgrade_WheelSpeed.asset",    "wheel_speed",    "Wheel Speed",
            "+15% income from every water wheel per level.",
            15, 1.5f, 5, UpgradeEffectType.WheelSpeed, 0.15f),

        new UpgradeSpec("Upgrade_CheaperWheels.asset", "cheaper_wheels", "Cheaper Wheels",
            "-8% wheel build & upgrade cost per level.",
            15, 1.5f, 5, UpgradeEffectType.CheaperWheels, 0.08f),

        new UpgradeSpec("Upgrade_OfflineCap.asset",    "offline_cap",    "Offline Cap",
            "+30 minutes of offline earnings cap per level.",
            10, 1.5f, 4, UpgradeEffectType.OfflineCap, 1800f),

        new UpgradeSpec("Upgrade_ExtraPad.asset",      "extra_pad",      "Extra Pad",
            "Unlocks +1 extra river pad (up to scene pad limit).",
            30, 1.0f, 1, UpgradeEffectType.ExtraPad, 1f),
    };

    [MenuItem("Aqua Rescue/Setup Shop & Upgrades")]
    public static void Build()
    {
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var mainMenu = Object.FindFirstObjectByType<MainMenuPanel>(FindObjectsInactive.Include);
        if (canvas == null || mainMenu == null)
        {
            EditorUtility.DisplayDialog(
                "Missing Scene Objects",
                "Open AquaRescue.unity first (needs a Canvas and MainMenuPanel).",
                "OK");
            return;
        }

        EnsureFolder("Assets", "Config");
        EnsureFolder(ConfigFolder, "Upgrades");
        EnsureFolder("Assets", "Prefabs");

        UpgradeData[] upgradeAssets = CreateUpgradeAssets();
        EnsureShopManager(upgradeAssets);
        ShopItemUI itemPrefab = CreateShopItemPrefab();
        ShopPanel shopPanel = CreateShopPanel(canvas.transform, itemPrefab);
        WireMainMenuShopButton(mainMenu, shopPanel);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);

        Debug.Log("Shop & Upgrades setup complete: 4 UpgradeData assets, ShopManager, ShopItemUI, and ShopPanel wired to MainMenuPanel.");
    }

    static UpgradeData[] CreateUpgradeAssets()
    {
        var list = new UpgradeData[Specs.Length];
        for (int i = 0; i < Specs.Length; i++)
        {
            var s = Specs[i];
            string path = UpgradesFolder + "/" + s.FileName;
            var asset = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<UpgradeData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.id = s.Id;
            asset.displayName = s.DisplayName;
            asset.description = s.Description;
            asset.gemCost = s.GemCost;
            asset.gemCostGrowth = s.Growth;
            asset.maxLevel = s.MaxLevel;
            asset.effectType = s.EffectType;
            asset.valuePerLevel = s.ValuePerLevel;
            EditorUtility.SetDirty(asset);
            list[i] = asset;
        }
        return list;
    }

    static void EnsureShopManager(UpgradeData[] upgradeAssets)
    {
        var mgr = Object.FindFirstObjectByType<ShopManager>();
        if (mgr == null)
        {
            var go = new GameObject("ShopManager", typeof(ShopManager));
            mgr = go.GetComponent<ShopManager>();
            mgr.upgrades = upgradeAssets;
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, ShopManagerPrefabPath, InteractionMode.UserAction);
        }
        else
        {
            Undo.RecordObject(mgr, "Assign Upgrade Assets");
            mgr.upgrades = upgradeAssets;
            EditorUtility.SetDirty(mgr);
        }
    }

    static ShopItemUI CreateShopItemPrefab()
    {
        var go = new GameObject("ShopItemUI", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(ShopItemUI));
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(740f, 92f);

        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = 92f;
        le.flexibleWidth = 1f;

        go.GetComponent<Image>().color = ItemBgColor;

        // Left: upgrade title + description
        var nameTmp = MakeText(go.transform, "NameText", "Wheel Speed", 22, FontStyles.Bold, Color.white,
            new Vector2(-120f, 17f), new Vector2(440f, 28f));
        nameTmp.alignment = TextAlignmentOptions.Left;

        var descTmp = MakeText(go.transform, "DescriptionText", "+15% income per level.", 15, FontStyles.Normal, SubTextColor,
            new Vector2(-120f, -15f), new Vector2(440f, 28f));
        descTmp.alignment = TextAlignmentOptions.Left;

        // Middle-right: level indicator
        var lvlTmp = MakeText(go.transform, "LevelText", "Lv 0 / 5", 17, FontStyles.Bold, new Color(0.76f, 0.90f, 1f, 1f),
            new Vector2(150f, 0f), new Vector2(100f, 30f));

        // Right: buy button
        var btnGo = MakePanel(go.transform, "BuyButton", new Vector2(280f, 0f), new Vector2(146f, 48f), PrimaryBtn);
        btnGo.AddComponent<Button>();
        var btnLabel = MakeText(btnGo.transform, "Label", "15 Gems", 17, FontStyles.Bold, Color.white,
            Vector2.zero, new Vector2(138f, 40f));

        var ui = go.GetComponent<ShopItemUI>();
        ui.nameText = nameTmp;
        ui.descriptionText = descTmp;
        ui.levelText = lvlTmp;
        ui.buyButton = btnGo.GetComponent<Button>();
        ui.buyButtonBg = btnGo.GetComponent<Image>();
        ui.buyButtonLabel = btnLabel;

        var saved = PrefabUtility.SaveAsPrefabAsset(go, ShopItemPrefabPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<ShopItemUI>();
    }

    static ShopPanel CreateShopPanel(Transform canvasTransform, ShopItemUI itemPrefab)
    {
        var existing = Object.FindFirstObjectByType<ShopPanel>(FindObjectsInactive.Include);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        var root = new GameObject("ShopPanel", typeof(RectTransform), typeof(Image), typeof(ShopPanel));
        root.transform.SetParent(canvasTransform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = BackdropColor;
        root.transform.SetAsLastSibling();

        var frame = MakePanel(root.transform, "Frame", Vector2.zero, new Vector2(840f, 610f), FrameColor);
        var accent = MakePanel(frame.transform, "AccentBar", new Vector2(0f, 301f), new Vector2(840f, 8f), AccentColor);
        accent.GetComponent<Image>().raycastTarget = false;

        MakeText(frame.transform, "TitleText", "GEM SHOP", 38, FontStyles.Bold, Color.white,
            new Vector2(0f, 240f), new Vector2(520f, 50f));
        MakeText(frame.transform, "SubtitleText", "Permanent upgrades kept across every level", 17, FontStyles.Normal, SubTextColor,
            new Vector2(0f, 198f), new Vector2(600f, 26f));

        var gemPill = MakePanel(frame.transform, "GemsPill", new Vector2(0f, 152f), new Vector2(210f, 40f), GemPillColor);
        var gemsTmp = MakeText(gemPill.transform, "GemsText", "Gems: 0", 19, FontStyles.Bold, GemTextColor,
            Vector2.zero, new Vector2(194f, 34f));

        // Vertical list container for spawned ShopItemUI rows
        var listGo = new GameObject("ItemsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        listGo.transform.SetParent(frame.transform, false);
        var listRt = listGo.GetComponent<RectTransform>();
        listRt.anchorMin = listRt.anchorMax = listRt.pivot = new Vector2(0.5f, 0.5f);
        listRt.anchoredPosition = new Vector2(0f, -52f);
        listRt.sizeDelta = new Vector2(748f, 396f);

        var vlg = listGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var closeGo = MakePanel(frame.transform, "CloseButton", new Vector2(0f, -264f), new Vector2(220f, 52f), SecondaryBtn);
        closeGo.AddComponent<Button>();
        MakeText(closeGo.transform, "Label", "Close", 20, FontStyles.Bold, Color.white,
            Vector2.zero, new Vector2(200f, 42f));

        var panel = root.GetComponent<ShopPanel>();
        panel.panelRoot = root;
        panel.itemsContainer = listGo.transform;
        panel.itemPrefab = itemPrefab;
        panel.gemsText = gemsTmp;
        panel.closeButton = closeGo.GetComponent<Button>();

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, ShopPanelPrefabPath, InteractionMode.UserAction);
        root.SetActive(false);

        return root.GetComponent<ShopPanel>();
    }

    static void WireMainMenuShopButton(MainMenuPanel mainMenu, ShopPanel shopPanel)
    {
        Transform frame = mainMenu.transform.Find("Frame");
        if (frame == null) return;

        // Arrange top pill row cleanly: StarsPill | GemsPill | ShopButton
        Transform starsPill = frame.Find("StarsPill");
        if (starsPill != null) SetAnchoredPos(starsPill.GetComponent<RectTransform>(), new Vector2(-240f, 165f));
        Transform gemsPill = frame.Find("GemsPill");
        if (gemsPill != null) SetAnchoredPos(gemsPill.GetComponent<RectTransform>(), new Vector2(0f, 165f));

        Transform existingBtn = frame.Find("ShopButton");
        if (existingBtn != null) Undo.DestroyObjectImmediate(existingBtn.gameObject);

        var shopBtnGo = MakePanel(frame, "ShopButton", new Vector2(236f, 165f), new Vector2(180f, 44f), ShopBtnColor);
        shopBtnGo.AddComponent<Button>();
        MakeText(shopBtnGo.transform, "Label", "Shop", 19, FontStyles.Bold, Color.white,
            Vector2.zero, new Vector2(168f, 36f));

        Undo.RecordObject(mainMenu, "Wire Shop Button");
        mainMenu.shopButton = shopBtnGo.GetComponent<Button>();
        mainMenu.shopPanel = shopPanel;
        EditorUtility.SetDirty(mainMenu);

        // Save button & layout inside MainMenuPanel prefab (keep scene-specific shopPanel reference intact).
        PrefabUtility.ApplyPrefabInstance(mainMenu.gameObject, InteractionMode.UserAction);
    }

    static void SetAnchoredPos(RectTransform rt, Vector2 pos)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "Reposition Menu Pill");
        rt.anchoredPosition = pos;
        EditorUtility.SetDirty(rt);
    }

    static GameObject MakePanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, float fontSize, FontStyles style, Color color, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void EnsureFolder(string parent, string folderName)
    {
        string full = Path.Combine(parent, folderName).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, folderName);
    }
}
