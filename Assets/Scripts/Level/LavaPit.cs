using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - Hell's lava pits ('l' cells).
///
/// You can't walk into them (an invisible wall stops you), but nothing blocks
/// your view across them: the lava lakes are where you can see the Watcher
/// coming from far away. The glow throbs slowly.
///
/// Setup: the level builder puts one on each lava cell's light.
/// </summary>
public class LavaPit : MonoBehaviour
{
    public Light glow;
    public float pulseSpeed = 0.7f;
    float baseIntensity, phase;

    void Start()
    {
        if (glow != null) baseIntensity = glow.intensity;
        phase = transform.position.x * 0.37f + transform.position.z * 0.21f;
    }

    void Update()
    {
        if (glow == null) return;
        glow.intensity = baseIntensity * (0.75f + 0.25f * Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f + phase))
                         * (0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 4f, phase));
    }
}
