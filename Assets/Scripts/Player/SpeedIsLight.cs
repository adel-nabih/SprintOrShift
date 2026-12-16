using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - SPEED IS LIGHT (optional rule, GameRules.speedIsLightEnabled).
///
/// The player's light depends on how fast they move. Full speed lights up the
/// corridor; slowing down shrinks the flashlight and dims the room; standing still
/// leaves you in near darkness until the 2-second teleport. It turns the
/// "don't stop" rule into something you can see, not just a countdown.
///
/// Before the first step (waiting on the Start Point) the light stays full, so the
/// level can be read at the start. Turning the rule off puts everything back.
///
/// Setup: on the Player, next to FirstPersonController. Finds the Flashlight child.
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
public class SpeedIsLight : MonoBehaviour
{
    [Tooltip("The player's spot light. Found automatically if left empty.")]
    public Light flashlight;
    [Tooltip("Flashlight brightness when standing still, as a share of its normal brightness.")]
    [Range(0f, 1f)] public float darkestIntensity = 0.35f;

    FirstPersonController player;
    float baseRange, baseIntensity;
    Color baseAmbient;
    float brightness = 1f;   // 0 = standing still, 1 = full speed (smoothed)
    bool applied;

    void Awake()
    {
        player = GetComponent<FirstPersonController>();
        if (flashlight == null) flashlight = GetComponentInChildren<Light>();
        baseRange = flashlight.range;
        baseIntensity = flashlight.intensity;
        baseAmbient = RenderSettings.ambientLight;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.SpeedIsLightOn)
        {
            if (applied) Restore();
            return;
        }

        GameRules rules = GameRules.Active;
        float target = player.HasLeftStart ? Mathf.Clamp01(player.HorizontalSpeed / player.moveSpeed) : 1f;
        brightness = Mathf.Lerp(brightness, target, 1f - Mathf.Exp(-rules.lightResponse * Time.deltaTime));

        flashlight.range = Mathf.Lerp(rules.minLightRange, rules.maxLightRange, brightness);
        flashlight.intensity = baseIntensity * Mathf.Lerp(darkestIntensity, 1f, brightness);
        Color dimmed = baseAmbient * Mathf.Lerp(rules.darkestAmbient, 1f, brightness);
        dimmed.a = baseAmbient.a;
        RenderSettings.ambientLight = dimmed;
        applied = true;
    }

    void Restore()
    {
        flashlight.range = baseRange;
        flashlight.intensity = baseIntensity;
        RenderSettings.ambientLight = baseAmbient;
        brightness = 1f;
        applied = false;
    }

    void OnDisable()
    {
        if (applied) Restore();
    }
}
