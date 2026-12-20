using UnityEngine;
using UnityEngine.SceneManagement;

// Loads LevelData into scene systems, manages Main Menu flow, unlocks levels, and saves 1-3 stars.
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance;

    [Header("Level List (in order)")]
    public LevelData[] levels;

    [Header("Scene References")]
    public GameManager gameManager;
    public EconomyManager economy;
    public WeatherSystem weather;
    public MainMenuPanel mainMenuPanel; // optional; when assigned, game launches to the level select menu

    [Header("Defaults")]
    [Min(0)] public int startLevelIndex = 0; // used on first launch when no progress is saved
    [Min(1)] public int maxStarsPerLevel = 3;

    [Header("Modifier Tuning (No Magic Numbers)")]
    [Min(1f)] public float expensiveWheelsCostMultiplier = 1.35f; // +35% wheel build & upgrade cost
    [Range(0.1f, 1f)] public float slowStartCoinsMultiplier = 0.70f;  // 30% fewer starting coins (clamped to >= 1st wheel cost)
    [Range(0.1f, 1f)] public float slowStartIncomeMultiplier = 0.85f; // -15% wheel income speed
    [Min(1f)] public float longDroughtDurationMultiplier = 1.80f;     // weather events last 1.8x longer
    [Range(0.2f, 1f)] public float longDroughtIntervalMultiplier = 0.75f; // shorter clear gaps between weather checks
    [Range(0f, 1f)] public float longDroughtExtraChance = 0.25f;      // extra drought probability on top of config.droughtChance
    [Min(1)] public int fewPadsReduction = 1;                         // removes 1 river pad (clamped to at least 1)

    // Separate keys from EconomyManager so clearing a run save never wipes unlocked levels or stars.
    const string UnlockedKey = "aqua_unlocked_level";
    const string CurrentKey = "aqua_current_level";
    const string StarsKeyPrefix = "aqua_stars_";

    // True only when reloading straight into gameplay via Replay or Next Level.
    static bool skipMenuOnce;

    // Ensures fresh Play always opens the Main Menu even with Unity 6 Fast Enter Play Mode (no domain reload).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        skipMenuOnce = false;
    }

    public int CurrentIndex { get; private set; }
    public int UnlockedIndex { get; private set; }
    public int LastEarnedStars { get; private set; }
    public int LastEarnedGems { get; private set; }
    public bool LastWinWasReplay { get; private set; }

    // Effective economy multipliers for the active level + its modifier (read by GameConfig).
    public float ActiveCostMultiplier { get; private set; } = 1f;
    public float ActiveIncomeMultiplier { get; private set; } = 1f;

    public LevelData CurrentLevel =>
        IsDailyRunActive && activeDailyLevel != null
            ? activeDailyLevel
            : ((levels != null && levels.Length > 0) ? levels[CurrentIndex] : null);

    public bool HasNextLevel =>
        !IsDailyRunActive && levels != null && CurrentIndex + 1 < levels.Length;

    public bool IsDailyRunActive { get; private set; }
    LevelData activeDailyLevel;
    int activeDailyBonusGems;

    void Awake()
    {
        Instance = this;
        LoadProgress();
    }

    void Start()
    {
        bool openMenu = mainMenuPanel != null && !skipMenuOnce;
        skipMenuOnce = false;

        if (openMenu)
            OpenMainMenu();
        else
            LoadCurrentLevel();
    }

    // Loads saved unlock/current indices and clamps them so stale prefs can never lock out or overflow.
    void LoadProgress()
    {
        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("LevelManager: Assign at least one LevelData asset in the Inspector.");
            CurrentIndex = 0;
            UnlockedIndex = 0;
            return;
        }

        int maxIndex = levels.Length - 1;
        UnlockedIndex = Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, startLevelIndex), 0, maxIndex);
        CurrentIndex = Mathf.Clamp(PlayerPrefs.GetInt(CurrentKey, startLevelIndex), 0, UnlockedIndex);
    }

    // Transitions GameFlowFSM to MainMenu (FSM owns panel visibility and menu music).
    public void OpenMainMenu()
    {
        if (mainMenuPanel == null) return;
        if (gameManager != null) gameManager.PrepareMenuView();
    }

    // Wired to the Menu button on the result card (and HUD later): resets active run state cleanly.
    public void ReturnToMainMenu()
    {
        IsDailyRunActive = false;
        activeDailyLevel = null;
        activeDailyBonusGems = 0;
        if (economy != null) economy.ClearSave();
        if (weather != null) weather.ResetWeather();
        if (ObstacleSpawner.Instance != null) ObstacleSpawner.Instance.ResetForLevel();
        OpenMainMenu();
    }

    // Called by MainMenuPanel when the player picks an unlocked level card (supports replaying older levels).
    public void SelectLevel(int index)
    {
        if (levels == null || index < 0 || index > UnlockedIndex || index >= levels.Length) return;

        IsDailyRunActive = false;
        activeDailyLevel = null;
        activeDailyBonusGems = 0;
        CurrentIndex = index;
        PlayerPrefs.SetInt(CurrentKey, CurrentIndex);
        PlayerPrefs.Save();

        // LoadCurrentLevel triggers GameManager.StartLevel, so GameFlowFSM closes MainMenuPanel.
        LoadCurrentLevel();
    }

    // Called by DailyChallengePanel to play today's runtime-generated bonus level.
    public void StartDailyChallenge(LevelData dailyLevel, int bonusGems)
    {
        if (dailyLevel == null) return;
        IsDailyRunActive = true;
        activeDailyLevel = dailyLevel;
        activeDailyBonusGems = Mathf.Max(0, bonusGems);
        LoadCurrentLevel();
    }

    // Applies the active LevelData to economy, weather, and game state in a fixed order.
    public void LoadCurrentLevel()
    {
        LevelData level = CurrentLevel;
        if (level == null) return;

        LastEarnedStars = 0;
        LastEarnedGems = 0;
        LastWinWasReplay = false;

        ApplyModifier(level, out int effectiveSlots, out double effectiveStartCoins,
                      out float durMult, out float intMult, out float droughtBonus);

        if (economy != null) economy.ResetForLevel(effectiveSlots, effectiveStartCoins);
        if (weather != null)
        {
            weather.ResetWeather();
            weather.SetWeatherChance(level.weatherChance);
            weather.SetModifier(durMult, intMult, droughtBonus);
        }
        if (ObstacleSpawner.Instance != null) ObstacleSpawner.Instance.ResetForLevel();
        if (gameManager != null) gameManager.StartLevel(level);
    }

    // Translates LevelData.levelModifier into concrete multipliers for economy, layout, and weather.
    public void ApplyModifier(LevelData level, out int effectiveSlots, out double effectiveStartCoins,
                              out float weatherDurationMult, out float weatherIntervalMult, out float droughtChanceBonus)
    {
        LevelModifier mod = level != null ? level.levelModifier : LevelModifier.None;
        float modCost = mod == LevelModifier.ExpensiveWheels ? expensiveWheelsCostMultiplier : 1f;
        float modIncome = mod == LevelModifier.SlowStart ? slowStartIncomeMultiplier : 1f;
        float shopCost = ShopManager.Instance != null ? ShopManager.Instance.WheelCostMultiplier : 1f;
        float shopIncome = ShopManager.Instance != null ? ShopManager.Instance.IncomeMultiplier : 1f;

        ActiveCostMultiplier = (level != null ? level.wheelCostMultiplier : 1f) * modCost * shopCost;
        ActiveIncomeMultiplier = (level != null ? level.incomeMultiplier : 1f) * modIncome * shopIncome;

        effectiveSlots = GetEffectiveSlotCount(level);

        // Compute the first wheel cost so SlowStart never soft-locks the player below 1 affordable wheel.
        GameConfig cfg = economy != null ? economy.config : (gameManager != null ? gameManager.config : null);
        double firstWheelCost = cfg != null
            ? System.Math.Round(cfg.baseCost * ActiveCostMultiplier, System.MidpointRounding.AwayFromZero)
            : 0;
        double baseStart = level != null ? level.startingCoins : 0;
        effectiveStartCoins = mod == LevelModifier.SlowStart
            ? System.Math.Max(firstWheelCost, System.Math.Floor(baseStart * slowStartCoinsMultiplier))
            : baseStart;

        weatherDurationMult = mod == LevelModifier.LongDrought ? longDroughtDurationMultiplier : 1f;
        weatherIntervalMult = mod == LevelModifier.LongDrought ? longDroughtIntervalMultiplier : 1f;
        droughtChanceBonus = mod == LevelModifier.LongDrought ? longDroughtExtraChance : 0f;
    }

    // Shared by LevelManager and LevelIntroPanel so the briefing always shows the real pad count.
    public int GetEffectiveSlotCount(LevelData level)
    {
        if (level == null) return 0;
        int raw = level.slotCount;
        if (level.levelModifier == LevelModifier.FewPads)
            raw = Mathf.Max(1, raw - fewPadsReduction);
        if (ShopManager.Instance != null)
            raw += ShopManager.Instance.ExtraPadCount;
        if (economy != null && economy.slots != null && economy.slots.Length > 0)
            raw = Mathf.Min(raw, economy.slots.Length);
        return raw;
    }

    // Called by GameManager on win: unlocks the next level, saves best 1-3 stars, and awards permanent gems.
    public void RecordWinAndStars(float timeLeft, float timeLimit)
    {
        LevelData level = CurrentLevel;
        float ratio = timeLimit > 0f ? Mathf.Clamp01(timeLeft / timeLimit) : 0f;

        // Daily Challenge awards its flat bonus gems and never unlocks/modifies normal campaign progress.
        if (IsDailyRunActive)
        {
            if (level != null && ratio >= level.threeStarTimeFraction) LastEarnedStars = 3;
            else if (level != null && ratio >= level.twoStarTimeFraction) LastEarnedStars = 2;
            else LastEarnedStars = 1;

            bool alreadyDone = DailyChallengeService.Instance != null && DailyChallengeService.Instance.IsCompletedToday;
            LastWinWasReplay = alreadyDone;
            LastEarnedGems = (!alreadyDone && GemWallet.Instance != null) ? activeDailyBonusGems : 0;
            if (!alreadyDone && GemWallet.Instance != null && activeDailyBonusGems > 0)
                GemWallet.Instance.Add(activeDailyBonusGems);
            if (!alreadyDone && DailyChallengeService.Instance != null)
                DailyChallengeService.Instance.MarkCompletedToday();
            return;
        }

        // Read before saving stars so we know whether this win is a replay of an already-cleared level.
        int prevBest = GetBestStars(CurrentIndex);
        bool alreadyCleared = prevBest > 0;

        if (level != null && ratio >= level.threeStarTimeFraction) LastEarnedStars = 3;
        else if (level != null && ratio >= level.twoStarTimeFraction) LastEarnedStars = 2;
        else LastEarnedStars = 1;

        if (LastEarnedStars > prevBest)
        {
            PlayerPrefs.SetInt(StarsKeyPrefix + CurrentIndex, LastEarnedStars);
            PlayerPrefs.Save();
        }

        LastWinWasReplay = alreadyCleared;
        LastEarnedGems = GemWallet.Instance != null
            ? GemWallet.Instance.AwardForLevelWin(CurrentIndex + 1, LastEarnedStars, alreadyCleared)
            : 0;

        OnLevelWon();
    }

    // Unlocks the next level in sequence without overwriting higher unlock progress.
    public void OnLevelWon()
    {
        if (!HasNextLevel) return;

        int nextIndex = CurrentIndex + 1;
        if (nextIndex > UnlockedIndex)
        {
            UnlockedIndex = nextIndex;
            PlayerPrefs.SetInt(UnlockedKey, UnlockedIndex);
            PlayerPrefs.Save();
        }
    }

    public int GetBestStars(int index)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(StarsKeyPrefix + index, 0), 0, maxStarsPerLevel);
    }

    public int GetTotalStars()
    {
        if (levels == null) return 0;
        int sum = 0;
        for (int i = 0; i < levels.Length; i++) sum += GetBestStars(i);
        return sum;
    }

    public int MaxTotalStars => levels != null ? levels.Length * maxStarsPerLevel : 0;

    // Called by GameManager.Restart() so Replay/Try Again reloads straight into the level instead of Main Menu.
    public static void SkipMainMenuOnNextLoad()
    {
        skipMenuOnce = true;
    }

    // Wired to NextLevelButton; advances only to an unlocked next level and reloads straight into it.
    public void NextLevel()
    {
        if (!HasNextLevel || CurrentIndex + 1 > UnlockedIndex) return;

        CurrentIndex++;
        PlayerPrefs.SetInt(CurrentKey, CurrentIndex);
        PlayerPrefs.Save();

        skipMenuOnce = true;
        if (economy != null) economy.ClearSave();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Convenience helper for viva demos: right-click component header in Inspector to reset unlocks & stars.
    [ContextMenu("Reset Level Progress")]
    public void ResetLevelProgress()
    {
        PlayerPrefs.DeleteKey(UnlockedKey);
        PlayerPrefs.DeleteKey(CurrentKey);
        if (levels != null)
            for (int i = 0; i < levels.Length; i++)
                PlayerPrefs.DeleteKey(StarsKeyPrefix + i);
        PlayerPrefs.Save();
        UnlockedIndex = Mathf.Clamp(startLevelIndex, 0, levels != null && levels.Length > 0 ? levels.Length - 1 : 0);
        CurrentIndex = UnlockedIndex;
        Debug.Log("LevelManager: Progress and stars reset to level index " + CurrentIndex);
    }
}
