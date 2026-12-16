using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - lights die around the Watcher (rule: watcherDrainsLights).
///
/// Every lamp within a few metres of it dims, and the ones nearest stutter, so a
/// corridor goes dark from the far end as it comes towards you. It's a warning
/// you can see even when you can't see the Watcher itself.
///
/// Setup: on the Watcher. Leaves the player's flashlight and its own lights alone.
/// </summary>
[RequireComponent(typeof(Watcher))]
public class WatcherLightDrain : MonoBehaviour
{
    [Tooltip("Lights closer than this are fully out (metres).")]
    public float deadRadius = 3.5f;
    [Tooltip("Lights further than this are untouched.")]
    public float drainRadius = 11f;

    Watcher watcher;
    readonly List<(Light light, float baseIntensity)> lamps = new();

    void Start()
    {
        watcher = GetComponent<Watcher>();
        var player = GameManager.Instance != null ? GameManager.Instance.player.transform : null;
        foreach (var l in FindObjectsByType<Light>())
        {
            if (l.type == LightType.Directional) continue;
            if (l.transform.IsChildOf(transform)) continue;
            if (l.GetComponentInParent<LavaPit>() != null) continue; // lava keeps burning
            if (player != null && l.transform.IsChildOf(player)) continue;
            lamps.Add((l, l.intensity));
        }
    }

    void LateUpdate()
    {
        bool on = GameRules.Active.watcherDrainsLights && watcher.IsOut;
        Vector3 at = transform.position;
        foreach (var (light, baseIntensity) in lamps)
        {
            if (light == null) continue;
            float factor = 1f;
            if (on)
            {
                float d = Vector3.Distance(light.transform.position, at);
                factor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(deadRadius, drainRadius, d));
                // Lamps at the edge of its reach stutter.
                if (factor > 0.05f && factor < 0.9f && Random.value < 0.12f) factor *= Random.Range(0f, 0.4f);
            }
            light.intensity = baseIntensity * factor;
        }
    }
}
