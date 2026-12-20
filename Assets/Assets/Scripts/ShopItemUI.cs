using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI card for a single UpgradeData item inside ShopPanel (TextMeshPro, zero magic numbers).
public class ShopItemUI : MonoBehaviour
{
    [Header("References")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI levelText;
    public Button buyButton;
    public Image buyButtonBg;
    public TextMeshProUGUI buyButtonLabel;

    [Header("Colors & Formats")]
    public Color affordableColor = new Color(0.05f, 0.65f, 0.91f, 1f);
    public Color unaffordableColor = new Color(0.32f, 0.37f, 0.44f, 0.9f);
    public Color maxedColor = new Color(0.16f, 0.52f, 0.36f, 1f);
    public string levelFormat = "Lv {0} / {1}";
    public string costFormat = "{0} Gems";
    public string maxedText = "MAXED";

    UpgradeData boundUpgrade;

    void Awake()
    {
        if (buyButton != null) buyButton.onClick.AddListener(OnBuyClicked);
    }

    void OnDestroy()
    {
        if (buyButton != null) buyButton.onClick.RemoveListener(OnBuyClicked);
    }

    public void Bind(UpgradeData upgrade)
    {
        boundUpgrade = upgrade;
        Refresh();
    }

    public void Refresh()
    {
        if (boundUpgrade == null || ShopManager.Instance == null) return;

        int level = ShopManager.Instance.GetLevel(boundUpgrade);
        bool maxed = level >= boundUpgrade.maxLevel;
        bool canBuy = ShopManager.Instance.CanBuy(boundUpgrade);

        if (nameText != null) nameText.text = boundUpgrade.displayName;
        if (descriptionText != null) descriptionText.text = boundUpgrade.description;
        if (levelText != null) levelText.text = string.Format(levelFormat, level, boundUpgrade.maxLevel);

        if (buyButton != null) buyButton.interactable = !maxed && canBuy;
        if (buyButtonBg != null)
            buyButtonBg.color = maxed ? maxedColor : (canBuy ? affordableColor : unaffordableColor);
        if (buyButtonLabel != null)
            buyButtonLabel.text = maxed
                ? maxedText
                : string.Format(costFormat, ShopManager.Instance.GetNextCost(boundUpgrade));
    }

    void OnBuyClicked()
    {
        if (boundUpgrade == null || ShopManager.Instance == null) return;
        if (ShopManager.Instance.TryBuy(boundUpgrade))
            Refresh();
    }
}
