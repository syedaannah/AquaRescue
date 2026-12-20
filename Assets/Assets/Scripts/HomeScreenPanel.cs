using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Launch Home Screen: big title, Play (current level), Music toggle, Levels button, and 3-hour Gem Bounty.
public class HomeScreenPanel : MonoBehaviour
{
    [Header("Panel & References")]
    public GameObject panelRoot;
    public MainMenuPanel levelSelectMenu;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI gemsText;

    [Header("Main Buttons")]
    public Button playButton;
    public TextMeshProUGUI playButtonLabel;
    public Button musicButton;
    public Image musicButtonBg;
    public TextMeshProUGUI musicButtonLabel;
    public Button levelsButton;

    [Header("3-Hour Bounty Reward")]
    public Button bountyButton;
    public Image bountyButtonBg;
    public TextMeshProUGUI bountyTitleText;
    public TextMeshProUGUI bountyTimerText;

    [Header("Copy & Colors")]
    public string gameTitle = "AQUA RESCUE";
    public string playFormat = "PLAY  (Lv {0})";
    public string musicOnText = "Music: ON";
    public string musicOffText = "Music: OFF";
    public string gemsFormat = "Gems: {0}";
    public string bountyClaimFormat = "CLAIM +{0} GEMS";
    public string bountyWaitFormat = "Next in {0:00}:{1:00}:{2:00}";
    public string bountyReadySubtext = "3-Hour Bounty Ready!";
    public Color musicOnColor = new Color(0.14f, 0.56f, 0.42f, 1f);
    public Color musicOffColor = new Color(0.45f, 0.24f, 0.26f, 1f);
    public Color bountyReadyColor = new Color(0.88f, 0.52f, 0.12f, 1f);
    public Color bountyWaitColor = new Color(0.20f, 0.28f, 0.38f, 0.92f);

    float refreshTimer;

    void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        if (musicButton != null) musicButton.onClick.AddListener(OnMusicClicked);
        if (levelsButton != null) levelsButton.onClick.AddListener(OnLevelsClicked);
        if (bountyButton != null) bountyButton.onClick.AddListener(OnBountyClicked);
    }

    void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
        if (musicButton != null) musicButton.onClick.RemoveListener(OnMusicClicked);
        if (levelsButton != null) levelsButton.onClick.RemoveListener(OnLevelsClicked);
        if (bountyButton != null) bountyButton.onClick.RemoveListener(OnBountyClicked);
    }

    void OnEnable()
    {
        if (GemWallet.Instance != null) GemWallet.Instance.Changed += OnGemsChanged;
        if (TimedRewardService.Instance != null) TimedRewardService.Instance.StateChanged += RefreshBounty;
    }

    void OnDisable()
    {
        if (GemWallet.Instance != null) GemWallet.Instance.Changed -= OnGemsChanged;
        if (TimedRewardService.Instance != null) TimedRewardService.Instance.StateChanged -= RefreshBounty;
    }

    void Update()
    {
        if (!panelRoot.activeInHierarchy) return;
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= 0.5f)
        {
            refreshTimer = 0f;
            RefreshBounty();
        }
    }

    public void Show()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(true);
        RefreshAll();
    }

    public void Hide()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(false);
    }

    public void RefreshAll()
    {
        if (titleText != null) titleText.text = gameTitle;
        if (playButtonLabel != null && LevelManager.Instance != null)
            playButtonLabel.text = string.Format(playFormat, LevelManager.Instance.UnlockedIndex + 1);

        RefreshMusic();
        OnGemsChanged(GemWallet.Instance != null ? GemWallet.Instance.Gems : 0);
        RefreshBounty();
    }

    void RefreshMusic()
    {
        bool muted = MusicManager.Instance != null && MusicManager.Instance.IsMuted;
        if (musicButtonLabel != null) musicButtonLabel.text = muted ? musicOffText : musicOnText;
        if (musicButtonBg != null) musicButtonBg.color = muted ? musicOffColor : musicOnColor;
    }

    void OnGemsChanged(int gems)
    {
        if (gemsText != null)
            gemsText.text = string.Format(gemsFormat, BigNumber.Format(gems));
    }

    void RefreshBounty()
    {
        var svc = TimedRewardService.Instance;
        if (svc == null) return;

        bool ready = svc.CanClaim;
        if (bountyButton != null) bountyButton.interactable = ready;
        if (bountyButtonBg != null) bountyButtonBg.color = ready ? bountyReadyColor : bountyWaitColor;

        if (ready)
        {
            if (bountyTitleText != null) bountyTitleText.text = string.Format(bountyClaimFormat, svc.gemRewardAmount);
            if (bountyTimerText != null) bountyTimerText.text = bountyReadySubtext;
        }
        else
        {
            TimeSpan t = svc.TimeRemaining;
            if (bountyTitleText != null) bountyTitleText.text = "3H BOUNTY";
            if (bountyTimerText != null)
                bountyTimerText.text = string.Format(bountyWaitFormat, (int)t.TotalHours, t.Minutes, t.Seconds);
        }
    }

    void OnPlayClicked()
    {
        if (LevelManager.Instance != null)
            LevelManager.Instance.SelectLevel(LevelManager.Instance.UnlockedIndex);
    }

    void OnMusicClicked()
    {
        if (MusicManager.Instance != null) MusicManager.Instance.ToggleMute();
        RefreshMusic();
    }

    void OnLevelsClicked()
    {
        Hide();
        if (levelSelectMenu != null) levelSelectMenu.Show();
    }

    void OnBountyClicked()
    {
        if (TimedRewardService.Instance != null && TimedRewardService.Instance.TryClaim())
            RefreshBounty();
    }
}
