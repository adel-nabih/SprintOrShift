using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>What the level is doing right now. Only one state at a time.</summary>
public enum GameState { Playing, Paused, LevelComplete, GameOver, Victory }

/// <summary>
/// SPRINT OR SHIFT - one GameManager per level scene: the game's rules referee.
///
/// Responsibilities:
///   - Game state (Playing, Paused, LevelComplete, GameOver, Victory).
///   - Lives: each stillness teleport costs one; at 0 it's Game Over.
///   - The level timer and best times.
///   - Holding the level's Start Point (the one place the spawn is set).
///   - Moving between levels through the SceneLoader.
///
/// It does NOT draw anything: the UIManager shows the HUD and panels, and other
/// systems (audio, effects) listen to the events below instead of being called directly.
/// Other scripts talk to it through GameManager.Instance.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    /// <summary>Time across every level of the current run (reset from the main menu).</summary>
    public static float RunTime { get; private set; }

    [Header("Level")]
    public string levelTitle = "LEVEL 1";
    public string levelSubtitle = "DON'T STOP. DON'T LOOK BACK.";
    [Tooltip("Scene to load after the portal. Leave EMPTY on the last level to show the Victory screen.")]
    public string nextSceneName = "Level2";
    [Tooltip("Seconds between touching the portal and loading the next level.")]
    public float transitionDelay = 2.5f;

    [Header("Scene References")]
    public FirstPersonController player;
    [Tooltip("Where the player spawns and is teleported back to.")]
    public Transform startPoint;
    public UIManager ui;
    [Tooltip("The level's look and sound (music and ambience are read by the AudioManager).")]
    public LevelTheme theme;

    [Header("Rule overrides for this level")]
    [Tooltip("FollowRules = use the GameRules switch. ForceOff/ForceOn = this level decides.")]
    public RuleSwitch watcher = RuleSwitch.FollowRules;
    public RuleSwitch speedIsLight = RuleSwitch.FollowRules;
    public RuleSwitch ghost = RuleSwitch.FollowRules;

    // What is actually on in this level right now (global switch + this level's override).
    public bool WatcherOn => GameRules.IsOn(GameRules.Active.watcherEnabled, watcher);
    public bool SpeedIsLightOn => GameRules.IsOn(GameRules.Active.speedIsLightEnabled, speedIsLight);
    public bool GhostOn => GameRules.IsOn(GameRules.Active.ghostEnabled, ghost);

    public GameState State { get; private set; } = GameState.Playing;
    public int Lives { get; private set; }
    public float LevelTime { get; private set; }
    public bool IsLastLevel => string.IsNullOrEmpty(nextSceneName);

    // Events for systems that react to the game (audio, effects, UI).
    public event Action<GameState> StateChanged;
    public event Action<int> LivesChanged;
    public event Action PlayerTeleported;

    DynamicMazeWall[] dynamicWalls;
    GameState stateBeforePause;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        dynamicWalls = FindObjectsByType<DynamicMazeWall>();
        Lives = GameRules.Active.startingLives;

        ui.ShowLives(Lives, GameRules.Active.livesEnabled);
        if (GameRules.Active.popUpMessages)
            ui.ShowMessage($"{levelTitle}\n<size=45%>{levelSubtitle}</size>", 3f);
        SetState(GameState.Playing);
    }

    void Update()
    {
        if (State == GameState.Playing)
        {
            LevelTime += Time.deltaTime;
            RunTime += Time.deltaTime;
            ui.ShowTimer(LevelTime);
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        // Shortcut on the end screens: R plays again.
        if (kb.rKey.wasPressedThisFrame)
        {
            if (State == GameState.GameOver) RestartLevel();
            else if (State == GameState.Victory) StartNewRun();
        }
    }

    // ------------------------------------------------------------ Events

    /// <summary>
    /// Called by the player after being sent back to Start.
    /// reason is the headline shown on screen ("TOO SLOW!", "CAUGHT!").
    /// </summary>
    public void OnPlayerTeleported(string reason = "TOO SLOW!")
    {
        if (State != GameState.Playing) return;

        // Every shifting wall goes back to how it began, so the level is fair again.
        foreach (DynamicMazeWall wall in dynamicWalls)
            wall.ResetWall();

        PlayerTeleported?.Invoke();

        if (!GameRules.Active.livesEnabled)
        {
            if (GameRules.Active.popUpMessages)
                ui.ShowMessage($"{reason}\n<size=45%>BACK TO START</size>", 1.5f);
            return;
        }

        Lives--;
        LivesChanged?.Invoke(Lives);
        ui.ShowLives(Lives, true);

        if (Lives <= 0)
        {
            SetState(GameState.GameOver);
            return;
        }

        string left = Lives == 1 ? "LAST LIFE" : $"{Lives} LIVES LEFT";
        if (GameRules.Active.popUpMessages)
            ui.ShowMessage($"{reason}\n<size=45%>{left}</size>", 1.5f);
    }

    /// <summary>Called by the player when they touch the Finish Portal.</summary>
    public void OnPortalReached()
    {
        if (State != GameState.Playing) return;

        bool newRecord = GameSettings.SubmitTime(SceneManager.GetActiveScene().name, LevelTime);

        if (IsLastLevel)
        {
            SetState(GameState.Victory);
            return;
        }

        SetState(GameState.LevelComplete);
        string record = newRecord ? "  NEW BEST!" : "";
        var flow = player.GetComponent<FlowStreak>();
        string flowLine = flow != null && GameRules.Active.flowStreak ? $"\nLONGEST FLOW {flow.Best:0.0}s" : "";
        ui.ShowMessage($"{levelTitle} COMPLETE\n<size=45%>{GameSettings.FormatTime(LevelTime)}{record}{flowLine}</size>", transitionDelay);
        StartCoroutine(LoadNextLevel());
    }

    IEnumerator LoadNextLevel()
    {
        yield return new WaitForSeconds(transitionDelay);
        SceneLoader.Load(nextSceneName);
    }

    /// <summary>Called every frame by the player. progress: 0 = moving, 1 = about to teleport.</summary>
    public void UpdateStillnessWarning(float progress)
    {
        ui.ShowStillness(progress, player.stillnessLimit * (1f - progress));
    }

    // ------------------------------------------------- Buttons / menu actions

    public void Pause()
    {
        if (State != GameState.Playing || Jumpscare.Active) return;
        stateBeforePause = State;
        SetState(GameState.Paused);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        SetState(stateBeforePause);
    }

    public void RestartLevel() => SceneLoader.ReloadCurrent();

    public void QuitToMenu() => SceneLoader.LoadMainMenu();

    /// <summary>Starts a fresh run from Level 1 (resets the run timer).</summary>
    public static void StartNewRun()
    {
        RunTime = 0f;
        SceneLoader.Load(SceneLoader.FirstLevelScene);
    }

    // ------------------------------------------------------------ State

    void SetState(GameState next)
    {
        State = next;

        bool playing = next == GameState.Playing;
        player.InputEnabled = playing;
        Time.timeScale = next == GameState.Paused ? 0f : 1f;
        Time.fixedDeltaTime = 0.02f; // undo any slow motion
        FirstPersonController.LockCursor(playing);

        ui.ShowState(next);
        StateChanged?.Invoke(next);
    }
}
