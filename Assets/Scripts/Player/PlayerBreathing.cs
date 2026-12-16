using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - the player's breathing (GameRules.breathing).
///
/// Exertion builds up the longer you run and recovers when you ease off; the
/// breathing gets faster and louder with it. Standing still overrides that with
/// short, panicked breaths as the stillness timer runs out.
///
/// Setup: on the Player. Plays through the AudioManager (SFX group).
/// </summary>
[RequireComponent(typeof(FirstPersonController))]
public class PlayerBreathing : MonoBehaviour
{
    [Tooltip("Seconds of running to reach full exertion.")]
    public float secondsToExhaustion = 25f;
    [Tooltip("Breaths per minute: resting / exhausted / panicking.")]
    public Vector3 breathsPerMinute = new(14f, 34f, 55f);
    [Tooltip("Volume when calm / at most.")]
    public Vector2 volume = new(0.12f, 0.55f);

    FirstPersonController player;
    float exertion, phase;
    bool exhaled;

    void Awake() => player = GetComponent<FirstPersonController>();

    void Update()
    {
        var gm = GameManager.Instance;
        var audio = AudioManager.Instance;
        if (gm == null || audio == null || gm.State != GameState.Playing || !GameRules.Active.breathing) return;

        float speed01 = Mathf.Clamp01(player.HorizontalSpeed / player.moveSpeed);
        float rate = speed01 > 0.6f ? 1f / secondsToExhaustion : -1f / (secondsToExhaustion * 0.5f);
        exertion = Mathf.Clamp01(exertion + rate * Time.deltaTime);

        float panic = player.StillnessProgress;
        float bpm = Mathf.Max(Mathf.Lerp(breathsPerMinute.x, breathsPerMinute.y, exertion),
                              panic > 0.1f ? Mathf.Lerp(breathsPerMinute.y, breathsPerMinute.z, panic) : 0f);
        float loud = Mathf.Lerp(volume.x, volume.y, Mathf.Max(exertion, panic));

        // One breath = inhale at the start of the cycle, exhale a little under halfway.
        float before = phase;
        phase += Time.deltaTime * bpm / 60f;
        if (phase >= 1f)
        {
            phase -= 1f;
            exhaled = false;
            audio.Play(audio.breathIn, loud, Random.Range(0.95f, 1.05f) + panic * 0.1f);
        }
        if (!exhaled && phase >= 0.42f && before < 0.42f)
        {
            exhaled = true;
            audio.Play(audio.breathOut, loud, Random.Range(0.95f, 1.05f) + panic * 0.1f);
        }
    }
}
