using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - the look of one level ("the nightmare drops you somewhere new").
///
/// Everything visual lives here: wall/floor colours, ceiling and lights, the props
/// on the walls, fog and ambient light, colour grading, the weather particles and
/// the form the Watcher takes. The maze LAYOUT is separate, so any layout can be
/// rebuilt in any theme: pick a theme for a level in the level builder and run
/// "Sprint or Shift > Build All Scenes".
///
/// Assets live in Assets/Themes. They are created by the builder the first time;
/// after that, edit them in the Inspector and rebuild the scenes to see changes.
/// </summary>
[CreateAssetMenu(menuName = "Sprint or Shift/Level Theme", fileName = "LevelTheme")]
public class LevelTheme : ScriptableObject
{
    /// <summary>Decides the textures and which props decorate the walls.</summary>
    public enum Style { Office, Alley, Pool, Hotel, Hell }
    /// <summary>How the wall signs look: glowing neon, printed paper notices, or painted on the tiles.</summary>
    public enum SignStyle { Neon, Paper, Painted, Plaque }
    public enum Weather { None, Dust, Rain, Embers }

    [Header("Identity")]
    public string displayName = "NIGHT SHIFT";
    [Tooltip("Shown under the level name when the level starts.")]
    public string tagline = "THE OFFICE NEVER CLOSES";
    public Style style = Style.Office;
    public SignStyle signStyle = SignStyle.Neon;

    [Header("Surfaces")]
    public Color wallColor = Color.gray;
    [Range(0f, 1f)] public float wallSmoothness = 0.1f;
    public Color floorColor = Color.gray;
    [Tooltip("For the Alley style, puddles in the floor texture are extra shiny.")]
    [Range(0f, 1f)] public float floorSmoothness = 0.1f;
    [Tooltip("The shifting walls. Keep them purple-ish in every theme so the rule stays readable.")]
    public Color shiftWallColor = new(0.3f, 0.12f, 0.32f);
    public Color shiftWallGlow = new(0.25f, 0.02f, 0.15f);
    [Tooltip("Pool style: colour of the flooded cells' water surface (alpha = how see-through).")]
    public Color waterColor = new(0.35f, 0.8f, 0.9f, 0.5f);

    [Header("Ceiling")]
    public bool hasCeiling;
    public Color ceilingColor = Color.gray;
    public Color ceilingLightColor = Color.white;
    [Range(0f, 5f)] public float ceilingLightIntensity = 1.5f;
    [Tooltip("A real light every N corridor cells (the panels in between stay dark).")]
    [Range(1, 6)] public int ceilingLightEvery = 3;
    [Tooltip("Share of lights that flicker.")]
    [Range(0f, 1f)] public float flickerChance = 0.3f;

    [Header("Glow")]
    [Tooltip("Thin glowing strip where walls meet the floor, and the colour of your footprints.")]
    [ColorUsage(false, true)] public Color rimColor = new(0.2f, 0.9f, 0.85f);

    [Header("Wall props")]
    [Tooltip("Alley: neon tube colours, picked at random.")]
    public Color[] neonColors = { new(1f, 0.2f, 0.7f), new(0.2f, 0.9f, 1f) };
    [Tooltip("Alley: share of wall faces with a neon tube.")]
    [Range(0f, 1f)] public float neonDensity = 0.2f;
    [Tooltip("Share of wall faces with a prop (boards and frames in the office; pipes and AC units in the alley).")]
    [Range(0f, 1f)] public float propDensity = 0.15f;

    [Header("Atmosphere")]
    public Color ambientColor = new(0.34f, 0.3f, 0.5f);
    public Color fogColor = new(0.02f, 0.02f, 0.05f);
    [Range(0f, 0.1f)] public float fogDensity = 0.025f;
    public Color moonColor = new(0.65f, 0.7f, 1f);
    [Range(0f, 2f)] public float moonIntensity = 0.7f;
    public Color flashlightColor = new(1f, 0.95f, 0.85f);
    public Weather weather = Weather.None;

    [Header("Colour grading")]
    public Color colorFilter = Color.white;
    [Range(-100f, 100f)] public float saturation;
    [Range(-100f, 100f)] public float contrast;
    [Range(0f, 4f)] public float bloom = 1.4f;
    [Range(0f, 1f)] public float vignette = 0.38f;

    [Header("Sound")]
    public AudioClip music;
    [Tooltip("Looping background sound (office hum, rain).")]
    public AudioClip ambience;
    [Range(0f, 1f)] public float ambienceVolume = 0.4f;

    [Header("The Watcher")]
    [Tooltip("The form the Watcher takes in this place.")]
    public GameObject watcherPrefab;
}
