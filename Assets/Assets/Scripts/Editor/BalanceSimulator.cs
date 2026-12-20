using System;
using System.Text;
using UnityEditor;
using UnityEngine;

// Editor tool: simulates a greedy buyer across all LevelData assets and logs goal completion times.
// Helps tune goals, timers, modifiers, and star thresholds without hand-playing every level.
public static class BalanceSimulator
{
    const string GameConfigPath = "Assets/Config/GameConfig.asset";
    const string LevelsFolder = "Assets/Config/Levels";
    const int MaxSimulationMultiplier = 3; // cap simulation at 3x timeLimit so impossible levels report TIMEOUT

    // Mirrors GameConfig.UpgradeCost (including per-slot cost multipliers & friendly first pad cap).
    static double ComputeUpgradeCost(GameConfig cfg, int currentLevel, int slotIndex, float totalCostMult)
    {
        float slotMult = 1f;
        if (cfg.slotCostMultipliers != null && cfg.slotCostMultipliers.Length > 0)
        {
            int idx = Mathf.Clamp(slotIndex, 0, cfg.slotCostMultipliers.Length - 1);
            slotMult = cfg.slotCostMultipliers[idx];
        }

        double cost = Math.Round(cfg.baseCost * totalCostMult * slotMult * Math.Pow(cfg.costGrowth, currentLevel),
                                 MidpointRounding.AwayFromZero);
        if (slotIndex == 0 && currentLevel == 0 && cfg.firstPadFriendlyCost > 0)
            cost = Math.Min(cost, Math.Round(cfg.firstPadFriendlyCost, MidpointRounding.AwayFromZero));
        return cost;
    }

    static double ComputeIncomeAt(GameConfig cfg, int level, float totalIncomeMult)
    {
        if (level <= 0) return 0;
        return (cfg.baseIncome + cfg.incomeStep * (level - 1)) * totalIncomeMult;
    }

    // Estimates the expected long-run weather income multiplier using continuous-time duty cycle:
    // duty = P(event triggers) * (eventDuration / (clearInterval + eventDuration)).
    static double EstimateAverageWeatherMultiplier(GameConfig cfg, WeatherSystem weather,
                                                   LevelData level, float durMult, float intMult, float droughtBonus)
    {
        float cloudyChance = weather != null ? weather.cloudyChance : 0.35f;
        float cloudyMult = weather != null ? weather.cloudyMultiplier : 0.85f;
        float effectiveDroughtChance = Mathf.Clamp01(cfg.droughtChance + droughtBonus);

        double eventMult = cloudyChance * cloudyMult
                         + (1.0 - cloudyChance) * (effectiveDroughtChance * cfg.droughtMultiplier
                                                   + (1.0 - effectiveDroughtChance) * cfg.rainMultiplier);

        double duration = cfg.weatherDuration * durMult;
        double interval = cfg.weatherCheckInterval * intMult;
        double dutyCycle = level.weatherChance * (duration / Math.Max(0.001, interval + duration));

        return (1.0 - dutyCycle) * 1.0 + dutyCycle * eventMult;
    }

    // Greedy policy: each second, repeatedly buy the affordable upgrade with the highest
    // marginal income-per-coin ratio (ROI = deltaIncome / cost). Empty pads (0 -> 1) naturally
    // score highest early because buying a wheel gives baseIncome instead of incomeStep.
    static int SimulateGreedyRun(GameConfig cfg, WeatherSystem weather, LevelManager lm,
                                 LevelData level, out int effectiveSlots, out double effectiveStart,
                                 out double avgWeatherMult, out string finalLevels)
    {
        // Use the open scene's LevelManager tuning values when present; otherwise use script defaults.
        float expCost = lm != null ? lm.expensiveWheelsCostMultiplier : 1.35f;
        float slowCoins = lm != null ? lm.slowStartCoinsMultiplier : 0.70f;
        float slowInc = lm != null ? lm.slowStartIncomeMultiplier : 0.85f;
        float ldDur = lm != null ? lm.longDroughtDurationMultiplier : 1.80f;
        float ldInt = lm != null ? lm.longDroughtIntervalMultiplier : 0.75f;
        float ldBonus = lm != null ? lm.longDroughtExtraChance : 0.25f;
        int fewRed = lm != null ? lm.fewPadsReduction : 1;

        LevelModifier mod = level.levelModifier;
        float totalCostMult = level.wheelCostMultiplier * (mod == LevelModifier.ExpensiveWheels ? expCost : 1f);
        float totalIncomeMult = level.incomeMultiplier * (mod == LevelModifier.SlowStart ? slowInc : 1f);
        float durMult = mod == LevelModifier.LongDrought ? ldDur : 1f;
        float intMult = mod == LevelModifier.LongDrought ? ldInt : 1f;
        float droughtBonus = mod == LevelModifier.LongDrought ? ldBonus : 0f;

        effectiveSlots = mod == LevelModifier.FewPads ? Mathf.Max(1, level.slotCount - fewRed) : level.slotCount;
        double firstCost = ComputeUpgradeCost(cfg, 0, 0, totalCostMult);
        effectiveStart = mod == LevelModifier.SlowStart
            ? Math.Max(firstCost, Math.Floor(level.startingCoins * slowCoins))
            : level.startingCoins;

        avgWeatherMult = EstimateAverageWeatherMultiplier(cfg, weather, level, durMult, intMult, droughtBonus);

        int[] slotLevels = new int[effectiveSlots];
        double coins = effectiveStart;
        double totalEarned = 0;
        int maxSeconds = Mathf.CeilToInt(level.timeLimit * MaxSimulationMultiplier);

        for (int second = 1; second <= maxSeconds; second++)
        {
            // Step 1: buy every affordable upgrade in descending ROI order before this second pays out.
            while (true)
            {
                int bestSlot = -1;
                double bestRoi = 0;

                for (int i = 0; i < slotLevels.Length; i++)
                {
                    int lv = slotLevels[i];
                    if (lv >= cfg.maxLevel) continue;

                    double cost = ComputeUpgradeCost(cfg, lv, i, totalCostMult);
                    if (coins < cost) continue;

                    double deltaIncome = ComputeIncomeAt(cfg, lv + 1, totalIncomeMult)
                                       - ComputeIncomeAt(cfg, lv, totalIncomeMult);
                    double roi = deltaIncome / Math.Max(1.0, cost);
                    if (roi > bestRoi)
                    {
                        bestRoi = roi;
                        bestSlot = i;
                    }
                }

                if (bestSlot == -1) break;
                coins -= ComputeUpgradeCost(cfg, slotLevels[bestSlot], bestSlot, totalCostMult);
                slotLevels[bestSlot]++;
            }

            // Step 2: advance 1 economy tick (matches EconomyManager.PayIncome).
            double tickIncome = 0;
            for (int i = 0; i < slotLevels.Length; i++)
                tickIncome += ComputeIncomeAt(cfg, slotLevels[i], totalIncomeMult);

            tickIncome *= avgWeatherMult;
            coins += tickIncome;
            totalEarned += tickIncome;

            if (totalEarned >= level.goalCoins)
            {
                finalLevels = string.Join(",", slotLevels);
                return second;
            }
        }

        finalLevels = string.Join(",", slotLevels);
        return -1;
    }

    [MenuItem("Aqua Rescue/Simulate Balance")]
    public static void Run()
    {
        var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
        if (cfg == null)
        {
            Debug.LogError("BalanceSimulator: Could not find GameConfig at " + GameConfigPath);
            return;
        }

        var lm = UnityEngine.Object.FindFirstObjectByType<LevelManager>();
        var weather = UnityEngine.Object.FindFirstObjectByType<WeatherSystem>();

        string[] guids = AssetDatabase.FindAssets("t:LevelData", new[] { LevelsFolder });
        Array.Sort(guids, (a, b) => string.Compare(
            AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b), StringComparison.Ordinal));

        if (guids.Length == 0)
        {
            Debug.LogWarning("BalanceSimulator: No LevelData assets found in " + LevelsFolder);
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine("=== Aqua Rescue: Greedy Balance Simulation ===");
        sb.AppendLine("Target: Greedy optimal buyer ~50-63% of timeLimit (normal player ~60-75%).");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (level == null) continue;

            int seconds = SimulateGreedyRun(cfg, weather, lm, level,
                out int effSlots, out double effStart, out double avgW, out string finalLvls);

            if (seconds < 0)
            {
                sb.AppendLine($"[FAIL] {level.name} ({level.levelName}) | Mod={level.levelModifier} | " +
                              $"Pads={effSlots} Start={effStart:0} Goal={level.goalCoins:0} | TIMEOUT (>{level.timeLimit * MaxSimulationMultiplier:0}s)");
            }
            else
            {
                float usedPct = (seconds / level.timeLimit) * 100f;
                float leftRatio = Mathf.Clamp01(1f - seconds / level.timeLimit);
                int stars = leftRatio >= level.threeStarTimeFraction ? 3
                          : (leftRatio >= level.twoStarTimeFraction ? 2 : 1);
                string tag = usedPct <= 65f && usedPct >= 48f ? "OK" : (usedPct < 48f ? "EASY" : "HARD");

                sb.AppendLine($"[{tag}] {level.name} - {level.levelName} | Mod={level.levelModifier} | " +
                              $"Pads={effSlots} Start={effStart:0} Goal={BigNumber.Format(level.goalCoins)} | " +
                              $"AvgW={avgW:0.00} | Time={seconds}/{level.timeLimit:0}s ({usedPct:0.0}% used, {leftRatio * 100f:0.0}% left) | " +
                              $"GreedyStars={stars} | FinalLv=[{finalLvls}]");
            }
        }

        Debug.Log(sb.ToString());
    }
}
