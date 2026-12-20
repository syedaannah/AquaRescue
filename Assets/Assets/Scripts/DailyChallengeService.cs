using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

// Bonus rule applied on top of a base level for the Daily Challenge.
public enum DailyBonusModifier
{
    ExtraGoal,
    ExtraWeather
}

// Fetches today's UTC date via UnityWebRequest, turns it into a deterministic seed,
// and builds a one-off Daily Challenge LevelData with bonus Gem rewards.
public class DailyChallengeService : MonoBehaviour
{
    public static DailyChallengeService Instance { get; private set; }

    [Serializable]
    class TimeApiResponse
    {
        public string dateTime; // timeapi.io uses camelCase "dateTime"
        public string datetime; // worldtimeapi.org uses lowercase "datetime"
    }

    [Header("Time APIs (tried in order for reliability)")]
    public string timeApiUrl = "https://timeapi.io/api/time/current/zone?timeZone=UTC";
    public string fallbackTimeApiUrl = "https://worldtimeapi.org/api/timezone/Etc/UTC";
    public string httpDateFallbackUrl = "https://www.google.com/generate_204"; // reads standard HTTP Date header
    [Min(2)] public int requestTimeoutSeconds = 8;
    public bool fetchOnStart = true;

    [Header("Daily Challenge Tuning (No Magic Numbers)")]
    [Min(1f)] public float extraGoalMultiplier = 1.25f;
    [Range(0f, 1f)] public float extraWeatherBonus = 0.35f;
    [Min(1)] public int bonusGemReward = 25;
    public string completedDateKey = "aqua_daily_completed_date";

    [Header("Friendly Status Messages")]
    public string loadingMessage = "Fetching today's challenge...";
    public string offlineMessage = "No internet connection — Daily Challenge is unavailable right now. Normal levels still work!";
    public string readyMessage = "Ready! Complete today's challenge for bonus gems.";
    public string completedMessage = "Completed for today! Come back tomorrow for a new challenge.";

    public bool IsFetching { get; private set; }
    public bool IsAvailable { get; private set; }
    public bool IsCompletedToday => !string.IsNullOrEmpty(DateKey) && PlayerPrefs.GetString(completedDateKey, "") == DateKey;

    public string DateKey { get; private set; } = "";
    public int DailySeed { get; private set; }
    public DailyBonusModifier BonusModifier { get; private set; }
    public LevelData GeneratedLevel { get; private set; }
    public string StatusMessage { get; private set; } = "";
    public string ModifierSummary { get; private set; } = "";

    public event Action StateChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (fetchOnStart)
            FetchDailyChallenge();
    }

    public void FetchDailyChallenge()
    {
        if (IsFetching) return;
        StartCoroutine(FetchRoutine());
    }

    IEnumerator FetchRoutine()
    {
        IsFetching = true;
        IsAvailable = false;
        StatusMessage = loadingMessage;
        StateChanged?.Invoke();

        string[] urls = { timeApiUrl, fallbackTimeApiUrl, httpDateFallbackUrl };
        bool gotDate = false;
        int year = 0, month = 0, day = 0;

        foreach (string url in urls)
        {
            if (string.IsNullOrWhiteSpace(url)) continue;

            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = requestTimeoutSeconds;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.Log($"DailyChallengeService: '{url}' failed ({request.responseCode} - {request.error}). Trying next...");
                    continue;
                }

                // Prefer JSON body date; fall back to standard HTTP "Date" response header.
                if (TryParseJsonDate(request.downloadHandler.text, out year, out month, out day) ||
                    TryParseHttpDateHeader(request.GetResponseHeader("Date"), out year, out month, out day))
                {
                    gotDate = true;
                    break;
                }

                Debug.Log($"DailyChallengeService: '{url}' responded but no valid date was found. Trying next...");
            }
        }

        IsFetching = false;

        if (!gotDate)
        {
            StatusMessage = offlineMessage;
            Debug.Log("DailyChallengeService: All time endpoints unreachable. Normal game continues offline.");
            StateChanged?.Invoke();
            yield break;
        }

        BuildChallengeForDate(year, month, day);
        IsAvailable = GeneratedLevel != null;
        StatusMessage = IsAvailable
            ? (IsCompletedToday ? completedMessage : readyMessage)
            : offlineMessage;
        StateChanged?.Invoke();
    }

    bool TryParseJsonDate(string json, out int year, out int month, out int day)
    {
        year = month = day = 0;
        if (string.IsNullOrEmpty(json) || json.Length < 10) return false;

        try
        {
            var data = JsonUtility.FromJson<TimeApiResponse>(json);
            if (data == null) return false;

            string raw = !string.IsNullOrEmpty(data.dateTime) ? data.dateTime : data.datetime;
            if (string.IsNullOrEmpty(raw) || raw.Length < 10) return false;

            // Both APIs start with ISO "YYYY-MM-DD".
            string ymd = raw.Substring(0, 10);
            string[] parts = ymd.Split('-');
            if (parts.Length != 3) return false;

            return int.TryParse(parts[0], out year)
                && int.TryParse(parts[1], out month)
                && int.TryParse(parts[2], out day);
        }
        catch
        {
            return false;
        }
    }

    bool TryParseHttpDateHeader(string header, out int year, out int month, out int day)
    {
        year = month = day = 0;
        if (string.IsNullOrEmpty(header)) return false;

        if (DateTime.TryParse(header, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime utc))
        {
            year = utc.Year;
            month = utc.Month;
            day = utc.Day;
            return true;
        }
        return false;
    }

    void BuildChallengeForDate(int year, int month, int day)
    {
        var lm = LevelManager.Instance;
        if (lm == null || lm.levels == null || lm.levels.Length == 0)
        {
            GeneratedLevel = null;
            return;
        }

        // Deterministic seed YYYYMMDD guarantees every player gets the same challenge on the same UTC date.
        DateKey = $"{year:0000}-{month:00}-{day:00}";
        DailySeed = year * 10000 + month * 100 + day;

        var rng = new System.Random(DailySeed);
        LevelData baseLevel = lm.levels[rng.Next(0, lm.levels.Length)];
        BonusModifier = rng.Next(0, 2) == 0 ? DailyBonusModifier.ExtraGoal : DailyBonusModifier.ExtraWeather;

        // Clone at runtime so we never modify the project's saved LevelData assets.
        var runtimeLevel = ScriptableObject.CreateInstance<LevelData>();
        runtimeLevel.name = "Daily_" + DateKey;
        runtimeLevel.levelName = "Daily: " + baseLevel.levelName;
        runtimeLevel.levelModifier = baseLevel.levelModifier;
        runtimeLevel.goalCoins = baseLevel.goalCoins;
        runtimeLevel.timeLimit = baseLevel.timeLimit;
        runtimeLevel.slotCount = baseLevel.slotCount;
        runtimeLevel.startingCoins = baseLevel.startingCoins;
        runtimeLevel.wheelCostMultiplier = baseLevel.wheelCostMultiplier;
        runtimeLevel.incomeMultiplier = baseLevel.incomeMultiplier;
        runtimeLevel.weatherChance = baseLevel.weatherChance;
        runtimeLevel.threeStarTimeFraction = baseLevel.threeStarTimeFraction;
        runtimeLevel.twoStarTimeFraction = baseLevel.twoStarTimeFraction;

        if (BonusModifier == DailyBonusModifier.ExtraGoal)
        {
            runtimeLevel.goalCoins = Math.Round(baseLevel.goalCoins * extraGoalMultiplier, MidpointRounding.AwayFromZero);
            int pct = Mathf.RoundToInt((extraGoalMultiplier - 1f) * 100f);
            ModifierSummary = $"Bonus Twist: +{pct}% Goal ({BigNumber.Format(runtimeLevel.goalCoins)} coins)";
            runtimeLevel.modifierDescription = ModifierSummary;
        }
        else
        {
            runtimeLevel.weatherChance = Mathf.Clamp01(baseLevel.weatherChance + extraWeatherBonus);
            int pct = Mathf.RoundToInt(runtimeLevel.weatherChance * 100f);
            ModifierSummary = $"Bonus Twist: Stormy River ({pct}% weather chance)";
            runtimeLevel.modifierDescription = ModifierSummary;
        }

        if (GeneratedLevel != null)
            Destroy(GeneratedLevel);
        GeneratedLevel = runtimeLevel;
    }

    public void MarkCompletedToday()
    {
        if (string.IsNullOrEmpty(DateKey)) return;
        PlayerPrefs.SetString(completedDateKey, DateKey);
        PlayerPrefs.Save();
        StatusMessage = completedMessage;
        StateChanged?.Invoke();
    }
}
