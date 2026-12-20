using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Cycles weather between Sun, Cloudy, Rain, and Drought with lighting, sky, cloud, and rain FX.
public class WeatherSystem : MonoBehaviour
{
    public enum WeatherType { Sun, Cloudy, Rain, Drought }

    public GameConfig config;
    public Light sun;
    public Camera skyCamera;

    [Header("Sun Light Colors")]
    public Color clearColor = Color.white;
    public Color cloudyColor = new Color(0.76f, 0.79f, 0.85f);
    public Color rainColor = new Color(0.55f, 0.65f, 0.90f);
    public Color droughtColor = new Color(1f, 0.70f, 0.40f);

    [Header("Sky Background Colors")]
    public Color sunSkyColor = new Color(0.56f, 0.79f, 0.96f);
    public Color cloudySkyColor = new Color(0.62f, 0.67f, 0.73f);
    public Color rainSkyColor = new Color(0.32f, 0.41f, 0.56f);
    public Color droughtSkyColor = new Color(0.88f, 0.65f, 0.40f);

    [Header("Sun Intensities")]
    public float sunIntensity = 1.15f;
    public float cloudyIntensity = 0.82f;
    public float rainIntensity = 0.65f;
    public float droughtIntensity = 1.40f;

    [Header("Cloudy Balance")]
    [Range(0f, 1f)] public float cloudyChance = 0.35f; // share of weather events that become Cloudy
    public float cloudyMultiplier = 0.85f;

    [Header("Optional Weather FX")]
    public ParticleSystem rainParticles;
    public GameObject cloudGroup;

    [Header("Timing (new)")]
    public float firstEventDelay = 15f;      // the first weather event ALWAYS happens after this many seconds
    public float checkIntervalSeconds = 15f; // then a chance roll every this many seconds

    [Header("Make Weather Obvious (new)")]
    public float overlayAlpha = 0.30f;       // strength of the screen tint
    public float fadeTime = 1.2f;            // seconds to fade the tint in/out
    public float bannerSeconds = 3f;         // how long the big "RAIN!" banner stays
    public bool lightning = true;            // random white flashes during Rain
    public float droughtBonusPerLevel = 0.03f; // droughts get more likely on higher levels

    public WeatherType CurrentWeather { get; private set; } = WeatherType.Sun;
    public float CurrentMultiplier { get; private set; } = 1f;
    public string Label { get; private set; } = "Weather: Sun";
    public event Action<WeatherType> Changed;

    float timer, activeLeft;
    bool active;
    bool useLevelWeatherChance;
    float levelWeatherChance;
    float modifierDurationMult = 1f;
    float modifierIntervalMult = 1f;
    float modifierDroughtBonus = 0f;

    bool firstEventDone;
    Image overlay;
    Color overlayTarget = Color.clear;
    GameObject bannerRoot;
    TextMeshProUGUI bannerText;
    float bannerLeft, lightningTimer;

    void Start()
    {
        if (skyCamera == null) skyCamera = Camera.main;
        BuildOverlay();
        ApplyVisuals(WeatherType.Sun);
    }

    // Creates a full-screen tint and a banner at run time (no prefab needed).
    void BuildOverlay()
    {
        var canvasGo = new GameObject("WeatherOverlayCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -5;   // behind the HUD so buttons stay clear

        var tint = new GameObject("Tint", typeof(RectTransform), typeof(Image));
        tint.transform.SetParent(canvasGo.transform, false);
        var tr = tint.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
        overlay = tint.GetComponent<Image>();
        overlay.color = Color.clear;
        overlay.raycastTarget = false;

        var bannerCanvasGo = new GameObject("WeatherBannerCanvas");
        bannerCanvasGo.transform.SetParent(transform, false);
        var bannerCanvas = bannerCanvasGo.AddComponent<Canvas>();
        bannerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        bannerCanvas.sortingOrder = 5;

        bannerRoot = new GameObject("Banner", typeof(RectTransform), typeof(Image));
        bannerRoot.transform.SetParent(bannerCanvasGo.transform, false);
        var br = bannerRoot.GetComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.78f);
        br.sizeDelta = new Vector2(900f, 90f);
        var bg = bannerRoot.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.55f);
        bg.raycastTarget = false;

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(bannerRoot.transform, false);
        var rt = textGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        bannerText = textGo.AddComponent<TextMeshProUGUI>();
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.fontSize = 44;
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.raycastTarget = false;
        bannerRoot.SetActive(false);
    }

    // Fades the tint, hides the banner and fires lightning. Runs every frame, even when the run is over.
    void UpdateVisualEffects()
    {
        if (overlay != null)
            overlay.color = Color.Lerp(overlay.color, overlayTarget, Time.deltaTime / Mathf.Max(0.05f, fadeTime));

        if (bannerLeft > 0f)
        {
            bannerLeft -= Time.deltaTime;
            if (bannerLeft <= 0f && bannerRoot != null) bannerRoot.SetActive(false);
        }

        if (lightning && overlay != null && CurrentWeather == WeatherType.Rain && GameManager.Instance.Running)
        {
            lightningTimer -= Time.deltaTime;
            if (lightningTimer <= 0f)
            {
                lightningTimer = UnityEngine.Random.Range(3f, 7f);
                overlay.color = new Color(1f, 1f, 1f, 0.55f);   // flash, then the Lerp above fades it back
                if (Feedback.Instance != null) Feedback.Instance.Shake();
            }
        }
    }

    void ShowBanner(WeatherType type, float mult)
    {
        if (bannerText == null) return;
        string title = type == WeatherType.Rain ? "HEAVY RAIN"
                     : type == WeatherType.Drought ? "DROUGHT"
                     : "CLOUDY SKIES";
        bool good = mult >= 1f;
        bannerText.text = title + "   income x" + mult.ToString("0.##");
        bannerText.color = good ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.75f, 0.45f);
        bannerRoot.SetActive(true);
        bannerLeft = bannerSeconds;
    }

    Color OverlayColorFor(WeatherType type)
    {
        switch (type)
        {
            case WeatherType.Cloudy: return new Color(0.45f, 0.5f, 0.55f, overlayAlpha * 0.7f);
            case WeatherType.Rain: return new Color(0.1f, 0.2f, 0.45f, overlayAlpha);
            case WeatherType.Drought: return new Color(1f, 0.55f, 0.15f, overlayAlpha);
            default: return Color.clear;
        }
    }

    void Update()
    {
        UpdateVisualEffects();
        if (!GameManager.Instance.Running) return;
        if (active)
        {
            activeLeft -= Time.deltaTime;
            if (activeLeft <= 0f) EndEvent();
        }
        else
        {
            timer += Time.deltaTime;
            // The first event is guaranteed so the player always sees weather; later ones are chance rolls.
            float needed = firstEventDone ? checkIntervalSeconds * modifierIntervalMult : firstEventDelay;
            if (timer >= needed)
            {
                timer = 0f;
                if (!firstEventDone)
                {
                    firstEventDone = true;
                    BeginEvent(PickNextWeather());
                }
                else
                {
                    float triggerChance = useLevelWeatherChance ? levelWeatherChance : 1f;
                    if (UnityEngine.Random.value < triggerChance)
                        BeginEvent(PickNextWeather());
                }
            }
        }
    }

    WeatherType PickNextWeather()
    {
        if (UnityEngine.Random.value < cloudyChance) return WeatherType.Cloudy;
        int levelIndex = LevelManager.Instance != null ? LevelManager.Instance.CurrentIndex : 0;
        float effectiveDroughtChance = Mathf.Clamp01(config.droughtChance + modifierDroughtBonus + droughtBonusPerLevel * levelIndex);
        return UnityEngine.Random.value < effectiveDroughtChance ? WeatherType.Drought : WeatherType.Rain;
    }

    void BeginEvent(WeatherType next)
    {
        active = true;
        activeLeft = config.weatherDuration * modifierDurationMult;
        CurrentWeather = next;

        float mult = MultiplierFor(next);
        CurrentMultiplier = mult;
        if (EconomyManager.Instance != null) EconomyManager.Instance.IncomeMultiplier = mult;

        ApplyVisuals(next);
        overlayTarget = OverlayColorFor(next);
        ShowBanner(next, mult);
        lightningTimer = 2f;
        Label = LabelFor(next, mult);
        Changed?.Invoke(next);

        if (Feedback.Instance != null)
        {
            Feedback.Instance.Flash(LightColorFor(next));
            Feedback.Instance.Shake();
        }
    }

    void EndEvent()
    {
        active = false;
        CurrentWeather = WeatherType.Sun;
        CurrentMultiplier = 1f;
        if (EconomyManager.Instance != null) EconomyManager.Instance.IncomeMultiplier = 1f;
        ApplyVisuals(WeatherType.Sun);
        overlayTarget = Color.clear;
        Label = "Weather: Sun";
        Changed?.Invoke(WeatherType.Sun);
    }

    void ApplyVisuals(WeatherType type)
    {
        if (sun != null)
        {
            sun.color = LightColorFor(type);
            sun.intensity = IntensityFor(type);
        }
        if (skyCamera != null)
            skyCamera.backgroundColor = SkyColorFor(type);

        if (cloudGroup != null)
            cloudGroup.SetActive(type == WeatherType.Cloudy || type == WeatherType.Rain);

        if (rainParticles != null)
        {
            if (type == WeatherType.Rain)
            {
                if (!rainParticles.isPlaying) rainParticles.Play();
            }
            else if (rainParticles.isPlaying)
            {
                rainParticles.Stop();
            }
        }
    }

    float MultiplierFor(WeatherType type)
    {
        switch (type)
        {
            case WeatherType.Cloudy: return cloudyMultiplier;
            case WeatherType.Rain: return config.rainMultiplier;
            case WeatherType.Drought: return config.droughtMultiplier;
            default: return 1f;
        }
    }

    Color LightColorFor(WeatherType type)
    {
        switch (type)
        {
            case WeatherType.Cloudy: return cloudyColor;
            case WeatherType.Rain: return rainColor;
            case WeatherType.Drought: return droughtColor;
            default: return clearColor;
        }
    }

    Color SkyColorFor(WeatherType type)
    {
        switch (type)
        {
            case WeatherType.Cloudy: return cloudySkyColor;
            case WeatherType.Rain: return rainSkyColor;
            case WeatherType.Drought: return droughtSkyColor;
            default: return sunSkyColor;
        }
    }

    float IntensityFor(WeatherType type)
    {
        switch (type)
        {
            case WeatherType.Cloudy: return cloudyIntensity;
            case WeatherType.Rain: return rainIntensity;
            case WeatherType.Drought: return droughtIntensity;
            default: return sunIntensity;
        }
    }

    string LabelFor(WeatherType type, float mult)
    {
        switch (type)
        {
            case WeatherType.Cloudy: return "CLOUDY: x" + mult.ToString("0.##");
            case WeatherType.Rain: return "RAIN: x" + mult.ToString("0.##");
            case WeatherType.Drought: return "DROUGHT: x" + mult.ToString("0.##");
            default: return "Weather: Sun";
        }
    }

    // Called by DroughtObstacle so obstacle droughts reuse the weather system's exact multiplier & visuals.
    public void TriggerDrought(float duration)
    {
        BeginEvent(WeatherType.Drought);
        if (duration > 0f) activeLeft = duration;
    }

    // Called by LevelManager so harder levels trigger weather events more often.
    public void SetWeatherChance(float chance)
    {
        levelWeatherChance = Mathf.Clamp01(chance);
        useLevelWeatherChance = true;
    }

    // Called by LevelManager to apply level modifiers such as LongDrought.
    public void SetModifier(float durationMult, float intervalMult, float droughtChanceBonus)
    {
        modifierDurationMult = Mathf.Max(0.1f, durationMult);
        modifierIntervalMult = Mathf.Max(0.1f, intervalMult);
        modifierDroughtBonus = Mathf.Clamp01(droughtChanceBonus);
    }

    // Guarantees every new level starts with sunny weather and a fresh timer.
    public void ResetWeather()
    {
        timer = 0f;
        activeLeft = 0f;
        firstEventDone = false;
        bannerLeft = 0f;
        if (bannerRoot != null) bannerRoot.SetActive(false);
        EndEvent();
        if (overlay != null) overlay.color = Color.clear;
    }

    // Handy viva helper: right-click WeatherSystem header in Play Mode to preview each weather state.
    [ContextMenu("Test Next Weather")]
    public void TestNextWeather()
    {
        int next = ((int)CurrentWeather + 1) % 4;
        BeginEvent((WeatherType)next);
    }
}
