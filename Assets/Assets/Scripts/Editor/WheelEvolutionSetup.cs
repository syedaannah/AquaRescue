using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-click editor builder: creates 3 detailed, realistic multi-part wheel evolution prefabs
// (Wooden Wheel, Iron Wheel, Turbine), 3 EvolutionData assets, and assigns them to every WheelSlot.
public static class WheelEvolutionSetup
{
    const string ConfigFolder = "Assets/Config";
    const string EvolutionsFolder = "Assets/Config/Evolutions";
    const string PrefabsFolder = "Assets/Prefabs";
    const string MaterialsFolder = "Assets/Materials";

    const string WoodenPrefabPath = "Assets/Prefabs/Wheel_Wooden.prefab";
    const string IronPrefabPath = "Assets/Prefabs/Wheel_Iron.prefab";
    const string TurbinePrefabPath = "Assets/Prefabs/Wheel_Turbine.prefab";

    [MenuItem("Aqua Rescue/Setup Wheel Evolutions")]
    public static void Build()
    {
        EnsureFolder("Assets", "Config");
        EnsureFolder(ConfigFolder, "Evolutions");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Materials");

        GameObject woodenPrefab = CreateWoodenPrefab();
        GameObject ironPrefab = CreateIronPrefab();
        GameObject turbinePrefab = CreateTurbinePrefab();

        EvolutionData woodenEvo = CreateEvolutionAsset(
            "Evolution_Wooden.asset", "Wooden Wheel", woodenPrefab, 1, 1.00f, 50f,
            new Color(0.95f, 0.72f, 0.35f, 1f));
        EvolutionData ironEvo = CreateEvolutionAsset(
            "Evolution_Iron.asset", "Iron Wheel", ironPrefab, 3, 1.25f, 85f,
            new Color(0.70f, 0.86f, 1f, 1f));
        EvolutionData turbineEvo = CreateEvolutionAsset(
            "Evolution_Turbine.asset", "Turbine", turbinePrefab, 5, 1.60f, 140f,
            new Color(0.18f, 0.94f, 0.84f, 1f));

        EvolutionData[] allEvos = { woodenEvo, ironEvo, turbineEvo };

        // Wire every WheelSlot in the open scene (including inactive ones controlled by LevelManager).
        var slots = Object.FindObjectsByType<WheelSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var slot in slots)
        {
            Undo.RecordObject(slot, "Assign Wheel Evolutions");
            slot.evolutions = allEvos;
            EditorUtility.SetDirty(slot);
        }

        AssetDatabase.SaveAssets();
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log($"Wheel Evolutions setup complete: 3 realistic prefabs, 3 EvolutionData assets, and {slots.Length} WheelSlots wired.");
    }

    // Tier 1 (Lv 1-2): Classic timber waterwheel with hollow twin rims, 8 spokes, 12 bucket paddles, and iron axle bands.
    static GameObject CreateWoodenPrefab()
    {
        var oakMat = MakeMat("Evo_Wood", new Color(0.58f, 0.37f, 0.19f, 1f), 0.0f, 0.22f);
        var darkWoodMat = MakeMat("Evo_WoodDark", new Color(0.36f, 0.22f, 0.11f, 1f), 0.0f, 0.18f);
        var ironBandMat = MakeMat("Evo_WoodIronBand", new Color(0.24f, 0.26f, 0.29f, 1f), 0.78f, 0.42f);

        var root = new GameObject("Wheel_Wooden");
        var pivot = new GameObject("SpinPivot");
        pivot.transform.SetParent(root.transform, false);

        // Twin hollow outer timber rims
        BuildSegmentedRing(pivot.transform, "OuterRimFront", 12, 0.92f, 0.26f, 0.16f, 0.14f, oakMat);
        BuildSegmentedRing(pivot.transform, "OuterRimBack", 12, 0.92f, -0.26f, 0.16f, 0.14f, oakMat);

        // 12 wooden water buckets bridging the twin rims
        for (int i = 0; i < 12; i++)
        {
            float rad = i * (Mathf.PI * 2f / 12f);
            float deg = i * 30f;
            Vector3 pos = new Vector3(Mathf.Cos(rad) * 0.98f, Mathf.Sin(rad) * 0.98f, 0f);
            MakePrim("Bucket" + (i + 1), PrimitiveType.Cube, pivot.transform, pos,
                Quaternion.Euler(0f, 0f, deg + 18f), new Vector3(0.32f, 0.08f, 0.56f), darkWoodMat);
        }

        // 8 radial timber spokes
        for (int i = 0; i < 4; i++)
        {
            float deg = i * 45f;
            MakePrim("SpokeFront" + (i + 1), PrimitiveType.Cube, pivot.transform, new Vector3(0f, 0f, 0.20f),
                Quaternion.Euler(0f, 0f, deg), new Vector3(1.80f, 0.12f, 0.10f), darkWoodMat);
            MakePrim("SpokeBack" + (i + 1), PrimitiveType.Cube, pivot.transform, new Vector3(0f, 0f, -0.20f),
                Quaternion.Euler(0f, 0f, deg), new Vector3(1.80f, 0.12f, 0.10f), darkWoodMat);
        }

        // Thick wooden axle + iron clamping collars
        MakePrim("Axle", PrimitiveType.Cylinder, pivot.transform, Vector3.zero,
            Quaternion.Euler(90f, 0f, 0f), new Vector3(0.42f, 0.42f, 0.42f), darkWoodMat);
        MakePrim("AxleBandFront", PrimitiveType.Cylinder, pivot.transform, new Vector3(0f, 0f, 0.34f),
            Quaternion.Euler(90f, 0f, 0f), new Vector3(0.46f, 0.06f, 0.46f), ironBandMat);
        MakePrim("AxleBandBack", PrimitiveType.Cylinder, pivot.transform, new Vector3(0f, 0f, -0.34f),
            Quaternion.Euler(90f, 0f, 0f), new Vector3(0.46f, 0.06f, 0.46f), ironBandMat);

        var visual = root.AddComponent<WheelVisual>();
        visual.spinPivot = pivot.transform;
        visual.fallbackSpinSpeed = 50f;

        var saved = PrefabUtility.SaveAsPrefabAsset(root, WoodenPrefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    // Tier 2 (Lv 3-4): Industrial riveted iron waterwheel with twin steel rings, 12 angled scoops, and bronze hub.
    static GameObject CreateIronPrefab()
    {
        var steelMat = MakeMat("Evo_Iron", new Color(0.46f, 0.52f, 0.59f, 1f), 0.84f, 0.56f);
        var darkSteelMat = MakeMat("Evo_IronDark", new Color(0.24f, 0.27f, 0.32f, 1f), 0.88f, 0.48f);
        var bronzeMat = MakeMat("Evo_Bronze", new Color(0.82f, 0.58f, 0.25f, 1f), 0.80f, 0.62f);

        var root = new GameObject("Wheel_Iron");
        var pivot = new GameObject("SpinPivot");
        pivot.transform.SetParent(root.transform, false);

        BuildSegmentedRing(pivot.transform, "SteelRingFront", 12, 0.96f, 0.30f, 0.18f, 0.12f, steelMat);
        BuildSegmentedRing(pivot.transform, "SteelRingBack", 12, 0.96f, -0.30f, 0.18f, 0.12f, steelMat);
        BuildSegmentedRing(pivot.transform, "InnerBrace", 12, 0.56f, 0f, 0.08f, 0.58f, darkSteelMat);

        for (int i = 0; i < 12; i++)
        {
            float rad = i * (Mathf.PI * 2f / 12f);
            float deg = i * 30f;
            Vector3 scoopPos = new Vector3(Mathf.Cos(rad) * 1.04f, Mathf.Sin(rad) * 1.04f, 0f);
            MakePrim("Scoop" + (i + 1), PrimitiveType.Cube, pivot.transform, scoopPos,
                Quaternion.Euler(0f, 0f, deg + 24f), new Vector3(0.36f, 0.09f, 0.66f), darkSteelMat);

            Vector3 rivetPos = new Vector3(Mathf.Cos(rad) * 0.96f, Mathf.Sin(rad) * 0.96f, 0.36f);
            MakePrim("RivetF" + (i + 1), PrimitiveType.Sphere, pivot.transform, rivetPos,
                Quaternion.identity, new Vector3(0.09f, 0.09f, 0.09f), bronzeMat);
        }

        for (int i = 0; i < 6; i++)
        {
            float deg = i * 30f;
            if (i % 2 == 0)
            {
                MakePrim("Truss" + (i + 1), PrimitiveType.Cube, pivot.transform, Vector3.zero,
                    Quaternion.Euler(0f, 0f, deg), new Vector3(1.88f, 0.11f, 0.44f), steelMat);
            }
        }

        MakePrim("BronzeHub", PrimitiveType.Cylinder, pivot.transform, Vector3.zero,
            Quaternion.Euler(90f, 0f, 0f), new Vector3(0.56f, 0.44f, 0.56f), bronzeMat);
        MakePrim("CenterBolt", PrimitiveType.Cylinder, pivot.transform, Vector3.zero,
            Quaternion.Euler(90f, 0f, 0f), new Vector3(0.24f, 0.52f, 0.24f), darkSteelMat);

        var visual = root.AddComponent<WheelVisual>();
        visual.spinPivot = pivot.transform;
        visual.fallbackSpinSpeed = 85f;

        var saved = PrefabUtility.SaveAsPrefabAsset(root, IronPrefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    // Tier 3 (Lv 5): Modern shrouded hydro-turbine with 10 pitched hydrofoil blades and glowing aqua core.
    static GameObject CreateTurbinePrefab()
    {
        var casingMat = MakeMat("Evo_TurbineSteel", new Color(0.16f, 0.22f, 0.30f, 1f), 0.88f, 0.72f);
        var bladeMat = MakeMat("Evo_TurbineBlade", new Color(0.86f, 0.93f, 0.99f, 1f), 0.72f, 0.82f);
        var aquaMat = MakeMat("Evo_TurbineAqua", new Color(0.10f, 0.88f, 0.85f, 1f), 0.25f, 0.90f);

        var root = new GameObject("Wheel_Turbine");
        var pivot = new GameObject("SpinPivot");
        pivot.transform.SetParent(root.transform, false);

        BuildSegmentedRing(pivot.transform, "ShroudRing", 12, 1.06f, 0f, 0.16f, 0.68f, casingMat);
        BuildSegmentedRing(pivot.transform, "EnergyRingF", 12, 1.05f, 0.36f, 0.08f, 0.08f, aquaMat);
        BuildSegmentedRing(pivot.transform, "EnergyRingB", 12, 1.05f, -0.36f, 0.08f, 0.08f, aquaMat);

        // 10 pitched hydrofoil blades radiating from the central hub
        for (int i = 0; i < 10; i++)
        {
            float rad = i * (Mathf.PI * 2f / 10f);
            float deg = i * 36f;
            Vector3 pos = new Vector3(Mathf.Cos(rad) * 0.66f, Mathf.Sin(rad) * 0.66f, 0f);
            MakePrim("Blade" + (i + 1), PrimitiveType.Cube, pivot.transform, pos,
                Quaternion.Euler(26f, 0f, deg), new Vector3(0.68f, 0.09f, 0.56f), bladeMat);
        }

        // Sleek chamfered nose cone & aqua reactor core
        MakePrim("CoreSphere", PrimitiveType.Sphere, pivot.transform, Vector3.zero,
            Quaternion.identity, new Vector3(0.64f, 0.64f, 0.78f), aquaMat);
        MakePrim("NoseCapF", PrimitiveType.Cylinder, pivot.transform, new Vector3(0f, 0f, 0.34f),
            Quaternion.Euler(90f, 0f, 0f), new Vector3(0.38f, 0.14f, 0.38f), casingMat);
        MakePrim("NoseCapB", PrimitiveType.Cylinder, pivot.transform, new Vector3(0f, 0f, -0.34f),
            Quaternion.Euler(90f, 0f, 0f), new Vector3(0.38f, 0.14f, 0.38f), casingMat);

        var visual = root.AddComponent<WheelVisual>();
        visual.spinPivot = pivot.transform;
        visual.fallbackSpinSpeed = 140f;

        var saved = PrefabUtility.SaveAsPrefabAsset(root, TurbinePrefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    // Builds a crisp hollow circular ring from angled rectangular segments so wheels read realistically.
    static void BuildSegmentedRing(Transform parent, string namePrefix, int segments,
                                   float radius, float zOffset, float thickness, float depth, Material mat)
    {
        float segLength = (2f * Mathf.PI * radius / segments) * 1.06f; // tiny overlap hides seams
        for (int i = 0; i < segments; i++)
        {
            float rad = i * (Mathf.PI * 2f / segments);
            float deg = i * (360f / segments);
            Vector3 pos = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, zOffset);
            MakePrim(namePrefix + "_" + (i + 1), PrimitiveType.Cube, parent, pos,
                Quaternion.Euler(0f, 0f, deg), new Vector3(thickness, segLength, depth), mat);
        }
    }

    static EvolutionData CreateEvolutionAsset(string fileName, string evoName, GameObject prefab,
                                              int unlockLevel, float incomeMult, float spinSpeed, Color burstColor)
    {
        string path = EvolutionsFolder + "/" + fileName;
        var asset = AssetDatabase.LoadAssetAtPath<EvolutionData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<EvolutionData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.evolutionName = evoName;
        asset.wheelPrefab = prefab;
        asset.unlockWheelLevel = unlockLevel;
        asset.incomeMultiplier = incomeMult;
        asset.spinSpeed = spinSpeed;
        asset.burstColor = burstColor;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static GameObject MakePrim(string name, PrimitiveType type, Transform parent,
                               Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = scale;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Material MakeMat(string name, Color color, float metallic, float smoothness)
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
