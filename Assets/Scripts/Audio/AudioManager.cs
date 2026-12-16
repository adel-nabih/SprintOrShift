using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// SPRINT OR SHIFT - the Audio Manager: all music and sound effects.
///
/// - One instance for the whole game (loaded from Resources/AudioManager when the
///   game starts, kept between scenes).
/// - Music crossfades between scenes: the menu track, then each level's theme track,
///   plus a looping ambience (office hum, rain) from the level's LevelTheme.
/// - Everything is routed through an Audio Mixer with "Music" and "SFX" groups.
///   Their volumes are exposed parameters (MusicVolume, SfxVolume) driven by the
///   sliders in Settings (GameSettings).
/// - It LISTENS to gameplay events (walls shifting, heartbeat, near misses,
///   footsteps, teleports, state changes) so gameplay scripts never call audio
///   directly. Every button in every scene gets a click sound automatically.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    public AudioMixer mixer;
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;

    [Header("Music")]
    public AudioClip menuMusic;
    [Range(0f, 1f)] public float musicLevel = 0.7f;
    public float crossfadeSeconds = 1.5f;

    [Header("Interface")]
    public AudioClip click;
    public AudioClip flowTierUp;
    public AudioClip lifeLost;
    [Tooltip("The Watcher's scream when it catches you.")]
    public AudioClip screech;
    public AudioClip levelComplete;
    public AudioClip gameOver;
    public AudioClip victory;

    [Header("World")]
    public AudioClip[] wallSlam;
    public AudioClip[] wallSink;
    public AudioClip[] propHit;
    public AudioClip[] stepsHard;
    public AudioClip[] stepsSoft;
    [Tooltip("Footsteps while wading through water.")]
    public AudioClip[] splashes;
    public AudioClip heartbeat;
    public AudioClip whoosh;
    public AudioClip breathIn;
    public AudioClip breathOut;
    [Tooltip("Played when you turn and freeze a Watcher that had built up speed.")]
    public AudioClip watcherFreeze;

    AudioSource musicA, musicB, ambience;
    readonly List<AudioSource> pool2D = new();
    readonly List<AudioSource> pool3D = new();
    float musicDuck = 1f;
    int stepCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var prefab = Resources.Load<AudioManager>("AudioManager");
        if (prefab == null) return;
        var instance = Instantiate(prefab);
        instance.name = "AudioManager";
        DontDestroyOnLoad(instance.gameObject);
    }

    // ----------------------------------------------------------------- Setup

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;

        musicA = NewSource("MusicA", musicGroup, loop: true);
        musicB = NewSource("MusicB", musicGroup, loop: true);
        ambience = NewSource("Ambience", musicGroup, loop: true);
        for (int i = 0; i < 10; i++) pool2D.Add(NewSource("Sfx2D", sfxGroup, false));
        for (int i = 0; i < 16; i++)
        {
            var s = NewSource("Sfx3D", sfxGroup, false);
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = 35f;
            pool3D.Add(s);
        }
    }

    AudioSource NewSource(string name, AudioMixerGroup group, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.outputAudioMixerGroup = group;
        s.playOnAwake = false;
        s.loop = loop;
        return s;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameSettings.Changed += ApplyVolumes;
        DynamicMazeWall.Shifted += OnWallShifted;
        GameFeel.NearMiss += OnNearMiss;
        StressEffects.Heartbeat += OnHeartbeat;
        Footprints.Stepped += OnStep;
        FlowStreak.TierUp += OnFlowTier;
        Watcher.Frozen += OnWatcherFrozen;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameSettings.Changed -= ApplyVolumes;
        DynamicMazeWall.Shifted -= OnWallShifted;
        GameFeel.NearMiss -= OnNearMiss;
        StressEffects.Heartbeat -= OnHeartbeat;
        Footprints.Stepped -= OnStep;
        FlowStreak.TierUp -= OnFlowTier;
        Watcher.Frozen -= OnWatcherFrozen;
    }

    void Start() => ApplyVolumes(); // the mixer ignores SetFloat before the first frame

    // ---------------------------------------------------------------- Volume

    /// <summary>Pushes the Settings sliders (0..1) into the mixer (decibels).</summary>
    public void ApplyVolumes()
    {
        if (mixer == null) return;
        mixer.SetFloat("MusicVolume", ToDecibels(GameSettings.MusicVolume));
        mixer.SetFloat("SfxVolume", ToDecibels(GameSettings.SfxVolume));
    }

    static float ToDecibels(float linear) => linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;

    // ----------------------------------------------------------------- Scenes

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        var gm = FindAnyObjectByType<GameManager>();
        LevelTheme theme = gm != null ? gm.theme : null;

        PlayMusic(theme != null && theme.music != null ? theme.music : menuMusic);
        SetAmbience(theme != null ? theme.ambience : null, theme != null ? theme.ambienceVolume : 0f);
        musicDuck = 1f;
        stepCount = 0;

        if (gm != null)
        {
            gm.StateChanged += OnStateChanged;
            gm.PlayerTeleported += OnTeleported;
        }

        // Every button gets a click (includes inactive panels like Pause and Settings).
        foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            button.onClick.AddListener(() => Play(click, 0.6f));
    }

    void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicA.clip == clip && musicA.isPlaying) return;
        (musicA, musicB) = (musicB, musicA); // musicA is now the new track
        musicA.clip = clip;
        musicA.volume = 0f;
        musicA.Play();
        StopAllCoroutines();
        StartCoroutine(Crossfade());
    }

    IEnumerator Crossfade()
    {
        float startB = musicB.volume;
        for (float t = 0f; t < crossfadeSeconds; t += Time.unscaledDeltaTime)
        {
            float k = t / crossfadeSeconds;
            musicA.volume = musicLevel * musicDuck * k;
            musicB.volume = startB * (1f - k);
            yield return null;
        }
        musicB.Stop();
        musicA.volume = musicLevel * musicDuck;
    }

    void SetAmbience(AudioClip clip, float volume)
    {
        ambience.Stop();
        ambience.clip = clip;
        ambience.volume = volume;
        if (clip != null) ambience.Play();
    }

    void Update()
    {
        // Pausing ducks the music; it comes back when play resumes.
        var gm = GameManager.Instance;
        float target = gm != null && gm.State == GameState.Paused ? 0.35f : 1f;
        if (Jumpscare.Active) target = 0f; // the music cuts out under the scream
        musicDuck = Mathf.MoveTowards(musicDuck, target, Time.unscaledDeltaTime * (Jumpscare.Active ? 20f : 2f));
        if (musicA.isPlaying && !musicB.isPlaying) musicA.volume = musicLevel * musicDuck;
    }

    // ------------------------------------------------------------ Game events

    void OnStateChanged(GameState state)
    {
        switch (state)
        {
            case GameState.LevelComplete: Play(levelComplete, 0.8f); break;
            case GameState.GameOver: Play(gameOver, 0.9f); break;
            case GameState.Victory: Play(victory, 0.9f); break;
        }
    }

    void OnTeleported()
    {
        Play(lifeLost, 0.7f);
        Play(whoosh, 0.5f, 0.7f);
    }

    void OnWallShifted(DynamicMazeWall wall, bool closed)
    {
        Vector3 at = wall.WallBounds.center;
        if (closed) PlayAt(Pick(wallSlam), at, 1f, 0.85f);
        else PlayAt(Pick(wallSink), at, 0.6f, 0.6f);
    }

    void OnNearMiss() => Play(whoosh, 0.9f);

    void OnHeartbeat(float stress) => Play(heartbeat, Mathf.Lerp(0.35f, 1f, stress), Mathf.Lerp(0.95f, 1.1f, stress));

    void OnStep(Vector3 position, bool softFloor)
    {
        // Footprints come every ~0.9 m; one footstep sound every second print sounds right.
        if (stepCount++ % 2 != 0) return;
        var wading = GameManager.Instance != null ? GameManager.Instance.player.GetComponent<Wading>() : null;
        if (wading != null && wading.InWater) { PlayAt(Pick(splashes), position, 0.6f, Random.Range(0.85f, 1.15f)); return; }
        PlayAt(Pick(softFloor ? stepsSoft : stepsHard), position, 0.45f, Random.Range(0.92f, 1.08f));
    }


    // Turning round on a Watcher that was close: a cold "it stopped" sound.
    void OnWatcherFrozen(float danger)
    {
        if (danger >= 0.35f) Play(watcherFreeze, Mathf.Lerp(0.45f, 0.9f, danger));
    }

    void OnFlowTier(int tier) => Play(flowTierUp, 0.6f, 1f + tier * 0.08f);

    // --------------------------------------------------------------- Playback

    /// <summary>Plays a 2D sound (UI, heartbeat, breathing).</summary>
    public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        var s = Free(pool2D);
        s.pitch = pitch;
        s.PlayOneShot(clip, volume);
    }

    /// <summary>Plays a sound in the world at a position (walls, props, footsteps).</summary>
    public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        var s = Free(pool3D);
        s.transform.position = position;
        s.pitch = pitch;
        s.PlayOneShot(clip, volume);
    }

    public void PlayRandomAt(AudioClip[] clips, Vector3 position, float volume = 1f) =>
        PlayAt(Pick(clips), position, volume, Random.Range(0.9f, 1.1f));

    static AudioSource Free(List<AudioSource> pool)
    {
        foreach (var s in pool) if (!s.isPlaying) return s;
        return pool[Random.Range(0, pool.Count)]; // all busy: steal one
    }

    static AudioClip Pick(AudioClip[] clips) =>
        clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
}
