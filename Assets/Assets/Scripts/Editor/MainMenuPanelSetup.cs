using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor builder: creates a crisp 5-point StarIcon sprite, LevelCardButton.prefab, and MainMenuPanel.prefab,
// wires LevelManager.mainMenuPanel, and saves the scene.
public static class MainMenuPanelSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string UIFolder = "Assets/UI";
    const string StarIconPath = "Assets/UI/StarIcon.png";
    const string CardPrefabPath = "Assets/Prefabs/LevelCardButton.prefab";
    const string MenuPrefabPath = "Assets/Prefabs/MainMenuPanel.prefab";

    static readonly Vector2 CardSize = new Vector2(215f, 165f);
    static readonly Vector2 StarSize = new Vector2(28f, 28f);
    static readonly Vector2 MenuFrameSize = new Vector2(1220f, 680f);

    static readonly Color BackdropColor = new Color(0.03f, 0.08f, 0.14f, 0.96f);
    static readonly Color FrameColor = new Color(0.07f, 0.14f, 0.22f, 0.98f);
    static readonly Color AccentColor = new Color(0.22f, 0.74f, 0.97f, 1f);
    static readonly Color PillColor = new Color(1f, 1f, 1f, 0.09f);
    static readonly Color SubtitleColor = new Color(0.70f, 0.81f, 0.92f, 1f);
    static readonly Color StarGold = new Color(0.99f, 0.77f, 0.22f, 1f);

    [MenuItem("Aqua Rescue/Create Main Menu Panel")]
    public static void Build()
    {
        var lm = Object.FindFirstObjectByType<LevelManager>();
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (lm == null || canvas == null)
        {
            EditorUtility.DisplayDialog(
                "Missing Scene Objects",
                "Open AquaRescue.unity first (needs a Canvas and LevelManager).",
                "OK");
            return;
        }

        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "UI");

        Sprite starSprite = EnsureStarSprite();
        LevelCardButton cardPrefab = CreateLevelCardPrefab(starSprite);

        // Remove any previous MainMenuPanel so rebuilding never leaves duplicates.
        var existing = Object.FindFirstObjectByType<MainMenuPanel>(FindObjectsInactive.Include);
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog(
                    "Rebuild MainMenuPanel?",
                    "A MainMenuPanel already exists in the scene. Replace it?",
                    "Replace", "Cancel"))
                return;
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        // Full-screen menu backdrop
        var root = new GameObject("MainMenuPanel", typeof(RectTransform), typeof(Image), typeof(MainMenuPanel));
        root.transform.SetParent(canvas.transform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = BackdropColor;
        root.transform.SetAsLastSibling();

        // Centered frame
        var frame = MakePanel(root.transform, "Frame", Vector2.zero, MenuFrameSize, FrameColor);
        var accent = MakePanel(frame.transform, "AccentBar",
            new Vector2(0f, MenuFrameSize.y * 0.5f - 4f), new Vector2(MenuFrameSize.x, 8f), AccentColor);
        accent.GetComponent<Image>().raycastTarget = false;

        // Title + subtitle
        var title = MakeText(frame.transform, "TitleText", "Aqua Rescue", 50, FontStyles.Bold, Color.white,
            new Vector2(0f, 270f), new Vector2(900f, 68f));
        var subtitle = MakeText(frame.transform, "SubtitleText",
            "Choose a level to build water power and save the village", 21, FontStyles.Normal, SubtitleColor,
            new Vector2(0f, 218f), new Vector2(920f, 34f));

        // Total stars badge pill
        var pill = MakePanel(frame.transform, "StarsPill", new Vector2(0f, 165f), new Vector2(230f, 44f), PillColor);
        var totalStars = MakeText(pill.transform, "TotalStarsText", "Stars: 0 / 30", 20, FontStyles.Bold, StarGold,
            Vector2.zero, new Vector2(210f, 36f));

        // 5 x 2 level card grid
        var gridGo = new GameObject("LevelGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridGo.transform.SetParent(frame.transform, false);
        var gridRt = gridGo.GetComponent<RectTransform>();
        gridRt.anchorMin = gridRt.anchorMax = gridRt.pivot = new Vector2(0.5f, 0.5f);
        gridRt.anchoredPosition = new Vector2(0f, -62f);
        gridRt.sizeDelta = new Vector2(1140f, 360f);

        var grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = CardSize;
        grid.spacing = new Vector2(16f, 20f);
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;

        // Wire MainMenuPanel component
        var menu = root.GetComponent<MainMenuPanel>();
        menu.panelRoot = root;
        menu.gridContainer = gridGo.transform;
        menu.levelCardPrefab = cardPrefab;
        menu.titleText = title;
        menu.subtitleText = subtitle;
        menu.totalStarsText = totalStars;

        // Save prefab and keep scene instance linked
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, MenuPrefabPath, InteractionMode.UserAction);

        // Wire LevelManager.mainMenuPanel
        Undo.RecordObject(lm, "Assign MainMenuPanel");
        lm.mainMenuPanel = root.GetComponent<MainMenuPanel>();
        EditorUtility.SetDirty(lm);

        // Keep hidden in Edit Mode so Scene view stays unobstructed
        root.SetActive(false);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(lm.gameObject.scene);
        EditorSceneManager.SaveScene(lm.gameObject.scene);

        Debug.Log("MainMenuPanel and LevelCardButton prefab created, wired to LevelManager, and scene saved.");
    }

    static LevelCardButton CreateLevelCardPrefab(Sprite starSprite)
    {
        var go = new GameObject("LevelCardButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LevelCardButton));
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = CardSize;

        var bg = go.GetComponent<Image>();
        bg.color = new Color(0.11f, 0.20f, 0.31f, 1f);

        var accent = MakePanel(go.transform, "AccentBar",
            new Vector2(0f, CardSize.y * 0.5f - 3f), new Vector2(CardSize.x, 6f), AccentColor);
        var accentImg = accent.GetComponent<Image>();
        accentImg.raycastTarget = false;

        var numText = MakeText(go.transform, "NumberText", "01", 32, FontStyles.Bold, Color.white,
            new Vector2(0f, 44f), new Vector2(180f, 40f));
        var nameText = MakeText(go.transform, "NameText", "Dry Creek", 18, FontStyles.Bold, Color.white,
            new Vector2(0f, 8f), new Vector2(195f, 30f));
        var infoText = MakeText(go.transform, "InfoText", "Goal: 300", 15, FontStyles.Normal, SubtitleColor,
            new Vector2(0f, -20f), new Vector2(190f, 24f));

        // 3 star icons along the bottom of the card
        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var sGo = new GameObject("Star" + (i + 1), typeof(RectTransform), typeof(Image));
            sGo.transform.SetParent(go.transform, false);
            var sRt = sGo.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = new Vector2((i - 1) * 34f, -54f);
            sRt.sizeDelta = StarSize;
            var sImg = sGo.GetComponent<Image>();
            sImg.sprite = starSprite;
            sImg.color = StarGold;
            sImg.raycastTarget = false;
            stars[i] = sImg;
        }

        var card = go.GetComponent<LevelCardButton>();
        card.button = go.GetComponent<Button>();
        card.backgroundImage = bg;
        card.accentBar = accentImg;
        card.numberText = numText;
        card.nameText = nameText;
        card.infoText = infoText;
        card.starImages = stars;

        var saved = PrefabUtility.SaveAsPrefabAsset(go, CardPrefabPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<LevelCardButton>();
    }

    // Generates a clean 5-point star sprite so stars render identically without needing special font glyphs.
    static Sprite EnsureStarSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(StarIconPath);
        if (existing != null) return existing;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var center = new Vector2(size * 0.5f, size * 0.5f);
        float outerR = size * 0.45f;
        float innerR = outerR * 0.42f;

        Vector2[] poly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
            float r = (i % 2 == 0) ? outerR : innerR;
            poly[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
        }

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = PointInPolygon(new Vector2(x + 0.5f, y + 0.5f), poly);
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        File.WriteAllBytes(StarIconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(StarIconPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(StarIconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(StarIconPath);
    }

    static bool PointInPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            bool intersect = ((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                             (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y + 0.0001f) + poly[i].x);
            if (intersect) inside = !inside;
        }
        return inside;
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
