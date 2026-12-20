using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Controls the "Next Level" button on the result panel (uses TextMeshPro for UI text).
[RequireComponent(typeof(Button))]
public class NextLevelButton : MonoBehaviour
{
    [Header("References")]
    public Button button;
    public TextMeshProUGUI label;

    [Header("Labels")]
    public string nextLevelText = "Next Level";
    public string allCompleteText = "All Levels Clear!";

    CanvasGroup canvasGroup;

    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        // Use CanvasGroup instead of SetActive(false) so OnEnable still fires if ResultPanel starts active.
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        button.onClick.AddListener(OnClicked);
    }

    void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnClicked);
    }

    // Result panel toggles active state on win/loss, so refreshing here always matches the latest run.
    void OnEnable()
    {
        Refresh();
    }

    void Refresh()
    {
        var gm = GameManager.Instance;
        var lm = LevelManager.Instance;

        bool show = gm != null && lm != null && gm.LastRunWon;
        bool hasNext = show && lm.HasNextLevel;

        // Hide visually and block clicks without deactivating the GameObject itself.
        canvasGroup.alpha = show ? 1f : 0f;
        canvasGroup.blocksRaycasts = show;
        canvasGroup.interactable = hasNext;
        button.interactable = hasNext;

        if (show && label != null)
            label.text = hasNext ? nextLevelText : allCompleteText;
    }

    void OnClicked()
    {
        if (LevelManager.Instance != null) LevelManager.Instance.NextLevel();
    }
}
