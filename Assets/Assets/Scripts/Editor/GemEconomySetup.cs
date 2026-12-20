using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// One-click editor setup: creates GemWallet.prefab, adds Gems display to MainMenuPanel & LevelResultPanel,
// applies balanced startingCoins / wheelCostMultiplier / incomeMultiplier to all 10 LevelData assets, and saves.
public static class GemEconomySetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string GemWalletPrefabPath = "Assets/Prefabs/GemWallet.prefab";
    const string LevelsFolder = "Assets/Config/Levels";

    static readonly Color PillColor = new Color(1f, 1f, 1f, 0.09f);
    static readonly Color GemPillColor = new Color(0.55f, 0.36f, 0.96f, 0.22f);
    static readonly Color GemTextColor = new Color(0.80f, 0.72f, 1f, 1f);

    struct EconomyRow
    {
        public double StartingCoins;
        public float CostMult;
        public float IncomeMult;
        public EconomyRow(double start, float cost, float inc)
        {
            StartingCoins = start;
            CostMult = cost;
            IncomeMult = inc;
        }
    }

    // Matches LevelDataGenerator so every level's first wheel is immediately affordable at start.
    static readonly EconomyRow[] Balancing =
    {
        new EconomyRow( 50, 1.00f, 1.00f),
        new EconomyRow( 60, 1.15f, 1.10f),
        new EconomyRow( 70, 1.30f, 1.20f),
        new EconomyRow( 80, 1.50f, 1.35f),
        new EconomyRow( 95, 1.75f, 1.50f),
        new EconomyRow(110, 2.00f, 1.70f),
        new EconomyRow(125, 2.30f, 1.90f),
        new EconomyRow(140, 2.60f, 2.15f),
        new EconomyRow(160, 3.00f, 2.45f),
        new EconomyRow(180, 3.40f, 2.80f),
    };

    [MenuItem("Aqua Rescue/Setup Gems & Economy")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        EnsureGemWallet();
        UpdateMainMenuGems();
        UpdateResultPanelGems();
        UpdateLevelAssets();

        AssetDatabase.SaveAssets();
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log("Gems & Economy setup complete: GemWallet.prefab created, MainMenu & ResultPanel updated, 10 LevelData assets balanced.");
    }

    static void EnsureGemWallet()
    {
        var existing = Object.FindFirstObjectByType<GemWallet>();
        if (existing != null) return;

        var go = new GameObject("GemWallet", typeof(GemWallet));
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, GemWalletPrefabPath, InteractionMode.UserAction);
    }

    static void UpdateMainMenuGems()
    {
        var menu = Object.FindFirstObjectByType<MainMenuPanel>(FindObjectsInactive.Include);
        if (menu == null)
        {
            Debug.LogWarning("GemEconomySetup: MainMenuPanel not found in scene.");
            return;
        }

        Transform frame = menu.transform.Find("Frame");
        if (frame == null) return;

        // Shift StarsPill left and place GemsPill beside it with a clean gap.
        Transform starsPill = frame.Find("StarsPill");
        if (starsPill != null)
        {
            var rt = starsPill.GetComponent<RectTransform>();
            Undo.RecordObject(rt, "Move StarsPill");
            rt.anchoredPosition = new Vector2(-128f, 165f);
            EditorUtility.SetDirty(rt);
        }

        Transform existingGemPill = frame.Find("GemsPill");
        if (existingGemPill != null) Undo.DestroyObjectImmediate(existingGemPill.gameObject);

        var pill = MakePanel(frame, "GemsPill", new Vector2(128f, 165f), new Vector2(220f, 44f), GemPillColor);
        var gemTmp = MakeText(pill.transform, "TotalGemsText", "Gems: 0", 20, FontStyles.Bold, GemTextColor,
            Vector2.zero, new Vector2(204f, 36f));

        Undo.RecordObject(menu, "Wire MainMenuPanel Gems");
        menu.totalGemsText = gemTmp;
        EditorUtility.SetDirty(menu);

        PrefabUtility.ApplyPrefabInstance(menu.gameObject, InteractionMode.UserAction);
    }

    static void UpdateResultPanelGems()
    {
        var result = Object.FindFirstObjectByType<LevelResultPanel>(FindObjectsInactive.Include);
        if (result == null)
        {
            Debug.LogWarning("GemEconomySetup: LevelResultPanel not found in scene.");
            return;
        }

        Transform card = result.transform.Find("Card");
        if (card == null) return;

        // Nudge stars slightly up and summary tiles slightly down for clean breathing room around the Gems pill.
        for (int i = 1; i <= 3; i++)
        {
            Transform star = card.Find("Star" + i);
            if (star != null) SetAnchoredY(star.GetComponent<RectTransform>(), 64f);
        }
        Transform earned = card.Find("EarnedTile");
        if (earned != null) SetAnchoredY(earned.GetComponent<RectTransform>(), -62f);
        Transform timeLeft = card.Find("TimeLeftTile");
        if (timeLeft != null) SetAnchoredY(timeLeft.GetComponent<RectTransform>(), -62f);
        Transform menuBtn = card.Find("MainMenuButton");
        if (menuBtn != null) SetAnchoredY(menuBtn.GetComponent<RectTransform>(), -174f);
        Transform replayBtn = card.Find("PlayAgainButton");
        if (replayBtn != null) SetAnchoredY(replayBtn.GetComponent<RectTransform>(), -174f);
        Transform nextBtn = card.Find("NextLevelButton");
        if (nextBtn != null) SetAnchoredY(nextBtn.GetComponent<RectTransform>(), -174f);

        Transform oldGems = card.Find("GemsTile");
        if (oldGems != null) Undo.DestroyObjectImmediate(oldGems.gameObject);

        var gemsTile = MakePanel(card, "GemsTile", new Vector2(0f, 10f), new Vector2(270f, 38f), GemPillColor);
        var gemsTmp = MakeText(gemsTile.transform, "GemsValue", "+20 Gems", 19, FontStyles.Bold, GemTextColor,
            Vector2.zero, new Vector2(252f, 32f));

        Undo.RecordObject(result, "Wire LevelResultPanel Gems");
        result.gemsTile = gemsTile;
        result.gemsValueText = gemsTmp;
        EditorUtility.SetDirty(result);

        PrefabUtility.ApplyPrefabInstance(result.gameObject, InteractionMode.UserAction);
    }

    static void UpdateLevelAssets()
    {
        for (int i = 0; i < Balancing.Length; i++)
        {
            string path = LevelsFolder + "/Level_" + (i + 1).ToString("00") + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (asset == null) continue;

            asset.startingCoins = Balancing[i].StartingCoins;
            asset.wheelCostMultiplier = Balancing[i].CostMult;
            asset.incomeMultiplier = Balancing[i].IncomeMult;
            EditorUtility.SetDirty(asset);
        }
    }

    static void SetAnchoredY(RectTransform rt, float y)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "Adjust Card Spacing");
        Vector2 p = rt.anchoredPosition;
        p.y = y;
        rt.anchoredPosition = p;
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
}
