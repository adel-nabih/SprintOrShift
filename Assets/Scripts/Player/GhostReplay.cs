using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - THE GHOST (optional rule, GameRules.ghostEnabled; off by default).
///
/// Records where the player runs. When they are sent back to Start, a faint ghost
/// replays that last attempt from the start, including the route that failed, so
/// the player can learn from it (or follow it into the same dead end).
///
/// Only the most recent attempt is kept. The ghost is just a picture: no collider,
/// it cannot touch the player or the walls.
///
/// Setup: the level builder places the Ghost prefab (visual child + trail).
/// </summary>
public class GhostReplay : MonoBehaviour
{
    [Tooltip("Child that holds the ghost's body. Hidden when nothing is replaying.")]
    public GameObject body;
    [Tooltip("Optional trail left behind while it replays.")]
    public TrailRenderer trail;
    [Tooltip("Seconds between recorded positions.")]
    public float sampleInterval = 0.05f;
    [Tooltip("Longest attempt kept, in seconds (older positions are dropped).")]
    public float maxRecordSeconds = 120f;

    GameManager gm;
    Transform player;
    List<Vector3> recording = new();
    List<Vector3> replay = new();
    float sampleTimer, replayTime;

    public bool IsReplaying => replay.Count > 1;

    void Start()
    {
        gm = GameManager.Instance;
        player = gm.player.transform;
        gm.PlayerTeleported += OnPlayerSentBack;
        StopReplay();
    }

    void OnDestroy()
    {
        if (gm != null) gm.PlayerTeleported -= OnPlayerSentBack;
    }

    void Update()
    {
        if (gm == null) return;
        if (!gm.GhostOn)
        {
            if (IsReplaying) StopReplay();
            recording.Clear();
            return;
        }
        if (gm.State != GameState.Playing) return;

        Record();
        if (IsReplaying) Play();
    }

    void Record()
    {
        sampleTimer -= Time.deltaTime;
        if (sampleTimer > 0f) return;
        sampleTimer = sampleInterval;

        recording.Add(player.position);
        int max = Mathf.CeilToInt(maxRecordSeconds / sampleInterval);
        if (recording.Count > max) recording.RemoveAt(0);
    }

    void OnPlayerSentBack()
    {
        if (!gm.GhostOn) return;

        // The attempt that just failed becomes the ghost; a new recording starts.
        (replay, recording) = (recording, replay);
        recording.Clear();
        sampleTimer = 0f;
        replayTime = 0f;

        if (!IsReplaying) { StopReplay(); return; }
        transform.position = replay[0];
        if (trail != null) trail.Clear();
        body.SetActive(true);
    }

    void Play()
    {
        replayTime += Time.deltaTime * GameRules.Active.ghostReplaySpeed;
        float exact = replayTime / sampleInterval;
        int i = Mathf.FloorToInt(exact);

        if (i >= replay.Count - 1) { StopReplay(); return; }

        Vector3 from = replay[i], to = replay[i + 1];
        transform.position = Vector3.Lerp(from, to, exact - i);
        Vector3 dir = to - from;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
    }

    void StopReplay()
    {
        replay.Clear();
        body.SetActive(false);
        if (trail != null) trail.Clear();
    }
}
