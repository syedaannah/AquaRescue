using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor helper: finishes wiring NextLevelButton in the open scene, positions it beside PlayAgain,
// saves Assets/Prefabs/NextLevelButton.prefab, and ensures GameConfig.defaultLevel is set.
public static class NextLevelButtonSetup
{
    const string PrefabsFolder = "Assets/Prefabs";
    const string PrefabPath = "Assets/Prefabs/NextLevelButton.prefab";
    const string GameConfigPath = "Assets/Config/GameConfig.asset";
    const string DefaultLevelPath = "Assets/Config/Levels/Level_01.asset";

    static readonly Vector2 ButtonSize = new Vector2(250f, 70f);
    static readonly Vector2 CenterAnchor = new Vector2(0.5f, 0.5f);
    static readonly Vector2 PlayAgainPos = new Vector2(-150f, -150f);
    static readonly Vector2 NextButtonPos = new Vector2(150f, -150f);

    [MenuItem("Aqua Rescue/Finish NextLevelButton Setup")]
    public static void FinishSetup()
    {
        // Search inactive objects too because ResultPanel is normally disabled before play.
        var nextBtn = Object.FindFirstObjectByType<NextLevelButton>(FindObjectsInactive.Include);
        if (nextBtn == null)
        {
            EditorUtility.DisplayDialog(
                "NextLevelButton Not Found",
                "Could not find a GameObject with NextLevelButton in the open scene.",
                "OK");
            return;
        }

        Undo.RecordObject(nextBtn, "Wire NextLevelButton");
        if (nextBtn.button == null)
            nextBtn.button = nextBtn.GetComponent<Button>();

        var tmp = nextBtn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp == null)
        {
            EditorUtility.DisplayDialog(
                "Missing TextMeshPro Child",
                "NextLevelButton has no Text (TMP) child. Add one (UI -> Button - TextMeshPro) and try again.",
                "OK");
            return;
        }

        Undo.RecordObject(tmp, "Set NextLevelButton Text");
        tmp.text = nextBtn.nextLevelText;
        nextBtn.label = tmp;
        EditorUtility.SetDirty(tmp);
        EditorUtility.SetDirty(nextBtn);

        // Position NextLevelButton on the right and PlayAgain on the left so they never overlap.
        SetCenteredRect(nextBtn.GetComponent<RectTransform>(), NextButtonPos, ButtonSize);
        if (nextBtn.transform.parent != null)
        {
            Transform playAgain = nextBtn.transform.parent.Find("PlayAgain");
            if (playAgain != null)
                SetCenteredRect(playAgain.GetComponent<RectTransform>(), PlayAgainPos, ButtonSize);
        }

        // Save NextLevelButton as a reusable prefab and keep the scene instance connected.
        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        PrefabUtility.SaveAsPrefabAssetAndConnect(
            nextBtn.gameObject, PrefabPath, InteractionMode.UserAction);

        // Ensure GameConfig fallback points to Level_01 if still empty.
        var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
        if (cfg != null && cfg.defaultLevel == null)
        {
            var lv1 = AssetDatabase.LoadAssetAtPath<LevelData>(DefaultLevelPath);
            if (lv1 != null)
            {
                cfg.defaultLevel = lv1;
                EditorUtility.SetDirty(cfg);
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(nextBtn.gameObject.scene);
        EditorSceneManager.SaveScene(nextBtn.gameObject.scene);

        Debug.Log("NextLevelButton wired, positioned beside PlayAgain, saved as " + PrefabPath + ", and scene saved.");
    }

    static void SetCenteredRect(RectTransform rt, Vector2 pos, Vector2 size)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "Position Result Button");
        rt.anchorMin = CenterAnchor;
        rt.anchorMax = CenterAnchor;
        rt.pivot = CenterAnchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        EditorUtility.SetDirty(rt);
    }
}
