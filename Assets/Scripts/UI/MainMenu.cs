using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SPRINT OR SHIFT - the Main Menu scene: Play, Settings, Quit, plus best times.
/// </summary>
public class MainMenu : MonoBehaviour
{
    public GameObject mainPanel;
    public Button playButton;
    public Button settingsButton;
    public Button quitButton;
    public SettingsPanel settingsPanel;
    public TMP_Text bestTimesText;

    [Tooltip("Level scene names, in order, for the best-times list.")]
    public string[] levels = { "Level1", "Level2" };

    void Start()
    {
        Time.timeScale = 1f;
        FirstPersonController.LockCursor(false);

        playButton.onClick.AddListener(GameManager.StartNewRun);
        settingsButton.onClick.AddListener(() => settingsPanel.Open(mainPanel));
        quitButton.onClick.AddListener(Quit);
        settingsPanel.gameObject.SetActive(false);

        ShowBestTimes();
    }

    void ShowBestTimes()
    {
        string text = "";
        for (int i = 0; i < levels.Length; i++)
        {
            float best = GameSettings.GetBestTime(levels[i]);
            text += $"LEVEL {i + 1}   {(best > 0f ? GameSettings.FormatTime(best) : "--:--")}\n";
        }
        bestTimesText.text = text.TrimEnd();
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
