using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - a failing light. Most of the time it is steady; every few
/// seconds it stutters on and off for a moment, like an old fluorescent tube or
/// a buzzing neon sign. Switches the Light and the glowing panel together.
///
/// Setup: the level builder adds this to some ceiling panels and neon tubes.
/// </summary>
public class LightFlicker : MonoBehaviour
{
    public Light target;
    [Tooltip("The glowing mesh (its emission is dimmed while the light is off).")]
    public Renderer glow;
    public Color emission = Color.white;
    [Tooltip("Average seconds between stutters.")]
    public float averageGap = 4f;

    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock block;
    float nextBurst, burstEnd, nextToggle;
    bool on = true;

    void Start()
    {
        block = new MaterialPropertyBlock();
        nextBurst = Time.time + Random.Range(0.5f, averageGap * 2f);
    }

    void Update()
    {
        if (Time.time < nextBurst) return;

        if (burstEnd < nextBurst) burstEnd = Time.time + Random.Range(0.2f, 0.9f);

        if (Time.time >= burstEnd)
        {
            Set(true);
            nextBurst = Time.time + Random.Range(averageGap * 0.5f, averageGap * 1.5f);
            return;
        }

        if (Time.time >= nextToggle)
        {
            Set(!on);
            nextToggle = Time.time + Random.Range(0.03f, 0.12f);
        }
    }

    void Set(bool lit)
    {
        on = lit;
        if (target != null) target.enabled = lit;
        if (glow != null)
        {
            glow.GetPropertyBlock(block);
            block.SetColor(EmissionId, lit ? emission : emission * 0.05f);
            glow.SetPropertyBlock(block);
        }
    }
}
