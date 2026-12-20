using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Permanent Gem Shop panel opened from MainMenuPanel. Spawns one ShopItemUI prefab per UpgradeData.
public class ShopPanel : MonoBehaviour
{
    [Header("References")]
    public GameObject panelRoot;
    public Transform itemsContainer;
    public ShopItemUI itemPrefab;
    public TextMeshProUGUI gemsText;
    public Button closeButton;

    [Header("Formatting")]
    public string gemsFormat = "Gems: {0}";

    readonly List<ShopItemUI> spawnedItems = new List<ShopItemUI>();

    void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (closeButton != null) closeButton.onClick.AddListener(Hide);
    }

    void OnDestroy()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(Hide);
    }

    void OnEnable()
    {
        if (ShopManager.Instance != null) ShopManager.Instance.Changed += RefreshAll;
        if (GemWallet.Instance != null) GemWallet.Instance.Changed += OnGemsChanged;
    }

    void OnDisable()
    {
        if (ShopManager.Instance != null) ShopManager.Instance.Changed -= RefreshAll;
        if (GemWallet.Instance != null) GemWallet.Instance.Changed -= OnGemsChanged;
    }

    public void Show()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(true);
        RebuildItems();
        RefreshAll();
    }

    public void Hide()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(false);
    }

    void RebuildItems()
    {
        if (itemsContainer == null || itemPrefab == null || ShopManager.Instance == null) return;

        for (int i = itemsContainer.childCount - 1; i >= 0; i--)
            Destroy(itemsContainer.GetChild(i).gameObject);
        spawnedItems.Clear();

        var upgrades = ShopManager.Instance.upgrades;
        if (upgrades == null) return;

        foreach (var upgrade in upgrades)
        {
            if (upgrade == null) continue;
            var ui = Instantiate(itemPrefab, itemsContainer);
            ui.Bind(upgrade);
            spawnedItems.Add(ui);
        }
    }

    void OnGemsChanged(int _)
    {
        RefreshAll();
    }

    void RefreshAll()
    {
        if (gemsText != null && GemWallet.Instance != null)
            gemsText.text = string.Format(gemsFormat, BigNumber.Format(GemWallet.Instance.Gems));

        foreach (var ui in spawnedItems)
            if (ui != null) ui.Refresh();
    }
}
