using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - the flow streak (GameRules.flowStreak).
///
/// Counts how long the player keeps (close to) full speed. Every 6 seconds the
/// streak goes up a tier, which brightens the footprints, is shown on the HUD,
/// and makes you faster (GameRules.flowSpeedPerTier), so a clean run lets you pull
/// away from the Watcher. Slowing down for more than a moment, or being sent
/// back, resets it, and the extra speed drains away.
///
/// Setup: on the Player.
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
public class FlowStreak : MonoBehaviour
{
    [Tooltip("Seconds of flow per tier.")]
    public float secondsPerTier = 6f;
    public int maxTier = 4;
    [Tooltip("Share of top speed that counts as 'full speed'.")]
    [Range(0f, 1f)] public float fullSpeed = 0.8f;
    [Tooltip("Slowdowns shorter than this (e.g. a corner) don't break the streak.")]
    public float grace = 0.35f;

    /// <summary>Fires when the streak reaches a new tier (for the sound).</summary>
    public static event System.Action<int> TierUp;

    public float Seconds { get; private set; }
    public int Tier => Mathf.Min(maxTier, Mathf.FloorToInt(Seconds / secondsPerTier));
    /// <summary>Longest streak this level (shown when the level is complete).</summary>
    public float Best { get; private set; }

    FirstPersonController player;
    float slowTimer;
    int lastTier;

    void Awake() => player = GetComponent<FirstPersonController>();

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;

        if (!GameRules.Active.flowStreak)
        {
            Seconds = 0f;
            player.SpeedMultiplier = 1f;
            gm.ui.ShowFlow(0f, 0, false);
            return;
        }

        if (player.HorizontalSpeed >= player.moveSpeed * fullSpeed)
        {
            slowTimer = 0f;
            Seconds += Time.deltaTime;
            Best = Mathf.Max(Best, Seconds);
        }
        else if ((slowTimer += Time.deltaTime) > grace)
        {
            Seconds = 0f;
        }

        bool tierUp = Tier > lastTier;
        if (tierUp) TierUp?.Invoke(Tier);
        lastTier = Tier;
        gm.ui.ShowFlow(Seconds, Tier, tierUp);

        // Speed builds up gently on a new tier and drains quickly when the streak breaks.
        float target = 1f + Tier * GameRules.Active.flowSpeedPerTier;
        float rate = target > player.SpeedMultiplier ? 0.25f : 0.8f;
        player.SpeedMultiplier = Mathf.MoveTowards(player.SpeedMultiplier, target, rate * Time.deltaTime);
    }
}
