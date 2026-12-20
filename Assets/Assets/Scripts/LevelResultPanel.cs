using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Styled win/loss result card matching LevelIntroPanel (TextMeshPro, Inspector-driven colors & formats).
public class LevelResultPanel : MonoBehaviour
{
    [Header("Visuals")]
    public Image accentBar;
    public Color winAccentColor = new Color(0.22f, 0.85f, 0.56f, 1f);
    public Color loseAccentColor = new Color(0.97f, 0.36f, 0.36f, 1f);
    public Image[] starImages;
    public Color earnedStarColor = new Color(0.99f, 0.77f, 0.22f, 1f);
    public Color emptyStarColor = new Color(1f, 1f, 1f, 0.18f);

    [Header("TextMeshPro Fields")]
    public TextMeshProUGUI badgeText;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subtitleText;
    public TextMeshProUGUI earnedValueText;
    public TextMeshProUGUI timeLeftValueText;
    public GameObject gemsTile;
    public TextMeshProUGUI gemsValueText;

    [Header("Buttons")]
    public Button menuButton;
    public RectTransform menuRect;
    public Button playAgainButton;
    public TextMeshProUGUI playAgainLabel;
    public RectTransform playAgainRect;
    public float menuWinX = -234f;       // 3-button layout on win: Menu | Replay | Next Level
    public float playAgainWinX = 0f;
    public float menuLoseX = -120f;      // 2-button layout on loss: Menu | Try Again
    public float playAgainLoseX = 120f;

    [Header("Copy & Formats")]
    public string winBadgeFormat = "LEVEL {0} COMPLETE";
    public string loseBadgeFormat = "LEVEL {0} FAILED";
    public string winTitle = "Village Saved!";
    public string loseTitle = "Time's Up!";
    public string winSubtitleFormat = "{0} reached its water goal.";
    public string loseSubtitleFormat = "{0} ran dry. Try again!";
    public string earnedFormat = "{0} / {1}";
    public string gemsEarnedFormat = "+{0} Gems";
    public string gemsAlreadyClaimedText = "Gems Already Claimed";
    public string replayButtonText = "Replay";
    public string retryButtonText = "Try Again";
    public int secondsPerMinute = 60;

    void Awake()
    {
        if (menuButton != null)
            menuButton.onClick.AddListener(OnMenuClicked);
        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);
    }

    void OnDestroy()
    {
        if (menuButton != null)
            menuButton.onClick.RemoveListener(OnMenuClicked);
        if (playAgainButton != null)
            playAgainButton.onClick.RemoveListener(OnPlayAgainClicked);
    }

    // Refresh whenever GameManager activates the result panel after a win or timeout.
    void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.ActiveLevel == null) return;

        bool won = gm.LastRunWon;
        LevelData level = gm.ActiveLevel;
        int levelNum = LevelManager.Instance != null ? LevelManager.Instance.CurrentIndex + 1 : 1;
        Color accent = won ? winAccentColor : loseAccentColor;

        if (accentBar != null) accentBar.color = accent;
        if (badgeText != null)
        {
            badgeText.color = accent;
            badgeText.text = string.Format(won ? winBadgeFormat : loseBadgeFormat, levelNum);
        }
        if (titleText != null) titleText.text = won ? winTitle : loseTitle;
        if (subtitleText != null)
            subtitleText.text = string.Format(won ? winSubtitleFormat : loseSubtitleFormat, level.levelName);

        if (earnedValueText != null && EconomyManager.Instance != null)
            earnedValueText.text = string.Format(
                earnedFormat,
                BigNumber.Format(EconomyManager.Instance.TotalEarned),
                BigNumber.Format(level.goalCoins));

        if (timeLeftValueText != null)
        {
            int secs = Mathf.Max(0, Mathf.CeilToInt(gm.TimeLeft));
            timeLeftValueText.text = (secs / secondsPerMinute) + ":" + (secs % secondsPerMinute).ToString("00");
        }

        if (playAgainLabel != null)
            playAgainLabel.text = won ? replayButtonText : retryButtonText;

        if (menuRect != null)
        {
            Vector2 mp = menuRect.anchoredPosition;
            mp.x = won ? menuWinX : menuLoseX;
            menuRect.anchoredPosition = mp;
        }

        if (playAgainRect != null)
        {
            Vector2 p = playAgainRect.anchoredPosition;
            p.x = won ? playAgainWinX : playAgainLoseX;
            playAgainRect.anchoredPosition = p;
        }

        if (gemsTile != null) gemsTile.SetActive(won);
        if (won && gemsValueText != null && LevelManager.Instance != null)
        {
            int gained = LevelManager.Instance.LastEarnedGems;
            bool replay = LevelManager.Instance.LastWinWasReplay;
            gemsValueText.text = (replay && gained == 0)
                ? gemsAlreadyClaimedText
                : string.Format(gemsEarnedFormat, BigNumber.Format(gained));
        }

        if (starImages != null)
        {
            int stars = (won && LevelManager.Instance != null) ? LevelManager.Instance.LastEarnedStars : 0;
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                starImages[i].gameObject.SetActive(won);
                starImages[i].color = i < stars ? earnedStarColor : emptyStarColor;
            }
        }
    }

    void OnMenuClicked()
    {
        if (LevelManager.Instance != null) LevelManager.Instance.ReturnToMainMenu();
    }

    void OnPlayAgainClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.Restart();
    }
}
