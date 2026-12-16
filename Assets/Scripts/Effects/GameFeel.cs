using System.Collections;
using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - one-off "juice" moments in a level.
///   - A puff of dust whenever a shifting wall rises or sinks.
///   - A burst of light where the player reappears after being sent back.
///   - Near miss (GameRules.nearMissSlowMo): a wall slamming shut right behind the
///     player slows time for a moment and punches the camera.
///
/// It only listens to events (DynamicMazeWall.Shifted, GameManager.PlayerTeleported),
/// so the gameplay scripts don't know it exists. Audio hooks into NearMiss later.
///
/// Setup: on the GameManager object; the particle prefabs are made by the builder.
/// </summary>
public class GameFeel : MonoBehaviour
{
    public ParticleSystem shiftDustPrefab;
    public ParticleSystem teleportBurstPrefab;

    [Header("Near miss")]
    [Tooltip("A closing wall this close to the player (metres) counts as a near miss.")]
    public float nearMissDistance = 2.6f;
    [Range(0.05f, 1f)] public float slowTimeScale = 0.3f;
    [Tooltip("Real seconds spent in slow motion, before easing back.")]
    public float slowDuration = 0.45f;

    /// <summary>Fires on a near miss (for the whoosh sound).</summary>
    public static event System.Action NearMiss;

    GameManager gm;
    CameraFeel cameraFeel;
    Coroutine slowMo;
    const float NormalFixedDelta = 0.02f;

    void OnEnable() => DynamicMazeWall.Shifted += OnWallShifted;
    void OnDisable() => DynamicMazeWall.Shifted -= OnWallShifted;

    void Start()
    {
        gm = GameManager.Instance;
        cameraFeel = gm.player.GetComponentInChildren<CameraFeel>();
        gm.PlayerTeleported += OnTeleported;
    }

    void OnDestroy()
    {
        if (gm != null) gm.PlayerTeleported -= OnTeleported;
    }

    void OnWallShifted(DynamicMazeWall wall, bool closed)
    {
        Bounds b = wall.WallBounds;
        Spawn(shiftDustPrefab, new Vector3(b.center.x, 0.1f, b.center.z));

        if (!closed || gm == null || gm.State != GameState.Playing || !GameRules.Active.nearMissSlowMo) return;
        if (b.SqrDistance(gm.player.transform.position) > nearMissDistance * nearMissDistance) return;

        NearMiss?.Invoke();
        if (cameraFeel != null) cameraFeel.Kick(-7f);
        if (slowMo != null) StopCoroutine(slowMo);
        slowMo = StartCoroutine(SlowMotion());
    }

    void OnTeleported() => Spawn(teleportBurstPrefab, gm.player.transform.position + Vector3.up * 1f);

    IEnumerator SlowMotion()
    {
        SetTimeScale(slowTimeScale);
        for (float t = 0f; t < slowDuration; t += Time.unscaledDeltaTime)
        {
            if (gm.State != GameState.Playing) yield break; // pausing takes over the time scale
            yield return null;
        }
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            if (gm.State != GameState.Playing) yield break;
            SetTimeScale(Mathf.Lerp(slowTimeScale, 1f, t / 0.25f));
            yield return null;
        }
        SetTimeScale(1f);
        slowMo = null;
    }

    static void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = NormalFixedDelta * scale; // keeps loose props smooth in slow motion
    }

    static void Spawn(ParticleSystem prefab, Vector3 position)
    {
        if (prefab == null) return;
        var fx = Instantiate(prefab, position, Quaternion.identity);
        var main = fx.main;
        main.stopAction = ParticleSystemStopAction.Destroy;
        fx.Play();
    }
}
