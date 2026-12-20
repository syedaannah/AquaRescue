using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI card showing today's Daily Challenge (date, seed, bonus modifier, gems reward, or offline notice).
public class DailyChallengePanel : MonoBehaviour
{
    [Header("Panel & Buttons")]
    public GameObject panelRoot;
    public Button playButton;
    public TextMeshProUGUI playButtonLabel;
    public Button retryButton;
    public Button closeButton;

    [Header("TextMeshPro Fields")]
    public TextMeshProUGUI dateSeedText;
    public TextMeshProUGUI levelNameText;
    public TextMeshProUGUI modifierText;
    public TextMeshProUGUI rewardText;
    public TextMeshProUGUI statusText;

    [Header("Formatting")]
    public string dateSeedFormat = "UTC {0}  ·  Seed {1}";
    public string rewardFormat = "Bonus Reward: +{0} Gems";
    public string playLabel = "Play Daily";
    public string completedLabel = "Done Today";
    public string offlineLabel = "Unavailable";
    public Color readyColor = new Color(0.22f, 0.85f, 0.56f, 1f);
    public Color offlineColor = new Color(0.99f, 0.77f, 0.22f, 1f);

    void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
        if (closeButton != null) closeButton.onClick.AddListener(Hide);
    }

    void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
        if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
        if (closeButton != null) closeButton.onClick.RemoveListener(Hide);
    }

    void OnEnable()
    {
        if (DailyChallengeService.Instance != null)
            DailyChallengeService.Instance.StateChanged += Refresh;
    }

    void OnDisable()
    {
        if (DailyChallengeService.Instance != null)
            DailyChallengeService.Instance.StateChanged -= Refresh;
    }

    public void Show()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(true);
        Refresh();

        // Automatically retry fetch if the player opens the panel while not yet loaded.
        var svc = DailyChallengeService.Instance;
        if (svc != null && !svc.IsAvailable && !svc.IsFetching)
            svc.FetchDailyChallenge();
    }

    public void Hide()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(false);
    }

    public void Refresh()
    {
        var svc = DailyChallengeService.Instance;
        if (svc == null)
        {
            if (statusText != null) statusText.text = "Daily Challenge service is missing from scene.";
            if (playButton != null) playButton.interactable = false;
            if (retryButton != null) retryButton.gameObject.SetActive(false);
            return;
        }

        if (statusText != null)
        {
            statusText.text = svc.StatusMessage;
            statusText.color = svc.IsAvailable ? readyColor : offlineColor;
        }

        bool showRetry = !svc.IsAvailable && !svc.IsFetching;
        if (retryButton != null) retryButton.gameObject.SetActive(showRetry);

        bool canPlay = svc.IsAvailable && !svc.IsCompletedToday && svc.GeneratedLevel != null;
        if (playButton != null) playButton.interactable = canPlay;

        if (playButtonLabel != null)
        {
            playButtonLabel.text = !svc.IsAvailable
                ? offlineLabel
                : (svc.IsCompletedToday ? completedLabel : playLabel);
        }

        if (svc.IsAvailable && svc.GeneratedLevel != null)
        {
            if (dateSeedText != null)
                dateSeedText.text = string.Format(dateSeedFormat, svc.DateKey, svc.DailySeed);
            if (levelNameText != null)
                levelNameText.text = svc.GeneratedLevel.levelName;
            if (modifierText != null)
                modifierText.text = svc.ModifierSummary;
            if (rewardText != null)
                rewardText.text = string.Format(rewardFormat, svc.bonusGemReward);
        }
        else
        {
            if (dateSeedText != null) dateSeedText.text = "DAILY CHALLENGE";
            if (levelNameText != null) levelNameText.text = svc.IsFetching ? "Loading..." : "Offline Mode";
            if (modifierText != null) modifierText.text = "";
            if (rewardText != null) rewardText.text = "";
        }
    }

    void OnPlayClicked()
    {
        var svc = DailyChallengeService.Instance;
        if (svc == null || !svc.IsAvailable || svc.IsCompletedToday || svc.GeneratedLevel == null) return;

        Hide();
        if (LevelManager.Instance != null)
            LevelManager.Instance.StartDailyChallenge(svc.GeneratedLevel, svc.bonusGemReward);
    }

    void OnRetryClicked()
    {
        if (DailyChallengeService.Instance != null)
            DailyChallengeService.Instance.FetchDailyChallenge();
    }
}
