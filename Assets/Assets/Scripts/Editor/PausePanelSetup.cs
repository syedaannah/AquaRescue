using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor builder: creates the styled PausePanel prefab (Resume, Music ON/OFF, Main Menu),
// wires GameManager.pausePanel, updates TopHudBar to include the Pause button, and saves the scene.
public static class PausePanelSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string PrefabPath = "Assets/Prefabs/PausePanel.prefab";

    static readonly Vector2 CardSize = new Vector2(440f, 390f);
    static readonly Vector2 ButtonSize = new Vector2(300f, 60f);

    static readonly Color BackdropColor = new Color(0.02f, 0.06f, 0.12f, 0.78f);
    static readonly Color CardColor = new Color(0.08f, 0.15f, 0.24f, 0.97f);
    static readonly Color AccentColor = new Color(0.22f, 0.74f, 0.97f, 1f);
    static readonly Color ResumeColor = new Color(0.05f, 0.65f, 0.91f, 1f);
    static readonly Color MusicOnColor = new Color(0.14f, 0.56f, 0.42f, 1f);
    static readonly Color MenuColor = new Color(1f, 1f, 1f, 0.14f);

    [MenuItem("Aqua Rescue/Create Pause Panel")]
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

        // Remove any previous PausePanel so rebuilding leaves no duplicates.
        var existing = Object.FindFirstObjectByType<PausePanel>(FindObjectsInactive.Include);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        // Full-screen dimmed backdrop
        var root = new GameObject("PausePanel", typeof(RectTransform), typeof(Image), typeof(PausePanel));
        root.transform.SetParent(canvas.transform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = BackdropColor;
        root.transform.SetAsLastSibling();

        // Centered card
        var card = MakePanel(root.transform, "Card", Vector2.zero, CardSize, CardColor);
        var accent = MakePanel(card.transform, "AccentBar",
            new Vector2(0f, CardSize.y * 0.5f - 4f), new Vector2(CardSize.x, 8f), AccentColor);
        accent.GetComponent<Image>().raycastTarget = false;

        MakeText(card.transform, "TitleText", "PAUSED", 38, FontStyles.Bold, Color.white,
            new Vector2(0f, 126f), new Vector2(360f, 54f));

        var resumeGo = MakeButton(card.transform, "ResumeButton", "Resume", new Vector2(0f, 36f), ButtonSize, ResumeColor);
        var musicGo = MakeButton(card.transform, "MusicToggleButton", "Music: ON", new Vector2(0f, -44f), ButtonSize, MusicOnColor);
        var menuGo = MakeButton(card.transform, "MainMenuButton", "Main Menu", new Vector2(0f, -124f), ButtonSize, MenuColor);

        // Wire PausePanel component
        var pause = root.GetComponent<PausePanel>();
        pause.panelRoot = root;
        pause.resumeButton = resumeGo.GetComponent<Button>();
        pause.musicToggleButton = musicGo.GetComponent<Button>();
        pause.musicButtonBg = musicGo.GetComponent<Image>();
        pause.musicButtonLabel = musicGo.GetComponentInChildren<TextMeshProUGUI>(true);
        pause.mainMenuButton = menuGo.GetComponent<Button>();

        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.UserAction);

        Undo.RecordObject(gm, "Assign PausePanel");
        gm.pausePanel = root.GetComponent<PausePanel>();
        EditorUtility.SetDirty(gm);

        root.SetActive(false);

        // Ensure TopHudBar also has the updated Coins/Income spacing and the Pause button wired.
        var hud = Object.FindFirstObjectByType<TopHudBar>(FindObjectsInactive.Include);
        if (hud == null || hud.pauseButton == null)
            TopHudAndWeatherSetup.Build();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
        EditorSceneManager.SaveScene(gm.gameObject.scene);

        Debug.Log("PausePanel created, saved as " + PrefabPath + ", wired to GameManager & TopHudBar, and scene saved.");
    }

    static GameObject MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor)
    {
        var go = MakePanel(parent, name, pos, size, bgColor);
        go.AddComponent<Button>();
        var txt = MakeText(go.transform, "Label", label, 23, FontStyles.Bold, Color.white, Vector2.zero, size);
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
