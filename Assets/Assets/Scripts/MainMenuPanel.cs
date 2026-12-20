using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main Menu level selector shown at launch. Spawns LevelCardButton prefabs for unlocked & locked levels.
public class MainMenuPanel : MonoBehaviour
{
    [Header("References")]
    public GameObject panelRoot;
    public Transform gridContainer;
    public LevelCardButton levelCardPrefab;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subtitleText;
    public TextMeshProUGUI totalStarsText;
    public TextMeshProUGUI totalGemsText;
    public Button shopButton;
    public ShopPanel shopPanel;
    public Button dailyButton;
    public DailyChallengePanel dailyChallengePanel;
    public Button backButton;
    public HomeScreenPanel homeScreenPanel;

    [Header("Copy & Formats")]
    public string gameTitle = "Aqua Rescue";
    public string gameSubtitle = "Choose a level to build water power and save the village";
    public string totalStarsFormat = "Stars: {0} / {1}";
    public string totalGemsFormat = "Gems: {0}";

    void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (shopButton != null) shopButton.onClick.AddListener(OnShopClicked);
        if (dailyButton != null) dailyButton.onClick.AddListener(OnDailyClicked);
        if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
    }

    void OnDestroy()
    {
        if (shopButton != null) shopButton.onClick.RemoveListener(OnShopClicked);
        if (dailyButton != null) dailyButton.onClick.RemoveListener(OnDailyClicked);
        if (backButton != null) backButton.onClick.RemoveListener(OnBackClicked);
    }

    void OnBackClicked()
    {
        Hide();
        if (homeScreenPanel != null) homeScreenPanel.Show();
    }

    void OnShopClicked()
    {
        if (shopPanel != null) shopPanel.Show();
    }

    void OnDailyClicked()
    {
        if (dailyChallengePanel != null) dailyChallengePanel.Show();
    }

    void OnEnable()
    {
        if (GemWallet.Instance != null) GemWallet.Instance.Changed += RefreshGems;
    }

    void OnDisable()
    {
        if (GemWallet.Instance != null) GemWallet.Instance.Changed -= RefreshGems;
    }

    void RefreshGems(int gems)
    {
        if (totalGemsText != null)
            totalGemsText.text = string.Format(totalGemsFormat, BigNumber.Format(gems));
    }

    public void Show()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(true);
        RebuildCards();
    }

    public void Hide()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (shopPanel != null) shopPanel.Hide();
        if (dailyChallengePanel != null) dailyChallengePanel.Hide();
        panelRoot.SetActive(false);
    }

    // Clears old cards first so reopening the menu never creates duplicate buttons.
    public void RebuildCards()
    {
        var lm = LevelManager.Instance;
        if (lm == null || lm.levels == null || gridContainer == null || levelCardPrefab == null) return;

        if (titleText != null) titleText.text = gameTitle;
        if (subtitleText != null) subtitleText.text = gameSubtitle;
        if (totalStarsText != null)
            totalStarsText.text = string.Format(totalStarsFormat, lm.GetTotalStars(), lm.MaxTotalStars);
        RefreshGems(GemWallet.Instance != null ? GemWallet.Instance.Gems : 0);

        for (int i = gridContainer.childCount - 1; i >= 0; i--)
            Destroy(gridContainer.GetChild(i).gameObject);

        for (int i = 0; i < lm.levels.Length; i++)
        {
            var card = Instantiate(levelCardPrefab, gridContainer);
            bool unlocked = i <= lm.UnlockedIndex;
            bool isCurrent = i == lm.UnlockedIndex;
            int stars = lm.GetBestStars(i);
            card.Setup(i, lm.levels[i], unlocked, isCurrent, stars, OnLevelChosen);
        }
    }

    void OnLevelChosen(int index)
    {
        if (LevelManager.Instance != null)
            LevelManager.Instance.SelectLevel(index);
    }
}
