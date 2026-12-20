using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pause menu card shown during gameplay: Resume, Music On/Off toggle, and Main Menu.
public class PausePanel : MonoBehaviour
{
    [Header("Panel & Buttons")]
    public GameObject panelRoot;
    public Button resumeButton;
    public Button musicToggleButton;
    public Image musicButtonBg;
    public TextMeshProUGUI musicButtonLabel;
    public Button mainMenuButton;

    [Header("Copy & Colors")]
    public string musicOnText = "Music: ON";
    public string musicOffText = "Music: OFF";
    public Color musicOnColor = new Color(0.14f, 0.56f, 0.42f, 1f);
    public Color musicOffColor = new Color(0.45f, 0.24f, 0.26f, 1f);

    void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
        if (musicToggleButton != null) musicToggleButton.onClick.AddListener(OnMusicToggleClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    void OnDestroy()
    {
        if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResumeClicked);
        if (musicToggleButton != null) musicToggleButton.onClick.RemoveListener(OnMusicToggleClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
    }

    public void Show()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(true);
        RefreshMusicButton();
    }

    public void Hide()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(false);
    }

    void RefreshMusicButton()
    {
        bool muted = MusicManager.Instance != null && MusicManager.Instance.IsMuted;
        if (musicButtonLabel != null)
            musicButtonLabel.text = muted ? musicOffText : musicOnText;
        if (musicButtonBg != null)
            musicButtonBg.color = muted ? musicOffColor : musicOnColor;
    }

    void OnResumeClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
    }

    void OnMusicToggleClicked()
    {
        if (MusicManager.Instance != null) MusicManager.Instance.ToggleMute();
        RefreshMusicButton();
    }

    void OnMainMenuClicked()
    {
        // Let GameFlowFSM hide PausePanel and open MainMenuPanel.
        if (LevelManager.Instance != null) LevelManager.Instance.ReturnToMainMenu();
    }
}
