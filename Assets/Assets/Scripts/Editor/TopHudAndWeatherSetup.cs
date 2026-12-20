using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor builder: creates the dark-slate TopHudBar prefab (timer left, coins/income + progress bar center,
// Replay/Menu buttons right), hides old overlapping legacy HUD texts, and adds Cloud + Rain FX for WeatherSystem.
public static class TopHudAndWeatherSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string HudPrefabPath = "Assets/Prefabs/TopHudBar.prefab";
    const string MaterialsFolder = "Assets/Materials";
    const string CloudMatPath = "Assets/Materials/Cloud.mat";
    const string RainMatPath = "Assets/Materials/RainDrop.mat";

    const float BarHeight = 104f;
    static readonly Color BarColor = new Color(0.06f, 0.12f, 0.20f, 0.90f);
    static readonly Color AccentColor = new Color(0.22f, 0.74f, 0.97f, 1f);
    static readonly Color PillColor = new Color(1f, 1f, 1f, 0.08f);
    static readonly Color TrackColor = new Color(1f, 1f, 1f, 0.14f);
    static readonly Color GoalGold = new Color(0.99f, 0.77f, 0.22f, 1f);
    static readonly Color IncomeMint = new Color(0.35f, 0.90f, 0.56f, 1f);
    static readonly Color LabelMuted = new Color(0.68f, 0.78f, 0.90f, 1f);
    static readonly Color SecondaryBtn = new Color(1f, 1f, 1f, 0.15f);
    static readonly Color PrimaryBtn = new Color(0.05f, 0.65f, 0.91f, 1f);

    [MenuItem("Aqua Rescue/Build Top HUD & Weather FX")]
    public static void Build()
    {
        var gm = Object.FindFirstObjectByType<GameManager>();
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var weather = Object.FindFirstObjectByType<WeatherSystem>();
        if (gm == null || canvas == null)
        {
            EditorUtility.DisplayDialog(
                "Missing Scene Objects",
                "Open AquaRescue.unity first (needs a Canvas and GameManager).",
                "OK");
            return;
        }

        BuildTopHud(gm, canvas);
        if (weather != null) BuildWeatherFx(weather);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
        EditorSceneManager.SaveScene(gm.gameObject.scene);

        Debug.Log("TopHudBar created, legacy top HUD hidden, and Cloud/Rain Weather FX wired.");
    }

    static void BuildTopHud(GameManager gm, Canvas canvas)
    {
        // Replace existing TopHudBar cleanly if re-run
        var existing = Object.FindFirstObjectByType<TopHudBar>(FindObjectsInactive.Include);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        // Hide old overlapping legacy white HUD elements (keep GameManager references non-null!)
        HideLegacy(gm.moneyText != null ? gm.moneyText.gameObject : null);
        HideLegacy(gm.incomeText != null ? gm.incomeText.gameObject : null);
        HideLegacy(gm.goalText != null ? gm.goalText.gameObject : null);
        HideLegacy(gm.timerText != null ? gm.timerText.gameObject : null);
        HideLegacy(gm.weatherText != null ? gm.weatherText.gameObject : null);
        Transform oldRestart = canvas.transform.Find("RestartButton");
        if (oldRestart != null) HideLegacy(oldRestart.gameObject);

        // Root bar stretched across the top edge
        var root = new GameObject("TopHudBar", typeof(RectTransform), typeof(Image), typeof(TopHudBar));
        root.transform.SetParent(canvas.transform, false);
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0f, 1f);
        rootRt.anchorMax = new Vector2(1f, 1f);
        rootRt.pivot = new Vector2(0.5f, 1f);
        rootRt.anchoredPosition = Vector2.zero;
        rootRt.sizeDelta = new Vector2(0f, BarHeight);
        root.GetComponent<Image>().color = BarColor;

        // Place behind menus (MainMenuPanel / LevelIntroPanel / LevelResultPanel) so menus cover the bar cleanly.
        int menuSibling = FindEarliestMenuSiblingIndex(canvas.transform);
        root.transform.SetSiblingIndex(menuSibling);

        // Crisp aqua bottom border
        var border = new GameObject("BottomAccent", typeof(RectTransform), typeof(Image));
        border.transform.SetParent(root.transform, false);
        var borderRt = border.GetComponent<RectTransform>();
        borderRt.anchorMin = new Vector2(0f, 0f);
        borderRt.anchorMax = new Vector2(1f, 0f);
        borderRt.pivot = new Vector2(0.5f, 0f);
        borderRt.anchoredPosition = Vector2.zero;
        borderRt.sizeDelta = new Vector2(0f, 3f);
        var borderImg = border.GetComponent<Image>();
        borderImg.color = AccentColor;
        borderImg.raycastTarget = false;

        // LEFT: Timer pill + Weather badge
        var timerPill = MakeAnchoredPanel(root.transform, "TimerPill",
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(138f, 68f), PillColor);
        MakeText(timerPill.transform, "Caption", "TIMER", 12, FontStyles.Bold, LabelMuted,
            new Vector2(0f, 18f), new Vector2(120f, 18f));
        var timerTmp = MakeText(timerPill.transform, "TimerValue", "2:00", 30, FontStyles.Bold, Color.white,
            new Vector2(0f, -8f), new Vector2(124f, 36f));

        var weatherPill = MakeAnchoredPanel(root.transform, "WeatherBadge",
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(174f, 0f), new Vector2(168f, 52f), new Color(0.85f, 0.60f, 0.14f, 0.9f));
        var weatherTmp = MakeText(weatherPill.transform, "WeatherValue", "SUN x1", 17, FontStyles.Bold, Color.white,
            Vector2.zero, new Vector2(156f, 40f));

        // CENTER: Coins & Income row + Goal Progress Bar
        var centerGroup = MakeAnchoredPanel(root.transform, "CenterStats",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 82f), Color.clear);
        centerGroup.GetComponent<Image>().raycastTarget = false;

        var levelTagTmp = MakeText(centerGroup.transform, "LevelTag", "Lv 1 · Dry Creek", 14, FontStyles.Bold, LabelMuted,
            new Vector2(0f, 30f), new Vector2(580f, 20f));
        var coinsTmp = MakeText(centerGroup.transform, "CoinsValue", "Coins: 50", 26, FontStyles.Bold, GoalGold,
            new Vector2(-148f, 4f), new Vector2(260f, 32f));
        coinsTmp.alignment = TextAlignmentOptions.Right;
        var incomeTmp = MakeText(centerGroup.transform, "IncomeValue", "+0/s", 22, FontStyles.Bold, IncomeMint,
            new Vector2(132f, 4f), new Vector2(220f, 30f));
        incomeTmp.alignment = TextAlignmentOptions.Left;

        var trackGo = MakeAnchoredPanel(centerGroup.transform, "ProgressTrack",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(520f, 24f), TrackColor);
        var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(trackGo.transform, false);
        Stretch(fillGo.GetComponent<RectTransform>());
        var fillImg = fillGo.GetComponent<Image>();
        fillImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 0f;
        fillImg.color = PrimaryBtn;
        fillImg.raycastTarget = false;

        var goalTmp = MakeText(trackGo.transform, "GoalValue", "Goal: 0 / 300", 15, FontStyles.Bold, Color.white,
            Vector2.zero, new Vector2(500f, 22f));

        // RIGHT: Pause, Replay & Menu buttons in the top-right corner
        var menuBtnGo = MakeButton(root.transform, "MenuButton", "Menu",
            new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(98f, 48f), SecondaryBtn);
        var replayBtnGo = MakeButton(root.transform, "ReplayButton", "Replay",
            new Vector2(1f, 0.5f), new Vector2(-130f, 0f), new Vector2(110f, 48f), SecondaryBtn);
        var pauseBtnGo = MakeButton(root.transform, "PauseButton", "Pause",
            new Vector2(1f, 0.5f), new Vector2(-250f, 0f), new Vector2(108f, 48f), PrimaryBtn);

        // Wire TopHudBar component
        var hud = root.GetComponent<TopHudBar>();
        hud.timerText = timerTmp;
        hud.weatherBadgeBg = weatherPill.GetComponent<Image>();
        hud.weatherText = weatherTmp;
        hud.levelTagText = levelTagTmp;
        hud.coinsText = coinsTmp;
        hud.incomeText = incomeTmp;
        hud.goalText = goalTmp;
        hud.progressFill = fillImg;
        hud.pauseButton = pauseBtnGo.GetComponent<Button>();
        hud.replayButton = replayBtnGo.GetComponent<Button>();
        hud.menuButton = menuBtnGo.GetComponent<Button>();

        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, HudPrefabPath, InteractionMode.UserAction);
    }

    static void BuildWeatherFx(WeatherSystem weather)
    {
        Undo.RecordObject(weather, "Wire Weather FX");
        weather.skyCamera = Camera.main;

        // Soft floating clouds overhead (visible during Cloudy & Rain)
        if (weather.cloudGroup == null)
        {
            var existingClouds = GameObject.Find("WeatherClouds");
            if (existingClouds != null) Undo.DestroyObjectImmediate(existingClouds);

            var cloudMat = EnsureUnlitMaterial(CloudMatPath, new Color(0.92f, 0.94f, 0.97f, 1f));
            var clouds = new GameObject("WeatherClouds");
            clouds.transform.position = new Vector3(0f, 7.2f, 0f);

            Vector3[] positions =
            {
                new Vector3(-7f, 0f, 2f),
                new Vector3(-1f, 0.5f, 3f),
                new Vector3(5.5f, 0.2f, 2.2f),
                new Vector3(2.2f, -0.3f, -2.2f),
            };
            Vector3[] scales =
            {
                new Vector3(3.6f, 1.1f, 2.0f),
                new Vector3(4.5f, 1.3f, 2.4f),
                new Vector3(3.9f, 1.1f, 2.1f),
                new Vector3(3.2f, 1.0f, 1.8f),
            };

            for (int i = 0; i < positions.Length; i++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = "CloudPuff" + (i + 1);
                puff.transform.SetParent(clouds.transform, false);
                puff.transform.localPosition = positions[i];
                puff.transform.localScale = scales[i];
                Object.DestroyImmediate(puff.GetComponent<Collider>());
                var rend = puff.GetComponent<Renderer>();
                rend.sharedMaterial = cloudMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            clouds.SetActive(false);
            weather.cloudGroup = clouds;
        }

        // Falling rain particles (plays during Rain only)
        if (weather.rainParticles == null)
        {
            var existingRain = GameObject.Find("WeatherRain");
            if (existingRain != null) Undo.DestroyObjectImmediate(existingRain);

            var rainGo = new GameObject("WeatherRain");
            rainGo.transform.position = new Vector3(0f, 9f, 0f);
            var ps = rainGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 14f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.68f, 0.84f, 1f, 0.85f);
            main.maxParticles = 400;

            var emission = ps.emission;
            emission.rateOverTime = 220f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 14f, 0.5f);
            // Rotating +90° around X aims local +Z straight down (-Y) so rain falls vertically.
            rainGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var psr = rainGo.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 6f;
            psr.sharedMaterial = EnsureParticleMaterial(RainMatPath);
            ps.Stop();

            weather.rainParticles = ps;
        }

        EditorUtility.SetDirty(weather);
    }

    static Material EnsureUnlitMaterial(string path, Color color)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        m = new Material(shader);
        m.color = color;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material EnsureParticleMaterial(string path)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        m = new Material(shader);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static int FindEarliestMenuSiblingIndex(Transform canvas)
    {
        int idx = canvas.childCount;
        foreach (string menuName in new[] { "LevelIntroPanel", "LevelResultPanel", "MainMenuPanel" })
        {
            Transform t = canvas.Find(menuName);
            if (t != null) idx = Mathf.Min(idx, t.GetSiblingIndex());
        }
        return idx;
    }

    static void HideLegacy(GameObject go)
    {
        if (go == null) return;
        Undo.RecordObject(go, "Hide Legacy HUD Element");
        go.SetActive(false);
        EditorUtility.SetDirty(go);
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

    static GameObject MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor)
    {
        var go = MakeAnchoredPanel(parent, name, anchor, anchor, pos, size, bgColor);
        go.AddComponent<Button>();
        var txt = MakeText(go.transform, "Label", label, 20, FontStyles.Bold, Color.white, Vector2.zero, size);
        Stretch(txt.GetComponent<RectTransform>());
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
