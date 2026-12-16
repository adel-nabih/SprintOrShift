using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// SPRINT OR SHIFT - stress builds on screen while you stand still (GameRules.stressEffects).
///
/// Drives the weight of a "stress" post-processing Volume (colour drained, red
/// vignette closing in, blur, colour fringing) from the stillness timer, and
/// pulses it like a heartbeat that speeds up as the 2-second limit gets close.
/// The Heartbeat event fires on every beat so the audio can play a thump.
///
/// The heartbeat also races when the Watcher is close (Watcher.Danger), even while
/// you're running: you hear the danger before you see it. That part is sound only;
/// the on-screen effect still comes from standing still.
///
/// Setup: on a global Volume (high priority) that holds the stress profile.
/// </summary>
[RequireComponent(typeof(Volume))]
public class StressEffects : MonoBehaviour
{
    [Tooltip("Heart rate (beats per minute) when stillness starts / right before the teleport.")]
    public Vector2 heartRate = new(70f, 170f);

    /// <summary>Fires on every heartbeat while stressed. Argument: stress 0..1.</summary>
    public static event Action<float> Heartbeat;

    /// <summary>0 = calm, 1 = about to be teleported.</summary>
    public float Stress { get; private set; }
    /// <summary>What the heart responds to: the larger of stillness stress and Watcher danger.</summary>
    public float HeartStress { get; private set; }

    Volume volume;
    Watcher watcher;
    float beatPhase;

    void Awake()
    {
        volume = GetComponent<Volume>();
        volume.weight = 0f;
    }

    void Start() => watcher = FindAnyObjectByType<Watcher>(FindObjectsInactive.Include);

    void Update()
    {
        var gm = GameManager.Instance;
        bool on = GameRules.Active.stressEffects && gm != null && gm.State == GameState.Playing;
        float target = on ? gm.player.StillnessProgress : 0f;
        Stress = Mathf.MoveTowards(Stress, target, Time.unscaledDeltaTime * 4f);

        float danger = on && watcher != null && gm.WatcherOn ? watcher.Danger : 0f;
        HeartStress = Mathf.MoveTowards(HeartStress, Mathf.Max(Stress, danger), Time.unscaledDeltaTime * 2f);

        if (HeartStress <= 0.01f)
        {
            volume.weight = 0f;
            beatPhase = 0f;
            return;
        }

        // A double "lub-dub" thump each beat, faster as stress rises.
        float bpm = Mathf.Lerp(heartRate.x, heartRate.y, HeartStress);
        float before = beatPhase;
        beatPhase = (beatPhase + Time.deltaTime * bpm / 60f) % 1f;
        if (beatPhase < before) Heartbeat?.Invoke(HeartStress);

        float lub = Mathf.Exp(-Mathf.Pow((beatPhase - 0.05f) * 18f, 2f));
        float dub = 0.6f * Mathf.Exp(-Mathf.Pow((beatPhase - 0.28f) * 18f, 2f));

        float eased = Stress * Stress * (3f - 2f * Stress);
        volume.weight = Mathf.Clamp01(eased * 0.8f + (lub + dub) * 0.25f * Stress);
    }
}
