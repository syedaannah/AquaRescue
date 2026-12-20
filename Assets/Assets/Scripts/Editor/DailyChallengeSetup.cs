using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// One-click editor builder: creates DailyChallengeService.prefab and DailyChallengePanel.prefab,
// adds a Daily button beside Shop on MainMenuPanel, and saves the scene.
public static class DailyChallengeSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string ServicePrefabPath = "Assets/Prefabs/DailyChallengeService.prefab";
    const string PanelPrefabPath = "Assets/Prefabs/DailyChallengePanel.prefab";

    static readonly Color BackdropColor = new Color(0.02f, 0.06f, 0.12f, 0.88f);
    static readonly Color FrameColor = new Color(0.07f, 0.14f, 0.22f, 0.98f);
    static readonly Color AccentColor = new Color(0.99f, 0.62f, 0.16f, 1f);
    static readonly Color TileColor = new Color(1f, 1f, 1f, 0.07f);
    static readonly Color GemPillColor = new Color(0.55f, 0.36f, 0.96f, 0.24f);
    static readonly Color GemTextColor = new Color(0.84f, 0.76f, 1f, 1f);
    static readonly Color SubTextColor = new Color(0.70f, 0.81f, 0.92f, 1f);
    static readonly Color PlayBtnColor = new Color(0.05f, 0.65f, 0.91f, 1f);
    static readonly Color DailyBtnColor = new Color(0.86f, 0.48f, 0.12f, 1f);
    static readonly Color SecondaryBtn = new Color(1f, 1f, 1f, 0.15f);

    [MenuItem("Aqua Rescue/Setup Daily Challenge")]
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

        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        EnsureService();
        DailyChallengePanel panel = CreatePanel(canvas.transform);
        WireMainMenuDailyButton(mainMenu, panel);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);

        Debug.Log("Daily Challenge setup complete: DailyChallengeService, DailyChallengePanel, and MainMenu Daily button wired.");
    }

    static void EnsureService()
    {
        var existing = Object.FindFirstObjectByType<DailyChallengeService>(FindObjectsInactive.Include);
        if (existing != null) return;

        var go = new GameObject("DailyChallengeService", typeof(DailyChallengeService));
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, ServicePrefabPath, InteractionMode.UserAction);
    }

    static DailyChallengePanel CreatePanel(Transform canvasTransform)
    {
        var existing = Object.FindFirstObjectByType<DailyChallengePanel>(FindObjectsInactive.Include);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        var root = new GameObject("DailyChallengePanel", typeof(RectTransform), typeof(Image), typeof(DailyChallengePanel));
        root.transform.SetParent(canvasTransform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = BackdropColor;
        root.transform.SetAsLastSibling();

        var frame = MakePanel(root.transform, "Frame", Vector2.zero, new Vector2(680f, 470f), FrameColor);
        var accent = MakePanel(frame.transform, "AccentBar", new Vector2(0f, 231f), new Vector2(680f, 8f), AccentColor);
        accent.GetComponent<Image>().raycastTarget = false;

        var dateSeed = MakeText(frame.transform, "DateSeedText", "DAILY CHALLENGE", 16, FontStyles.Bold, AccentColor,
            new Vector2(0f, 182f), new Vector2(580f, 26f));
        var levelName = MakeText(frame.transform, "LevelNameText", "Loading...", 38, FontStyles.Bold, Color.white,
            new Vector2(0f, 132f), new Vector2(600f, 54f));

        var modTile = MakePanel(frame.transform, "ModifierTile", new Vector2(0f, 64f), new Vector2(560f, 52f), TileColor);
        var modTmp = MakeText(modTile.transform, "ModifierText", "", 18, FontStyles.Bold, new Color(1f, 0.84f, 0.56f, 1f),
            Vector2.zero, new Vector2(536f, 40f));

        var rewardPill = MakePanel(frame.transform, "RewardPill", new Vector2(0f, -2f), new Vector2(300f, 46f), GemPillColor);
        var rewardTmp = MakeText(rewardPill.transform, "RewardText", "Bonus Reward: +25 Gems", 19, FontStyles.Bold, GemTextColor,
            Vector2.zero, new Vector2(280f, 36f));

        var statusTmp = MakeText(frame.transform, "StatusText", "Fetching today's challenge...", 16, FontStyles.Normal, SubTextColor,
            new Vector2(0f, -66f), new Vector2(580f, 52f));

        var playGo = MakeButton(frame.transform, "PlayDailyButton", "Play Daily", new Vector2(0f, -138f), new Vector2(240f, 54f), PlayBtnColor);
        var retryGo = MakeButton(frame.transform, "RetryButton", "Retry", new Vector2(-155f, -198f), new Vector2(180f, 44f), SecondaryBtn);
        var closeGo = MakeButton(frame.transform, "CloseButton", "Close", new Vector2(155f, -198f), new Vector2(180f, 44f), SecondaryBtn);

        var panel = root.GetComponent<DailyChallengePanel>();
        panel.panelRoot = root;
        panel.dateSeedText = dateSeed;
        panel.levelNameText = levelName;
        panel.modifierText = modTmp;
        panel.rewardText = rewardTmp;
        panel.statusText = statusTmp;
        panel.playButton = playGo.GetComponent<Button>();
        panel.playButtonLabel = playGo.GetComponentInChildren<TextMeshProUGUI>(true);
        panel.retryButton = retryGo.GetComponent<Button>();
        panel.closeButton = closeGo.GetComponent<Button>();

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PanelPrefabPath, InteractionMode.UserAction);
        root.SetActive(false);

        return root.GetComponent<DailyChallengePanel>();
    }

    static void WireMainMenuDailyButton(MainMenuPanel mainMenu, DailyChallengePanel dailyPanel)
    {
        Transform frame = mainMenu.transform.Find("Frame");
        if (frame == null) return;

        // Arrange top pill row cleanly: StarsPill | GemsPill | ShopButton | DailyButton
        Transform starsPill = frame.Find("StarsPill");
        if (starsPill != null) SetAnchoredPos(starsPill.GetComponent<RectTransform>(), new Vector2(-335f, 165f));
        Transform gemsPill = frame.Find("GemsPill");
        if (gemsPill != null) SetAnchoredPos(gemsPill.GetComponent<RectTransform>(), new Vector2(-105f, 165f));
        Transform shopBtn = frame.Find("ShopButton");
        if (shopBtn != null) SetAnchoredPos(shopBtn.GetComponent<RectTransform>(), new Vector2(125f, 165f));

        Transform existingDaily = frame.Find("DailyButton");
        if (existingDaily != null) Undo.DestroyObjectImmediate(existingDaily.gameObject);

        var dailyBtnGo = MakeButton(frame, "DailyButton", "Daily", new Vector2(325f, 165f), new Vector2(170f, 44f), DailyBtnColor);

        Undo.RecordObject(mainMenu, "Wire Daily Button");
        mainMenu.dailyButton = dailyBtnGo.GetComponent<Button>();
        mainMenu.dailyChallengePanel = dailyPanel;
        EditorUtility.SetDirty(mainMenu);

        PrefabUtility.ApplyPrefabInstance(mainMenu.gameObject, InteractionMode.UserAction);
    }

    static void SetAnchoredPos(RectTransform rt, Vector2 pos)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "Reposition Menu Pill");
        rt.anchoredPosition = pos;
        EditorUtility.SetDirty(rt);
    }

    static GameObject MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor)
    {
        var go = MakePanel(parent, name, pos, size, bgColor);
        go.AddComponent<Button>();
        var txt = MakeText(go.transform, "Label", label, 19, FontStyles.Bold, Color.white, Vector2.zero, size);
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
