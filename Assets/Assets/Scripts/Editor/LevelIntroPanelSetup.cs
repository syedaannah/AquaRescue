using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor builder: creates a styled LevelIntroPanel (TextMeshPro), saves Assets/Prefabs/LevelIntroPanel.prefab,
// wires it to GameManager.levelIntroPanel, and saves the active scene.
public static class LevelIntroPanelSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string PrefabPath = "Assets/Prefabs/LevelIntroPanel.prefab";

    // Layout & palette presets for the briefing card (edit in the prefab Inspector anytime afterwards).
    static readonly Vector2 CardSize = new Vector2(680f, 540f);
    static readonly Vector2 TileSize = new Vector2(280f, 92f);
    static readonly Vector2 StartBtnSize = new Vector2(300f, 68f);

    static readonly Color BackdropColor = new Color(0.02f, 0.06f, 0.12f, 0.78f);
    static readonly Color CardColor = new Color(0.08f, 0.15f, 0.24f, 0.97f);
    static readonly Color AccentColor = new Color(0.22f, 0.74f, 0.97f, 1f);
    static readonly Color TileColor = new Color(1f, 1f, 1f, 0.07f);
    static readonly Color LabelColor = new Color(0.68f, 0.78f, 0.90f, 1f);
    static readonly Color GoalColor = new Color(0.99f, 0.77f, 0.22f, 1f);
    static readonly Color PadsColor = new Color(0.35f, 0.90f, 0.56f, 1f);
    static readonly Color WeatherColor = new Color(0.49f, 0.83f, 0.99f, 1f);
    static readonly Color ButtonColor = new Color(0.05f, 0.65f, 0.91f, 1f);

    [MenuItem("Aqua Rescue/Create Level Intro Panel")]
    public static void Build()
    {
        var gm = Object.FindFirstObjectByType<GameManager>();
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (gm == null || canvas == null)
        {
            EditorUtility.DisplayDialog(
                "Missing Scene Objects",
                "Open AquaRescue.unity first (needs a Canvas and GameManager).",
                "OK");
            return;
        }

        // Remove any previous instance so re-running this menu item rebuilds cleanly without duplicates.
        var existing = Object.FindFirstObjectByType<LevelIntroPanel>(FindObjectsInactive.Include);
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog(
                    "Rebuild LevelIntroPanel?",
                    "A LevelIntroPanel already exists in the scene. Replace it?",
                    "Replace", "Cancel"))
                return;
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        // Full-screen dimmed backdrop
        var root = new GameObject("LevelIntroPanel", typeof(RectTransform), typeof(Image), typeof(LevelIntroPanel));
        root.transform.SetParent(canvas.transform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = BackdropColor;

        // Place just under ResultPanel so ResultPanel always draws on top if both are ever active.
        if (gm.resultPanel != null)
            root.transform.SetSiblingIndex(gm.resultPanel.transform.GetSiblingIndex());

        // Centered card
        var card = MakePanel(root.transform, "Card", Vector2.zero, CardSize, CardColor);

        // Top accent strip
        var accent = MakePanel(card.transform, "AccentBar", new Vector2(0f, CardSize.y * 0.5f - 4f), new Vector2(CardSize.x, 8f), AccentColor);
        accent.GetComponent<Image>().raycastTarget = false;

        // Badge + Level Name + Modifier Banner
        var badge = MakeText(card.transform, "BadgeText", "LEVEL 1 OF 10", 18, FontStyles.Bold, AccentColor,
            new Vector2(0f, 214f), new Vector2(560f, 28f));
        var title = MakeText(card.transform, "LevelNameText", "Dry Creek", 42, FontStyles.Bold, Color.white,
            new Vector2(0f, 166f), new Vector2(600f, 58f));

        var modBanner = MakePanel(card.transform, "ModifierBanner", new Vector2(0f, 108f),
            new Vector2(584f, 44f), new Color(0.97f, 0.56f, 0.18f, 0.24f));
        var modBannerImg = modBanner.GetComponent<Image>();
        modBannerImg.raycastTarget = false;
        var modTmp = MakeText(modBanner.transform, "ModifierText", "Standard Flow: Balanced river conditions.",
            17, FontStyles.Bold, new Color(1f, 0.82f, 0.54f, 1f), Vector2.zero, new Vector2(560f, 36f));

        // 2x2 Objective Grid
        var goalVal = MakeStatTile(card.transform, "GoalTile", new Vector2(-152f, 12f), "GOAL", "2K coins", GoalColor);
        var timeVal = MakeStatTile(card.transform, "TimeTile", new Vector2(152f, 12f), "TIME LIMIT", "1:20", Color.white);
        var padsVal = MakeStatTile(card.transform, "PadsTile", new Vector2(-152f, -96f), "RIVER PADS", "2 active pads", PadsColor);
        var weatherVal = MakeStatTile(card.transform, "WeatherTile", new Vector2(152f, -96f), "WEATHER", "20% event chance", WeatherColor);

        // Start Level button
        var btnGo = new GameObject("StartLevelButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(card.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = btnRt.anchorMax = btnRt.pivot = new Vector2(0.5f, 0.5f);
        btnRt.anchoredPosition = new Vector2(0f, -202f);
        btnRt.sizeDelta = StartBtnSize;
        btnGo.GetComponent<Image>().color = ButtonColor;

        var btnLabel = MakeText(btnGo.transform, "Label", "Start Level", 26, FontStyles.Bold, Color.white,
            Vector2.zero, StartBtnSize);
        Stretch(btnLabel.GetComponent<RectTransform>());

        // Wire LevelIntroPanel component
        var intro = root.GetComponent<LevelIntroPanel>();
        intro.panelRoot = root;
        intro.badgeText = badge;
        intro.levelNameText = title;
        intro.modifierBannerBg = modBannerImg;
        intro.modifierText = modTmp;
        intro.goalValueText = goalVal;
        intro.timeValueText = timeVal;
        intro.slotsValueText = padsVal;
        intro.weatherValueText = weatherVal;
        intro.startButton = btnGo.GetComponent<Button>();
        intro.startButtonLabel = btnLabel;

        // Save prefab and keep scene instance linked
        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.UserAction);

        // Wire GameManager.levelIntroPanel
        Undo.RecordObject(gm, "Assign LevelIntroPanel");
        gm.levelIntroPanel = root.GetComponent<LevelIntroPanel>();
        EditorUtility.SetDirty(gm);

        // Start disabled in Edit Mode so it doesn't block the Scene view while editing.
        root.SetActive(false);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
        EditorSceneManager.SaveScene(gm.gameObject.scene);

        Debug.Log("LevelIntroPanel created, saved as " + PrefabPath + ", wired to GameManager, and scene saved.");
    }

    static TextMeshProUGUI MakeStatTile(Transform parent, string name, Vector2 pos, string caption, string value, Color valueColor)
    {
        var tile = MakePanel(parent, name, pos, TileSize, TileColor);
        MakeText(tile.transform, "Caption", caption, 15, FontStyles.Bold, LabelColor,
            new Vector2(0f, 20f), new Vector2(TileSize.x - 24f, 24f));
        return MakeText(tile.transform, "Value", value, 26, FontStyles.Bold, valueColor,
            new Vector2(0f, -14f), new Vector2(TileSize.x - 24f, 38f));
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
