using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-click editor tool: widens Ground & River to fill the entire screen, polishes Grass/Water materials,
// and rebuilds the 3 realistic multi-part wheel evolution prefabs (Wooden, Iron, Turbine).
public static class EnvironmentAndWheelPolish
{
    static readonly Vector3 WideGroundScale = new Vector3(72f, 0.5f, 48f);
    static readonly Vector3 WideRiverScale = new Vector3(72f, 0.1f, 5.4f);
    const float WideFoamWrapX = 32f;

    [MenuItem("Aqua Rescue/Polish World & Realistic Wheels")]
    public static void Build()
    {
        WidenEnvironment();
        PolishMaterials();
        WheelEvolutionSetup.Build();

        AssetDatabase.SaveAssets();
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log("World widened to cover full screen, Grass/Water materials polished, and realistic wheels rebuilt!");
    }

    static void WidenEnvironment()
    {
        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
        {
            Undo.RecordObject(ground.transform, "Widen Ground");
            ground.transform.localScale = WideGroundScale;
            EditorUtility.SetDirty(ground.transform);
        }

        GameObject river = GameObject.Find("River");
        if (river != null)
        {
            Undo.RecordObject(river.transform, "Widen River");
            river.transform.localScale = WideRiverScale;
            EditorUtility.SetDirty(river.transform);
        }

        var drifters = Object.FindObjectsByType<FlowDrifter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var d in drifters)
        {
            Undo.RecordObject(d, "Widen Foam Wrap");
            d.wrapX = WideFoamWrapX;
            EditorUtility.SetDirty(d);
        }
    }

    static void PolishMaterials()
    {
        var grass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Grass.mat");
        if (grass != null)
        {
            grass.color = new Color(0.28f, 0.56f, 0.25f, 1f);
            if (grass.HasProperty("_Smoothness")) grass.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(grass);
        }

        var water = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Water.mat");
        if (water != null)
        {
            water.color = new Color(0.12f, 0.46f, 0.88f, 1f);
            if (water.HasProperty("_Smoothness")) water.SetFloat("_Smoothness", 0.85f);
            if (water.HasProperty("_Metallic")) water.SetFloat("_Metallic", 0.08f);
            EditorUtility.SetDirty(water);
        }

        var pad = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Pad.mat");
        if (pad != null)
        {
            pad.color = new Color(0.48f, 0.51f, 0.56f, 1f);
            if (pad.HasProperty("_Smoothness")) pad.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(pad);
        }
    }
}
