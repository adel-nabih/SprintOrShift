using System;
using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - player preferences (mouse sensitivity, volumes, best times),
/// saved with PlayerPrefs so they survive quitting the game.
/// </summary>
public static class GameSettings
{
    const string SensitivityKey = "MouseSensitivity";
    const string MusicKey = "MusicVolume";
    const string SfxKey = "SfxVolume";

    /// <summary>Raised whenever a setting changes, so the player/audio can react.</summary>
    public static event Action Changed;

    static float? sensitivity; // read every frame by the player, so cached

    public static float MouseSensitivity
    {
        get => sensitivity ??= PlayerPrefs.GetFloat(SensitivityKey, 0.45f);
        set { sensitivity = value; PlayerPrefs.SetFloat(SensitivityKey, value); Changed?.Invoke(); }
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.8f);
        set { PlayerPrefs.SetFloat(MusicKey, value); Changed?.Invoke(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, 0.8f);
        set { PlayerPrefs.SetFloat(SfxKey, value); Changed?.Invoke(); }
    }

    /// <summary>Best completion time for a level in seconds, or 0 if never finished.</summary>
    public static float GetBestTime(string sceneName) => PlayerPrefs.GetFloat("Best_" + sceneName, 0f);

    /// <summary>Saves the time if it beats the record. Returns true for a new record.</summary>
    public static bool SubmitTime(string sceneName, float seconds)
    {
        float best = GetBestTime(sceneName);
        if (best > 0f && seconds >= best) return false;
        PlayerPrefs.SetFloat("Best_" + sceneName, seconds);
        PlayerPrefs.Save();
        return true;
    }

    public static string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        return $"{minutes}:{seconds - minutes * 60f:00.0}";
    }
}
