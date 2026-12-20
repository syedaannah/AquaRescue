using UnityEngine;

// Per-level rule twist so levels play differently, not just with bigger numbers.
public enum LevelModifier
{
    None,
    ExpensiveWheels,
    SlowStart,
    LongDrought,
    FewPads
}

// Holds per-level tuning values so new levels are added as assets, not code edits.
[CreateAssetMenu(menuName = "Aqua Rescue/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Identity")]
    public string levelName = "Level 1";

    [Header("Modifier (Gameplay Twist)")]
    public LevelModifier levelModifier = LevelModifier.None;
    [TextArea(1, 2)]
    public string modifierDescription = ""; // leave blank to use the built-in summary for levelModifier

    [Header("Goal & Timer")]
    [Min(1)] public double goalCoins = 300;   // total coins earned required to win
    [Min(1f)] public float timeLimit = 120f;  // seconds before the run fails

    [Header("River Layout")]
    [Min(1)] public int slotCount = 2;        // base number of wheel pads before modifier adjustment

    [Header("Per-Level Economy Scaling")]
    [Min(0)] public double startingCoins = 50;             // coins reset to this each run
    [Min(0.1f)] public float wheelCostMultiplier = 1f;     // scales GameConfig.UpgradeCost for this level
    [Min(0.1f)] public float incomeMultiplier = 1f;        // scales GameConfig.IncomeAt for this level

    [Header("Weather Difficulty")]
    [Range(0f, 1f)] public float weatherChance = 0.2f; // chance each weather check triggers an event

    [Header("Star Thresholds (fraction of timeLimit remaining)")]
    [Range(0f, 1f)] public float threeStarTimeFraction = 0.40f; // finish fast with smart upgrades -> 3 stars
    [Range(0f, 1f)] public float twoStarTimeFraction = 0.20f;   // solid finish -> 2 stars

    // Returns custom text if authored in the Inspector; otherwise falls back to a concise default.
    public string GetModifierDescription()
    {
        if (!string.IsNullOrWhiteSpace(modifierDescription))
            return modifierDescription;

        switch (levelModifier)
        {
            case LevelModifier.ExpensiveWheels:
                return "Expensive Wheels: +35% build & upgrade costs.";
            case LevelModifier.SlowStart:
                return "Slow Start: Fewer starting coins & -15% income.";
            case LevelModifier.LongDrought:
                return "Long Drought: Longer, more frequent dry spells.";
            case LevelModifier.FewPads:
                return "Few Pads: 1 fewer river pad available.";
            default:
                return "Standard Flow: Balanced river conditions.";
        }
    }

    public string GetModifierBadge()
    {
        switch (levelModifier)
        {
            case LevelModifier.ExpensiveWheels: return "EXPENSIVE WHEELS";
            case LevelModifier.SlowStart: return "SLOW START";
            case LevelModifier.LongDrought: return "LONG DROUGHT";
            case LevelModifier.FewPads: return "FEW PADS";
            default: return "STANDARD FLOW";
        }
    }
}
