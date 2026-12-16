using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SPRINT OR SHIFT - the Settings panel, shared by the main menu and the pause menu.
/// Sliders read and write GameSettings, which saves them with PlayerPrefs.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    public Slider sensitivitySlider;
    public TMP_Text sensitivityValue;
    [Header("Volume (0-1, routed to the Audio Mixer by the AudioManager)")]
    public Slider musicSlider;
    public TMP_Text musicLabel;
    public Slider sfxSlider;
    public TMP_Text sfxLabel;
    public Button backButton;

    GameObject returnTo;

    void Awake()
    {
        sensitivitySlider.minValue = 0.1f;
        sensitivitySlider.maxValue = 1.5f;
        sensitivitySlider.onValueChanged.AddListener(v =>
        {
            GameSettings.MouseSensitivity = v;
            sensitivityValue.text = v.ToString("0.00");
        });
        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(v => { GameSettings.MusicVolume = v; ShowVolumes(); });
        if (sfxSlider != null)
            sfxSlider.onValueChanged.AddListener(v => { GameSettings.SfxVolume = v; ShowVolumes(); });
        backButton.onClick.AddListener(Close);
    }

    void ShowVolumes()
    {
        if (musicLabel != null) musicLabel.text = $"Music {GameSettings.MusicVolume * 100f:0}%";
        if (sfxLabel != null) sfxLabel.text = $"Sound effects {GameSettings.SfxVolume * 100f:0}%";
    }

    /// <summary>Opens the panel in place of another one, which comes back on Close.</summary>
    public void Open(GameObject from)
    {
        returnTo = from;
        if (returnTo != null) returnTo.SetActive(false);

        sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
        sensitivityValue.text = GameSettings.MouseSensitivity.ToString("0.00");
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        ShowVolumes();
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        if (returnTo != null) returnTo.SetActive(true);
    }
}
