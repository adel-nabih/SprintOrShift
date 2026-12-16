using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - RULE 2: "Don't Look Back".
///
/// A purple maze wall that only ever changes BEHIND the player's back.
/// The rule, in plain words:
///   1. The player must actually SEE the wall: it is on screen AND nothing blocks
///      the line of sight (a wall hidden behind other walls does not count).
///   2. Later, once the wall is BEHIND the player (and off screen), it shifts.
///   3. After a shift it must be seen again before it can shift again.
///
/// Two behaviours, picked in the Inspector:
///   CloseBehindPlayer - a one-way gate. Starts open; once the player has walked
///                       through it (in the direction of the blue Z arrow) and it is
///                       behind them, it slams shut so they cannot retrace their steps.
///   Toggle            - flips open/closed each time it ends up behind the player.
///                       Used for morphing corridors and dead-end traps.
///
/// Why not OnBecameInvisible()? It also counts the Scene-view camera in the Editor,
/// stops firing once the Renderer is hidden, and ignores what is in the way.
/// Checking the player camera directly is the same idea, but predictable.
///
/// Look and feel:
///   - The wall is animated by an Animator (bool "Closed"): it rises out of the
///     floor with a slam, and sinks back into it when it opens.
///   - Warning walls (GameRules.warningWalls): once seen, the wall's cracks glow,
///     brighter the further it gets behind you. An open wall shows a glowing mark
///     on the floor where it can rise.
///   - Every shift raises the static Shifted event (dust, near-miss slow-mo, sound).
///
/// Setup: the root has the Collider (+ Animator); the visible cube is a child
/// ("Mesh"); "FloorMark" is an optional flat child on the floor.
/// </summary>
[RequireComponent(typeof(Collider))]
public class DynamicMazeWall : MonoBehaviour
{
    public enum ShiftMode { CloseBehindPlayer, Toggle }

    [Tooltip("CloseBehindPlayer = one-way gate. Toggle = flips every time it ends up behind the player.")]
    public ShiftMode mode = ShiftMode.CloseBehindPlayer;

    [Tooltip("Is the wall solid when the level starts (and after a reset)?")]
    public bool startsClosed = false;

    [Tooltip("Never shift while the player is closer than this to the wall (stops it trapping them inside it).")]
    public float minPlayerDistance = 1.5f;

    [Tooltip("CloseBehindPlayer only: how far past the wall's centre the player must be before it can close.")]
    public float passDistance = 3f;

    [Tooltip("How far round (degrees from where the player looks) the wall must be to count as 'behind'.")]
    public float behindAngle = 110f;

    [Tooltip("Minimum seconds between two shifts. Lower = more chaos.")]
    public float shiftCooldown = 1.5f;

    [Header("Look")]
    [Tooltip("The visible cube (child). Found automatically if left empty.")]
    public Renderer wallRenderer;
    [Tooltip("Flat glowing square on the floor, shown while the wall is open.")]
    public Renderer floorMark;
    [Tooltip("Emission colour of the cracks when calm (bright when about to shift).")]
    public Color glowColor = new(0.25f, 0.02f, 0.15f);

    /// <summary>Raised on every shift: (wall, closed). Used for effects and sound.</summary>
    public static event System.Action<DynamicMazeWall, bool> Shifted;

    /// <summary>True while the wall blocks the corridor.</summary>
    public bool IsClosed { get; private set; }
    /// <summary>The space the wall fills when closed.</summary>
    public Bounds WallBounds => wallBounds;
    /// <summary>0 = calm, 1 = about to shift (drives the warning glow).</summary>
    public float Readiness { get; private set; }

    static readonly Plane[] frustumPlanes = new Plane[6];
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    static readonly int ClosedId = Animator.StringToHash("Closed");

    Collider wallCollider;
    Animator animator;
    MaterialPropertyBlock block;
    Bounds wallBounds;      // cached once from the collider (it reports nothing while disabled)
    Camera playerCamera;
    Transform player;
    bool hasBeenSeen;
    float lastShiftTime;

    void Awake()
    {
        if (wallRenderer == null) wallRenderer = GetComponentInChildren<Renderer>();
        wallCollider = GetComponent<Collider>();
        animator = GetComponent<Animator>();
        block = new MaterialPropertyBlock();
        wallBounds = wallCollider.bounds;
        SetClosed(startsClosed, instant: true);
    }

    void Start()
    {
        FirstPersonController fpc = FindAnyObjectByType<FirstPersonController>();
        if (fpc != null)
        {
            player = fpc.transform;
            playerCamera = fpc.GetComponentInChildren<Camera>();
        }
    }

    void Update()
    {
        if (playerCamera == null) return;

        bool seen = CanPlayerSee();
        UpdateWarning();

        // 1) Can the player actually see us right now?
        if (seen)
        {
            hasBeenSeen = true;
            return;
        }

        // 2) Only shift once the player saw us AND we are now behind them,
        //    the cooldown has passed, and they are not standing right next to us.
        if (!hasBeenSeen || !IsBehindPlayer()) return;
        if (Time.time - lastShiftTime < shiftCooldown) return;
        if (wallBounds.SqrDistance(player.position) < minPlayerDistance * minPlayerDistance) return;

        // 3) Shift!
        if (mode == ShiftMode.Toggle)
        {
            Shift(!IsClosed);
        }
        else if (!IsClosed && PlayerHasPassedThrough())
        {
            Shift(true);
        }
    }

    /// <summary>
    /// Warning walls: glow brighter the further the wall (once seen) is behind the
    /// player's view, i.e. the closer it is to being allowed to shift.
    /// </summary>
    void UpdateWarning()
    {
        bool on = GameRules.Active.warningWalls;
        float target = on && hasBeenSeen ? Mathf.InverseLerp(20f, behindAngle, AngleFromView()) : 0f;
        Readiness = Mathf.MoveTowards(Readiness, target, Time.deltaTime * 3f);

        wallRenderer.GetPropertyBlock(block);
        block.SetColor(EmissionId, glowColor * (1f + Readiness * 7f));
        wallRenderer.SetPropertyBlock(block);

        if (floorMark != null)
        {
            floorMark.enabled = on && !IsClosed;
            floorMark.GetPropertyBlock(block);
            block.SetColor(EmissionId, glowColor * (1.5f + Readiness * 10f));
            floorMark.SetPropertyBlock(block);
        }
    }

    float AngleFromView()
    {
        Vector3 look = playerCamera.transform.forward;
        Vector3 toWall = wallBounds.center - playerCamera.transform.position;
        look.y = 0f;
        toWall.y = 0f;
        return Vector3.Angle(look, toWall);
    }

    /// <summary>On screen, and no other wall blocks the line from the camera to us.</summary>
    bool CanPlayerSee()
    {
        GeometryUtility.CalculateFrustumPlanes(playerCamera, frustumPlanes);
        if (!GeometryUtility.TestPlanesAABB(frustumPlanes, wallBounds)) return false;

        bool blocked = Physics.Linecast(playerCamera.transform.position, wallBounds.center,
            out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return !blocked || hit.collider == wallCollider;
    }

    /// <summary>The wall is roughly behind where the player is looking (ignoring up/down).</summary>
    bool IsBehindPlayer() => AngleFromView() > behindAngle;

    /// <summary>The player is on the far side of the gate (along its blue Z arrow).</summary>
    bool PlayerHasPassedThrough()
    {
        return Vector3.Dot(player.position - transform.position, transform.forward) > passDistance;
    }

    void Shift(bool closed)
    {
        SetClosed(closed, instant: false);
        hasBeenSeen = false;
        Readiness = 0f;
        lastShiftTime = Time.time;
        Shifted?.Invoke(this, closed);
    }

    /// <summary>
    /// Raise or lower the wall. Collision switches at once (so a closing wall is
    /// solid immediately); the Animator slides the visible cube up or down.
    /// </summary>
    void SetClosed(bool closed, bool instant)
    {
        IsClosed = closed;
        wallCollider.enabled = closed;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool(ClosedId, closed);
            if (instant) animator.Play(closed ? "Closed" : "Open", 0, 1f); // jump to the end pose
        }
        else
        {
            wallRenderer.enabled = closed; // no Animator: just pop in and out
        }
    }

    /// <summary>Put the wall back to its level-start state (called when the player is sent to Start).</summary>
    public void ResetWall()
    {
        SetClosed(startsClosed, instant: true);
        hasBeenSeen = false;
        Readiness = 0f;
        lastShiftTime = Time.time;
    }

    // Editor helper (only when the wall is selected, so it never clutters the Game view):
    // draws the wall's box, plus the travel direction for one-way gates.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = mode == ShiftMode.Toggle ? Color.magenta : Color.cyan;
        Gizmos.DrawWireCube(transform.position, transform.lossyScale);
        if (mode == ShiftMode.CloseBehindPlayer)
            Gizmos.DrawRay(transform.position, transform.forward * passDistance);
    }
}
