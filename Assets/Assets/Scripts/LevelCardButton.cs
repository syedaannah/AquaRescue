using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Single level-select tile used inside MainMenuPanel (shows number, name, goal/locked state, and 3 stars).
[RequireComponent(typeof(Button))]
public class LevelCardButton : MonoBehaviour
{
    [Header("References")]
    public Button button;
    public Image backgroundImage;
    public Image accentBar;
    public TextMeshProUGUI numberText;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI infoText;
    public Image[] starImages;

    [Header("Colors")]
    public Color unlockedBg = new Color(0.11f, 0.20f, 0.31f, 1f);
    public Color currentBg = new Color(0.10f, 0.31f, 0.45f, 1f);
    public Color lockedBg = new Color(0.07f, 0.11f, 0.16f, 0.78f);
    public Color unlockedAccent = new Color(0.22f, 0.85f, 0.56f, 1f);
    public Color currentAccent = new Color(0.22f, 0.74f, 0.97f, 1f);
    public Color lockedAccent = new Color(0.30f, 0.36f, 0.44f, 0.5f);
    public Color earnedStarColor = new Color(0.99f, 0.77f, 0.22f, 1f);
    public Color emptyStarColor = new Color(1f, 1f, 1f, 0.16f);
    public Color lockedTextColor = new Color(0.50f, 0.56f, 0.64f, 1f);

    [Header("Labels")]
    public string goalFormat = "Goal: {0}";
    public string lockedLabel = "LOCKED";

    int levelIndex;
    Action<int> onSelected;

    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(HandleClick);
    }

    // Configures appearance and click callback for one level card.
    public void Setup(int index, LevelData data, bool unlocked, bool isCurrent, int bestStars, Action<int> callback)
    {
        levelIndex = index;
        onSelected = callback;

        if (button == null) button = GetComponent<Button>();
        button.interactable = unlocked;

        if (backgroundImage != null)
            backgroundImage.color = !unlocked ? lockedBg : (isCurrent ? currentBg : unlockedBg);

        if (accentBar != null)
            accentBar.color = !unlocked ? lockedAccent : (isCurrent ? currentAccent : unlockedAccent);

        if (numberText != null)
        {
            numberText.text = (index + 1).ToString("00");
            numberText.color = unlocked ? Color.white : lockedTextColor;
        }

        if (nameText != null)
        {
            nameText.text = data != null ? data.levelName : "Level " + (index + 1);
            nameText.color = unlocked ? Color.white : lockedTextColor;
        }

        if (infoText != null)
        {
            infoText.text = unlocked && data != null
                ? string.Format(goalFormat, BigNumber.Format(data.goalCoins))
                : lockedLabel;
            infoText.color = unlocked ? new Color(0.72f, 0.84f, 0.94f, 1f) : lockedTextColor;
        }

        if (starImages != null)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                starImages[i].gameObject.SetActive(unlocked);
                starImages[i].color = i < bestStars ? earnedStarColor : emptyStarColor;
            }
        }
    }

    void HandleClick()
    {
        onSelected?.Invoke(levelIndex);
    }
}
