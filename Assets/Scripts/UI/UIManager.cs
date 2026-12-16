using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SPRINT OR SHIFT - UI Management for a level (lives on the GameUI prefab).
///
/// Everything the player sees on screen during a level:
///   - HUD: level name, lives, timer.
///   - Feedback: the red "DON'T STOP!" overlay and centre-screen messages.
///   - Panels: Pause, Settings, Game Over, Victory.
///
/// The GameManager decides WHAT happens; this script only shows it. Buttons are
/// connected here in code, so the prefab only needs its references filled in.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("HUD")]
    public GameObject hud;
    public TMP_Text levelText;
    public TMP_Text timerText;
    [Tooltip("Parent of the life pips. One pip is created per starting life.")]
    public RectTransform livesRoot;

    [Header("Feedback")]
    [Tooltip("Full-screen red overlay that fades in while standing still.")]
    public CanvasGroup stillnessOverlay;
    public TMP_Text stillnessText;
    [Tooltip("Centre-screen text for level intros, 'Too slow', 'Level complete'.")]
    public TMP_Text messageText;
    [Tooltip("Flow streak counter (bottom centre).")]
    public TMP_Text flowText;

    [Header("Panels")]
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject victoryPanel;
    public TMP_Text victoryDetails;
    public SettingsPanel settingsPanel;

    [Header("Buttons")]
    public Button resumeButton;
    public Button restartButton;
    public Button settingsButton;
    public Button pauseMenuButton;
    public Button retryButton;
    public Button gameOverMenuButton;
    public Button playAgainButton;
    public Button victoryMenuButton;

    static readonly Color PipOn = new(0.25f, 1f, 0.95f);
    static readonly Color PipOff = new(1f, 1f, 1f, 0.15f);

    readonly List<Image> pips = new();
    Coroutine messageRoutine;
    Image overlayImage;

    void Awake()
    {
        var gm = FindAnyObjectByType<GameManager>();

        resumeButton.onClick.AddListener(gm.Resume);
        restartButton.onClick.AddListener(gm.RestartLevel);
        settingsButton.onClick.AddListener(() => settingsPanel.Open(pausePanel));
        pauseMenuButton.onClick.AddListener(gm.QuitToMenu);
        retryButton.onClick.AddListener(gm.RestartLevel);
        gameOverMenuButton.onClick.AddListener(gm.QuitToMenu);
        playAgainButton.onClick.AddListener(GameManager.StartNewRun);
        victoryMenuButton.onClick.AddListener(gm.QuitToMenu);

        levelText.text = gm.levelTitle;
        ShowStillness(0f, 0f);
        messageText.text = "";
        if (flowText != null) flowText.alpha = 0f;
    }

    // ------------------------------------------------------------------ HUD

    public void ShowTimer(float seconds) => timerText.text = GameSettings.FormatTime(seconds);

    /// <summary>Lit pips for the lives left, dim ones for lives lost.</summary>
    public void ShowLives(int lives, bool enabled)
    {
        livesRoot.gameObject.SetActive(enabled);
        if (!enabled) return;

        while (pips.Count < Mathf.Max(lives, GameRules.Active.startingLives))
        {
            var pip = new GameObject("Life", typeof(RectTransform)).AddComponent<Image>();
            pip.transform.SetParent(livesRoot, false);
            pip.rectTransform.sizeDelta = new Vector2(26f, 26f);
            pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f); // a diamond
            pips.Add(pip);
        }

        for (int i = 0; i < pips.Count; i++)
            pips[i].color = i < lives ? PipOn : PipOff;
    }

    // ------------------------------------------------------------- Feedback

    static readonly Color[] FlowColors =
    {
        new(1f, 1f, 1f), new(0.3f, 1f, 0.95f), new(0.4f, 1f, 0.45f), new(1f, 0.85f, 0.2f), new(1f, 0.3f, 0.75f),
    };
    float flowPop, flowAlpha;

    /// <summary>Flow streak on the HUD: hidden under 3 s, pops when a new tier is reached.</summary>
    public void ShowFlow(float seconds, int tier, bool tierUp)
    {
        if (flowText == null) return;
        if (tierUp) flowPop = 1f;
        flowPop = Mathf.MoveTowards(flowPop, 0f, Time.deltaTime * 2.5f);

        float target = seconds >= 3f ? 1f : 0f;
        flowAlpha = Mathf.MoveTowards(flowAlpha, target, Time.deltaTime * (target > 0f ? 4f : 1.5f));

        string label = tier > 0 ? $"FLOW x{tier + 1}" : "FLOW";
        if (seconds > 0f) flowText.text = $"{label}  <size=70%>{seconds:0.0}s</size>";
        flowText.color = FlowColors[Mathf.Clamp(tier, 0, FlowColors.Length - 1)];
        flowText.alpha = flowAlpha;
        flowText.rectTransform.localScale = Vector3.one * (1f + flowPop * 0.35f);
    }

    /// <summary>progress: 0 = moving, 1 = about to teleport. Fades the red overlay in.</summary>
    public void ShowStillness(float progress, float secondsLeft)
    {
        // Ignore tiny pauses, then fade in fast so the danger is obvious.
        float alpha = Mathf.InverseLerp(0.15f, 0.6f, progress);
        stillnessOverlay.alpha = alpha;

        // With stress effects on, the screen already drains and darkens, so the red
        // tint stays light and only the warning text stays strong.
        if (overlayImage == null) overlayImage = stillnessOverlay.GetComponent<Image>();
        if (overlayImage != null)
        {
            Color c = overlayImage.color;
            c.a = GameRules.Active.stressEffects ? 0.05f : 0.45f;
            overlayImage.color = c;
        }

        // The countdown text is a pop-up; without pop-ups the screen effects and heartbeat warn you.
        stillnessText.text = alpha > 0f && GameRules.Active.popUpMessages
            ? $"DON'T STOP!\n<size=50%>{secondsLeft:0.0}</size>" : "";
    }

    /// <summary>Shows centre-screen text for a few seconds (0 = keep it up).</summary>
    public void ShowMessage(string text, float duration)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, duration));
    }

    IEnumerator MessageRoutine(string text, float duration)
    {
        messageText.text = text;
        messageText.alpha = 1f;
        if (duration <= 0f) yield break;

        yield return new WaitForSeconds(duration);

        // Quick fade-out.
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            messageText.alpha = 1f - t / 0.4f;
            yield return null;
        }
        messageText.text = "";
    }

    // --------------------------------------------------------------- Panels

    /// <summary>Shows the panel that belongs to the new game state and hides the rest.</summary>
    public void ShowState(GameState state)
    {
        pausePanel.SetActive(state == GameState.Paused);
        gameOverPanel.SetActive(state == GameState.GameOver);
        victoryPanel.SetActive(state == GameState.Victory);
        settingsPanel.gameObject.SetActive(false);
        hud.SetActive(state != GameState.Victory);

        if (state != GameState.Playing)
            ShowStillness(0f, 0f);

        if (state == GameState.GameOver || state == GameState.Victory)
            ShowMessage("", 0f);

        if (state == GameState.Victory)
        {
            float best = GameSettings.GetBestTime(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            victoryDetails.text = $"Total time  {GameSettings.FormatTime(GameManager.RunTime)}\n" +
                                  $"<size=80%>Final level best  {GameSettings.FormatTime(best)}</size>";
        }
    }
}
