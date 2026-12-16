using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// EDITOR-ONLY: sets up the audio for the level builder.
///   - Assets/Audio/SprintOrShift.mixer: Master > Music + SFX, with their volumes
///     exposed as "MusicVolume" and "SfxVolume" (what the Settings sliders drive).
///     Unity has no public API to create a mixer, so this uses the same internal
///     editor calls as the "Create > Audio Mixer" menu (via reflection).
///   - Assets/Resources/AudioManager.prefab with every clip filled in.
///
/// Sound sources (all CC0): Kenney "Impact Sounds" and "Interface Sounds"
/// (kenney.nl), Joth "Ambience Pack 1 - Sci Fi Horror" (opengameart.org), and the
/// sounds made by SoundSynth (Assets/Audio/Generated).
/// </summary>
public static class AudioSetup
{
    const string MixerPath = "Assets/Audio/SprintOrShift.mixer";
    const string Sfx = "Assets/Audio/SFX";
    const string Music = "Assets/Audio/Music";

    public static string MenuMusic => $"{Music}/The Surreal Truth.mp3";
    public static string NightShiftMusic => $"{Music}/Infestation in the Control Room.mp3";
    public static string DeepEndMusic => $"{Music}/Cage of the Cryptid.mp3";
    public static string HotelMusic => $"{Music}/Final Captain's Log.mp3";
    public static string HellMusic => $"{Music}/The Depths of Hell.mp3";
    public static string NeonRainMusic => $"{Music}/The Depths of Hell.mp3";

    // ================================================================= MIXER

    public static AudioMixer EnsureMixer()
    {
        var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (existing != null) return existing;

        Assembly editor = typeof(Editor).Assembly;
        Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController");
        Type groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController");
        Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath");
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        object mixer = controllerType.GetMethod("CreateMixerControllerAtPath", all).Invoke(null, new object[] { MixerPath });
        object master = controllerType.GetProperty("masterGroup", all).GetValue(mixer);

        // A fresh controller has no "view" (the list of groups the Audio Mixer window shows),
        // so add the default one, holding the master group, before adding groups to it.
        Type viewType = editor.GetType("UnityEditor.Audio.MixerGroupView");
        object view = Activator.CreateInstance(viewType);
        viewType.GetField("name", all).SetValue(view, "View");
        object masterGuid = groupType.GetProperty("groupID", all)?.GetValue(master);
        var guidArray = Array.CreateInstance(typeof(GUID), masterGuid != null ? 1 : 0);
        if (masterGuid != null) guidArray.SetValue(masterGuid, 0);
        viewType.GetField("guids", all).SetValue(view, guidArray);
        var views = Array.CreateInstance(viewType, 1);
        views.SetValue(view, 0);
        controllerType.GetProperty("views", all).SetValue(mixer, views);

        foreach (var (groupName, parameter) in new[] { ("Music", "MusicVolume"), ("SFX", "SfxVolume") })
        {
            object group = controllerType.GetMethod("CreateNewGroup", all).Invoke(mixer, new object[] { groupName, false });
            controllerType.GetMethod("AddChildToParent", all).Invoke(mixer, new[] { group, master });
            try { controllerType.GetMethod("AddGroupToCurrentView", all).Invoke(mixer, new[] { group }); }
            catch (TargetInvocationException e) { Debug.Log($"[Sprint or Shift] Mixer view not updated: {e.InnerException?.Message}"); }

            // Expose the group's volume and give the parameter a readable name.
            object guid = groupType.GetMethod("GetGUIDForVolume", all).Invoke(group, null);
            object path = Activator.CreateInstance(pathType, group, guid);
            controllerType.GetMethod("AddExposedParameter", all).Invoke(mixer, new[] { path });

            var exposedProp = controllerType.GetProperty("exposedParameters", all);
            var exposed = (Array)exposedProp.GetValue(mixer);
            for (int i = 0; i < exposed.Length; i++)
            {
                object p = exposed.GetValue(i);
                var guidField = p.GetType().GetField("guid", all);
                if (!guidField.GetValue(p).Equals(guid)) continue;
                p.GetType().GetField("name", all).SetValue(p, parameter);
                exposed.SetValue(p, i);
            }
            exposedProp.SetValue(mixer, exposed);
        }

        EditorUtility.SetDirty((UnityEngine.Object)mixer);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
    }

    static AudioMixerGroup Group(AudioMixer mixer, string name) => mixer.FindMatchingGroups(name).FirstOrDefault(g => g.name == name);

    // =========================================================== AUDIO MANAGER

    /// <summary>Creates/refreshes Resources/AudioManager.prefab with all clips assigned.</summary>
    public static void BuildAudioManager()
    {
        SoundSynth.Generate(force: false);
        ConfigureImports();
        var mixer = EnsureMixer();

        var go = new GameObject("AudioManager");
        var am = go.AddComponent<AudioManager>();
        am.mixer = mixer;
        am.musicGroup = Group(mixer, "Music");
        am.sfxGroup = Group(mixer, "SFX");

        am.menuMusic = Clip(MenuMusic);
        am.screech = Clip($"{SoundSynth.Dir}/screech.wav");
        am.click = Clip($"{Sfx}/click_002.ogg");
        am.flowTierUp = Clip($"{Sfx}/maximize_006.ogg");
        am.lifeLost = Clip($"{Sfx}/glitch_002.ogg");
        am.levelComplete = Clip($"{Sfx}/confirmation_004.ogg");
        am.gameOver = Clip($"{Sfx}/error_005.ogg");
        am.victory = Clip($"{Sfx}/bong_001.ogg");

        am.wallSlam = Clips("impactPlate_heavy");
        am.wallSink = Clips("impactSoft_heavy");
        am.propHit = Clips("impactSoft_medium").Concat(Clips("impactTin_medium")).ToArray();
        am.stepsHard = Clips("footstep_concrete");
        am.stepsSoft = Clips("footstep_carpet");
        am.splashes = Splashes();

        am.heartbeat = Clip($"{SoundSynth.Dir}/heartbeat.wav");
        am.whoosh = Clip($"{SoundSynth.Dir}/whoosh.wav");
        am.breathIn = Clip($"{SoundSynth.Dir}/breath_in.wav");
        am.breathOut = Clip($"{SoundSynth.Dir}/breath_out.wav");
        am.watcherFreeze = Clip($"{SoundSynth.Dir}/freeze.wav");

        PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/AudioManager.prefab");
        UnityEngine.Object.DestroyImmediate(go);
    }

    /// <summary>Gives a level theme its music and ambience (only fills empty slots).</summary>
    public static void AssignThemeSound(LevelTheme theme, string musicPath, string ambienceName, float ambienceVolume)
    {
        if (theme.music == null) theme.music = Clip(musicPath);
        if (theme.ambience == null) theme.ambience = Clip($"{SoundSynth.Dir}/{ambienceName}.wav");
        theme.ambienceVolume = ambienceVolume;
        EditorUtility.SetDirty(theme);
    }

    /// <summary>The Watcher's 3D footsteps (heard from far away, loud up close).</summary>
    public static void AddWatcherSteps(GameObject watcher)
    {
        var source = watcher.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 3f;
        source.maxDistance = 60f;
        source.outputAudioMixerGroup = Group(EnsureMixer(), "SFX");
        var audio = watcher.AddComponent<WatcherAudio>();
        audio.steps = Clips("footstep_concrete").Concat(Clips("footstep_wood")).ToArray();
        audio.splashes = Splashes();
        audio.stomp = Clip($"{SoundSynth.Dir}/stomp.wav");
        audio.growl = Clip($"{SoundSynth.Dir}/growl_loop.wav");
        source.maxDistance = 80f;
    }

    // ================================================================ HELPERS

    static AudioClip Clip(string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning($"[Sprint or Shift] Missing sound: {path}");
        return clip;
    }

    static AudioClip[] Splashes() =>
        Enumerable.Range(1, 3).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundSynth.Dir}/splash_{i}.wav"))
            .Where(c => c != null).ToArray();

    static AudioClip[] Clips(string prefix) =>
        Enumerable.Range(0, 5).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sfx}/{prefix}_{i:000}.ogg"))
            .Where(c => c != null).ToArray();

    /// <summary>Music streams from disk; short effects are decompressed in memory for instant playback.</summary>
    static void ConfigureImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer) continue;
            var settings = importer.defaultSampleSettings;
            bool isMusic = path.StartsWith(Music);
            var wanted = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            if (settings.loadType == wanted && importer.forceToMono == !isMusic) continue;
            settings.loadType = wanted;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = !isMusic;
            importer.SaveAndReimport();
        }
    }
}
