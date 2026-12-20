using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pre-level goal briefing card. Shown before the timer starts until the player clicks Start Level.
public class LevelIntroPanel : MonoBehaviour
{
    [Header("Panel & Buttons")]
    public GameObject panelRoot;
    public Button startButton;
    public TextMeshProUGUI startButtonLabel;

    [Header("TextMeshPro Fields")]
    public TextMeshProUGUI badgeText;
    public TextMeshProUGUI levelNameText;
    public TextMeshProUGUI goalValueText;
    public TextMeshProUGUI timeValueText;
    public TextMeshProUGUI slotsValueText;
    public TextMeshProUGUI weatherValueText;
    public Image modifierBannerBg;
    public TextMeshProUGUI modifierText;

    [Header("Modifier Banner Colors")]
    public Color normalModifierColor = new Color(0.22f, 0.74f, 0.97f, 0.16f);
    public Color challengeModifierColor = new Color(0.97f, 0.56f, 0.18f, 0.24f);
    public Color normalModifierTextColor = new Color(0.76f, 0.90f, 1f, 1f);
    public Color challengeModifierTextColor = new Color(1f, 0.82f, 0.54f, 1f);

    [Header("Formatting")]
    public string levelBadgeFormat = "LEVEL {0} OF {1}";
    public string goalFormat = "{0} coins";
    public string slotsFormat = "{0} active pads";
    public string weatherFormat = "{0}% event chance";
    public string startButtonText = "Start Level";
    public int secondsPerMinute = 60;
    public float percentScale = 100f;

    void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
        if (startButtonLabel != null) startButtonLabel.text = startButtonText;
    }

    void OnDestroy()
    {
        if (startButton != null) startButton.onClick.RemoveListener(OnStartClicked);
    }

    // Populates the briefing card from the active LevelData and shows it.
    public void Show(LevelData level, int levelNumber, int totalLevels)
    {
        if (level == null) return;

        if (badgeText != null)
            badgeText.text = string.Format(levelBadgeFormat, levelNumber, totalLevels);

        if (levelNameText != null)
            levelNameText.text = level.levelName;

        if (goalValueText != null)
            goalValueText.text = string.Format(goalFormat, BigNumber.Format(level.goalCoins));

        if (timeValueText != null)
        {
            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(level.timeLimit));
            timeValueText.text = (totalSeconds / secondsPerMinute) + ":" +
                                 (totalSeconds % secondsPerMinute).ToString("00");
        }

        if (slotsValueText != null)
        {
            int effectiveSlots = LevelManager.Instance != null
                ? LevelManager.Instance.GetEffectiveSlotCount(level)
                : level.slotCount;
            slotsValueText.text = string.Format(slotsFormat, effectiveSlots);
        }

        if (weatherValueText != null)
        {
            int percent = Mathf.RoundToInt(level.weatherChance * percentScale);
            weatherValueText.text = string.Format(weatherFormat, percent);
        }

        if (modifierText != null)
        {
            bool isChallenge = level.levelModifier != LevelModifier.None;
            modifierText.text = level.GetModifierDescription();
            modifierText.color = isChallenge ? challengeModifierTextColor : normalModifierTextColor;
            if (modifierBannerBg != null)
                modifierBannerBg.color = isChallenge ? challengeModifierColor : normalModifierColor;
        }

        if (startButtonLabel != null) startButtonLabel.text = startButtonText;
        panelRoot.SetActive(true);
    }

    void OnStartClicked()
    {
        // Let GameFlowFSM close this panel when transitioning into Playing.
        if (GameManager.Instance != null) GameManager.Instance.BeginRun();
    }
}
