using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - speed you can feel (GameRules.cameraFeel).
///   - The field of view widens as you reach full speed.
///   - The camera bobs with your stride.
///   - The view tilts into fast turns (a small "kick" when you whip round a corner).
///   - Kick() punches the view for one-off moments (a near miss).
///   - Flow shake (GameRules.flowShake): a rumble that grows with your Flow tier,
///     plus a jolt every time you reach a new tier.
///
/// Setup: on the player camera. Runs in LateUpdate, after FirstPersonController
/// has set the look direction, and rebuilds the camera's local rotation from its pitch.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFeel : MonoBehaviour
{
    public FirstPersonController player;
    [Tooltip("Extra field of view (degrees) at full speed.")]
    public float sprintFovBoost = 9f;
    [Tooltip("Head bob height in metres at full speed.")]
    public float bobAmplitude = 0.05f;
    [Tooltip("Bob cycles per metre run.")]
    public float bobFrequency = 0.32f;
    [Tooltip("Most the view tilts in a turn (degrees).")]
    public float maxRoll = 3.5f;
    [Tooltip("Tilt per degree-per-second of turning.")]
    public float rollPerTurnSpeed = 0.012f;
    [Tooltip("Shake (degrees) at the top Flow tier, at full speed.")]
    public float flowShakeAngle = 0.9f;
    [Tooltip("Shake (metres) at the top Flow tier, at full speed.")]
    public float flowShakeOffset = 0.025f;
    [Tooltip("How fast the shake wobbles.")]
    public float shakeFrequency = 18f;

    Camera cam;
    Vector3 basePosition;
    float baseFov, bobPhase, roll, fovKick, jolt, shakeTime;
    FlowStreak flow;
    Vector3 smoothedPosition;

    void Awake()
    {
        cam = GetComponent<Camera>();
        basePosition = transform.localPosition;
        smoothedPosition = basePosition;
        baseFov = cam.fieldOfView;
        if (player == null) player = GetComponentInParent<FirstPersonController>();
        flow = player.GetComponent<FlowStreak>();
    }

    void OnEnable() => FlowStreak.TierUp += OnTierUp;
    void OnDisable() => FlowStreak.TierUp -= OnTierUp;

    void OnTierUp(int tier)
    {
        if (!GameRules.Active.flowShake) return;
        jolt = 1f;
        Kick(3f + tier);
    }

    /// <summary>Briefly widens (positive) or narrows (negative) the view.</summary>
    public void Kick(float degrees) => fovKick += degrees;

    [Header("Ground shake (the Watcher's steps)")]
    [Tooltip("Degrees of shake from one full-strength step.")]
    public float tremorAngle = 2.6f;
    [Tooltip("Metres of shake from one full-strength step.")]
    public float tremorOffset = 0.09f;

    static float tremor;
    float tremorTime;

    /// <summary>Shakes the camera like something heavy just hit the floor (0..1, adds up).</summary>
    public static void Tremor(float strength) => tremor = Mathf.Min(1.5f, tremor + strength);

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        if (Time.timeScale == 0f) return; // paused

        bool on = GameRules.Active.cameraFeel;
        float speed01 = Mathf.Clamp01(player.HorizontalSpeed / player.moveSpeed);

        fovKick = Mathf.Lerp(fovKick, 0f, 1f - Mathf.Exp(-5f * dt));
        float targetFov = baseFov + (on ? sprintFovBoost * speed01 : 0f) + fovKick;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-8f * dt));

        Vector3 bob = Vector3.zero;
        if (on)
        {
            bobPhase += player.HorizontalSpeed * Time.deltaTime * bobFrequency * Mathf.PI * 2f;
            bob = new Vector3(Mathf.Cos(bobPhase) * bobAmplitude * 0.6f, Mathf.Abs(Mathf.Sin(bobPhase)) * bobAmplitude, 0f) * speed01;
        }
        // Flow shake: smooth noise, stronger with the tier and with speed; jolts decay fast.
        Vector3 shakeAngles = Vector3.zero, shakeOffset = Vector3.zero;
        jolt = Mathf.MoveTowards(jolt, 0f, dt * 3f);
        if (GameRules.Active.flowShake && flow != null && flow.maxTier > 0)
        {
            float amount = (float)flow.Tier / flow.maxTier * speed01 + jolt * 1.5f;
            shakeTime += Time.deltaTime * shakeFrequency;
            float nx = Mathf.PerlinNoise(shakeTime, 0.3f) * 2f - 1f;
            float ny = Mathf.PerlinNoise(0.7f, shakeTime) * 2f - 1f;
            float nz = Mathf.PerlinNoise(shakeTime * 0.7f, 5.1f) * 2f - 1f;
            shakeAngles = new Vector3(nx, ny, nz) * flowShakeAngle * amount;
            shakeOffset = new Vector3(ny, nx, 0f) * flowShakeOffset * amount;
        }

        // Ground shake: each Watcher step adds a hit that dies away fast, and a steady
        // low rumble builds up while it's close.
        tremor = Mathf.MoveTowards(tremor, 0f, dt * 3.5f);
        var w = Watcher.Current;
        float rumble = GameRules.Active.watcherGroundShake && w != null && w.IsOut && !w.IsSeen ? Mathf.Pow(w.Danger, 2f) * 0.25f : 0f;
        float quake = tremor + rumble;
        if (quake > 0.001f)
        {
            tremorTime += dt * 32f;
            float tx = Mathf.PerlinNoise(tremorTime, 9.1f) * 2f - 1f;
            float ty = Mathf.PerlinNoise(3.3f, tremorTime) * 2f - 1f;
            float tz = Mathf.PerlinNoise(tremorTime * 0.8f, 1.7f) * 2f - 1f;
            shakeAngles += new Vector3(tx, ty * 0.5f, tz) * tremorAngle * quake;
            shakeOffset += new Vector3(ty * 0.4f, tx, 0f) * tremorOffset * quake;
        }

        smoothedPosition = Vector3.Lerp(smoothedPosition, basePosition + bob, 1f - Mathf.Exp(-20f * dt));
        transform.localPosition = smoothedPosition + shakeOffset;

        float targetRoll = on ? Mathf.Clamp(-player.YawVelocity * rollPerTurnSpeed, -maxRoll, maxRoll) : 0f;
        roll = Mathf.Lerp(roll, targetRoll, 1f - Mathf.Exp(-10f * dt));
        transform.localRotation = Quaternion.Euler(player.Pitch + shakeAngles.x, shakeAngles.y, roll + shakeAngles.z);
    }
}
