using System.Collections.Generic;
using UnityEngine;

// Game flow states used by GameFlowFSM (replaces loose bool flags in GameManager).
public enum GameFlowState
{
    MainMenu,
    LevelIntro,
    Playing,
    Paused,
    Result
}

/*
 * State Diagram (Aqua Rescue GameFlowFSM)
 * =======================================
 *
 *   [App Start]
 *        |
 *        +---------------------------+
 *        v                           | (Return to Main Menu)
 *  +-----------+  Select Level   +------------+
 *  | MainMenu  | --------------> | LevelIntro |
 *  +-----------+                 +------------+
 *        ^                             |
 *        |                             | Click "Start Level"
 *        |                             v
 *        |                       +------------+
 *        |                       |  Playing   | <-----+
 *        |                       +------------+       |
 *        |                         |        |         | Resume / Esc
 *        |     Pause / Esc         |        |         |
 *        |   +---------------------+        |         |
 *        |   v                              |         |
 *        | +------------+                   |         |
 *        +-|   Paused   |-------------------+---------+
 *        | +------------+
 *        |
 *        |     Goal Reached / Time Up
 *        |   +------------------------------+
 *        |   v
 *        | +------------+
 *        +-|   Result   |  (Replay / Next Level reloads straight into LevelIntro)
 *          +------------+
 *
 * Rule: ONLY the FSM's state Enter/Exit methods show or hide the top-level UI panels
 *       (MainMenuPanel, LevelIntroPanel, PausePanel, LevelResultPanel).
 */

// Contract implemented by each small flow state class.
public interface IGameFlowState
{
    void Enter();
    void Exit();
    void Tick();
}

// Finite State Machine coordinating game flow and owning top-level panel visibility.
public class GameFlowFSM
{
    readonly Dictionary<GameFlowState, IGameFlowState> states;
    IGameFlowState activeState;

    public GameFlowState CurrentState { get; private set; }
    public bool LastRunWon { get; set; }

    public GameFlowFSM(GameManager gm)
    {
        states = new Dictionary<GameFlowState, IGameFlowState>
        {
            { GameFlowState.MainMenu,   new MainMenuState(gm, this) },
            { GameFlowState.LevelIntro, new LevelIntroState(gm, this) },
            { GameFlowState.Playing,    new PlayingState(gm, this) },
            { GameFlowState.Paused,     new PausedState(gm, this) },
            { GameFlowState.Result,     new ResultState(gm, this) },
        };
    }

    // Transitions cleanly: Exit old state -> update CurrentState -> Enter new state.
    public void ChangeState(GameFlowState next)
    {
        if (activeState != null && CurrentState == next) return;
        activeState?.Exit();
        CurrentState = next;
        activeState = states[next];
        activeState.Enter();
    }

    public void Tick()
    {
        activeState?.Tick();
    }

    // Shared helper so only the FSM toggles top-level flow panels.
    public static void SetExclusivePanel(GameManager gm, GameFlowState target)
    {
        MainMenuPanel menu = LevelManager.Instance != null ? LevelManager.Instance.mainMenuPanel : null;
        bool hasHome = gm.homeScreenPanel != null;

        if (hasHome)
        {
            if (target == GameFlowState.MainMenu) gm.homeScreenPanel.Show();
            else gm.homeScreenPanel.Hide();
        }

        if (menu != null)
        {
            // When HomeScreenPanel is present, MainMenuPanel opens only when the player clicks Levels.
            if (target == GameFlowState.MainMenu && !hasHome) menu.Show();
            else menu.Hide();
        }

        if (gm.levelIntroPanel != null)
        {
            if (target == GameFlowState.LevelIntro)
            {
                int levelNum = LevelManager.Instance != null ? LevelManager.Instance.CurrentIndex + 1 : 1;
                int totalLevels = (LevelManager.Instance != null && LevelManager.Instance.levels != null)
                    ? LevelManager.Instance.levels.Length : 1;
                gm.levelIntroPanel.Show(gm.ActiveLevel, levelNum, totalLevels);
            }
            else if (gm.levelIntroPanel.panelRoot != null)
            {
                gm.levelIntroPanel.panelRoot.SetActive(false);
            }
        }

        if (gm.pausePanel != null)
        {
            if (target == GameFlowState.Paused) gm.pausePanel.Show();
            else gm.pausePanel.Hide();
        }

        if (gm.resultPanel != null)
            gm.resultPanel.SetActive(target == GameFlowState.Result);
    }
}

// --- 1. Main Menu (level selection & shop access) ---
public class MainMenuState : IGameFlowState
{
    readonly GameManager gm;
    readonly GameFlowFSM fsm;

    public MainMenuState(GameManager gm, GameFlowFSM fsm)
    {
        this.gm = gm;
        this.fsm = fsm;
    }

    public void Enter()
    {
        fsm.LastRunWon = false;
        GameFlowFSM.SetExclusivePanel(gm, GameFlowState.MainMenu);
        if (MusicManager.Instance != null) MusicManager.Instance.PlayMenuMusic();
    }

    public void Exit() { }
    public void Tick() { }
}

// --- 2. Level Intro (goal & modifier briefing before the timer starts) ---
public class LevelIntroState : IGameFlowState
{
    readonly GameManager gm;
    readonly GameFlowFSM fsm;

    public LevelIntroState(GameManager gm, GameFlowFSM fsm)
    {
        this.gm = gm;
        this.fsm = fsm;
    }

    public void Enter()
    {
        fsm.LastRunWon = false;
        GameFlowFSM.SetExclusivePanel(gm, GameFlowState.LevelIntro);
        if (MusicManager.Instance != null) MusicManager.Instance.PlayMenuMusic();
    }

    public void Exit() { }
    public void Tick() { }
}

// --- 3. Playing (active gameplay loop: timer, clicks, win/loss check, Esc to pause) ---
public class PlayingState : IGameFlowState
{
    readonly GameManager gm;
    readonly GameFlowFSM fsm;

    public PlayingState(GameManager gm, GameFlowFSM fsm)
    {
        this.gm = gm;
        this.fsm = fsm;
    }

    public void Enter()
    {
        GameFlowFSM.SetExclusivePanel(gm, GameFlowState.Playing);
        if (MusicManager.Instance != null) MusicManager.Instance.PlayGameplayMusic();
    }

    public void Exit() { }

    public void Tick()
    {
        if (GameManager.PauseKeyPressed() && gm.pausePanel != null)
        {
            fsm.ChangeState(GameFlowState.Paused);
            return;
        }
        gm.TickGameplay();
    }
}

// --- 4. Paused (freezes timer, income, weather, obstacles, and wheel spinning) ---
public class PausedState : IGameFlowState
{
    readonly GameManager gm;
    readonly GameFlowFSM fsm;

    public PausedState(GameManager gm, GameFlowFSM fsm)
    {
        this.gm = gm;
        this.fsm = fsm;
    }

    public void Enter()
    {
        GameFlowFSM.SetExclusivePanel(gm, GameFlowState.Paused);
    }

    public void Exit() { }

    public void Tick()
    {
        if (GameManager.PauseKeyPressed())
            fsm.ChangeState(GameFlowState.Playing);
    }
}

// --- 5. Result (win/loss summary card, stars, gems, next level / replay / menu) ---
public class ResultState : IGameFlowState
{
    readonly GameManager gm;
    readonly GameFlowFSM fsm;

    public ResultState(GameManager gm, GameFlowFSM fsm)
    {
        this.gm = gm;
        this.fsm = fsm;
    }

    public void Enter()
    {
        bool win = fsm.LastRunWon;
        if (gm.economy != null) gm.economy.ClearSave();

        // Save stars & gems BEFORE activating resultPanel so OnEnable UI reads updated totals.
        if (win && LevelManager.Instance != null && gm.ActiveLevel != null)
            LevelManager.Instance.RecordWinAndStars(gm.TimeLeft, gm.ActiveLevel.timeLimit);

        if (gm.resultTitle != null)
            gm.resultTitle.text = win ? "LEVEL COMPLETE!\nVillage saved." : "TIME'S UP!\nThe village ran dry.";

        GameFlowFSM.SetExclusivePanel(gm, GameFlowState.Result);

        // Trigger the Hidden -> SlideIn -> Idle Animator Controller on LevelResultPanel when entering Result.
        if (gm.resultPanel != null)
        {
            var driver = gm.resultPanel.GetComponentInChildren<UiAnimatorDriver>(true);
            if (driver != null) driver.PlayShow();
        }

        if (MusicManager.Instance != null) MusicManager.Instance.PlayResultSting(win);
        else if (Feedback.Instance != null) Feedback.Instance.EndJingle(win);
    }

    public void Exit() { }
    public void Tick() { }
}
