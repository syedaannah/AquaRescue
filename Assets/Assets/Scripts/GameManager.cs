using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Coordinates gameplay loop, click picking, HUD refresh, and delegates flow/panel state to GameFlowFSM.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public GameConfig config;
    public EconomyManager economy;
    public WeatherSystem weather;
    public Camera cam;

    public Text moneyText, incomeText, goalText, timerText, weatherText, hintText, resultTitle;
    public TextMeshProUGUI levelNameText; // optional TMP label for the current level name
    public GameObject resultPanel;
    public LevelIntroPanel levelIntroPanel; // optional pre-level goal briefing card
    public PausePanel pausePanel;           // optional pause menu card
    public HomeScreenPanel homeScreenPanel; // optional launch title screen (Play / Music / Levels / 3h Bounty)

    // Single source of truth for game flow (replaces Running / IsPaused / LastRunWon bool fields).
    public GameFlowFSM Flow { get; private set; }
    public GameFlowState CurrentState => Flow != null ? Flow.CurrentState : GameFlowState.MainMenu;

    // Read-only convenience facades so existing gameplay & UI scripts keep working without rewrites.
    public bool Running => Flow != null && Flow.CurrentState == GameFlowState.Playing;
    public bool IsPaused => Flow != null && Flow.CurrentState == GameFlowState.Paused;
    public bool LastRunWon => Flow != null && Flow.LastRunWon;

    public LevelData ActiveLevel => activeLevel;
    public float TimeLeft => timeLeft;
    LevelData activeLevel;
    float timeLeft;
    float hintTimer;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Flow = new GameFlowFSM(this);
        ShowHint("Click a pad to buy a water wheel. Click a wheel to upgrade it.");
    }

    void Start()
    {
        // When LevelManager is present it drives StartLevel() / PrepareMenuView().
        if (LevelManager.Instance != null) return;
        StartLevel(config.defaultLevel);
    }

    // Configures goal, timer, and transitions FSM into LevelIntro (or directly to Playing if no intro panel).
    public void StartLevel(LevelData level)
    {
        if (level == null)
        {
            Debug.LogError("GameManager: No LevelData supplied (assign LevelManager levels or GameConfig.defaultLevel).");
            Flow.ChangeState(GameFlowState.MainMenu);
            return;
        }

        activeLevel = level;
        timeLeft = level.timeLimit;
        if (levelNameText != null) levelNameText.text = level.levelName;
        RefreshHud();

        Flow.ChangeState(levelIntroPanel != null ? GameFlowState.LevelIntro : GameFlowState.Playing);
    }

    // Called by LevelIntroPanel when the player clicks Start Level.
    public void BeginRun()
    {
        if (activeLevel == null) return;
        Flow.ChangeState(GameFlowState.Playing);
    }

    // Transitions FSM cleanly to MainMenu (pauses gameplay & hides all other flow panels).
    public void PrepareMenuView()
    {
        Flow.ChangeState(GameFlowState.MainMenu);
    }

    // Freezes gameplay systems cleanly without changing Time.timeScale (keeps UI transitions responsive).
    public void PauseGame()
    {
        if (CurrentState != GameFlowState.Playing || pausePanel == null) return;
        Flow.ChangeState(GameFlowState.Paused);
    }

    public void ResumeGame()
    {
        if (CurrentState != GameFlowState.Paused) return;
        Flow.ChangeState(GameFlowState.Playing);
    }

    void Update()
    {
        Flow.Tick();
        RefreshHud();
    }

    // Called by PlayingState.Tick() every frame while actively playing.
    public void TickGameplay()
    {
        if (activeLevel == null) return;
        timeLeft -= Time.deltaTime;
        HandleClick();
        if (economy.TotalEarned >= activeLevel.goalCoins) End(true);
        else if (timeLeft <= 0f) End(false);
    }

    public static bool PauseKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null &&
               UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void HandleClick()
    {
        if (!PointerInput.PressedThisFrame()) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        Ray ray = cam.ScreenPointToRay(PointerInput.Position());
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            // Check clickable obstacles first so clearing debris sitting on top of a wheel takes priority.
            var obs = hit.collider.GetComponentInParent<Obstacle>();
            if (obs != null)
            {
                obs.OnClicked();
                return;
            }
            var slot = hit.collider.GetComponentInParent<WheelSlot>();
            if (slot != null) economy.TryBuyOrUpgrade(slot);
        }
    }

    void End(bool win)
    {
        Flow.LastRunWon = win;
        Flow.ChangeState(GameFlowState.Result);
    }

    // Wired to the Restart buttons. Reloads directly into the current level (skips Main Menu).
    public void Restart()
    {
        LevelManager.SkipMainMenuOnNextLoad();
        economy.ClearSave();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ShowHint(string message)
    {
        hintText.text = message;
        hintTimer = 5f;
    }

    void RefreshHud()
    {
        moneyText.text = "Coins: " + BigNumber.Format(economy.Money);
        incomeText.text = "Income: +" + BigNumber.Format(economy.IncomePerSecond) + "/s";
        if (activeLevel != null)
            goalText.text = "Earned " + BigNumber.Format(economy.TotalEarned) + " / " + BigNumber.Format(activeLevel.goalCoins);
        int t = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
        timerText.text = (t / 60) + ":" + (t % 60).ToString("00");
        weatherText.text = weather.Label;
        if (hintTimer > 0f)
        {
            hintTimer -= Time.deltaTime;
            if (hintTimer <= 0f) hintText.text = "";
        }
    }
}
