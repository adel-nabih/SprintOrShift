using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - every optional rule in one place, so they can be switched
/// on and off to test which combination plays best.
///
/// The asset lives at Assets/Resources/GameRules.asset (edit it in the Inspector).
/// While playing, press Tab to flip the same switches live (RulesDebugMenu).
/// Each level can also force a rule on or off (the overrides on its GameManager).
/// Runtime changes go to a copy (GameRules.Active), so testing never edits the asset.
///
/// To add a new rule: add a bool (and its tuning values) here, then check
/// GameRules.IsOn(...) in the script that implements it. The Tab menu
/// picks up new fields automatically.
/// </summary>
[CreateAssetMenu(menuName = "Sprint or Shift/Game Rules", fileName = "GameRules")]
public class GameRules : ScriptableObject
{
    [Header("Lives")]
    [Tooltip("Each stillness teleport costs a life. At 0 lives it's Game Over.")]
    public bool livesEnabled = true;
    [Range(1, 9)] public int startingLives = 3;

    [Header("The Watcher")]
    [Tooltip("A figure follows you through the maze, but only moves while you are NOT looking at it. If it reaches you, you lose a life.")]
    public bool watcherEnabled = true;
    [Tooltip("Metres per second while unseen (the player runs at 11).")]
    [Range(1f, 16f)] public float watcherSpeed = 9f;
    [Tooltip("Seconds after you leave the start before it steps out after you.")]
    [Range(0f, 15f)] public float watcherStartDelay = 2.5f;
    [Tooltip("How close it has to get to catch you.")]
    [Range(0.5f, 3f)] public float watcherCatchDistance = 1.8f;
    [Tooltip("Catch-up: while it's far away AND out of sight it races towards you (you hear its footsteps speed up), then drops to normal speed once it's close enough to see.")]
    public bool watcherCatchUp = true;
    [Tooltip("Catch-up speed (the player runs at 11).")]
    [Range(6f, 40f)] public float watcherCatchUpSpeed = 30f;
    [Tooltip("Walking distance (metres) where it stops racing and goes back to normal speed.")]
    [Range(6f, 30f)] public float watcherCloseRange = 16f;
    [Tooltip("Jumpscare: when it catches you, its face fills the screen with a screech, a red flash and a hard shake, then the screen cuts to black and you're back at Start. Off = you're sent back instantly.")]
    public bool jumpscare = true;
    [Tooltip("Ground shake: every step it takes shakes your camera, harder the closer it is, with a low rumble when it's right behind you.")]
    public bool watcherGroundShake = true;
    [Tooltip("Light drain: lights near it dim and stutter, so the corridor goes dark around it as it comes.")]
    public bool watcherDrainsLights = true;
    [Tooltip("Uncanny: it moves in stiff stop-motion jerks, its head stays locked on you at a wrong angle, and it twitches while you stare.")]
    public bool watcherUncanny = true;

    [Header("Interface")]
    [Tooltip("Text pop-ups: the level title at the start, 'CAUGHT! 2 LIVES LEFT', and the 'DON'T STOP!' countdown. Off = the game explains itself through sound and the screen effects.")]
    public bool popUpMessages = false;

    [Header("Speed Is Light")]
    [Tooltip("Your light depends on how fast you move: sprinting lights the corridor, slowing down shrinks it, standing still is darkness.")]
    public bool speedIsLightEnabled = true;
    [Tooltip("Flashlight reach (metres) when standing still.")]
    [Range(0f, 15f)] public float minLightRange = 3f;
    [Tooltip("Flashlight reach (metres) at full speed.")]
    [Range(10f, 40f)] public float maxLightRange = 24f;
    [Tooltip("How much of the room's background light is left when standing still (0 = pitch black).")]
    [Range(0f, 1f)] public float darkestAmbient = 0.2f;
    [Tooltip("How quickly the light follows your speed. Lower = it lingers.")]
    [Range(0.5f, 10f)] public float lightResponse = 3f;

    [Header("Ghost")]
    [Tooltip("After you are sent back to the start, a ghost replays your last attempt.")]
    public bool ghostEnabled = false;
    [Tooltip("Replay speed of the ghost (1 = the speed you actually ran).")]
    [Range(0.5f, 3f)] public float ghostReplaySpeed = 1f;

    [Header("Feel (look and feel effects)")]
    [Tooltip("Purple walls grow glowing cracks once you've seen them, brightest as they get ready to shift.")]
    public bool warningWalls = true;
    [Tooltip("Standing still drains the colour, closes the vignette, blurs the view and pulses like a heartbeat.")]
    public bool stressEffects = true;
    [Tooltip("The view widens and bobs as you run, and tilts into fast turns.")]
    public bool cameraFeel = true;
    [Tooltip("Glowing footprints that fade behind you.")]
    public bool footprints = true;
    [Tooltip("Time slows for a moment when a wall slams shut right behind you.")]
    public bool nearMissSlowMo = true;
    [Tooltip("You hear yourself breathe: harder the longer you sprint, panicked when you stand still.")]
    public bool breathing = true;
    [Tooltip("Count how long you keep full speed; the longer the streak, the brighter your footprints.")]
    public bool flowStreak = true;
    [Tooltip("Flow makes you faster: extra speed per Flow tier (0.08 = +8% each, +32% at the top tier). 0 = off.")]
    [Range(0f, 0.25f)] public float flowSpeedPerTier = 0.08f;
    [Tooltip("The camera shakes harder the higher your Flow tier, with a jolt on each new tier.")]
    public bool flowShake = true;

    static GameRules active;

    /// <summary>The rules in use right now (a runtime copy of the asset).</summary>
    public static GameRules Active
    {
        get
        {
            if (active == null)
            {
                var asset = Resources.Load<GameRules>("GameRules");
                active = asset != null ? Instantiate(asset) : CreateInstance<GameRules>();
                active.name = "GameRules (runtime)";
            }
            return active;
        }
    }

    /// <summary>
    /// Is a rule on in the current level? The level's override (on its GameManager)
    /// wins; otherwise the global switch above decides.
    /// </summary>
    public static bool IsOn(bool globalSwitch, RuleSwitch levelOverride) => levelOverride switch
    {
        RuleSwitch.ForceOff => false,
        RuleSwitch.ForceOn => true,
        _ => globalSwitch,
    };

    /// <summary>Throws away Tab-menu changes and goes back to the asset's values.</summary>
    public static void ResetToAsset() => active = null;
}

/// <summary>A level's say over one rule: follow the global switch, or force it.</summary>
public enum RuleSwitch { FollowRules, ForceOff, ForceOn }
