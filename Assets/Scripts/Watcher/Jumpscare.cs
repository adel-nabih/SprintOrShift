using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// SPRINT OR SHIFT - what happens when the Watcher catches you (rule: jumpscare).
///
/// 1. Everything stops. Its face lunges into your view, jaw wide, eyes blazing.
/// 2. A screech, a red flash, the camera shakes hard and the picture tears
///    (chromatic aberration, lens warp, grain) while the face shudders.
/// 3. The screen cuts to black, you're sent back to Start (and lose a life),
///    then the picture fades back in.
///
/// Setup: none. The Watcher adds this to itself; the screech comes from the AudioManager.
/// </summary>
public class Jumpscare : MonoBehaviour
{
    [Tooltip("Seconds the face stays in your view.")]
    public float faceTime = 0.95f;
    [Tooltip("Seconds of black while you're moved back to Start.")]
    public float blackTime = 0.45f;
    [Tooltip("Seconds for the picture to come back.")]
    public float fadeInTime = 0.6f;
    [Tooltip("How far in front of your eyes its face appears (metres).")]
    public float faceDistance = 0.82f;

    /// <summary>True while the jumpscare is playing (the Watcher, input and music hold still).</summary>
    public static bool Active { get; private set; }

    Watcher watcher;
    Image flash;
    Volume volume;

    void Awake() => watcher = GetComponent<Watcher>();
    void OnDestroy() { if (Active) Active = false; }

    public void Play(string reason)
    {
        if (Active) return;
        StartCoroutine(Run(reason));
    }

    IEnumerator Run(string reason)
    {
        Active = true;
        var gm = GameManager.Instance;
        var player = gm.player;
        var cam = player.GetComponentInChildren<Camera>();
        var feel = cam.GetComponent<CameraFeel>();
        player.InputEnabled = false;
        EnsureOverlay();
        var flashlight = player.GetComponentInChildren<Light>();
        bool flashlightWasOn = flashlight != null && flashlight.enabled;
        float strobe = 0f;

        if (AudioManager.Instance != null) AudioManager.Instance.Play(AudioManager.Instance.screech, 1.6f);
        if (feel != null) feel.Kick(-14f); // the view punches in

        // --- The face in your view.
        float t = 0f;
        while (t < faceTime)
        {
            t += Time.unscaledDeltaTime;
            PlaceFace(cam.transform, t);
            CameraFeel.Tremor(1.5f);
            float k = t / faceTime;
            flash.color = new Color(0.7f, 0f, 0f, Mathf.Clamp01(0.55f - k * 1.4f) + (Random.value < 0.15f ? 0.25f : 0f));
            volume.weight = 1f;
            // The flashlight strobes: the face flickers in and out of the dark.
            strobe -= Time.unscaledDeltaTime;
            if (flashlight != null && strobe <= 0f)
            {
                flashlight.enabled = !flashlight.enabled;
                strobe = flashlight.enabled ? Random.Range(0.03f, 0.07f) : Random.Range(0.04f, 0.12f);
            }
            yield return null;
        }

        // --- Cut to black, send the player back, fade in.
        flash.color = Color.black;
        volume.weight = 0f;
        if (flashlight != null) flashlight.enabled = flashlightWasOn;
        watcher.body.SetActive(false);
        Active = false;
        player.TeleportToStart(reason);
        player.InputEnabled = false;
        yield return new WaitForSecondsRealtime(blackTime);

        t = 0f;
        while (t < fadeInTime)
        {
            t += Time.unscaledDeltaTime;
            flash.color = new Color(0f, 0f, 0f, 1f - t / fadeInTime);
            yield return null;
        }
        flash.color = Color.clear;
        if (gm.State == GameState.Playing) player.InputEnabled = true;
    }

    /// <summary>Puts its head right in front of the camera, facing you, shuddering.</summary>
    void PlaceFace(Transform cam, float t)
    {
        var head = watcher.headPivot != null ? watcher.headPivot : transform;
        Vector3 flatBack = -Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        if (flatBack.sqrMagnitude < 0.01f) flatBack = -transform.forward;
        transform.rotation = Quaternion.LookRotation(flatBack);
        // Lunges from a little further away to right in your face in the first tenth of a second.
        float lunge = Mathf.Lerp(faceDistance + 0.9f, faceDistance, Mathf.SmoothStep(0f, 1f, t / 0.1f));
        Vector3 jitter = Random.insideUnitSphere * 0.035f;
        Vector3 want = cam.position + cam.forward * lunge + Vector3.down * 0.02f + jitter;
        transform.position += want - head.position;
        head.rotation = Quaternion.LookRotation(cam.position - head.position) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 40f) * 12f);
    }

    /// <summary>A full-screen flash image and a "torn picture" post-processing volume, made once.</summary>
    void EnsureOverlay()
    {
        if (flash != null) return;
        var canvasGO = new GameObject("JumpscareOverlay", typeof(Canvas));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // over the HUD, under nothing
        var img = new GameObject("Flash", typeof(RectTransform), typeof(Image));
        img.transform.SetParent(canvasGO.transform, false);
        var rt = (RectTransform)img.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        flash = img.GetComponent<Image>();
        flash.raycastTarget = false;
        flash.color = Color.clear;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.Add<ChromaticAberration>(true).intensity.Override(1f);
        profile.Add<LensDistortion>(true).intensity.Override(-0.45f);
        var grain = profile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Large02);
        grain.intensity.Override(1f);
        var grade = profile.Add<ColorAdjustments>(true);
        grade.colorFilter.Override(new Color(1f, 0.55f, 0.5f));
        grade.contrast.Override(45f);
        grade.saturation.Override(-30f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.6f);
        vignette.color.Override(new Color(0.3f, 0f, 0f));
        var v = new GameObject("JumpscareVolume").AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 200f;
        v.weight = 0f;
        v.sharedProfile = profile;
        volume = v;
    }
}
