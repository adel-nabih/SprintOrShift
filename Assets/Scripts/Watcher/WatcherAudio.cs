using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - the Watcher's footsteps.
///
/// One heavy, slightly-too-slow step per stride while it walks; a fast, light
/// scuttle while it races to catch up. The sound is 3D and carries a long way
/// (you hear it coming from far off), and gets much louder in the last few
/// metres. It goes silent the moment you turn round and freeze it.
///
/// Setup: on the Watcher prefab, with an AudioSource (3D, SFX group) and step clips.
/// </summary>
[RequireComponent(typeof(Watcher), typeof(AudioSource))]
public class WatcherAudio : MonoBehaviour
{
    public AudioClip[] steps;
    [Tooltip("Played instead of a step while it wades through water.")]
    public AudioClip[] splashes;
    [Tooltip("Pitch while walking (low = heavy) / while racing.")]
    public Vector2 pitch = new(0.62f, 1.05f);
    [Tooltip("Extra loudness when it's right behind you.")]
    public float closeBoost = 2.5f;
    [Tooltip("A deep thud under every step (the floor taking its weight). Louder as it gets close.")]
    public AudioClip stomp;
    [Tooltip("Wet, ragged breathing that loops while it's out. Rises as it gets close.")]
    public AudioClip growl;
    [Tooltip("Distance (m) where the steps start getting louder and shaking the ground.")]
    public float feelRange = 28f;

    AudioSource breath;

    Watcher watcher;
    AudioSource source;
    Transform listener;

    void Awake()
    {
        watcher = GetComponent<Watcher>();
        source = GetComponent<AudioSource>();
        source.loop = false;
        source.playOnAwake = false;
    }

    void OnEnable() { if (watcher != null) watcher.Footstep += OnStep; }
    void OnDisable() { if (watcher != null) watcher.Footstep -= OnStep; }

    void Start()
    {
        if (AudioManager.Instance != null) source.outputAudioMixerGroup = AudioManager.Instance.sfxGroup;
        if (growl != null)
        {
            breath = gameObject.AddComponent<AudioSource>();
            breath.clip = growl;
            breath.loop = true;
            breath.spatialBlend = 1f;
            breath.rolloffMode = AudioRolloffMode.Linear;
            breath.minDistance = 2f;
            breath.maxDistance = 22f;
            breath.volume = 0f;
            breath.outputAudioMixerGroup = source.outputAudioMixerGroup;
            breath.Play();
        }
        var cam = GameManager.Instance != null ? GameManager.Instance.player.GetComponentInChildren<Camera>() : null;
        listener = cam != null ? cam.transform : null;
    }

    void Update()
    {
        if (breath == null) return;
        // Breathing: silent when it's frozen or far away, ragged and loud right behind you.
        float target = watcher.IsOut && !watcher.IsSeen ? Mathf.Lerp(0.1f, 1f, watcher.Danger) : 0f;
        breath.volume = Mathf.MoveTowards(breath.volume, target, Time.deltaTime * (target > breath.volume ? 1.5f : 6f));
        breath.pitch = Mathf.Lerp(0.85f, 1.1f, watcher.Danger);
    }

    void OnStep(bool racing)
    {
        var pool = watcher.InWater && splashes != null && splashes.Length > 0 ? splashes : steps;
        if (pool == null || pool.Length == 0) return;
        float distance = listener != null ? Vector3.Distance(listener.position, transform.position) : 20f;
        float close = Mathf.InverseLerp(feelRange, 2f, distance); // 0 far .. 1 right behind you
        float close2 = close * close;
        source.pitch = (racing ? pitch.y : pitch.x) * Random.Range(0.95f, 1.05f);
        float volume = (racing ? 0.85f : 1.2f) * (1f + close2 * closeBoost);
        source.PlayOneShot(pool[Random.Range(0, pool.Length)], Mathf.Min(volume, 4f));
        if (stomp != null && !watcher.InWater)
            source.PlayOneShot(stomp, (0.5f + close2 * 2.5f) * (racing ? 0.6f : 1f));

        // The floor shakes under every step.
        if (GameRules.Active.watcherGroundShake)
            CameraFeel.Tremor(Mathf.Lerp(0.04f, 1f, close2) * (racing ? 0.55f : 1f));
    }
}
