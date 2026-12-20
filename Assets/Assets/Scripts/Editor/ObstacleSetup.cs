using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// One-click editor builder: creates 4 Obstacle prefabs + 4 ObstacleData assets,
// a crisp WarningIcon sprite, ObstacleWarningUI banner below TopHudBar, and ObstacleSpawner.prefab.
public static class ObstacleSetup
{
    const string ConfigFolder = "Assets/Config";
    const string ObstaclesFolder = "Assets/Config/Obstacles";
    const string PrefabsFolder = "Assets/Prefabs";
    const string MaterialsFolder = "Assets/Materials";
    const string UIFolder = "Assets/UI";

    const string WarningIconPath = "Assets/UI/WarningIcon.png";
    const string WarningPrefabPath = "Assets/Prefabs/ObstacleWarningUI.prefab";
    const string SpawnerPrefabPath = "Assets/Prefabs/ObstacleSpawner.prefab";

    [MenuItem("Aqua Rescue/Setup Obstacles")]
    public static void Build()
    {
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog(
                "Missing Canvas",
                "Open AquaRescue.unity first (needs a Canvas).",
                "OK");
            return;
        }

        EnsureFolder("Assets", "Config");
        EnsureFolder(ConfigFolder, "Obstacles");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets", "UI");

        Sprite warningSprite = EnsureWarningIcon();

        GameObject floodPrefab = CreateFloodPrefab();
        GameObject debrisPrefab = CreateDebrisPrefab();
        GameObject leakPrefab = CreateLeakPrefab();
        GameObject droughtPrefab = CreateDroughtPrefab();

        ObstacleData debrisData = CreateObstacleAsset(
            "Obstacle_Debris.asset", "River Debris", debrisPrefab, 24f, 0f, 1,
            "DEBRIS! Click floating logs before they block a wheel!",
            new Color(0.86f, 0.54f, 0.14f, 0.96f), 0f, 2.6f);

        ObstacleData leakData = CreateObstacleAsset(
            "Obstacle_Leak.asset", "Pipe Leak", leakPrefab, 28f, 0f, 2,
            "PIPE LEAK! Click the pulsing red leak to stop coin drain!",
            new Color(0.88f, 0.24f, 0.24f, 0.96f), 8f, 0f);

        ObstacleData floodData = CreateObstacleAsset(
            "Obstacle_Flood.asset", "Flash Flood", floodPrefab, 30f, 8f, 3,
            "FLOOD! A river pad is temporarily disabled!",
            new Color(0.14f, 0.52f, 0.88f, 0.96f), 0f, 0f);

        ObstacleData droughtData = CreateObstacleAsset(
            "Obstacle_Drought.asset", "Sudden Drought", droughtPrefab, 35f, 10f, 4,
            "DROUGHT! River flow dropped — income reduced!",
            new Color(0.90f, 0.44f, 0.14f, 0.96f), 0f, 0f);

        ObstacleData[] allData = { debrisData, leakData, floodData, droughtData };

        var warningBanner = CreateWarningBanner(canvas.transform, warningSprite);
        CreateOrUpdateSpawner(allData, warningBanner);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);

        Debug.Log("Obstacles setup complete: 4 prefabs, 4 ObstacleData assets, warning banner, and ObstacleSpawner wired.");
    }

    static GameObject CreateFloodPrefab()
    {
        var mat = MakeMat("Obs_Flood", new Color(0.12f, 0.48f, 0.92f, 0.72f), 0.1f, 0.75f, true);
        var root = new GameObject("Obstacle_Flood", typeof(FloodObstacle));

        var surge = GameObject.CreatePrimitive(PrimitiveType.Cube);
        surge.name = "FloodSurge";
        surge.transform.SetParent(root.transform, false);
        surge.transform.localScale = new Vector3(2.8f, 1.0f, 2.8f);
        Object.DestroyImmediate(surge.GetComponent<Collider>());
        surge.GetComponent<Renderer>().sharedMaterial = mat;

        var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsFolder + "/Obstacle_Flood.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }

    static GameObject CreateDebrisPrefab()
    {
        var logMat = MakeMat("Obs_DebrisLog", new Color(0.36f, 0.22f, 0.11f, 1f), 0f, 0.15f, false);
        var mossMat = MakeMat("Obs_DebrisMoss", new Color(0.28f, 0.46f, 0.20f, 1f), 0f, 0.15f, false);

        var root = new GameObject("Obstacle_Debris");
        var col = root.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(1.5f, 1.2f, 1.3f);

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        root.AddComponent<DebrisObstacle>();

        var log1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        log1.name = "LogA";
        log1.transform.SetParent(root.transform, false);
        log1.transform.localRotation = Quaternion.Euler(0f, 22f, 90f);
        log1.transform.localScale = new Vector3(0.45f, 0.78f, 0.45f);
        Object.DestroyImmediate(log1.GetComponent<Collider>());
        log1.GetComponent<Renderer>().sharedMaterial = logMat;

        var log2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        log2.name = "LogB";
        log2.transform.SetParent(root.transform, false);
        log2.transform.localPosition = new Vector3(0.1f, 0.22f, 0.15f);
        log2.transform.localRotation = Quaternion.Euler(14f, -35f, 82f);
        log2.transform.localScale = new Vector3(0.32f, 0.65f, 0.32f);
        Object.DestroyImmediate(log2.GetComponent<Collider>());
        log2.GetComponent<Renderer>().sharedMaterial = mossMat;

        var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsFolder + "/Obstacle_Debris.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }

    static GameObject CreateLeakPrefab()
    {
        var redMat = MakeMat("Obs_LeakRed", new Color(0.92f, 0.20f, 0.20f, 1f), 0.2f, 0.65f, false);
        var sprayMat = MakeMat("Obs_LeakSpray", new Color(0.45f, 0.85f, 1f, 0.85f), 0f, 0.85f, true);

        var root = new GameObject("Obstacle_Leak");
        var col = root.AddComponent<SphereCollider>();
        col.radius = 0.85f;
        root.AddComponent<LeakObstacle>();

        var valve = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        valve.name = "LeakValve";
        valve.transform.SetParent(root.transform, false);
        valve.transform.localScale = new Vector3(0.95f, 0.95f, 0.95f);
        Object.DestroyImmediate(valve.GetComponent<Collider>());
        valve.GetComponent<Renderer>().sharedMaterial = redMat;

        var spray = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        spray.name = "WaterSpurt";
        spray.transform.SetParent(root.transform, false);
        spray.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        spray.transform.localScale = new Vector3(0.28f, 0.55f, 0.28f);
        Object.DestroyImmediate(spray.GetComponent<Collider>());
        spray.GetComponent<Renderer>().sharedMaterial = sprayMat;

        var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsFolder + "/Obstacle_Leak.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }

    static GameObject CreateDroughtPrefab()
    {
        // Reuses WeatherSystem visuals & multiplier, so the prefab itself needs no extra 3D geometry.
        var root = new GameObject("Obstacle_Drought", typeof(DroughtObstacle));
        var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsFolder + "/Obstacle_Drought.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }

    static ObstacleData CreateObstacleAsset(string fileName, string displayName, GameObject prefab,
                                              float spawnInterval, float duration, int minLevel,
                                              string warningMsg, Color warningColor,
                                              float coinDrainPerSec, float floatSpeed)
    {
        string path = ObstaclesFolder + "/" + fileName;
        var asset = AssetDatabase.LoadAssetAtPath<ObstacleData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ObstacleData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.displayName = displayName;
        asset.obstaclePrefab = prefab;
        asset.spawnInterval = spawnInterval;
        asset.duration = duration;
        asset.minLevel = minLevel;
        asset.warningMessage = warningMsg;
        asset.warningColor = warningColor;
        asset.coinDrainPerSecond = coinDrainPerSec;
        asset.floatSpeed = floatSpeed;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static (GameObject root, Image bg, Image icon, TextMeshProUGUI text) CreateWarningBanner(Transform canvasTransform, Sprite warningSprite)
    {
        Transform old = canvasTransform.Find("ObstacleWarningUI");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var root = new GameObject("ObstacleWarningUI", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvasTransform, false);
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        // Sit just underneath the 104px TopHudBar so it's unmistakable without covering HUD or river pads.
        rt.anchoredPosition = new Vector2(0f, -118f);
        rt.sizeDelta = new Vector2(700f, 52f);

        var bg = root.GetComponent<Image>();
        bg.color = new Color(0.88f, 0.28f, 0.18f, 0.96f);
        bg.raycastTarget = false;

        // Place behind full-screen menus so menus always draw on top.
        int menuIdx = canvasTransform.childCount;
        foreach (string menuName in new[] { "LevelIntroPanel", "LevelResultPanel", "MainMenuPanel", "PausePanel", "ShopPanel" })
        {
            Transform t = canvasTransform.Find(menuName);
            if (t != null) menuIdx = Mathf.Min(menuIdx, t.GetSiblingIndex());
        }
        root.transform.SetSiblingIndex(menuIdx);

        var iconGo = new GameObject("WarningIcon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(root.transform, false);
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(18f, 0f);
        iconRt.sizeDelta = new Vector2(32f, 32f);
        var iconImg = iconGo.GetComponent<Image>();
        iconImg.sprite = warningSprite;
        iconImg.color = Color.white;
        iconImg.raycastTarget = false;

        var txtGo = new GameObject("WarningText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(root.transform, false);
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = new Vector2(0f, 0f);
        txtRt.anchorMax = new Vector2(1f, 1f);
        txtRt.offsetMin = new Vector2(62f, 4f);
        txtRt.offsetMax = new Vector2(-18f, -4f);
        var tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "WARNING!";
        tmp.fontSize = 19f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.raycastTarget = false;

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, WarningPrefabPath, InteractionMode.UserAction);
        root.SetActive(false);

        return (root, root.GetComponent<Image>(), iconImg, tmp);
    }

    static void CreateOrUpdateSpawner(ObstacleData[] allData, (GameObject root, Image bg, Image icon, TextMeshProUGUI text) banner)
    {
        var spawner = Object.FindFirstObjectByType<ObstacleSpawner>();
        if (spawner == null)
        {
            var go = new GameObject("ObstacleSpawner", typeof(ObstacleSpawner));
            spawner = go.GetComponent<ObstacleSpawner>();
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, SpawnerPrefabPath, InteractionMode.UserAction);
            spawner = go.GetComponent<ObstacleSpawner>();
        }

        Undo.RecordObject(spawner, "Wire ObstacleSpawner");
        spawner.obstacles = allData;
        spawner.warningBannerRoot = banner.root;
        spawner.warningAccentBg = banner.bg;
        spawner.warningIcon = banner.icon;
        spawner.warningText = banner.text;
        EditorUtility.SetDirty(spawner);
    }

    // Generates a crisp white warning triangle sprite with an exclamation mark cutout.
    static Sprite EnsureWarningIcon()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(WarningIconPath);
        if (existing != null) return existing;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 top = new Vector2(32f, 58f);
        Vector2 bl = new Vector2(6f, 8f);
        Vector2 br = new Vector2(58f, 8f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                bool inTri = PointInTriangle(p, top, bl, br);
                bool inBar = Mathf.Abs(p.x - 32f) <= 3.2f && p.y >= 24f && p.y <= 44f;
                bool inDot = Vector2.Distance(p, new Vector2(32f, 16f)) <= 3.6f;
                tex.SetPixel(x, y, (inTri && !inBar && !inDot) ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        File.WriteAllBytes(WarningIconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(WarningIconPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(WarningIconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(WarningIconPath);
    }

    static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sign(p, a, b);
        float d2 = Sign(p, b, c);
        float d3 = Sign(p, c, a);
        bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
        bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
        return !(hasNeg && hasPos);
    }

    static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }

    static Material MakeMat(string name, Color color, float metallic, float smoothness, bool transparent)
    {
        string path = MaterialsFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (transparent && m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void EnsureFolder(string parent, string folderName)
    {
        string full = Path.Combine(parent, folderName).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, folderName);
    }
}
