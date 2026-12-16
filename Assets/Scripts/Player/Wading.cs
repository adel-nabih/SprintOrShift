using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - wading through flooded cells (Deep End's 'w' cells).
///
/// In water you move at about half speed, your footsteps splash, and your Flow
/// streak breaks because you can't keep full speed. It makes the flooded short
/// cuts a real choice: shorter, but slow, and the stillness rule still applies.
///
/// Setup: on the Player. Does nothing in levels without water.
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
public class Wading : MonoBehaviour
{
    [Tooltip("Speed multiplier while in water.")]
    [Range(0.2f, 1f)] public float waterSpeed = 0.55f;
    [Tooltip("How fast you slow down / speed up when entering / leaving water.")]
    public float blend = 4f;

    /// <summary>True while standing in a flooded cell.</summary>
    public bool InWater { get; private set; }

    FirstPersonController player;
    MazeGrid grid;

    void Awake() => player = GetComponent<FirstPersonController>();
    void Start() => grid = FindAnyObjectByType<MazeGrid>();

    void Update()
    {
        InWater = grid != null && grid.IsWater(grid.WorldToCell(transform.position));
        float target = InWater ? waterSpeed : 1f;
        player.TerrainMultiplier = Mathf.MoveTowards(player.TerrainMultiplier, target, blend * Time.deltaTime);
    }
}
