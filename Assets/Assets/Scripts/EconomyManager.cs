using System;
using System.Globalization;
using UnityEngine;

// Money, income every second, buying/upgrading wheels, saving and offline earnings.
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance;

    public GameConfig config;
    public WheelSlot[] slots;

    public double Money { get; private set; }
    public double TotalEarned { get; private set; }
    public float IncomeMultiplier = 1f;   // set by WeatherSystem

    public event Action Changed;

    const string Key = "aqua_";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    float tick;
    bool saveEnabled = true;

    // Income per second with no weather effect (also used for offline earnings).
    public double BaseIncome
    {
        get
        {
            double sum = 0;
            foreach (var s in slots)
                if (s != null && s.gameObject.activeInHierarchy && !s.IsDisabledByObstacle)
                    sum += config.IncomeAt(s.Level) * s.EvolutionIncomeMultiplier;
            return sum;
        }
    }
    public double IncomePerSecond { get { return BaseIncome * IncomeMultiplier; } }

    void Awake() { Instance = this; }

    void Start()
    {
        // When LevelManager is present it resets coins per level, so skip loading old run coins.
        if (LevelManager.Instance != null) return;
        LoadOrNew();
    }

    void Update()
    {
        if (!GameManager.Instance.Running) return;
        tick += Time.deltaTime;
        while (tick >= 1f)
        {
            tick -= 1f;
            PayIncome();
        }
    }

    void PayIncome()
    {
        bool any = false;
        foreach (var s in slots)
        {
            if (s == null || !s.gameObject.activeInHierarchy || s.Level <= 0 || s.IsDisabledByObstacle) continue;
            double amount = config.IncomeAt(s.Level) * s.EvolutionIncomeMultiplier * IncomeMultiplier;
            Money += amount;
            TotalEarned += amount;
            s.Pop(amount);
            any = true;
        }
        if (any) Feedback.Instance.CoinTick();
        Changed?.Invoke();
    }

    // Called by LeakObstacle to drain run coins per second (never drops below 0).
    public void DrainCoins(double amount)
    {
        if (amount <= 0 || Money <= 0) return;
        Money = Math.Max(0, Money - amount);
        Changed?.Invoke();
    }

    // Empty slot = buy a wheel (level 0 -> 1). Occupied slot = upgrade.
    public bool TryBuyOrUpgrade(WheelSlot slot)
    {
        if (slot.Level >= config.maxLevel) return false;
        double cost = config.UpgradeCost(slot.Level, slot.SlotIndex);
        if (Money < cost)
        {
            Feedback.Instance.Deny(slot.transform.position);
            return false;
        }
        Money -= cost;
        slot.SetLevel(slot.Level + 1);
        Feedback.Instance.Upgrade(slot.transform.position);
        Save();
        Changed?.Invoke();
        return true;
    }

    public void ApplyOffline(double seconds)
    {
        float extraCap = ShopManager.Instance != null ? ShopManager.Instance.ExtraOfflineCapSeconds : 0f;
        seconds = Math.Min(seconds, config.offlineCapSeconds + extraCap);
        double earned = BaseIncome * seconds * config.offlineRate;
        if (earned <= 0) return;
        Money += earned;
        TotalEarned += earned;
        GameManager.Instance.ShowHint("Welcome back! Offline earnings: +" + BigNumber.Format(earned));
        Changed?.Invoke();
    }

    // Resets run coins and wheel levels for a fresh level (gems & persistent upgrades live outside runs).
    public void ResetForLevel(int activeSlotCount)
    {
        ResetForLevel(activeSlotCount, config.startingMoney);
    }

    public void ResetForLevel(int activeSlotCount, double startingCoins)
    {
        if (activeSlotCount > slots.Length)
            Debug.LogWarning("EconomyManager: Level asks for " + activeSlotCount +
                             " slots, but only " + slots.Length + " exist in the scene.");

        int enabledCount = Mathf.Clamp(activeSlotCount, 0, slots.Length);
        Money = startingCoins;
        TotalEarned = 0;
        IncomeMultiplier = 1f;
        tick = 0f;
        saveEnabled = true;

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            slots[i].SlotIndex = i;
            slots[i].gameObject.SetActive(i < enabledCount);
            slots[i].SetLevel(0);
        }
        Changed?.Invoke();
    }

    // Button for testing/video: pretend the player was away for one hour.
    public void SimulateOfflineHour() { ApplyOffline(3600); }

    void LoadOrNew()
    {
        if (PlayerPrefs.HasKey(Key + "money"))
        {
            Money = double.Parse(PlayerPrefs.GetString(Key + "money"), Inv);
            TotalEarned = double.Parse(PlayerPrefs.GetString(Key + "total", "0"), Inv);
            for (int i = 0; i < slots.Length; i++)
                slots[i].SetLevel(PlayerPrefs.GetInt(Key + "lvl" + i, 0));

            long last;
            if (long.TryParse(PlayerPrefs.GetString(Key + "time", "0"), out last) && last > 0)
            {
                double away = (DateTime.UtcNow.Ticks - last) / (double)TimeSpan.TicksPerSecond;
                if (away > 5) ApplyOffline(away);
            }
        }
        else
        {
            Money = config.startingMoney;
        }
        Changed?.Invoke();
    }

    public void Save()
    {
        if (!saveEnabled) return;
        PlayerPrefs.SetString(Key + "money", Money.ToString("R", Inv));
        PlayerPrefs.SetString(Key + "total", TotalEarned.ToString("R", Inv));
        for (int i = 0; i < slots.Length; i++) PlayerPrefs.SetInt(Key + "lvl" + i, slots[i].Level);
        PlayerPrefs.SetString(Key + "time", DateTime.UtcNow.Ticks.ToString());
        PlayerPrefs.Save();
    }

    // Called when a run ends or is restarted: wipes the save and stops further saving.
    public void ClearSave()
    {
        saveEnabled = false;
        foreach (var k in new[] { "money", "total", "time" }) PlayerPrefs.DeleteKey(Key + k);
        for (int i = 0; i < slots.Length; i++) PlayerPrefs.DeleteKey(Key + "lvl" + i);
        PlayerPrefs.Save();
    }

    void OnApplicationQuit() { Save(); }
    void OnApplicationPause(bool paused) { if (paused) Save(); }
}
