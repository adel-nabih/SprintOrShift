using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - sounds from somewhere else in the building.
///
/// Every so often a quiet knock, thud or slam plays from a random corridor far
/// from the player, out of sight, pitched down so it sounds big and far off.
/// Nothing is ever there. It makes the empty office feel occupied, and keeps the
/// player unsure which footsteps are the Watcher's.
///
/// Setup: on the GameManager object in levels that want it (the builder adds it
/// to office levels).
/// </summary>
public class DistantNoises : MonoBehaviour
{
    [Tooltip("Seconds between noises (random in this range).")]
    public Vector2 interval = new(9f, 22f);
    [Tooltip("How far from the player (metres) a noise can come from.")]
    public Vector2 distance = new(14f, 30f);
    [Range(0f, 1f)] public float volume = 0.55f;

    MazeGrid grid;
    float timer;

    void Start()
    {
        grid = FindAnyObjectByType<MazeGrid>();
        timer = Random.Range(interval.x, interval.y);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        var audio = AudioManager.Instance;
        if (gm == null || audio == null || grid == null || gm.State != GameState.Playing) return;
        if ((timer -= Time.deltaTime) > 0f) return;
        timer = Random.Range(interval.x, interval.y);

        // Pick a corridor cell at the right distance.
        Vector3 player = gm.player.transform.position;
        for (int tries = 0; tries < 30; tries++)
        {
            var cell = new Vector2Int(Random.Range(0, grid.Rows), Random.Range(0, grid.Cols));
            if (!grid.IsWalkable(cell)) continue;
            Vector3 at = grid.CellToWorld(cell) + Vector3.up * 1.5f;
            float d = Vector3.Distance(at, player);
            if (d < distance.x || d > distance.y) continue;

            var pool = Random.value < 0.5f ? audio.wallSlam : audio.propHit;
            if (pool == null || pool.Length == 0) return;
            var clip = pool[Random.Range(0, pool.Length)];
            int knocks = Random.value < 0.3f ? Random.Range(2, 4) : 1; // sometimes a few knocks in a row
            for (int k = 0; k < knocks; k++)
                StartCoroutine(Later(k * Random.Range(0.35f, 0.6f), () => audio.PlayAt(clip, at, volume, Random.Range(0.45f, 0.65f))));
            return;
        }
    }

    static System.Collections.IEnumerator Later(float seconds, System.Action action)
    {
        yield return new WaitForSeconds(seconds);
        action();
    }
}
