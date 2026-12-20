using UnityEngine;

// Effect categories supported by the permanent Gem Shop.
public enum UpgradeEffectType
{
    WheelSpeed,     // adds to income multiplier (e.g., 0.15 = +15% per level)
    CheaperWheels,  // subtracts from wheel cost multiplier (e.g., 0.08 = -8% per level)
    OfflineCap,     // adds extra seconds to offline earnings cap (e.g., 1800 = +30 min per level)
    ExtraPad        // adds extra active river pad slots (e.g., 1 = +1 pad, max level 1)
}

// Data asset defining one permanent shop upgrade purchased with Gems.
[CreateAssetMenu(menuName = "Aqua Rescue/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    [Header("Identity")]
    public string id = "upgrade_id";            // unique PlayerPrefs key suffix
    public string displayName = "New Upgrade";
    [TextArea(1, 2)]
    public string description = "";

    [Header("Cost & Limits")]
    [Min(1)] public int gemCost = 10;           // cost to buy level 1
    [Min(1f)] public float gemCostGrowth = 1.5f; // cost(level) = gemCost * gemCostGrowth ^ currentLevel
    [Min(1)] public int maxLevel = 5;

    [Header("Effect")]
    public UpgradeEffectType effectType = UpgradeEffectType.WheelSpeed;
    [Min(0f)] public float valuePerLevel = 0.1f;

    // Gem cost to advance from currentLevel to currentLevel + 1.
    public int CostAtLevel(int currentLevel)
    {
        return Mathf.Max(1, Mathf.RoundToInt(gemCost * Mathf.Pow(gemCostGrowth, currentLevel)));
    }

    // Cumulative bonus applied at the given purchased level.
    public float TotalEffect(int currentLevel)
    {
        return Mathf.Max(0, currentLevel) * valuePerLevel;
    }
}
