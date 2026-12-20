using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor builder: creates Assets/Prefabs/MusicManager.prefab, drops it into the open scene, and saves.
public static class MusicManagerSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string PrefabPath = "Assets/Prefabs/MusicManager.prefab";

    [MenuItem("Aqua Rescue/Create Music Manager")]
    public static void Build()
    {
        var existing = Object.FindFirstObjectByType<MusicManager>();
        if (existing != null)
        {
            EditorUtility.DisplayDialog(
                "Already Exists",
                "MusicManager is already in the open scene. Select it to tweak volumes or assign custom AudioClips.",
                "OK");
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        var go = new GameObject("MusicManager", typeof(MusicManager));
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, PrefabPath, InteractionMode.UserAction);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(go.scene);
        EditorSceneManager.SaveScene(go.scene);
        Selection.activeGameObject = go;

        Debug.Log("MusicManager created, saved as " + PrefabPath + ", and scene saved.");
    }
}
