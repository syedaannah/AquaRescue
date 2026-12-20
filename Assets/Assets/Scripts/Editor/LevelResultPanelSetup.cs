using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor builder: creates/updates the styled LevelResultPanel with 3 star icons, Menu button,
// Replay/Try Again button, and NextLevelButton prefab, matching LevelIntroPanel & MainMenuPanel.
public static class LevelResultPanelSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string PrefabPath = "Assets/Prefabs/LevelResultPanel.prefab";
    const string NextBtnPrefabPath = "Assets/Prefabs/NextLevelButton.prefab";
    const string StarIconPath = "Assets/UI/StarIcon.png";

    static readonly Vector2 CardSize = new Vector2(780f, 515f);
    static readonly Vector2 TileSize = new Vector2(290f, 86f);
    static readonly Vector2 ButtonSize = new Vector2(210f, 62f);
    static readonly Vector2 StarSize = new Vector2(52f, 52f);

    static readonly Color BackdropColor = new Color(0.02f, 0.06f, 0.12f, 0.80f);
    static readonly Color CardColor = new Color(0.08f, 0.15f, 0.24f, 0.97f);
    static readonly Color WinAccent = new Color(0.22f, 0.85f, 0.56f, 1f);
    static readonly Color TileColor = new Color(1f, 1f, 1f, 0.07f);
    static readonly Color LabelColor = new Color(0.68f, 0.78f, 0.90f, 1f);
    static readonly Color GoalColor = new Color(0.99f, 0.77f, 0.22f, 1f);
    static readonly Color SecondaryButtonColor = new Color(1f, 1f, 1f, 0.14f);
    static readonly Color PrimaryButtonColor = new Color(0.05f, 0.65f, 0.91f, 1f);

    [MenuItem("Aqua Rescue/Create Level Result Panel")]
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

        if (gm.resultPanel != null)
        {
            if (!EditorUtility.DisplayDialog(
                    "Rebuild LevelResultPanel?",
                    "Replace '" + gm.resultPanel.name + "' with the updated LevelResultPanel (stars + Menu button)?",
                    "Replace", "Cancel"))
                return;
            Undo.DestroyObjectImmediate(gm.resultPanel);
        }

        // Full-screen dimmed backdrop on top of HUD & LevelIntroPanel
        var root = new GameObject("LevelResultPanel", typeof(RectTransform), typeof(Image), typeof(LevelResultPanel));
        root.transform.SetParent(canvas.transform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = BackdropColor;
        root.transform.SetAsLastSibling();

        // Centered card
        var card = MakePanel(root.transform, "Card", Vector2.zero, CardSize, CardColor);

        // Top accent bar (green on win, red on loss at runtime)
        var accentGo = MakePanel(card.transform, "AccentBar",
            new Vector2(0f, CardSize.y * 0.5f - 4f), new Vector2(CardSize.x, 8f), WinAccent);
        var accentImg = accentGo.GetComponent<Image>();
        accentImg.raycastTarget = false;

        // Badge + Title + Subtitle
        var badge = MakeText(card.transform, "BadgeText", "LEVEL 1 COMPLETE", 18, FontStyles.Bold, WinAccent,
            new Vector2(0f, 206f), new Vector2(620f, 30f));
        var title = MakeText(card.transform, "TitleText", "Village Saved!", 44, FontStyles.Bold, Color.white,
            new Vector2(0f, 156f), new Vector2(660f, 60f));
        var subtitle = MakeText(card.transform, "SubtitleText", "Dry Creek reached its water goal.", 20, FontStyles.Normal, LabelColor,
            new Vector2(0f, 108f), new Vector2(620f, 34f));

        // 3 Star icons row (reuses Assets/UI/StarIcon.png created by MainMenuPanelSetup)
        Sprite starSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StarIconPath);
        if (starSprite == null)
            Debug.LogWarning("StarIcon.png not found at " + StarIconPath + ". Run 'Aqua Rescue > Create Main Menu Panel' first for star graphics.");

        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var sGo = new GameObject("Star" + (i + 1), typeof(RectTransform), typeof(Image));
            sGo.transform.SetParent(card.transform, false);
            var sRt = sGo.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = new Vector2((i - 1) * 66f, 52f);
            sRt.sizeDelta = StarSize;
            var sImg = sGo.GetComponent<Image>();
            sImg.sprite = starSprite;
            sImg.color = GoalColor;
            sImg.raycastTarget = false;
            stars[i] = sImg;
        }

        // 2x1 Run Summary Tiles
        var earnedVal = MakeStatTile(card.transform, "EarnedTile", new Vector2(-160f, -44f), "COINS EARNED", "300 / 300", GoalColor);
        var timeVal = MakeStatTile(card.transform, "TimeLeftTile", new Vector2(160f, -44f), "TIME LEFT", "0:48", Color.white);

        // Button row: Menu | Replay/Try Again | Next Level (centers Menu + Try Again on loss)
        var menuGo = MakeButton(card.transform, "MainMenuButton", "Menu", new Vector2(-234f, -166f), ButtonSize, SecondaryButtonColor);
        var replayGo = MakeButton(card.transform, "PlayAgainButton", "Replay", new Vector2(0f, -166f), ButtonSize, SecondaryButtonColor);

        // Reuse existing NextLevelButton prefab on the right side
        var nextPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NextBtnPrefabPath);
        GameObject nextGo;
        if (nextPrefab != null)
        {
            nextGo = (GameObject)PrefabUtility.InstantiatePrefab(nextPrefab, card.transform);
            nextGo.name = "NextLevelButton";
        }
        else
        {
            nextGo = MakeButton(card.transform, "NextLevelButton", "Next Level", new Vector2(234f, -166f), ButtonSize, PrimaryButtonColor);
            var fallbackNext = nextGo.AddComponent<NextLevelButton>();
            fallbackNext.button = nextGo.GetComponent<Button>();
            fallbackNext.label = nextGo.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        var nextRt = nextGo.GetComponent<RectTransform>();
        nextRt.anchorMin = nextRt.anchorMax = nextRt.pivot = new Vector2(0.5f, 0.5f);
        nextRt.anchoredPosition = new Vector2(234f, -166f);
        nextRt.sizeDelta = ButtonSize;
        var nextImg = nextGo.GetComponent<Image>();
        if (nextImg != null) nextImg.color = PrimaryButtonColor;
        var nextTmp = nextGo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (nextTmp != null)
        {
            nextTmp.text = "Next Level";
            nextTmp.fontSize = 23f;
            nextTmp.fontStyle = FontStyles.Bold;
            nextTmp.color = Color.white;
        }
        var nextComp = nextGo.GetComponent<NextLevelButton>();
        if (nextComp != null)
        {
            if (nextComp.button == null) nextComp.button = nextGo.GetComponent<Button>();
            if (nextComp.label == null) nextComp.label = nextTmp;
        }

        // Wire LevelResultPanel component
        var result = root.GetComponent<LevelResultPanel>();
        result.accentBar = accentImg;
        result.starImages = stars;
        result.badgeText = badge;
        result.titleText = title;
        result.subtitleText = subtitle;
        result.earnedValueText = earnedVal;
        result.timeLeftValueText = timeVal;
        result.menuButton = menuGo.GetComponent<Button>();
        result.menuRect = menuGo.GetComponent<RectTransform>();
        result.playAgainButton = replayGo.GetComponent<Button>();
        result.playAgainLabel = replayGo.GetComponentInChildren<TextMeshProUGUI>(true);
        result.playAgainRect = replayGo.GetComponent<RectTransform>();

        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.UserAction);

        Undo.RecordObject(gm, "Assign LevelResultPanel");
        gm.resultPanel = root;
        gm.resultTitle = null;
        EditorUtility.SetDirty(gm);

        root.SetActive(false);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
        EditorSceneManager.SaveScene(gm.gameObject.scene);

        Debug.Log("LevelResultPanel rebuilt with 3 stars + Menu button, saved as " + PrefabPath + ", and scene saved.");
    }

    static GameObject MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = bgColor;

        var txt = MakeText(go.transform, "Label", label, 23, FontStyles.Bold, Color.white, Vector2.zero, size);
        Stretch(txt.GetComponent<RectTransform>());
        return go;
    }

    static TextMeshProUGUI MakeStatTile(Transform parent, string name, Vector2 pos, string caption, string value, Color valueColor)
    {
        var tile = MakePanel(parent, name, pos, TileSize, TileColor);
        MakeText(tile.transform, "Caption", caption, 14, FontStyles.Bold, LabelColor,
            new Vector2(0f, 18f), new Vector2(TileSize.x - 24f, 22f));
        return MakeText(tile.transform, "Value", value, 26, FontStyles.Bold, valueColor,
            new Vector2(0f, -14f), new Vector2(TileSize.x - 24f, 36f));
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
