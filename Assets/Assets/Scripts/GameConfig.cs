using UnityEngine;

// All tunable numbers live here (ScriptableObject). Edit in the Inspector - no magic numbers in code.
[CreateAssetMenu(menuName = "Aqua Rescue/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Economy")]
    public double startingMoney = 50;
    public double baseCost = 50;        // cost of the first wheel
    public float costGrowth = 1.5f;     // cost = baseCost * costGrowth ^ currentLevel
    public float[] slotCostMultipliers = { 0.70f, 1.00f, 1.45f, 2.00f }; // pad 1 cheapest -> pad 4 priciest
    public double firstPadFriendlyCost = 40; // cap so the very first wheel stays cheap even on higher levels
    public double baseIncome = 10;      // income per second at level 1
    public double incomeStep = 5;       // extra income per second for each further level
    public int maxLevel = 5;

    [Header("Level Fallback")]
    public LevelData defaultLevel;      // used only when no LevelManager is in the scene

    [Header("Weather (twist)")]
    public float weatherCheckInterval = 30f;  // seconds of clear weather between events
    public float weatherDuration = 10f;       // how long an event lasts
    [Range(0f, 1f)] public float droughtChance = 0.5f;
    public float droughtMultiplier = 0.5f;
    public float rainMultiplier = 1.5f;

    [Header("Offline earnings")]
    [Range(0f, 1f)] public float offlineRate = 0.5f;  // fraction of normal income earned offline
    public float offlineCapSeconds = 3600f;           // max offline time counted

    [Header("Feedback")]
    public float shakeDuration = 0.15f;
    public float shakeStrength = 0.25f;
    public float popRise = 1.5f;
    public float popTime = 0.8f;
    public int burstCount = 20;

    // Reads active level from LevelManager (falls back to defaultLevel in standalone test scenes).
    LevelData ActiveLevel =>
        LevelManager.Instance != null && LevelManager.Instance.CurrentLevel != null
            ? LevelManager.Instance.CurrentLevel
            : defaultLevel;

    // Backwards-compatible overload (treats as slot 0).
    public double UpgradeCost(int currentLevel)
    {
        return UpgradeCost(currentLevel, 0);
    }

    // Cost to go from currentLevel to currentLevel + 1, scaled by level, modifier, shop discount, and pad index.
    public double UpgradeCost(int currentLevel, int slotIndex)
    {
        float mult = LevelManager.Instance != null && LevelManager.Instance.CurrentLevel != null
            ? LevelManager.Instance.ActiveCostMultiplier
            : (ActiveLevel != null ? ActiveLevel.wheelCostMultiplier : 1f);

        float slotMult = 1f;
        if (slotCostMultipliers != null && slotCostMultipliers.Length > 0)
        {
            int idx = Mathf.Clamp(slotIndex, 0, slotCostMultipliers.Length - 1);
            slotMult = slotCostMultipliers[idx];
        }

        double cost = System.Math.Round(baseCost * mult * slotMult * System.Math.Pow(costGrowth, currentLevel),
                                        System.MidpointRounding.AwayFromZero);

        // Keep the very first empty pad friendly & accessible even on harder levels.
        if (slotIndex == 0 && currentLevel == 0 && firstPadFriendlyCost > 0)
            cost = System.Math.Min(cost, System.Math.Round(firstPadFriendlyCost, System.MidpointRounding.AwayFromZero));

        return cost;
    }

    // Income per second of one wheel at a given level, scaled by level + modifier.
    public double IncomeAt(int level)
    {
        if (level <= 0) return 0;
        float mult = LevelManager.Instance != null && LevelManager.Instance.CurrentLevel != null
            ? LevelManager.Instance.ActiveIncomeMultiplier
            : (ActiveLevel != null ? ActiveLevel.incomeMultiplier : 1f);
        return (baseIncome + incomeStep * (level - 1)) * mult;
    }
}
