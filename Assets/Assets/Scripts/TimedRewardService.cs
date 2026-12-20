using System;
using UnityEngine;

// 3-hour recurring bounty timer persisted in PlayerPrefs using UTC ticks.
// Rewards permanent Gems via GemWallet whenever the cooldown expires.
public class TimedRewardService : MonoBehaviour
{
    public static TimedRewardService Instance { get; private set; }

    [Header("Reward Tuning (No Magic Numbers)")]
    [Min(1)] public int gemRewardAmount = 15;
    [Min(0.01f)] public float cooldownHours = 3f; // resets every 3 hours
    public string nextClaimTicksKey = "aqua_bounty_next_ticks";

    public event Action StateChanged;

    long nextClaimUtcTicks;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        string saved = PlayerPrefs.GetString(nextClaimTicksKey, "0");
        long.TryParse(saved, out nextClaimUtcTicks);
    }

    public TimeSpan TimeRemaining
    {
        get
        {
            long remaining = nextClaimUtcTicks - DateTime.UtcNow.Ticks;
            return remaining > 0 ? TimeSpan.FromTicks(remaining) : TimeSpan.Zero;
        }
    }

    public bool CanClaim => TimeRemaining <= TimeSpan.Zero;

    public bool TryClaim()
    {
        if (!CanClaim) return false;

        if (GemWallet.Instance != null)
            GemWallet.Instance.Add(gemRewardAmount);

        nextClaimUtcTicks = DateTime.UtcNow.AddHours(cooldownHours).Ticks;
        PlayerPrefs.SetString(nextClaimTicksKey, nextClaimUtcTicks.ToString());
        PlayerPrefs.Save();

        StateChanged?.Invoke();
        return true;
    }

    // Viva demo helper: right-click component header in Inspector to make the bounty claimable immediately.
    [ContextMenu("Reset 3h Bounty Timer")]
    public void ResetTimer()
    {
        nextClaimUtcTicks = 0;
        PlayerPrefs.DeleteKey(nextClaimTicksKey);
        PlayerPrefs.Save();
        StateChanged?.Invoke();
        Debug.Log("TimedRewardService: Bounty timer reset — ready to claim!");
    }
}
