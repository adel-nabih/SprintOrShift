using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - THE WATCHER (optional rule, GameRules.watcherEnabled).
///
/// A figure that follows the player through the maze, but only moves while the
/// player is NOT looking at it. If it reaches the player, they lose a life and
/// go back to Start, exactly like the stillness rule.
///
/// This clashes on purpose with Rule 2: turning round freezes the Watcher, but
/// the walls you just turned away from are now behind you, so they can shift.
///
/// How it works:
///   - It waits out of sight until the player has left the Start Point, then
///     steps out from the start after a delay (only while the start is not watched).
///   - "Seen" = on the player's screen AND an unblocked line from the camera to
///     its head or chest (the same idea as the shifting walls).
///   - It finds its way with MazeGrid (shortest path over the grid). Only permanent
///     walls stop it; it walks straight through the purple shifting walls.
///   - When the player is sent back to Start (for any reason) it vanishes and
///     starts waiting again.
///   - CATCH-UP (toggle, on): far away and unseen, it races at catch-up speed;
///     within close range it slows to normal speed. Its footsteps (WatcherAudio)
///     tell you which is happening.
///   - UNCANNY (toggle, on): moves in stop-motion jerks, keeps its head locked on
///     you, tilted, and twitches while you stare at it.
///
/// Setup: the level builder places the Watcher prefab (visual children, no colliders).
/// </summary>
public class Watcher : MonoBehaviour
{
    [Tooltip("Child that holds the visible body. Hidden while the Watcher is waiting.")]
    public GameObject body;
    [Tooltip("Seconds between path updates.")]
    public float repathInterval = 0.25f;
    [Tooltip("Optional: the neck joint that turns the head towards the player.")]
    public Transform headPivot;
    [Tooltip("Uncanny: seconds between stop-motion poses.")]
    public float stopMotionStep = 0.11f;
    [Tooltip("Metres per footstep (sound).")]
    public float strideLength = 1.3f;
    [Tooltip("Uncanny: how far the head leans to one side (degrees).")]
    public float headTilt = 22f;

    [Tooltip("Size of its body when hidden (used for the 'can the player see it' check before it appears).")]
    public Vector3 hiddenSize = new(1.2f, 3.2f, 1.2f);

    /// <summary>The Watcher in the current level (null if there isn't one).</summary>
    public static Watcher Current { get; private set; }

    /// <summary>True while it is in the maze (not waiting for the player to leave Start).</summary>
    public bool IsOut { get; private set; }
    /// <summary>True on frames where it moved (for sounds/effects later).</summary>
    public bool IsMoving { get; private set; }
    /// <summary>True while the player can see it.</summary>
    public bool IsSeen { get; private set; }
    /// <summary>Current speed in metres per second (0 while seen).</summary>
    public float Speed { get; private set; }
    /// <summary>Walking distance to the player in metres (updated a few times a second).</summary>
    public float PathDistance { get; private set; } = 999f;
    /// <summary>True while racing to catch up (far and unseen).</summary>
    public bool IsRacing { get; private set; }
    /// <summary>True while wading through a flooded cell (it slows down too).</summary>
    public bool InWater { get; private set; }
    /// <summary>0 = far / hidden, 1 = right behind you. Drives the heartbeat.</summary>
    public float Danger => IsOut ? Mathf.InverseLerp(GameRules.Active.watcherCloseRange * 1.6f, 3f, PathDistance) : 0f;

    /// <summary>Fires on every footstep (for its sound).</summary>
    public event System.Action<bool> Footstep; // argument: racing?

    /// <summary>Fired when it steps out into the maze.</summary>
    public static event System.Action Appeared;
    /// <summary>Fired when the player turns and freezes it; passes how close it was (Danger 0..1).</summary>
    public static event System.Action<float> Frozen;

    static readonly Plane[] frustumPlanes = new Plane[6];

    GameManager gm;
    FirstPersonController player;
    Camera playerCamera;
    MazeGrid grid;
    readonly List<Vector2Int> path = new();
    float waitTimer, repathTimer;
    float stepTimer, strideLeft, twitchTimer, twitchRoll;
    Vector3 truePosition; // where it really is; the body snaps to it in stop-motion

    Jumpscare jumpscare;

    void Awake()
    {
        Current = this;
        if (!TryGetComponent(out jumpscare)) jumpscare = gameObject.AddComponent<Jumpscare>();
    }

    void Start()
    {
        gm = GameManager.Instance;
        player = gm.player;
        playerCamera = player.GetComponentInChildren<Camera>();
        grid = FindAnyObjectByType<MazeGrid>();

        gm.PlayerTeleported += GoBackIntoHiding;
        GoBackIntoHiding();
    }

    void OnDestroy()
    {
        if (gm != null) gm.PlayerTeleported -= GoBackIntoHiding;
        if (Current == this) Current = null;
    }

    void Update()
    {
        IsMoving = false;
        if (gm == null || grid == null) return;

        if (!gm.WatcherOn)
        {
            if (IsOut || body.activeSelf) GoBackIntoHiding();
            return;
        }
        if (gm.State != GameState.Playing) return;
        if (Jumpscare.Active) return; // holding still in your face

        if (!IsOut) { WaitToAppear(); return; }

        bool wasSeen = IsSeen;
        IsSeen = CanPlayerSee(transform.position);
        var rules = GameRules.Active;

        if (IsSeen)
        {
            if (!wasSeen) { Frozen?.Invoke(Danger); twitchTimer = Random.Range(0.6f, 1.5f); }
            Speed = 0f; IsRacing = false;
            Stare(rules.watcherUncanny);
            return; // frozen while watched
        }

        Speed = rules.watcherSpeed;
        IsRacing = rules.watcherCatchUp && PathDistance > rules.watcherCloseRange;
        if (IsRacing) Speed = Mathf.Max(Speed, rules.watcherCatchUpSpeed);

        Chase();

        // Stop-motion: the body only jumps to where it really is a few times a second.
        stepTimer -= Time.deltaTime;
        if (!rules.watcherUncanny || stepTimer <= 0f)
        {
            stepTimer = stopMotionStep * (IsRacing ? 0.6f : 1f);
            transform.position = truePosition;
            FacePlayer();
        }
        LookAtPlayer(rules.watcherUncanny, 0f);

        if (FlatDistance(truePosition, player.transform.position) < rules.watcherCatchDistance)
        {
            if (rules.jumpscare) jumpscare.Play("CAUGHT!");
            else player.TeleportToStart("CAUGHT!");
        }
    }

    // -------------------------------------------------------------- Uncanny

    /// <summary>Frozen in place, but the head keeps following you and now and then twitches.</summary>
    void Stare(bool uncanny)
    {
        if (uncanny)
        {
            twitchTimer -= Time.deltaTime;
            if (twitchTimer <= 0f)
            {
                twitchTimer = Random.Range(1.2f, 3.5f);
                twitchRoll = Random.Range(-35f, 35f);
            }
            twitchRoll = Mathf.MoveTowards(twitchRoll, 0f, Time.deltaTime * 60f);
        }
        LookAtPlayer(uncanny, twitchRoll);
    }

    /// <summary>The head turns to the player's camera, leaning at a wrong angle.</summary>
    void LookAtPlayer(bool uncanny, float extraRoll)
    {
        if (headPivot == null) return;
        Vector3 toEye = playerCamera.transform.position - headPivot.position;
        if (toEye.sqrMagnitude < 0.01f) return;
        Quaternion look = Quaternion.LookRotation(toEye);
        // Keep the neck believable-ish: limit how far it turns from the body.
        look = Quaternion.RotateTowards(transform.rotation, look, uncanny ? 110f : 60f);
        headPivot.rotation = look * Quaternion.Euler(0f, 0f, (uncanny ? headTilt : 0f) + extraRoll);
    }

    // ---------------------------------------------------------- Appearing

    void WaitToAppear()
    {
        if (!player.HasLeftStart) return;

        waitTimer += Time.deltaTime;
        if (waitTimer < GameRules.Active.watcherStartDelay) return;

        // Step out at the start, but never while the player is looking right at it.
        Vector3 spawn = gm.startPoint.position;
        if (CanPlayerSee(spawn)) return;

        transform.position = spawn;
        truePosition = spawn;
        PathDistance = 999f;
        FacePlayer();
        body.SetActive(true);
        IsOut = true;
        repathTimer = 0f;
        Appeared?.Invoke();
    }

    void GoBackIntoHiding()
    {
        IsOut = false;
        IsSeen = false;
        waitTimer = 0f;
        path.Clear();
        PathDistance = 999f;
        IsRacing = false;
        body.SetActive(false);
    }

    // ------------------------------------------------------------- Chasing

    void Chase()
    {
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            grid.FindPath(grid.WorldToCell(truePosition), grid.WorldToCell(player.transform.position), path);
            PathDistance = path.Count * grid.cellSize + FlatDistance(truePosition, player.transform.position) * (path.Count == 0 ? 1f : 0f);
        }

        // Head for the next cell centre; in the player's own cell, head straight for them.
        Vector3 target = player.transform.position;
        while (path.Count > 0)
        {
            Vector3 next = grid.CellToWorld(path[0]);
            if (FlatDistance(truePosition, next) > 0.05f) { target = next; break; }
            path.RemoveAt(0);
        }
        target.y = truePosition.y;

        Vector3 before = truePosition;
        InWater = grid.IsWater(grid.WorldToCell(truePosition));
        truePosition = Vector3.MoveTowards(before, target, Speed * (InWater ? 0.55f : 1f) * Time.deltaTime);
        float moved = FlatDistance(before, truePosition);
        IsMoving = moved > 0f;

        // Footsteps by distance walked: slow heavy steps, or a fast scuttle when racing.
        strideLeft -= moved;
        if (strideLeft <= 0f)
        {
            strideLeft = strideLength;
            Footstep?.Invoke(IsRacing);
        }
    }

    void FacePlayer()
    {
        Vector3 toPlayer = player.transform.position - truePosition;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(toPlayer);
    }

    // ------------------------------------------------------------- Seeing

    /// <summary>
    /// Could the player see the Watcher if it stood at 'feet'? On screen, and nothing
    /// solid between the camera and its head or chest.
    /// </summary>
    bool CanPlayerSee(Vector3 feet)
    {
        Vector3 offset = feet - transform.position;
        Bounds bounds = BodyBounds();
        bounds.center += offset;

        GeometryUtility.CalculateFrustumPlanes(playerCamera, frustumPlanes);
        if (!GeometryUtility.TestPlanesAABB(frustumPlanes, bounds)) return false;

        Vector3 eye = playerCamera.transform.position;
        Vector3 chest = bounds.center;
        Vector3 head = bounds.center + Vector3.up * bounds.extents.y * 0.8f;
        return LineIsClear(eye, head) || LineIsClear(eye, chest);
    }

    static bool LineIsClear(Vector3 from, Vector3 to) =>
        !Physics.Linecast(from, to, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    Bounds BodyBounds()
    {
        // Its body only (not a long arm reaching ahead of it), so a hand creeping into
        // the edge of your view doesn't freeze it a step before it reaches you.
        return new Bounds(transform.position + Vector3.up * hiddenSize.y / 2f + transform.forward * hiddenSize.z * 0.25f, hiddenSize);
    }

    static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
}
