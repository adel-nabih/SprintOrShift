using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - the Watcher's face.
///
/// Its jaw hangs open and gapes wider the closer it gets; while you stare at it
/// the jaw shudders. Its pin-prick eyes burn brighter as it closes in, and a dim
/// red light on its face makes it the brightest thing in a dark corridor.
///
/// Setup: on the Watcher, with the jaw pivot, the eye renderers and the face light.
/// </summary>
[RequireComponent(typeof(Watcher))]
public class WatcherFace : MonoBehaviour
{
    public Transform jaw;
    [Tooltip("Jaw angle far away / right behind you (degrees).")]
    public Vector2 jawOpen = new(10f, 32f);
    public Renderer[] eyes;
    [ColorUsage(false, true)] public Color eyeColor = new(3f, 0.35f, 0.25f);
    [Tooltip("Eye brightness far away / up close.")]
    public Vector2 eyeGlow = new(1f, 4f);
    public Light faceLight;

    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    Watcher watcher;
    MaterialPropertyBlock block;
    float jawAngle, lightBase;

    void Awake()
    {
        watcher = GetComponent<Watcher>();
        block = new MaterialPropertyBlock();
        if (faceLight != null) lightBase = faceLight.intensity;
    }

    void LateUpdate()
    {
        float danger = watcher.Danger;
        if (jaw != null)
        {
            float target = Mathf.Lerp(jawOpen.x, jawOpen.y, danger);
            if (Jumpscare.Active) target = 36f + Random.Range(-6f, 6f); // screaming
            if (watcher.IsSeen) target += Mathf.PerlinNoise(Time.time * 14f, 0.5f) * 10f - 3f; // shudders while watched
            jawAngle = Mathf.Lerp(jawAngle, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            jaw.localRotation = Quaternion.Euler(jawAngle, 0f, 0f);
        }

        if (Jumpscare.Active) danger = 1.6f;
        float glow = Mathf.Lerp(eyeGlow.x, eyeGlow.y, danger) * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 3f, 2f));
        foreach (var eye in eyes)
        {
            if (eye == null) continue;
            eye.GetPropertyBlock(block);
            block.SetColor(EmissionId, eyeColor * glow);
            eye.SetPropertyBlock(block);
        }
        // In a jumpscare the face goes dark: just burning eyes and teeth in the gloom.
        if (faceLight != null) faceLight.intensity = Jumpscare.Active ? lightBase * Random.Range(0.08f, 0.22f) : lightBase * Mathf.Lerp(0.6f, 2.2f, danger);
    }
}
