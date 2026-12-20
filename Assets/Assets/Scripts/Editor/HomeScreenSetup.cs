using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// One-click editor builder: imports Assets/UI/HomeBackground.jpg as a Sprite,
// builds TimedRewardService.prefab and HomeScreenPanel.prefab framed around the artwork's
// painted AQUA RESCUE logo & water wheels, adds Back to MainMenuPanel, and saves the scene.
public static class HomeScreenSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string RewardPrefabPath = "Assets/Prefabs/TimedRewardService.prefab";
    const string HomePrefabPath = "Assets/Prefabs/HomeScreenPanel.prefab";
    const string BackgroundPath = "Assets/UI/HomeBackground.jpg";

    static readonly Color DockBgColor = new Color(0.05f, 0.14f, 0.26f, 0.78f);
    static readonly Color DockAccentColor = new Color(0.22f, 0.74f, 0.97f, 1f);
    static readonly Color GemPillColor = new Color(0.08f, 0.12f, 0.24f, 0.80f);
    static readonly Color GemTextColor = new Color(0.88f, 0.80f, 1f, 1f);
    static readonly Color PlayBtnColor = new Color(0.04f, 0.62f, 0.92f, 1f);
    static readonly Color MusicOnColor = new Color(0.12f, 0.58f, 0.43f, 0.95f);
    static readonly Color LevelsBtnColor = new Color(0.12f, 0.24f, 0.38f, 0.95f);
    static readonly Color BountyReadyColor = new Color(0.92f, 0.54f, 0.10f, 0.96f);
    static readonly Color BackBtnColor = new Color(1f, 1f, 1f, 0.15f);

    [MenuItem("Aqua Rescue/Create Home Screen")]
    public static void Build()
    {
        var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        var canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
        var levelSelect = Object.FindFirstObjectByType<MainMenuPanel>(FindObjectsInactive.Include);

        if (gm == null || canvas == null)
        {
            EditorUtility.DisplayDialog(
                "Missing Scene Objects",
                "Open AquaRescue.unity first (needs a Canvas and GameManager).",
                "OK");
            return;
        }

        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        Sprite bgSprite = EnsureBackgroundSprite();
        EnsureTimedRewardService();
        HomeScreenPanel home = BuildHomeScreen(canvas.transform, levelSelect, bgSprite);
        WireBackButton(levelSelect, home);

        Undo.RecordObject(gm, "Assign HomeScreenPanel");
        gm.homeScreenPanel = home;
        EditorUtility.SetDirty(gm);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);

        Debug.Log("HomeScreenPanel updated with Assets/UI/HomeBackground.jpg, Back button wired, and scene saved.");
    }

    static Sprite EnsureBackgroundSprite()
    {
        AssetDatabase.ImportAsset(BackgroundPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(BackgroundPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
    }

    static void EnsureTimedRewardService()
    {
        var existing = Object.FindFirstObjectByType<TimedRewardService>(FindObjectsInactive.Include);
        if (existing != null) return;

        var go = new GameObject("TimedRewardService", typeof(TimedRewardService));
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, RewardPrefabPath, InteractionMode.UserAction);
    }

    static HomeScreenPanel BuildHomeScreen(Transform canvasTransform, MainMenuPanel levelSelect, Sprite bgSprite)
    {
        var existing = Object.FindFirstObjectByType<HomeScreenPanel>(FindObjectsInactive.Include);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        // Full-screen container with dark ocean fallback tint (covers edges if any).
        var root = new GameObject("HomeScreenPanel", typeof(RectTransform), typeof(Image), typeof(HomeScreenPanel));
        root.transform.SetParent(canvasTransform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = new Color(0.05f, 0.20f, 0.38f, 1f);
        root.transform.SetAsLastSibling();

        // Artwork background image using EnvelopeParent so it fills cleanly with no stretching.
        var bgGo = new GameObject("BackgroundArt", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
        bgGo.transform.SetParent(root.transform, false);
        Stretch(bgGo.GetComponent<RectTransform>());
        var bgImg = bgGo.GetComponent<Image>();
        bgImg.sprite = bgSprite;
        bgImg.color = Color.white;
        bgImg.raycastTarget = false;
        var fitter = bgGo.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (bgSprite != null && bgSprite.rect.height > 0f)
            fitter.aspectRatio = bgSprite.rect.width / bgSprite.rect.height;

        // Top-right Gems pill (dark translucent so text reads crisply over the bright sky)
        var gemsPill = MakeAnchoredPanel(root.transform, "GemsPill",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -30f), new Vector2(210f, 48f), GemPillColor);
        var gemsTmp = MakeText(gemsPill.transform, "GemsText", "Gems: 0", 21, FontStyles.Bold, GemTextColor,
            Vector2.zero, new Vector2(194f, 38f));

        // Bottom-center translucent dock leaves the painted AQUA RESCUE logo & water wheels clearly visible.
        var dock = MakeAnchoredPanel(root.transform, "ActionDock",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(460f, 168f), DockBgColor);
        var dockAccent = MakeAnchoredPanel(dock.transform, "DockAccent",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(460f, 5f), DockAccentColor);
        dockAccent.GetComponent<Image>().raycastTarget = false;

        // Prominent Play button on top of the dock
        var playGo = MakeButton(dock.transform, "PlayButton", "PLAY  (Lv 1)", 27,
            new Vector2(0f, 32f), new Vector2(408f, 68f), PlayBtnColor);

        // Music toggle + Levels side-by-side right underneath Play
        var musicGo = MakeButton(dock.transform, "MusicButton", "Music: ON", 20,
            new Vector2(-106f, -40f), new Vector2(196f, 52f), MusicOnColor);
        var levelsGo = MakeButton(dock.transform, "LevelsButton", "Levels", 20,
            new Vector2(106f, -40f), new Vector2(196f, 52f), LevelsBtnColor);

        // Bottom-right 3-Hour Bounty reward card (easy to spot without covering the center wheels)
        var bountyGo = MakeAnchoredPanel(root.transform, "BountyButton",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 34f), new Vector2(280f, 84f), BountyReadyColor);
        bountyGo.AddComponent<Button>();
        var bountyTitle = MakeText(bountyGo.transform, "BountyTitle", "CLAIM +15 GEMS", 20, FontStyles.Bold, Color.white,
            new Vector2(0f, 14f), new Vector2(262f, 30f));
        var bountyTimer = MakeText(bountyGo.transform, "BountyTimer", "3-Hour Bounty Ready!", 14, FontStyles.Normal,
            new Color(1f, 0.94f, 0.80f, 1f), new Vector2(0f, -16f), new Vector2(262f, 24f));

        // Wire HomeScreenPanel (titleText left null because the AQUA RESCUE logo is already in the artwork).
        var home = root.GetComponent<HomeScreenPanel>();
        home.panelRoot = root;
        home.levelSelectMenu = levelSelect;
        home.titleText = null;
        home.gemsText = gemsTmp;
        home.playButton = playGo.GetComponent<Button>();
        home.playButtonLabel = playGo.GetComponentInChildren<TextMeshProUGUI>(true);
        home.musicButton = musicGo.GetComponent<Button>();
        home.musicButtonBg = musicGo.GetComponent<Image>();
        home.musicButtonLabel = musicGo.GetComponentInChildren<TextMeshProUGUI>(true);
        home.levelsButton = levelsGo.GetComponent<Button>();
        home.bountyButton = bountyGo.GetComponent<Button>();
        home.bountyButtonBg = bountyGo.GetComponent<Image>();
        home.bountyTitleText = bountyTitle;
        home.bountyTimerText = bountyTimer;

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, HomePrefabPath, InteractionMode.UserAction);
        root.SetActive(false);

        return root.GetComponent<HomeScreenPanel>();
    }

    static void WireBackButton(MainMenuPanel levelSelect, HomeScreenPanel home)
    {
        if (levelSelect == null) return;
        Transform frame = levelSelect.transform.Find("Frame");
        if (frame == null) return;

        Transform existingBack = frame.Find("BackButton");
        if (existingBack != null) Undo.DestroyObjectImmediate(existingBack.gameObject);

        var backGo = MakeButton(frame, "BackButton", "< Back", 18,
            new Vector2(-518f, 286f), new Vector2(120f, 42f), BackBtnColor);

        Undo.RecordObject(levelSelect, "Wire Back Button");
        levelSelect.backButton = backGo.GetComponent<Button>();
        levelSelect.homeScreenPanel = home;
        EditorUtility.SetDirty(levelSelect);

        PrefabUtility.ApplyPrefabInstance(levelSelect.gameObject, InteractionMode.UserAction);
    }

    static GameObject MakeAnchoredPanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    static GameObject MakeButton(Transform parent, string name, string label, float fontSize, Vector2 pos, Vector2 size, Color bgColor)
    {
        var go = MakePanel(parent, name, pos, size, bgColor);
        go.AddComponent<Button>();
        var txt = MakeText(go.transform, "Label", label, fontSize, FontStyles.Bold, Color.white, Vector2.zero, size);
        Stretch(txt.GetComponent<RectTransform>());
        return go;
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
}
