using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

// Menu: Aqua Rescue > Build Greybox Scene. Builds the whole 3D prototype scene in one click.
public static class AquaRescueSetup
{
    const string ScenePath = "Assets/Scenes/AquaRescue.unity";

    [MenuItem("Aqua Rescue/Build Greybox Scene")]
    public static void Build()
    {
        foreach (var f in new[] { "Assets/Scenes", "Assets/Materials", "Assets/Config" })
            if (!AssetDatabase.IsValidFolder(f))
                AssetDatabase.CreateFolder("Assets", Path.GetFileName(f));

        GameConfig cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Config/GameConfig.asset");
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(cfg, "Assets/Config/GameConfig.asset");
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera cam = Camera.main;
        cam.transform.position = new Vector3(0f, 9f, -10f);
        cam.transform.rotation = Quaternion.Euler(42f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.6f, 0.8f, 0.95f);
        Light sun = Object.FindFirstObjectByType<Light>();

        // Ground + river
        Prim("Ground", PrimitiveType.Cube, new Vector3(0, -0.25f, 0), new Vector3(26, 0.5f, 18), Mat("Grass", new Color(0.35f, 0.65f, 0.3f)));
        Prim("River", PrimitiveType.Cube, new Vector3(0, 0.02f, 0), new Vector3(26, 0.1f, 5), Mat("Water", new Color(0.2f, 0.5f, 0.9f)));
        var foamMat = Mat("Foam", new Color(0.9f, 0.95f, 1f));
        for (int i = 0; i < 12; i++)
        {
            var foam = Prim("Foam" + i, PrimitiveType.Cube,
                new Vector3(Random.Range(-12f, 12f), 0.1f, Random.Range(-2f, 2f)), new Vector3(0.5f, 0.05f, 0.2f), foamMat);
            foam.AddComponent<FlowDrifter>();
        }

        // Wheel slots
        Color[] levelColors = {
            new Color(0.75f, 0.6f, 0.4f), new Color(0.9f, 0.7f, 0.3f), new Color(0.95f, 0.5f, 0.2f),
            new Color(0.9f, 0.3f, 0.3f), new Color(0.7f, 0.3f, 0.9f) };
        var padMat = Mat("Pad", new Color(0.6f, 0.6f, 0.65f));
        var wheelMat = Mat("Wheel", new Color(0.75f, 0.6f, 0.4f));
        var slots = new WheelSlot[4];
        for (int i = 0; i < slots.Length; i++)
        {
            float x = -4.5f + i * 3f;
            var root = new GameObject("Slot" + (i + 1));
            root.transform.position = new Vector3(x, 0f, 0f);
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.9f, 0);
            box.size = new Vector3(2.6f, 2.2f, 2.6f);

            var pad = Prim("Pad", PrimitiveType.Cube, Vector3.zero, new Vector3(2.4f, 0.3f, 2.4f), padMat);
            pad.transform.SetParent(root.transform, false);
            pad.transform.localPosition = new Vector3(0, 0.15f, 0);

            var pivot = new GameObject("WheelPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0, 1.1f, 0);

            var rend = new System.Collections.Generic.List<Renderer>();
            var disc = Prim("Disc", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.8f, 0.25f, 1.8f), wheelMat);
            disc.transform.SetParent(pivot.transform, false);
            disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
            rend.Add(disc.GetComponent<Renderer>());
            foreach (var size in new[] { new Vector3(2.0f, 0.15f, 0.6f), new Vector3(0.15f, 2.0f, 0.6f) })
            {
                var spoke = Prim("Spoke", PrimitiveType.Cube, Vector3.zero, size, wheelMat);
                spoke.transform.SetParent(pivot.transform, false);
                rend.Add(spoke.GetComponent<Renderer>());
            }

            var label = Feedback.CreateWorldText("Label", root.transform, new Vector3(x, 2.8f, 0), 0.07f, Color.white);

            var slot = root.AddComponent<WheelSlot>();
            slot.config = cfg;
            slot.wheelPivot = pivot.transform;
            slot.label = label;
            slot.wheelRenderers = rend.ToArray();
            slot.levelColors = levelColors;
            slots[i] = slot;
        }

        // Particle burst template
        var psGo = new GameObject("CoinBurst");
        var ps = psGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = 0.8f;
        main.startSpeed = 4f;
        main.startSize = 0.25f;
        main.gravityModifier = 1f;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        var pMat = new Material(shader);
        AssetDatabase.CreateAsset(pMat, "Assets/Materials/Burst.mat");
        psGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = pMat;
        ps.Stop();

        // UI
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }
        Transform ct = canvasGo.transform;

        var flash = new GameObject("Flash", typeof(RectTransform), typeof(Image));
        flash.transform.SetParent(ct, false);
        Stretch(flash.GetComponent<RectTransform>());
        var flashImg = flash.GetComponent<Image>();
        flashImg.color = Color.clear;
        flashImg.raycastTarget = false;

        var moneyT = Txt(ct, "Money", "Coins: 0", 44, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(30, -20), new Vector2(600, 60));
        var incomeT = Txt(ct, "Income", "Income: +0/s", 30, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(30, -80), new Vector2(600, 50));
        var goalT = Txt(ct, "Goal", "", 30, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(-250, -20), new Vector2(500, 50));
        var timerT = Txt(ct, "Timer", "", 44, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(-250, -65), new Vector2(500, 60));
        var weatherT = Txt(ct, "Weather", "Weather: Clear", 30, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-30, -20), new Vector2(650, 50));
        var hintT = Txt(ct, "Hint", "", 30, TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(-400, 30), new Vector2(800, 60));

        // Managers
        var sys = new GameObject("GameSystems");
        var eco = sys.AddComponent<EconomyManager>();
        var weather = sys.AddComponent<WeatherSystem>();
        var fb = sys.AddComponent<Feedback>();
        var gm = sys.AddComponent<GameManager>();
        eco.config = cfg; eco.slots = slots;
        weather.config = cfg; weather.sun = sun;
        fb.config = cfg; fb.burst = ps; fb.flashImage = flashImg; fb.camTransform = cam.transform;

        var restartBtn = Btn(ct, "RestartButton", "Restart", new Vector2(1, 1), new Vector2(-30, -80), new Vector2(200, 55));
        var offlineBtn = Btn(ct, "OfflineButton", "Test: +1h offline", new Vector2(1, 0), new Vector2(-30, 30), new Vector2(300, 55));
        UnityEventTools.AddPersistentListener(restartBtn.onClick, gm.Restart);
        UnityEventTools.AddPersistentListener(offlineBtn.onClick, eco.SimulateOfflineHour);

        var panel = new GameObject("ResultPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(ct, false);
        Stretch(panel.GetComponent<RectTransform>());
        panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.7f);
        var title = Txt(panel.transform, "Title", "", 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(-500, 40), new Vector2(1000, 250));
        var again = Btn(panel.transform, "PlayAgain", "Play again", new Vector2(0.5f, 0.5f), new Vector2(-125, -150), new Vector2(250, 70));
        UnityEventTools.AddPersistentListener(again.onClick, gm.Restart);

        gm.config = cfg; gm.economy = eco; gm.weather = weather; gm.cam = cam;
        gm.moneyText = moneyT; gm.incomeText = incomeT; gm.goalText = goalT; gm.timerText = timerT;
        gm.weatherText = weatherT; gm.hintText = hintT; gm.resultTitle = title; gm.resultPanel = panel;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Aqua Rescue scene built. Press Play!");
    }


    static GameObject Prim(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (name != "Ground" && name != "River") Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Material Mat(string name, Color c)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        m = new Material(shader);
        m.color = c;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static Text Txt(Transform parent, string name, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = box;
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text; t.fontSize = size; t.alignment = align;
        t.color = Color.white; t.raycastTarget = false;
        return t;
    }

    static Button Btn(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.15f, 0.85f);
        var t = Txt(go.transform, "Label", label, 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        Stretch(t.GetComponent<RectTransform>());
        return go.GetComponent<Button>();
    }
}
