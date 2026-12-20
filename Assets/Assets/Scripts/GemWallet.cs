using System;
using UnityEngine;

// Permanent currency wallet persisted in PlayerPrefs. Instance-based singleton (no static currency state).
public class GemWallet : MonoBehaviour
{
    public static GemWallet Instance { get; private set; }

    [Header("Persistence")]
    public string saveKey = "aqua_gems";

    [Header("Level Win Reward Tuning")]
    [Min(0)] public int gemsPerLevel = 5;              // base gems = levelNumber * gemsPerLevel
    [Min(0)] public int gemsPerStar = 5;               // bonus gems per star earned
    [Range(0f, 1f)] public float replayGemFraction = 0f;   // 0 = replaying a cleared level grants no new gems

    public int Gems { get; private set; }
    public int LastAwarded { get; private set; }
    public bool LastWasReplay { get; private set; }

    public event Action<int> Changed;

    void Awake()
    {
        // Keep one wallet alive across scene reloads so the gem count stays consistent.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Gems = Mathf.Max(0, PlayerPrefs.GetInt(saveKey, 0));
    }

    // Calculates and awards gems for winning a level; replays of already-cleared levels pay a reduced fraction.
    public int AwardForLevelWin(int levelNumber, int starsEarned, bool alreadyCleared)
    {
        int fullReward = levelNumber * gemsPerLevel + starsEarned * gemsPerStar;
        int awarded = alreadyCleared
            ? Mathf.RoundToInt(fullReward * replayGemFraction)
            : fullReward;

        LastAwarded = Mathf.Max(0, awarded);
        LastWasReplay = alreadyCleared;
        Add(LastAwarded);
        return LastAwarded;
    }

    public void Add(int amount)
    {
        if (amount <= 0) return;
        Gems += amount;
        Save();
        Changed?.Invoke(Gems);
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || Gems < amount) return false;
        Gems -= amount;
        Save();
        Changed?.Invoke(Gems);
        return true;
    }

    void Save()
    {
        PlayerPrefs.SetInt(saveKey, Gems);
        PlayerPrefs.Save();
    }

    // Viva testing helper: right-click component header in Inspector to clear saved gems.
    [ContextMenu("Reset Gems")]
    public void ResetGems()
    {
        Gems = 0;
        LastAwarded = 0;
        LastWasReplay = false;
        PlayerPrefs.DeleteKey(saveKey);
        PlayerPrefs.Save();
        Changed?.Invoke(Gems);
        Debug.Log("GemWallet: Gems reset to 0.");
    }
}
