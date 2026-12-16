using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - glowing footprints that fade behind the player (GameRules.footprints).
///
/// Emits one flat particle per stride from a world-space ParticleSystem, alternating
/// left and right foot. They get brighter as the flow streak grows, so a long
/// streak leaves a bright trail. In a shifting maze they also show where you've
/// already been.
///
/// Setup: on the Player; 'prints' is a child ParticleSystem (made by the builder).
/// </summary>
public class Footprints : MonoBehaviour
{
    public ParticleSystem prints;
    [Tooltip("Metres between two footprints.")]
    public float stride = 0.9f;
    [Tooltip("Distance of each foot from the centre line.")]
    public float footOffset = 0.17f;
    public float size = 0.38f;
    [Tooltip("Brightness with no streak / at the top flow tier.")]
    public Vector2 brightness = new(0.35f, 1f);

    /// <summary>Fires on every stride (position, soft floor?), for footstep sounds.</summary>
    public static event System.Action<Vector3, bool> Stepped;

    FirstPersonController player;
    FlowStreak flow;
    Vector3 lastPrint;
    bool leftFoot;

    void Awake()
    {
        player = GetComponent<FirstPersonController>();
        flow = GetComponent<FlowStreak>();
        lastPrint = transform.position;
    }

    void Update()
    {
        Vector3 pos = transform.position;
        Vector3 moved = pos - lastPrint;
        moved.y = 0f;

        // A teleport is not a step: start counting again from the new spot.
        if (moved.magnitude > stride * 4f) { lastPrint = pos; return; }
        if (moved.magnitude < stride) return;
        lastPrint = pos;

        var gm = GameManager.Instance;
        bool soft = gm != null && gm.theme != null && gm.theme.style == LevelTheme.Style.Office;
        Stepped?.Invoke(pos, soft);

        if (!GameRules.Active.footprints || prints == null) return;

        Vector3 forward = moved.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward) * (leftFoot ? -footOffset : footOffset);
        leftFoot = !leftFoot;

        float tier01 = flow != null && flow.maxTier > 0 ? (float)flow.Tier / flow.maxTier : 0f;
        float b = Mathf.Lerp(brightness.x, brightness.y, tier01);
        float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg + 180f; // texture's toe points along -yaw

        var emit = new ParticleSystem.EmitParams
        {
            position = new Vector3(pos.x, 0.02f, pos.z) + side,
            rotation3D = new Vector3(90f, yaw, 0f),
            startSize = size,
            startColor = new Color(b, b, b, 1f),
            applyShapeToPosition = false,
        };
        prints.Emit(emit, 1);
    }
}
