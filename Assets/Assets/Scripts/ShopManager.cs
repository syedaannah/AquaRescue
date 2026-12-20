using System;
using UnityEngine;

// Manages permanent Gem Shop upgrades and persists purchased levels in PlayerPrefs.
public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance { get; private set; }

    [Header("Available Upgrades")]
    public UpgradeData[] upgrades;

    [Header("Persistence")]
    public string saveKeyPrefix = "aqua_upgrade_";

    [Header("Safety Clamps")]
    [Range(0.1f, 1f)] public float minWheelCostMultiplier = 0.25f; // prevents discounts from reaching 0 or negative cost

    public event Action Changed;

    void Awake()
    {
        // Singleton kept alive across scene reloads so shop levels stay synced with GameManager/LevelManager.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public int GetLevel(UpgradeData upgrade)
    {
        if (upgrade == null || string.IsNullOrEmpty(upgrade.id)) return 0;
        int saved = PlayerPrefs.GetInt(saveKeyPrefix + upgrade.id, 0);
        return Mathf.Clamp(saved, 0, upgrade.maxLevel);
    }

    public bool IsMaxed(UpgradeData upgrade)
    {
        return upgrade != null && GetLevel(upgrade) >= upgrade.maxLevel;
    }

    public int GetNextCost(UpgradeData upgrade)
    {
        return upgrade != null ? upgrade.CostAtLevel(GetLevel(upgrade)) : 0;
    }

    public bool CanBuy(UpgradeData upgrade)
    {
        if (upgrade == null || IsMaxed(upgrade)) return false;
        if (GemWallet.Instance == null) return false;
        return GemWallet.Instance.Gems >= GetNextCost(upgrade);
    }

    // Spends gems via GemWallet and saves the incremented upgrade level immediately.
    public bool TryBuy(UpgradeData upgrade)
    {
        if (!CanBuy(upgrade)) return false;

        int cost = GetNextCost(upgrade);
        if (!GemWallet.Instance.TrySpend(cost)) return false;

        int nextLevel = GetLevel(upgrade) + 1;
        PlayerPrefs.SetInt(saveKeyPrefix + upgrade.id, nextLevel);
        PlayerPrefs.Save();
        Changed?.Invoke();
        return true;
    }

    // Sums total effect value for all upgrades matching the requested effectType.
    float SumEffect(UpgradeEffectType type)
    {
        if (upgrades == null) return 0f;
        float total = 0f;
        foreach (var u in upgrades)
        {
            if (u != null && u.effectType == type)
                total += u.TotalEffect(GetLevel(u));
        }
        return total;
    }

    // Multipliers & bonuses read by LevelManager and EconomyManager.
    public float IncomeMultiplier => 1f + SumEffect(UpgradeEffectType.WheelSpeed);
    public float WheelCostMultiplier => Mathf.Max(minWheelCostMultiplier, 1f - SumEffect(UpgradeEffectType.CheaperWheels));
    public float ExtraOfflineCapSeconds => SumEffect(UpgradeEffectType.OfflineCap);
    public int ExtraPadCount => Mathf.RoundToInt(SumEffect(UpgradeEffectType.ExtraPad));

    // Viva helper: right-click component header in Inspector to reset all purchased upgrades.
    [ContextMenu("Reset Shop Upgrades")]
    public void ResetAllUpgrades()
    {
        if (upgrades != null)
        {
            foreach (var u in upgrades)
            {
                if (u != null && !string.IsNullOrEmpty(u.id))
                    PlayerPrefs.DeleteKey(saveKeyPrefix + u.id);
            }
        }
        PlayerPrefs.Save();
        Changed?.Invoke();
        Debug.Log("ShopManager: All shop upgrades reset to level 0.");
    }
}
