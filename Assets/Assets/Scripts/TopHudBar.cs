using TMPro;
using UnityEngine;
using UnityEngine.UI;

// High-contrast top HUD bar matching the menu palette (timer left, coins/income + progress bar center, replay/menu right).
public class TopHudBar : MonoBehaviour
{
    [Header("Left: Timer & Weather")]
    public TextMeshProUGUI timerText;
    public float warnSeconds = 30f;
    public float dangerSeconds = 10f;
    public Color normalTimerColor = Color.white;
    public Color warnTimerColor = new Color(0.99f, 0.77f, 0.22f, 1f);
    public Color dangerTimerColor = new Color(0.97f, 0.36f, 0.36f, 1f);

    public Image weatherBadgeBg;
    public TextMeshProUGUI weatherText;
    public Color sunBadgeColor = new Color(0.85f, 0.60f, 0.14f, 0.90f);
    public Color cloudyBadgeColor = new Color(0.42f, 0.48f, 0.56f, 0.92f);
    public Color rainBadgeColor = new Color(0.20f, 0.48f, 0.80f, 0.92f);
    public Color droughtBadgeColor = new Color(0.80f, 0.36f, 0.18f, 0.92f);

    [Header("Center: Coins, Income & Goal Progress")]
    public TextMeshProUGUI levelTagText;
    public TextMeshProUGUI coinsText;
    public UiAnimatorDriver coinsPulseAnimator; // pulses when coins increase
    public TextMeshProUGUI incomeText;
    public TextMeshProUGUI goalText;
    public Image progressFill;
    public Color progressStartColor = new Color(0.05f, 0.65f, 0.91f, 1f);
    public Color progressCompleteColor = new Color(0.22f, 0.85f, 0.56f, 1f);

    [Header("Right: Corner Actions")]
    public Button pauseButton;
    public Button replayButton;
    public Button menuButton;

    [Header("Formats")]
    public string levelTagFormat = "Lv {0} · {1}";
    public string coinsFormat = "Coins: {0}";
    public string incomeFormat = "+{0}/s";
    public string goalFormat = "Goal: {0} / {1}";
    public int secondsPerMinute = 60;

    double lastCoins = -1;

    void Awake()
    {
        if (pauseButton != null) pauseButton.onClick.AddListener(OnPauseClicked);
        if (replayButton != null) replayButton.onClick.AddListener(OnReplayClicked);
        if (menuButton != null) menuButton.onClick.AddListener(OnMenuClicked);
    }

    void OnDestroy()
    {
        if (pauseButton != null) pauseButton.onClick.RemoveListener(OnPauseClicked);
        if (replayButton != null) replayButton.onClick.RemoveListener(OnReplayClicked);
        if (menuButton != null) menuButton.onClick.RemoveListener(OnMenuClicked);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        var eco = EconomyManager.Instance;
        var weather = gm != null ? gm.weather : null;
        if (gm == null || eco == null) return;

        // Timer with warning tints as time runs low
        float left = Mathf.Max(0f, gm.TimeLeft);
        if (timerText != null)
        {
            int secs = Mathf.CeilToInt(left);
            timerText.text = (secs / secondsPerMinute) + ":" + (secs % secondsPerMinute).ToString("00");
            timerText.color = left <= dangerSeconds
                ? dangerTimerColor
                : (left <= warnSeconds ? warnTimerColor : normalTimerColor);
        }

        // Weather badge updates text and tint to match Sun / Cloudy / Rain / Drought
        if (weather != null)
        {
            if (weatherText != null)
                weatherText.text = FormatWeatherShort(weather.CurrentWeather, weather.CurrentMultiplier);
            if (weatherBadgeBg != null)
                weatherBadgeBg.color = BadgeColorFor(weather.CurrentWeather);
        }

        // Center coins & income (+ pulse animation whenever coins increase)
        if (coinsText != null)
            coinsText.text = string.Format(coinsFormat, BigNumber.Format(eco.Money));
        if (lastCoins >= 0 && eco.Money > lastCoins && coinsPulseAnimator != null)
            coinsPulseAnimator.PlayPulse();
        lastCoins = eco.Money;
        if (incomeText != null)
            incomeText.text = string.Format(incomeFormat, BigNumber.Format(eco.IncomePerSecond));

        // Goal progress bar & label
        LevelData level = gm.ActiveLevel;
        if (level != null)
        {
            int levelNum = LevelManager.Instance != null ? LevelManager.Instance.CurrentIndex + 1 : 1;
            if (levelTagText != null)
                levelTagText.text = string.Format(levelTagFormat, levelNum, level.levelName);

            double earned = eco.TotalEarned;
            double goal = System.Math.Max(1, level.goalCoins);
            float t = Mathf.Clamp01((float)(earned / goal));

            if (goalText != null)
                goalText.text = string.Format(goalFormat, BigNumber.Format(earned), BigNumber.Format(goal));
            if (progressFill != null)
            {
                progressFill.fillAmount = t;
                progressFill.color = Color.Lerp(progressStartColor, progressCompleteColor, t);
            }
        }
    }

    string FormatWeatherShort(WeatherSystem.WeatherType type, float mult)
    {
        switch (type)
        {
            case WeatherSystem.WeatherType.Cloudy: return "CLOUDY x" + mult.ToString("0.##");
            case WeatherSystem.WeatherType.Rain: return "RAIN x" + mult.ToString("0.##");
            case WeatherSystem.WeatherType.Drought: return "DROUGHT x" + mult.ToString("0.##");
            default: return "SUN x" + mult.ToString("0.##");
        }
    }

    Color BadgeColorFor(WeatherSystem.WeatherType type)
    {
        switch (type)
        {
            case WeatherSystem.WeatherType.Cloudy: return cloudyBadgeColor;
            case WeatherSystem.WeatherType.Rain: return rainBadgeColor;
            case WeatherSystem.WeatherType.Drought: return droughtBadgeColor;
            default: return sunBadgeColor;
        }
    }

    void OnPauseClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.PauseGame();
    }

    void OnReplayClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.Restart();
    }

    void OnMenuClicked()
    {
        if (LevelManager.Instance != null) LevelManager.Instance.ReturnToMainMenu();
    }
}
