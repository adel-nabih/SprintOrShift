using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// EDITOR-ONLY: turns a LevelTheme into things in the scene. Used by the level builder.
///   - Creates the two starting themes (Night Shift, Neon Rain) in Assets/Themes.
///   - Generates the tiling textures (office plaster/carpet/ceiling, brick, wet asphalt).
///   - Themed materials, fog/ambient/moon, a colour-grading volume per theme.
///   - Ceiling with fluorescent panels, wall props, neon tubes, weather particles.
/// </summary>
public static class ThemeBuilder
{
    const float Cell = SprintOrShiftLevelBuilder.Cell;
    const float WallHeight = SprintOrShiftLevelBuilder.WallHeight;
    const string ThemeDir = "Assets/Themes";
    const string TexDir = "Assets/Themes/Textures";
    const string MatDir = "Assets/Themes/Materials";

    // ================================================================ THEMES

    public static LevelTheme NightShift(bool rebuild, GameObject watcher) => Theme("NightShift", rebuild, t =>
    {
        // A "backrooms" office: the same yellowed wallpaper, damp carpet and buzzing
        // ceiling panels in every direction, no windows, nobody else. Corridors fade
        // into a yellow haze instead of darkness, so it never quite ends.
        t.displayName = "NIGHT SHIFT";
        t.tagline = "YOU'VE BEEN HERE BEFORE";
        t.style = LevelTheme.Style.Office;
        t.signStyle = LevelTheme.SignStyle.Paper;
        t.wallColor = new Color(0.86f, 0.78f, 0.5f);
        t.wallSmoothness = 0.1f;
        t.floorColor = new Color(0.66f, 0.58f, 0.38f);
        t.floorSmoothness = 0.02f;
        t.shiftWallColor = new Color(0.42f, 0.36f, 0.2f);
        t.shiftWallGlow = new Color(0.35f, 0.08f, 0.02f);
        t.hasCeiling = true;
        t.ceilingColor = new Color(0.82f, 0.78f, 0.6f);
        t.ceilingLightColor = new Color(1f, 0.95f, 0.78f);
        t.ceilingLightIntensity = 2.1f;
        t.ceilingLightEvery = 2;
        t.flickerChance = 0.3f;
        t.propDensity = 0.12f;
        t.neonDensity = 0f;
        t.ambientColor = new Color(0.46f, 0.41f, 0.25f);
        t.fogColor = new Color(0.45f, 0.4f, 0.22f);
        t.fogDensity = 0.045f;
        t.moonColor = new Color(1f, 0.9f, 0.7f);
        t.moonIntensity = 0f;
        t.flashlightColor = new Color(1f, 0.96f, 0.85f);
        t.rimColor = new Color(0.32f, 0.26f, 0.1f);
        t.weather = LevelTheme.Weather.Dust;
        t.colorFilter = new Color(1f, 0.95f, 0.8f);
        t.saturation = -12f;
        t.contrast = 6f;
        t.bloom = 0.7f;
        t.vignette = 0.38f;
        t.watcherPrefab = watcher;
    });

    /// <summary>
    /// Level 3: an abandoned indoor pool complex ("poolrooms"). White tiles on every
    /// surface, cold bright light, flooded halls you can wade through (slowly), and
    /// the echo of dripping water. Too clean, too quiet, too bright.
    /// </summary>
    public static LevelTheme DeepEnd(bool rebuild, GameObject watcher) => Theme("DeepEnd", rebuild, t =>
    {
        t.displayName = "DEEP END";
        t.tagline = "THE WATER IS ALWAYS WARM";
        t.style = LevelTheme.Style.Pool;
        t.signStyle = LevelTheme.SignStyle.Painted;
        t.wallColor = new Color(0.9f, 0.95f, 0.96f);
        t.wallSmoothness = 0.75f;
        t.floorColor = new Color(0.82f, 0.9f, 0.92f);
        t.floorSmoothness = 0.7f;
        t.shiftWallColor = new Color(0.55f, 0.62f, 0.66f);
        t.shiftWallGlow = new Color(0.02f, 0.25f, 0.35f);
        t.waterColor = new Color(0.3f, 0.78f, 0.88f, 0.55f);
        t.hasCeiling = true;
        t.ceilingColor = new Color(0.86f, 0.92f, 0.94f);
        t.ceilingLightColor = new Color(0.85f, 0.97f, 1f);
        t.ceilingLightIntensity = 2.4f;
        t.ceilingLightEvery = 3;
        t.flickerChance = 0.1f;
        t.propDensity = 0.22f;
        t.neonDensity = 0f;
        t.ambientColor = new Color(0.5f, 0.6f, 0.64f);
        t.fogColor = new Color(0.62f, 0.78f, 0.82f);
        t.fogDensity = 0.035f;
        t.moonColor = new Color(0.8f, 0.95f, 1f);
        t.moonIntensity = 0.15f;
        t.flashlightColor = new Color(0.9f, 0.98f, 1f);
        t.rimColor = new Color(0.05f, 0.45f, 0.6f);
        t.weather = LevelTheme.Weather.Dust;
        t.colorFilter = new Color(0.92f, 1f, 1f);
        t.saturation = -10f;
        t.contrast = 4f;
        t.bloom = 0.9f;
        t.vignette = 0.3f;
        t.watcherPrefab = watcher;
    });

    /// <summary>
    /// A grand old hotel that has been closed for a very long time. Endless corridors
    /// of red damask wallpaper and dark wood, numbered doors (some ajar), portraits,
    /// flickering wall lamps and a loud carpet that goes on forever.
    /// </summary>
    public static LevelTheme Hotel(bool rebuild, GameObject watcher) => Theme("Hotel", rebuild, t =>
    {
        t.displayName = "THE HOTEL";
        t.tagline = "CHECK-OUT IS NEVER";
        t.style = LevelTheme.Style.Hotel;
        t.signStyle = LevelTheme.SignStyle.Plaque;
        t.wallColor = new Color(1f, 0.95f, 0.95f);
        t.wallSmoothness = 0.15f;
        t.floorColor = Color.white;
        t.floorSmoothness = 0.05f;
        t.shiftWallColor = new Color(0.28f, 0.12f, 0.16f);
        t.shiftWallGlow = new Color(0.4f, 0.03f, 0.05f);
        t.hasCeiling = true;
        t.ceilingColor = new Color(0.3f, 0.22f, 0.18f);
        t.ceilingLightColor = new Color(1f, 0.72f, 0.42f);
        t.ceilingLightIntensity = 1.7f;
        t.ceilingLightEvery = 3;
        t.flickerChance = 0.5f;
        t.propDensity = 0.38f;
        t.neonDensity = 0f;
        t.ambientColor = new Color(0.2f, 0.11f, 0.08f);
        t.fogColor = new Color(0.07f, 0.03f, 0.02f);
        t.fogDensity = 0.06f;
        t.moonIntensity = 0f;
        t.flashlightColor = new Color(1f, 0.9f, 0.75f);
        t.rimColor = new Color(0.35f, 0.2f, 0.05f);
        t.weather = LevelTheme.Weather.Dust;
        t.colorFilter = new Color(1f, 0.88f, 0.76f);
        t.saturation = -6f;
        t.contrast = 14f;
        t.bloom = 0.9f;
        t.vignette = 0.48f;
        t.watcherPrefab = watcher;
    });

    /// <summary>
    /// Hell: cracked black rock split by glowing veins, no ceiling, a red sky full of
    /// rising embers, and lakes of lava you can't cross but can see across.
    /// </summary>
    public static LevelTheme Hell(bool rebuild, GameObject watcher) => Theme("Hell", rebuild, t =>
    {
        t.displayName = "HELL";
        t.tagline = "IT WAS ALWAYS GOING TO END HERE";
        t.style = LevelTheme.Style.Hell;
        t.signStyle = LevelTheme.SignStyle.Neon;
        t.wallColor = new Color(0.9f, 0.85f, 0.85f);
        t.wallSmoothness = 0.35f;
        t.floorColor = Color.white;
        t.floorSmoothness = 0.45f;
        t.shiftWallColor = new Color(0.18f, 0.07f, 0.05f);
        t.shiftWallGlow = new Color(0.7f, 0.12f, 0.02f);
        t.hasCeiling = false;
        t.propDensity = 0.35f;
        t.neonDensity = 0f;
        t.ambientColor = new Color(0.32f, 0.09f, 0.05f);
        t.fogColor = new Color(0.24f, 0.04f, 0.015f);
        t.fogDensity = 0.04f;
        t.moonColor = new Color(1f, 0.35f, 0.15f);
        t.moonIntensity = 0.55f;
        t.flashlightColor = new Color(1f, 0.85f, 0.7f);
        t.rimColor = new Color(1f, 0.3f, 0.04f);
        t.weather = LevelTheme.Weather.Embers;
        t.colorFilter = new Color(1f, 0.82f, 0.72f);
        t.saturation = 12f;
        t.contrast = 18f;
        t.bloom = 1.5f;
        t.vignette = 0.45f;
        t.watcherPrefab = watcher;
    });

    public static LevelTheme NeonRain(bool rebuild, GameObject watcher) => Theme("NeonRain", rebuild, t =>
    {
        t.displayName = "NEON RAIN";
        t.tagline = "IT ALWAYS RAINS HERE";
        t.style = LevelTheme.Style.Alley;
        t.wallColor = new Color(0.5f, 0.36f, 0.42f);
        t.wallSmoothness = 0.35f;
        t.floorColor = new Color(0.28f, 0.27f, 0.32f);
        t.floorSmoothness = 0.95f;
        t.shiftWallColor = new Color(0.3f, 0.08f, 0.34f);
        t.shiftWallGlow = new Color(0.35f, 0.02f, 0.3f);
        t.hasCeiling = false;
        t.neonColors = new[] { new Color(1f, 0.15f, 0.65f), new Color(0.15f, 0.9f, 1f), new Color(0.75f, 0.2f, 1f) };
        t.neonDensity = 0.22f;
        t.propDensity = 0.2f;
        t.flickerChance = 0.25f;
        t.ambientColor = new Color(0.2f, 0.14f, 0.3f);
        t.fogColor = new Color(0.06f, 0.02f, 0.08f);
        t.fogDensity = 0.034f;
        t.moonColor = new Color(0.6f, 0.55f, 1f);
        t.moonIntensity = 0.45f;
        t.flashlightColor = new Color(1f, 0.93f, 0.88f);
        t.rimColor = new Color(0.95f, 0.15f, 0.6f);
        t.weather = LevelTheme.Weather.Rain;
        t.colorFilter = new Color(1f, 0.93f, 1f);
        t.saturation = 15f;
        t.contrast = 18f;
        t.bloom = 1.9f;
        t.vignette = 0.4f;
        t.watcherPrefab = watcher;
    });

    /// <summary>Loads a theme asset by name (e.g. "NightShift").</summary>
    public static LevelTheme Load(string name) => AssetDatabase.LoadAssetAtPath<LevelTheme>($"{ThemeDir}/{name}.asset");

    /// <summary>Loads Assets/Themes/name.asset, (re)filling it with the defaults when missing or on rebuild.</summary>
    static LevelTheme Theme(string name, bool rebuild, System.Action<LevelTheme> fill)
    {
        EnsureFolder(ThemeDir);
        string path = $"{ThemeDir}/{name}.asset";
        var theme = AssetDatabase.LoadAssetAtPath<LevelTheme>(path);
        if (theme != null && !rebuild) return theme;

        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<LevelTheme>();
            AssetDatabase.CreateAsset(theme, path);
        }
        fill(theme);
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        return theme;
    }

    // ============================================================ ATMOSPHERE

    /// <summary>Fog, ambient light, moon and a colour-grading volume for the theme.</summary>
    public static void Atmosphere(LevelTheme t)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = t.ambientColor;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = t.fogColor;
        RenderSettings.fogDensity = t.fogDensity;
        // No sky here, so keep the default sky reflection from lighting up shiny floors.
        RenderSettings.reflectionIntensity = 0.25f;

        var moon = new GameObject("Moon Light").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.intensity = t.moonIntensity;
        moon.color = t.moonColor;
        moon.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

        var volume = new GameObject("Global Volume").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = VolumeProfileFor(t);
    }

    static VolumeProfile VolumeProfileFor(LevelTheme t)
    {
        string path = $"{ThemeDir}/{t.name}_Volume.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }

        var bloom = Get<Bloom>(profile);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(t.bloom);
        bloom.scatter.Override(0.72f);

        Get<Vignette>(profile).intensity.Override(t.vignette);
        Get<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);

        var grade = Get<ColorAdjustments>(profile);
        grade.colorFilter.Override(t.colorFilter);
        grade.saturation.Override(t.saturation);
        grade.contrast.Override(t.contrast);

        // Old-camcorder grain in the office: makes the flat yellow light feel like found footage.
        var grain = Get<FilmGrain>(profile);
        grain.active = t.style == LevelTheme.Style.Office || t.style == LevelTheme.Style.Hotel;
        grain.type.Override(FilmGrainLookup.Medium3);
        grain.intensity.Override(0.45f);
        grain.response.Override(0.6f);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    static T Get<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile.TryGet(out T existing)) return existing;
        var c = profile.Add<T>(true);
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }

    // ============================================================= MATERIALS

    public static Material WallMaterial(LevelTheme t)
    {
        bool office = t.style == LevelTheme.Style.Office;
        var tex = t.style switch
        {
            LevelTheme.Style.Office => Texture("BackroomsWallpaper", OfficeWallPixels),
            LevelTheme.Style.Pool => Texture("PoolTiles", PoolTilePixels),
            LevelTheme.Style.Hotel => Texture("HotelWallpaper", DamaskPixels),
            LevelTheme.Style.Hell => Texture("HellRock", HellRockPixels),
            _ => Texture("Brick", BrickPixels),
        };
        if (t.style == LevelTheme.Style.Hell)
            return GlowMapped(Lit($"{t.name}_Wall", t.wallColor, t.wallSmoothness, tex, new Vector2(Cell, WallHeight) / 2f),
                Texture("HellVeins", HellVeinPixels), new Color(1f, 0.32f, 0.05f) * 1.6f);
        if (t.style == LevelTheme.Style.Hotel)
            return Lit($"{t.name}_Wall", t.wallColor, t.wallSmoothness, tex, new Vector2(Cell, WallHeight) / 1.4f);
        // Each cube face is 4 m wide and 3.5 m tall; the brick texture covers 1 m.
        Vector2 tiling = office ? Vector2.one : new Vector2(Cell, WallHeight);
        return Lit($"{t.name}_Wall", t.wallColor, t.wallSmoothness, tex, tiling);
    }

    /// <summary>Shifting walls: the glow comes through a crack pattern (brightened by warning walls).</summary>
    public static Material ShiftWallMaterial(LevelTheme t)
    {
        var mat = Lit($"{t.name}_ShiftWall", t.shiftWallColor, 0.4f, null, Vector2.one, t.shiftWallGlow);
        mat.SetTexture("_EmissionMap", CrackTexture());
        return mat;
    }

    /// <summary>The glowing square on the floor where an open shifting wall can rise.</summary>
    public static Material FloorMarkMaterial(LevelTheme t) =>
        Lit($"{t.name}_FloorMark", Color.black, 0.5f, null, Vector2.one, t.shiftWallGlow);

    /// <summary>Glowing footprint particles in the theme's rim colour.</summary>
    public static Material FootprintMaterial(LevelTheme t)
    {
        EnsureFolder(MatDir);
        string path = $"{MatDir}/{t.name}_Footprint.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", FootprintTexture());
        mat.SetColor("_BaseColor", t.rimColor * 2.5f);
        mat.SetFloat("_Cull", 0f); // flat on the floor: draw both sides
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>A soft particle material bright enough to bloom (sparks, motes, bursts).</summary>
    public static Material GlowParticleMaterial()
    {
        EnsureFolder(MatDir);
        string path = $"{MatDir}/FX_Glow.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", Color.white * 3f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public const string ParticleMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";

    /// <summary>The floor is one big box, so its tiling depends on the maze size.</summary>
    public static Material FloorMaterial(LevelTheme t, Vector2 size)
    {
        if (t.style == LevelTheme.Style.Hotel)
            return Lit($"{t.name}_Floor_{size.x:0}x{size.y:0}", t.floorColor, t.floorSmoothness, Texture("HotelCarpet", CarpetPatternPixels), size / 2.2f);
        if (t.style == LevelTheme.Style.Hell)
            return GlowMapped(Lit($"{t.name}_Floor_{size.x:0}x{size.y:0}", t.floorColor, t.floorSmoothness, Texture("HellRock", HellRockPixels), size / 3f),
                Texture("HellVeins", HellVeinPixels), new Color(1f, 0.3f, 0.04f) * 1.0f);
        bool office = t.style == LevelTheme.Style.Office, pool = t.style == LevelTheme.Style.Pool;
        var tex = office ? Texture("DampCarpet", CarpetPixels)
            : pool ? Texture("PoolTiles", PoolTilePixels)
            : Texture("Asphalt", AsphaltPixels, alpha: true);
        float covers = office ? 2f : pool ? 1f : 4f; // metres one copy of the texture covers
        var mat = Lit($"{t.name}_Floor_{size.x:0}x{size.y:0}", t.floorColor, t.floorSmoothness, tex, size / covers);
        if (!office && !pool)
        {
            // Smoothness comes from the texture's alpha: puddles shine, dry asphalt doesn't.
            mat.SetFloat("_SmoothnessTextureChannel", 1f);
            mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        }
        return mat;
    }

    static Material Lit(string name, Color color, float smoothness, Texture2D tex, Vector2 tiling, Color? glow = null)
    {
        EnsureFolder(MatDir);
        string path = $"{MatDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetTexture("_BaseMap", tex);
        mat.SetTextureScale("_BaseMap", tiling);
        if (glow.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetColor("_EmissionColor", glow.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Adds a glowing emission map (lava veins) to a lit material.</summary>
    static Material GlowMapped(Material mat, Texture2D emissionMap, Color emission)
    {
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mat.SetTexture("_EmissionMap", emissionMap);
        mat.SetColor("_EmissionColor", emission);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>The glowing lava surface in a pit (Hell).</summary>
    public static Material LavaMaterial()
    {
        var tex = Texture("Lava", LavaPixels);
        return GlowMapped(Lit("Hell_Lava", Color.white, 0.6f, tex, new Vector2(1f, 1f)), tex, new Color(1f, 0.55f, 0.2f) * 3f);
    }

    static Material Glow(string name, Color color, float strength) =>
        Lit(name, color * 0.3f, 0.5f, null, Vector2.one, color * strength);

    // ============================================================== CEILING

    /// <summary>A tiled office ceiling with a fluorescent panel over every corridor cell.</summary>
    public static void Ceiling(LevelTheme t, string[] layout, Transform parent, int seed)
    {
        if (!t.hasCeiling) return;
        int rows = layout.Length, cols = layout[0].Length;
        var root = new GameObject("Ceiling").transform;
        root.SetParent(parent, false);

        bool pool = t.style == LevelTheme.Style.Pool, hotel = t.style == LevelTheme.Style.Hotel;
        var tex = pool ? Texture("PoolTiles", PoolTilePixels) : hotel ? Texture("DarkWood", WoodPixels) : Texture("StainedCeilingTiles", CeilingPixels);
        var size = new Vector2(cols * Cell, rows * Cell);
        var slab = Cube("CeilingSlab", root, new Vector3((cols - 1) * Cell / 2f, WallHeight + 0.1f, (rows - 1) * Cell / 2f),
            new Vector3(size.x, 0.2f, size.y), Lit($"{t.name}_Ceiling", t.ceilingColor, pool ? 0.6f : 0.1f, tex, size / (pool ? 1f : 2.4f)));
        slab.isStatic = true;

        var lit = Glow($"{t.name}_PanelOn", t.ceilingLightColor, 2.2f);
        var dead = Lit($"{t.name}_PanelOff", t.ceilingColor * 0.7f, 0.6f, null, Vector2.one);
        var rng = new System.Random(seed);
        int index = 0;

        for (int r = 0; r < rows; r++)
        for (int c = 0; c < cols; c++)
        {
            if (!Walkable(layout, r, c)) continue;
            bool hasLight = index++ % t.ceilingLightEvery == 0;
            Vector3 pos = CellPos(r, c, rows) + Vector3.up * (WallHeight - 0.03f);
            var panel = Cube("Panel", root, pos, hotel ? new Vector3(0.45f, 0.12f, 0.45f) : new Vector3(1.2f, 0.05f, 0.6f), hasLight ? lit : dead);
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            if (!hasLight) continue;

            var light = new GameObject("PanelLight").AddComponent<Light>();
            light.transform.SetParent(panel.transform, false);
            light.transform.localPosition = Vector3.down * 4f; // undo the panel's thin scale
            light.transform.position = pos + Vector3.down * 0.3f;
            light.type = LightType.Point;
            light.color = t.ceilingLightColor;
            light.intensity = t.ceilingLightIntensity;
            light.range = 6.5f;
            light.shadows = LightShadows.None;

            if (rng.NextDouble() < t.flickerChance)
                AddFlicker(panel, light, t.ceilingLightColor * 2.2f, 3f + (float)rng.NextDouble() * 4f);
        }
    }

    // ============================================================ WALL PROPS

    /// <summary>
    /// Decorates every wall face that looks onto a corridor: boards and frames in
    /// the office; neon tubes, drain pipes and AC units in the alley. Seeded, so a
    /// rebuild gives the same result.
    /// </summary>
    public static void WallProps(LevelTheme t, string[] layout, Transform parent, int seed)
    {
        int rows = layout.Length, cols = layout[0].Length;
        var root = new GameObject("WallProps").transform;
        root.SetParent(parent, false);
        var rng = new System.Random(seed);
        (int dr, int dc, Vector3 dir)[] sides =
        {
            (-1, 0, Vector3.forward), (0, 1, Vector3.right), (1, 0, Vector3.back), (0, -1, Vector3.left),
        };

        for (int r = 0; r < rows; r++)
        for (int c = 0; c < cols; c++)
        {
            if (layout[r][c] != '#') continue;
            foreach (var (dr, dc, dir) in sides)
            {
                int nr = r + dr, nc = c + dc;
                if (!Walkable(layout, nr, nc)) continue;
                if ("SF".IndexOf(layout[nr][nc]) >= 0) continue; // keep the start and portal clean

                // A spot on the face, slid a little sideways so props don't all line up.
                Vector3 across = Vector3.Cross(Vector3.up, dir);
                float slide = ((float)rng.NextDouble() - 0.5f) * 1.6f;
                Vector3 face = CellPos(r, c, rows) + dir * (Cell / 2f) + across * slide;
                Quaternion facing = Quaternion.LookRotation(dir);
                double roll = rng.NextDouble();

                // Glowing edge where the wall meets the floor (helps in the dark, too).
                var rim = Part("Rim", root, Vector3.zero, new Vector3(Cell, 0.05f, 0.03f), Glow($"{t.name}_Rim", t.rimColor, 2.2f));
                rim.transform.SetPositionAndRotation(CellPos(r, c, rows) + dir * (Cell / 2f + 0.015f) + Vector3.up * 0.06f, facing);
                rim.isStatic = true;

                if (t.style == LevelTheme.Style.Office) OfficeProp(t, root, face, facing, roll, rng);
                else if (t.style == LevelTheme.Style.Pool) PoolProp(t, root, face, facing, roll, rng, layout[nr][nc] == 'w');
                else if (t.style == LevelTheme.Style.Hotel) HotelProp(t, root, face, facing, roll, rng);
                else if (t.style == LevelTheme.Style.Hell) HellProp(t, root, face, facing, roll, rng);

                // Hotel: dark wood panelling up to waist height, with a rail on top.
                if (t.style == LevelTheme.Style.Hotel)
                {
                    var wood = Lit("Hotel_Panelling", new Color(0.5f, 0.38f, 0.32f), 0.35f, Texture("DarkWood", WoodPixels), new Vector2(2f, 0.5f));
                    var panel = Part("Wainscot", root, Vector3.zero, new Vector3(Cell, 1.05f, 0.05f), wood);
                    panel.transform.SetPositionAndRotation(CellPos(r, c, rows) + dir * (Cell / 2f + 0.025f) + Vector3.up * 0.525f, facing);
                    var rail = Part("Rail", root, Vector3.zero, new Vector3(Cell, 0.07f, 0.09f), Lit("Hotel_Rail", new Color(0.25f, 0.13f, 0.07f), 0.5f, null, Vector2.one));
                    rail.transform.SetPositionAndRotation(CellPos(r, c, rows) + dir * (Cell / 2f + 0.045f) + Vector3.up * 1.07f, facing);
                    panel.isStatic = rail.isStatic = true;
                }
                else AlleyProp(t, root, face, facing, roll, rng);

                // Pools: the classic dark tile stripe at waist height along every wall.
                if (t.style == LevelTheme.Style.Pool)
                {
                    var stripe = Part("TileStripe", root, Vector3.zero, new Vector3(Cell, 0.16f, 0.02f),
                        Lit("Pool_Stripe", new Color(0.08f, 0.3f, 0.42f), 0.8f, null, Vector2.one));
                    stripe.transform.SetPositionAndRotation(CellPos(r, c, rows) + dir * (Cell / 2f + 0.01f) + Vector3.up * 1.15f, facing);
                    stripe.isStatic = true;
                }
            }
        }
    }

    /// <summary>
    /// Loose physics props (Rigidbodies) the player can knock around: boxes and bins
    /// in the office, trash cans and boxes in the alley. Pushed to the side of a
    /// corridor so they never block it, and kept off cells where walls shift.
    /// </summary>
    public static void LooseProps(LevelTheme t, string[] layout, Transform parent, int seed)
    {
        int rows = layout.Length, cols = layout[0].Length;
        var root = new GameObject("LooseProps").transform;
        root.SetParent(parent, false);
        var rng = new System.Random(seed + 1);

        var cells = new System.Collections.Generic.List<Vector2Int>();
        for (int r = 0; r < rows; r++)
        for (int c = 0; c < cols; c++)
            if (layout[r][c] == '.') cells.Add(new Vector2Int(r, c));

        bool office = t.style == LevelTheme.Style.Office;
        if (t.style == LevelTheme.Style.Pool) { PoolLooseProps(layout, root, rng, cells); return; }
        if (t.style == LevelTheme.Style.Hotel || t.style == LevelTheme.Style.Hell) { ScatterProps(t, layout, root, rng, cells); return; }
        var cardboard = Lit("Prop_Cardboard", new Color(0.5f, 0.36f, 0.22f), 0.1f, null, Vector2.one);
        var bin = Lit(office ? "Prop_Bin" : "Prop_TrashCan", office ? new Color(0.25f, 0.3f, 0.32f) : new Color(0.2f, 0.24f, 0.22f), 0.55f, null, Vector2.one);
        int count = Mathf.Max(4, cells.Count / 8);

        for (int i = 0; i < count && cells.Count > 0; i++)
        {
            int pick = rng.Next(cells.Count);
            Vector2Int cell = cells[pick];
            cells.RemoveAt(pick);

            // Push towards a wall side, so the middle of the corridor stays clear.
            Vector3 pos = CellPos(cell.x, cell.y, rows);
            if (!Walkable(layout, cell.x, cell.y - 1)) pos.x -= 1.3f;
            else if (!Walkable(layout, cell.x, cell.y + 1)) pos.x += 1.3f;
            else if (!Walkable(layout, cell.x - 1, cell.y)) pos.z += 1.3f;
            else pos.z -= 1.3f;

            bool isBox = rng.NextDouble() < 0.55;
            GameObject prop;
            if (isBox)
            {
                float size = 0.45f + (float)rng.NextDouble() * 0.25f;
                prop = Cube("Box", root, pos + Vector3.up * size / 2f, Vector3.one * size, cardboard);
                prop.AddComponent<Rigidbody>().mass = 3f;
            }
            else
            {
                prop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                prop.name = office ? "WasteBin" : "TrashCan";
                prop.transform.SetParent(root, false);
                Vector3 scale = office ? new Vector3(0.4f, 0.25f, 0.4f) : new Vector3(0.6f, 0.45f, 0.6f);
                prop.transform.position = pos + Vector3.up * scale.y;
                prop.transform.localScale = scale;
                prop.GetComponent<MeshRenderer>().sharedMaterial = bin;
                prop.AddComponent<Rigidbody>().mass = office ? 2f : 6f;
            }
            prop.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * prop.transform.rotation;
            prop.GetComponent<Rigidbody>().interpolation = RigidbodyInterpolation.Interpolate;
            prop.AddComponent<PropImpactSound>();
        }
    }

    static void OfficeProp(LevelTheme t, Transform root, Vector3 face, Quaternion facing, double roll, System.Random rng)
    {
        if (roll >= t.propDensity) return;
        var prop = new GameObject("OfficeProp").transform;
        prop.SetParent(root, false);
        prop.SetPositionAndRotation(face, facing);

        // Backrooms: almost nothing on the walls. What's there makes it worse.
        var frame = Lit("Office_Frame", new Color(0.2f, 0.17f, 0.1f), 0.3f, null, Vector2.one);
        if (roll < t.propDensity * 0.35f)
        {
            // An empty frame, slightly crooked, over a paler patch where something used to hang.
            Part("Ghost", prop, new Vector3(0.05f, 1.72f, 0.012f), new Vector3(0.62f, 0.82f, 0.01f),
                Lit("Office_PalePatch", new Color(0.95f, 0.88f, 0.6f), 0.1f, null, Vector2.one));
            var f = Part("Frame", prop, new Vector3(0f, 1.75f, 0.03f), new Vector3(0.7f, 0.9f, 0.04f), frame);
            f.transform.localRotation = Quaternion.Euler(0f, 0f, Jitter(rng, 6f));
            Part("Picture", prop, new Vector3(0f, 1.75f, 0.055f), new Vector3(0.58f, 0.78f, 0.01f),
                Lit("Office_Picture", new Color(0.04f, 0.035f, 0.02f), 0.9f, null, Vector2.one));
        }
        else if (roll < t.propDensity * 0.7f)
        {
            // A wall outlet and a light switch at the wrong height.
            var plastic = Lit("Office_Plastic", new Color(0.8f, 0.75f, 0.58f), 0.3f, null, Vector2.one);
            Part("Switch", prop, new Vector3(0f, 2.55f, 0.02f), new Vector3(0.09f, 0.14f, 0.02f), plastic);
            Part("Outlet", prop, new Vector3(0.4f, 0.3f, 0.02f), new Vector3(0.08f, 0.12f, 0.02f), plastic);
        }
        else
        {
            // An office chair, facing the wall.
            var dark = Lit("Office_ChairFabric", new Color(0.12f, 0.1f, 0.08f), 0.2f, null, Vector2.one);
            var metal = Lit("Office_ChairMetal", new Color(0.3f, 0.3f, 0.3f), 0.6f, null, Vector2.one);
            Part("Seat", prop, new Vector3(0f, 0.5f, 0.6f), new Vector3(0.5f, 0.08f, 0.48f), dark);
            Part("Back", prop, new Vector3(0f, 0.85f, 0.83f), new Vector3(0.46f, 0.55f, 0.06f), dark);
            Part("Post", prop, new Vector3(0f, 0.28f, 0.6f), new Vector3(0.05f, 0.42f, 0.05f), metal);
            Part("Base", prop, new Vector3(0f, 0.06f, 0.6f), new Vector3(0.5f, 0.04f, 0.5f), metal);
        }
    }

    /// <summary>Pool walls: ladders down into the flooded cells, drain grates, a lifebuoy hook, a wall clock.</summary>
    static void PoolProp(LevelTheme t, Transform root, Vector3 face, Quaternion facing, double roll, System.Random rng, bool facesWater)
    {
        var prop = new GameObject("PoolProp").transform;
        prop.SetParent(root, false);
        prop.SetPositionAndRotation(face, facing);
        var steel = Lit("Pool_Steel", new Color(0.75f, 0.78f, 0.8f), 0.9f, null, Vector2.one);

        if (facesWater && roll < 0.45)
        {
            // Ladder: two rails curving over the edge, three rungs.
            foreach (float side in new[] { -0.28f, 0.28f })
            {
                Part("Rail", prop, new Vector3(side, 0.75f, 0.12f), new Vector3(0.05f, 1.5f, 0.05f), steel);
                Part("RailTop", prop, new Vector3(side, 1.5f, 0.06f), new Vector3(0.05f, 0.05f, 0.14f), steel);
            }
            for (int i = 0; i < 3; i++)
                Part("Rung", prop, new Vector3(0f, 0.3f + i * 0.4f, 0.12f), new Vector3(0.56f, 0.04f, 0.06f), steel);
            return;
        }
        if (roll >= t.propDensity) return;

        if (roll < t.propDensity * 0.4f)
        {
            // Floor drain grate where the wall meets the floor.
            Part("Drain", prop, new Vector3(0f, 0.012f, 0.3f), new Vector3(0.45f, 0.02f, 0.45f),
                Lit("Pool_Drain", new Color(0.12f, 0.14f, 0.15f), 0.6f, null, Vector2.one));
        }
        else if (roll < t.propDensity * 0.75f)
        {
            // An empty lifebuoy hook: the ring is gone.
            Part("Hook", prop, new Vector3(0f, 1.9f, 0.05f), new Vector3(0.06f, 0.06f, 0.1f), steel);
            Part("Board", prop, new Vector3(0f, 1.75f, 0.015f), new Vector3(0.7f, 0.7f, 0.02f),
                Lit("Pool_Board", new Color(0.75f, 0.15f, 0.12f), 0.4f, null, Vector2.one));
        }
        else
        {
            // A wall clock. Stopped.
            var face2 = Part("Clock", prop, new Vector3(0f, 2.6f, 0.03f), new Vector3(0.45f, 0.45f, 0.04f),
                Lit("Pool_ClockFace", new Color(0.95f, 0.95f, 0.92f), 0.5f, null, Vector2.one));
            var hand = Lit("Pool_ClockHand", new Color(0.05f, 0.05f, 0.05f), 0.3f, null, Vector2.one);
            Part("Hand", prop, new Vector3(0f, 2.65f, 0.055f), new Vector3(0.02f, 0.16f, 0.01f), hand);
            Part("Hand", prop, new Vector3(0.05f, 2.6f, 0.055f), new Vector3(0.12f, 0.02f, 0.01f), hand);
            face2.isStatic = true;
        }
    }

    /// <summary>Pool loose props: foam kickboards and a few buckets, all light enough to kick.</summary>
    static void PoolLooseProps(string[] layout, Transform root, System.Random rng, System.Collections.Generic.List<Vector2Int> cells)
    {
        int rows = layout.Length;
        var foamBlue = Lit("Pool_FoamBlue", new Color(0.15f, 0.45f, 0.85f), 0.3f, null, Vector2.one);
        var foamYellow = Lit("Pool_FoamYellow", new Color(0.95f, 0.8f, 0.2f), 0.3f, null, Vector2.one);
        var bucket = Lit("Pool_Bucket", new Color(0.85f, 0.85f, 0.85f), 0.4f, null, Vector2.one);
        int count = Mathf.Max(5, cells.Count / 7);
        for (int i = 0; i < count && cells.Count > 0; i++)
        {
            int pick = rng.Next(cells.Count);
            Vector2Int cell = cells[pick];
            cells.RemoveAt(pick);
            Vector3 pos = CellPos(cell.x, cell.y, rows) + new Vector3(Jitter(rng, 1.3f), 0f, Jitter(rng, 1.3f));
            GameObject prop;
            if (rng.NextDouble() < 0.7)
            {
                prop = Cube("Kickboard", root, pos + Vector3.up * 0.05f, new Vector3(0.45f, 0.05f, 0.7f), rng.NextDouble() < 0.5 ? foamBlue : foamYellow);
                prop.AddComponent<Rigidbody>().mass = 0.4f;
            }
            else
            {
                prop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                prop.name = "Bucket";
                prop.transform.SetParent(root, false);
                prop.transform.position = pos + Vector3.up * 0.18f;
                prop.transform.localScale = new Vector3(0.3f, 0.18f, 0.3f);
                prop.GetComponent<MeshRenderer>().sharedMaterial = bucket;
                prop.AddComponent<Rigidbody>().mass = 1.5f;
            }
            prop.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * prop.transform.rotation;
            prop.GetComponent<Rigidbody>().interpolation = RigidbodyInterpolation.Interpolate;
            prop.AddComponent<PropImpactSound>();
        }
    }

    /// <summary>The see-through water surface over a flooded cell (Pool style).</summary>
    public static Material WaterMaterial(LevelTheme t)
    {
        var mat = Lit($"{t.name}_Water", t.waterColor, 0.95f, Texture("WaterRipples", WaterPixels, alpha: true), new Vector2(2f, 2f));
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mat.SetColor("_EmissionColor", new Color(t.waterColor.r, t.waterColor.g, t.waterColor.b) * 0.25f);
        mat.SetTexture("_EmissionMap", Texture("WaterRipples", WaterPixels, alpha: true));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Hotel walls: numbered doors (some ajar onto nothing), wall lamps, and portraits.</summary>
    static void HotelProp(LevelTheme t, Transform root, Vector3 face, Quaternion facing, double roll, System.Random rng)
    {
        if (roll >= t.propDensity) return;
        var prop = new GameObject("HotelProp").transform;
        prop.SetParent(root, false);
        prop.SetPositionAndRotation(face, facing);
        var wood = Lit("Hotel_Door", new Color(0.55f, 0.42f, 0.35f), 0.4f, Texture("DarkWood", WoodPixels), new Vector2(1f, 2f));
        var brass = Lit("Hotel_Brass", new Color(0.75f, 0.55f, 0.2f), 0.8f, null, Vector2.one);

        if (roll < t.propDensity * 0.42f)
        {
            // A room door with a brass number plate and knob. One in three stands ajar onto pure black.
            Part("Frame", prop, new Vector3(0f, 2.36f, 0.05f), new Vector3(1.3f, 0.12f, 0.1f), wood);
            foreach (float side in new[] { -0.6f, 0.6f })
                Part("Frame", prop, new Vector3(side, 1.15f, 0.05f), new Vector3(0.1f, 2.3f, 0.1f), wood);
            bool ajar = rng.NextDouble() < 0.35;
            Transform door = prop;
            if (ajar)
            {
                Part("Dark", prop, new Vector3(0f, 1.15f, 0.005f), new Vector3(1.1f, 2.3f, 0.01f),
                    Lit("Hotel_Void", Color.black, 0f, null, Vector2.one));
                door = new GameObject("Hinge").transform;
                door.SetParent(prop, false);
                door.localPosition = new Vector3(-0.55f, 0f, 0.04f);
                door.localRotation = Quaternion.Euler(0f, -32f, 0f);
            }
            Vector3 o = ajar ? new Vector3(0.55f, 0f, 0f) : new Vector3(0f, 0f, 0.04f);
            Part("Door", door, o + new Vector3(0f, 1.15f, 0f), new Vector3(1.08f, 2.28f, 0.07f), wood);
            Part("Plate", door, o + new Vector3(0f, 1.8f, 0.045f), new Vector3(0.2f, 0.11f, 0.01f), brass);
            var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(knob.GetComponent<Collider>());
            knob.transform.SetParent(door, false);
            knob.transform.localPosition = o + new Vector3(0.4f, 1.05f, 0.07f);
            knob.transform.localScale = Vector3.one * 0.08f;
            knob.GetComponent<Renderer>().sharedMaterial = brass;
            if (rng.NextDouble() < 0.3)
                Part("DoNotDisturb", door, o + new Vector3(0.4f, 0.88f, 0.06f), new Vector3(0.11f, 0.22f, 0.005f),
                    Lit("Hotel_DND", new Color(0.6f, 0.06f, 0.05f), 0.2f, null, Vector2.one));
        }
        else if (roll < t.propDensity * 0.72f)
        {
            // Wall lamp: brass arm and a warm glowing shade. Many of them stutter.
            Part("Backplate", prop, new Vector3(0f, 2.05f, 0.02f), new Vector3(0.12f, 0.24f, 0.04f), brass);
            Part("Arm", prop, new Vector3(0f, 2.1f, 0.1f), new Vector3(0.03f, 0.03f, 0.16f), brass);
            var shade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(shade.GetComponent<Collider>());
            shade.name = "Shade";
            shade.transform.SetParent(prop, false);
            shade.transform.localPosition = new Vector3(0f, 2.2f, 0.2f);
            shade.transform.localScale = new Vector3(0.24f, 0.2f, 0.24f);
            var warm = new Color(1f, 0.6f, 0.3f);
            shade.GetComponent<Renderer>().sharedMaterial = Glow("Hotel_Shade", warm, 1.8f);
            var light = new GameObject("LampLight").AddComponent<Light>();
            light.transform.SetParent(prop, false);
            light.transform.localPosition = new Vector3(0f, 2.15f, 0.45f);
            light.type = LightType.Point;
            light.color = warm;
            light.intensity = 1.1f;
            light.range = 4.5f;
            light.shadows = LightShadows.None;
            if (rng.NextDouble() < 0.45) AddFlicker(shade, light, warm * 1.8f, 2f + (float)rng.NextDouble() * 3f);
        }
        else
        {
            // A portrait in a gilt frame. The face is a pale smear; on some, there is no face at all.
            var gilt = Lit("Hotel_Gilt", new Color(0.6f, 0.45f, 0.15f), 0.7f, null, Vector2.one);
            Part("Frame", prop, new Vector3(0f, 1.85f, 0.03f), new Vector3(0.8f, 1.0f, 0.05f), gilt);
            Part("Canvas", prop, new Vector3(0f, 1.85f, 0.06f), new Vector3(0.64f, 0.84f, 0.01f),
                Lit("Hotel_Canvas", new Color(0.08f, 0.05f, 0.04f), 0.1f, null, Vector2.one));
            if (rng.NextDouble() < 0.7)
            {
                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(head.GetComponent<Collider>());
                head.transform.SetParent(prop, false);
                head.transform.localPosition = new Vector3(0f, 1.95f, 0.07f);
                head.transform.localScale = new Vector3(0.2f, 0.28f, 0.015f);
                head.GetComponent<Renderer>().sharedMaterial = Lit("Hotel_PortraitFace", new Color(0.55f, 0.5f, 0.42f), 0.1f, null, Vector2.one);
                var black = Lit("Hotel_Void", Color.black, 0f, null, Vector2.one);
                foreach (float side in new[] { -0.045f, 0.045f })
                    Part("Eye", prop, new Vector3(side, 2.0f, 0.08f), new Vector3(0.035f, 0.025f, 0.005f), black);
                Part("Mouth", prop, new Vector3(0f, 1.87f, 0.08f), new Vector3(0.05f, 0.05f, 0.005f), black);
                Part("Shoulders", prop, new Vector3(0f, 1.6f, 0.065f), new Vector3(0.5f, 0.3f, 0.01f),
                    Lit("Hotel_PortraitCoat", new Color(0.03f, 0.03f, 0.04f), 0.1f, null, Vector2.one));
            }
        }
    }

    /// <summary>Hell walls: hanging chains, piles of skulls, clusters of candles, iron spikes.</summary>
    static void HellProp(LevelTheme t, Transform root, Vector3 face, Quaternion facing, double roll, System.Random rng)
    {
        if (roll >= t.propDensity) return;
        var prop = new GameObject("HellProp").transform;
        prop.SetParent(root, false);
        prop.SetPositionAndRotation(face, facing);
        var iron = Lit("Hell_Iron", new Color(0.09f, 0.07f, 0.06f), 0.55f, null, Vector2.one);
        var bone = Lit("Hell_Bone", new Color(0.62f, 0.55f, 0.44f), 0.2f, null, Vector2.one);
        var black = Lit("Hell_Void", Color.black, 0f, null, Vector2.one);

        if (roll < t.propDensity * 0.3f)
        {
            // Chains hanging from the top of the wall, each ending in a hook.
            int chains = 2 + rng.Next(2);
            for (int k = 0; k < chains; k++)
            {
                float x = (k - (chains - 1) / 2f) * 0.5f, length = 1.2f + (float)rng.NextDouble() * 1.4f;
                int links = Mathf.RoundToInt(length / 0.1f);
                for (int i = 0; i < links; i++)
                {
                    var link = Part("Link", prop, new Vector3(x, WallHeight - 0.05f - i * 0.1f, 0.1f), new Vector3(0.05f, 0.12f, 0.018f), iron);
                    link.transform.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 0f);
                }
                var hook = Part("Hook", prop, new Vector3(x, WallHeight - links * 0.1f - 0.08f, 0.13f), new Vector3(0.03f, 0.18f, 0.03f), iron);
                hook.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            }
        }
        else if (roll < t.propDensity * 0.55f)
        {
            // A heap of skulls against the wall.
            int skulls = 3 + rng.Next(4);
            for (int i = 0; i < skulls; i++)
            {
                Vector3 at = new(Jitter(rng, 0.5f), 0.11f + (i > 3 ? 0.18f : 0f), 0.2f + (float)rng.NextDouble() * 0.2f);
                Skull(prop, at, Quaternion.Euler(Jitter(rng, 20f), Jitter(rng, 50f), Jitter(rng, 20f)), bone, black, collider: false);
            }
        }
        else if (roll < t.propDensity * 0.8f)
        {
            // Candles of different heights, with one warm light between them.
            var wax = Lit("Hell_Wax", new Color(0.55f, 0.45f, 0.35f), 0.3f, null, Vector2.one);
            var flame = Glow("Hell_Flame", new Color(1f, 0.55f, 0.15f), 4f);
            int candles = 3 + rng.Next(3);
            for (int i = 0; i < candles; i++)
            {
                float h = 0.12f + (float)rng.NextDouble() * 0.35f;
                Vector3 at = new(Jitter(rng, 0.45f), 0f, 0.12f + (float)rng.NextDouble() * 0.2f);
                var candle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(candle.GetComponent<Collider>());
                candle.transform.SetParent(prop, false);
                candle.transform.localPosition = at + Vector3.up * h / 2f;
                candle.transform.localScale = new Vector3(0.07f, h / 2f, 0.07f);
                candle.GetComponent<Renderer>().sharedMaterial = wax;
                var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(f.GetComponent<Collider>());
                f.transform.SetParent(prop, false);
                f.transform.localPosition = at + Vector3.up * (h + 0.04f);
                f.transform.localScale = new Vector3(0.03f, 0.07f, 0.03f);
                f.GetComponent<Renderer>().sharedMaterial = flame;
            }
            var light = new GameObject("CandleLight").AddComponent<Light>();
            light.transform.SetParent(prop, false);
            light.transform.localPosition = new Vector3(0f, 0.6f, 0.4f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.5f, 0.15f);
            light.intensity = 1.3f;
            light.range = 3.5f;
            light.shadows = LightShadows.None;
        }
        else
        {
            // Iron spikes driven through the wall at odd angles.
            for (int i = 0; i < 3; i++)
            {
                var spike = Part("Spike", prop, new Vector3(Jitter(rng, 0.7f), 0.9f + (float)rng.NextDouble() * 1.6f, 0.3f),
                    new Vector3(0.05f, 0.05f, 0.65f), iron);
                spike.transform.localRotation = Quaternion.Euler(Jitter(rng, 15f), Jitter(rng, 20f), 45f);
            }
        }
    }

    /// <summary>A skull: cranium, two black sockets, a nose hole and a jaw.</summary>
    static GameObject Skull(Transform parent, Vector3 localPos, Quaternion rot, Material bone, Material black, bool collider)
    {
        var skull = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        skull.name = "Skull";
        if (!collider) Object.DestroyImmediate(skull.GetComponent<Collider>());
        skull.transform.SetParent(parent, false);
        skull.transform.localPosition = localPos;
        skull.transform.localRotation = rot;
        skull.transform.localScale = new Vector3(0.2f, 0.22f, 0.24f);
        skull.GetComponent<Renderer>().sharedMaterial = bone;
        // Children are in the skull's scaled space (1 = the skull's size).
        foreach (float side in new[] { -0.22f, 0.22f })
            ChildPart(skull.transform, new Vector3(side, 0.05f, 0.42f), new Vector3(0.3f, 0.28f, 0.2f), black);
        ChildPart(skull.transform, new Vector3(0f, -0.18f, 0.46f), new Vector3(0.1f, 0.14f, 0.1f), black);
        ChildPart(skull.transform, new Vector3(0f, -0.42f, 0.22f), new Vector3(0.6f, 0.22f, 0.6f), bone);
        return skull;
    }

    static void ChildPart(Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    /// <summary>Loose kickable props: suitcases and silver cloches in the hotel; skulls and bones in Hell.</summary>
    static void ScatterProps(LevelTheme t, string[] layout, Transform root, System.Random rng, System.Collections.Generic.List<Vector2Int> cells)
    {
        int rows = layout.Length;
        bool hell = t.style == LevelTheme.Style.Hell;
        var bone = Lit("Hell_Bone", new Color(0.62f, 0.55f, 0.44f), 0.2f, null, Vector2.one);
        var black = Lit("Hell_Void", Color.black, 0f, null, Vector2.one);
        var leather = Lit("Hotel_Suitcase", new Color(0.32f, 0.17f, 0.09f), 0.35f, null, Vector2.one);
        var silver = Lit("Hotel_Silver", new Color(0.75f, 0.75f, 0.75f), 0.9f, null, Vector2.one);
        int count = Mathf.Max(6, cells.Count / (hell ? 4 : 7));
        for (int i = 0; i < count && cells.Count > 0; i++)
        {
            int pick = rng.Next(cells.Count);
            Vector2Int cell = cells[pick];
            cells.RemoveAt(pick);
            Vector3 pos = CellPos(cell.x, cell.y, rows) + new Vector3(Jitter(rng, 1.4f), 0f, Jitter(rng, 1.4f));
            var rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            GameObject prop;
            if (hell)
            {
                if (rng.NextDouble() < 0.6)
                {
                    prop = Skull(root, pos + Vector3.up * 0.12f, rot, bone, black, collider: true);
                    prop.AddComponent<Rigidbody>().mass = 0.8f;
                }
                else
                {
                    prop = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    prop.name = "Bone";
                    prop.transform.SetParent(root, false);
                    prop.transform.SetPositionAndRotation(pos + Vector3.up * 0.05f, rot * Quaternion.Euler(90f, 0f, 0f));
                    prop.transform.localScale = new Vector3(0.07f, 0.28f, 0.07f);
                    prop.GetComponent<Renderer>().sharedMaterial = bone;
                    prop.AddComponent<Rigidbody>().mass = 0.4f;
                }
            }
            else if (rng.NextDouble() < 0.65)
            {
                prop = Cube("Suitcase", root, pos + Vector3.up * 0.2f, new Vector3(0.62f, 0.4f, 0.22f), leather);
                prop.transform.rotation = rot;
                Part("Handle", prop.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.3f, 0.15f, 0.25f), leather);
                prop.AddComponent<Rigidbody>().mass = 5f;
            }
            else
            {
                prop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                prop.name = "Cloche";
                prop.transform.SetParent(root, false);
                prop.transform.SetPositionAndRotation(pos + Vector3.up * 0.12f, rot);
                prop.transform.localScale = new Vector3(0.42f, 0.24f, 0.42f);
                prop.GetComponent<Renderer>().sharedMaterial = silver;
                prop.AddComponent<Rigidbody>().mass = 1f;
            }
            prop.GetComponent<Rigidbody>().interpolation = RigidbodyInterpolation.Interpolate;
            prop.AddComponent<PropImpactSound>();
        }
    }

    static void AlleyProp(LevelTheme t, Transform root, Vector3 face, Quaternion facing, double roll, System.Random rng)
    {
        var prop = new GameObject("AlleyProp").transform;
        prop.SetParent(root, false);
        prop.SetPositionAndRotation(face, facing);

        if (roll < t.neonDensity && t.neonColors.Length > 0)
        {
            Color color = t.neonColors[rng.Next(t.neonColors.Length)];
            int index = System.Array.IndexOf(t.neonColors, color);
            bool vertical = rng.NextDouble() < 0.3;
            var tube = Part("NeonTube", prop, vertical ? new Vector3(0f, 2.1f, 0.08f) : new Vector3(0f, 2.95f, 0.08f),
                vertical ? new Vector3(0.07f, 1.5f, 0.07f) : new Vector3(2.4f, 0.07f, 0.07f),
                Glow($"{t.name}_Neon{index}", color, 4f));

            var light = new GameObject("NeonLight").AddComponent<Light>();
            light.transform.SetParent(prop, false);
            light.transform.localPosition = new Vector3(0f, vertical ? 2.1f : 2.8f, 0.6f);
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 2.5f;
            light.range = 5.5f;
            light.shadows = LightShadows.None;

            if (rng.NextDouble() < t.flickerChance)
                AddFlicker(tube, light, color * 4f, 4f + (float)rng.NextDouble() * 5f);
            return;
        }

        roll -= t.neonDensity;
        if (roll < 0 || roll >= t.propDensity) { Object.DestroyImmediate(prop.gameObject); return; }

        var metal = Lit("Alley_Metal", new Color(0.16f, 0.16f, 0.18f), 0.75f, null, Vector2.one);
        if (roll < t.propDensity * 0.6f)
        {
            // Drain pipe running from the roof to the ground.
            var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = "DrainPipe";
            Object.DestroyImmediate(pipe.GetComponent<Collider>());
            pipe.transform.SetParent(prop, false);
            pipe.transform.localPosition = new Vector3(0f, WallHeight / 2f, 0.12f);
            pipe.transform.localScale = new Vector3(0.14f, WallHeight / 2f, 0.14f);
            pipe.GetComponent<MeshRenderer>().sharedMaterial = metal;
        }
        else
        {
            // Air-conditioning unit with a dark grille.
            Part("ACUnit", prop, new Vector3(0f, 2.3f, 0.25f), new Vector3(0.9f, 0.6f, 0.5f), metal);
            Part("Grille", prop, new Vector3(0.12f, 2.3f, 0.51f), new Vector3(0.5f, 0.45f, 0.02f),
                Lit("Alley_Grille", new Color(0.03f, 0.03f, 0.04f), 0.2f, null, Vector2.one));
        }
    }

    static void AddFlicker(GameObject glowObject, Light light, Color emission, float gap)
    {
        var flicker = glowObject.AddComponent<LightFlicker>();
        flicker.target = light;
        flicker.glow = glowObject.GetComponent<Renderer>();
        flicker.emission = emission;
        flicker.averageGap = gap;
    }

    // ============================================================== WEATHER

    /// <summary>Dust or rain that follows 'follow' around (world-space particles).</summary>
    public static void Weather(LevelTheme t, Transform follow)
    {
        if (t.weather == LevelTheme.Weather.None) return;

        var go = new GameObject(t.weather.ToString());
        go.transform.SetParent(follow, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        var emission = ps.emission;
        var shape = ps.shape;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.prewarm = true;
        shape.shapeType = ParticleSystemShapeType.Box;

        if (t.weather == LevelTheme.Weather.Embers)
        {
            // Glowing embers drifting up out of the ground and swirling away into the red sky.
            renderer.sharedMaterial = GlowParticleMaterial();
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.08f, 1f), new Color(1f, 0.75f, 0.25f, 1f));
            main.maxParticles = 1200;
            emission.rateOverTime = 180f;
            shape.position = new Vector3(0f, 0.2f, 0f);
            shape.scale = new Vector3(20f, 0.5f, 20f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.4f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.4f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.3f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            return;
        }
        if (t.weather == LevelTheme.Weather.Dust)
        {
            // Slow motes hanging in the air.
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.045f);
            main.startColor = new Color(0.85f, 1f, 0.95f, 0.45f);
            main.maxParticles = 500;
            emission.rateOverTime = 60f;
            shape.position = new Vector3(0f, 0.4f, 0f);
            shape.scale = new Vector3(14f, 3f, 14f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.25f;
        }
        else
        {
            // Rain: thin streaks falling from above the walls down to the floor.
            main.startLifetime = 0.62f;
            main.startSpeed = 0f;
            main.startSize = 0.014f;
            main.startColor = new Color(0.6f, 0.65f, 0.8f, 0.22f);
            main.maxParticles = 4000;
            emission.rateOverTime = 2200f;
            shape.position = new Vector3(0f, 9.5f, 0f);
            shape.scale = new Vector3(26f, 0.1f, 26f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-16f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1f;
        }
    }

    // ============================================================= TEXTURES
    // Small procedural textures (256 px), written once to Assets/Themes/Textures.

    delegate Color PixelFn(int x, int y, System.Random rng);

    static Texture2D Texture(string name, PixelFn pixel, bool alpha = false)
    {
        EnsureFolder(TexDir);
        string path = $"{TexDir}/{name}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var rng = new System.Random(name.GetHashCode());
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            tex.SetPixel(x, y, pixel(x, y, rng));
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 4;
        importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Color Grey(float v, float a = 1f) => new(v, v, v, a);
    static float Jitter(System.Random rng, float amount) => ((float)rng.NextDouble() - 0.5f) * 2f * amount;

    // Hash so a "tile" or "brick" gets one random tone (same every rebuild).
    static float Hash(int a, int b) => (Mathf.Abs((a * 73856093) ^ (b * 19349663)) % 1000) / 1000f;

    /// <summary>
    /// Backrooms wallpaper: faint vertical stripes with a small repeating diamond,
    /// grimy near the floor, a few tea-coloured damp streaks running down from the top.
    /// Greyscale; the material tints it yellow.
    /// </summary>
    static Color OfficeWallPixels(int x, int y, System.Random rng)
    {
        if (y < 8) return Grey(0.42f + Jitter(rng, 0.03f));            // scuffed skirting
        float v = 0.92f + Jitter(rng, 0.025f);
        if (x % 32 < 2) v -= 0.07f;                                   // stripe
        int dx = Mathf.Abs(x % 32 - 16), dy = Mathf.Abs(y % 32 - 16);
        if (dx + dy == 5) v -= 0.06f;                                 // diamond outline
        v -= Mathf.Clamp01(1f - (y - 8) / 40f) * 0.12f;               // grime at the bottom
        float streak = TilingNoise(x, 0, 16, 5);                       // damp runs down from the ceiling
        if (streak > 0.72f) v -= (streak - 0.72f) * 1.6f * Mathf.Clamp01((y - 120) / 136f);
        v -= Mathf.Max(0f, TilingNoise(x, y, 6, 9) - 0.6f) * 0.5f;     // large blotchy stains
        return Grey(Mathf.Clamp01(v));
    }

    /// <summary>Deep red damask wallpaper: a repeating flower-and-diamond motif, a bit faded and stained.</summary>
    static Color DamaskPixels(int x, int y, System.Random rng)
    {
        int tile = 64;
        int row = y / tile;
        float u = ((x + (row % 2) * tile / 2) % tile) - tile / 2f, v = (y % tile) - tile / 2f;
        float r = Mathf.Sqrt(u * u + v * v) / (tile / 2f), a = Mathf.Atan2(v, u);
        float petal = 0.55f * (0.7f + 0.3f * Mathf.Cos(a * 4f)) * (0.85f + 0.15f * Mathf.Cos(a * 8f));
        float diamond = (Mathf.Abs(u) + Mathf.Abs(v)) / (tile / 2f);
        var baseC = new Color(0.32f, 0.04f, 0.06f);
        var motif = new Color(0.5f, 0.12f, 0.11f);
        var gold = new Color(0.45f, 0.28f, 0.1f);
        Color c = r < petal ? motif : baseC;
        if (r < 0.12f) c = gold;
        if (Mathf.Abs(diamond - 0.95f) < 0.035f) c = Color.Lerp(c, gold, 0.6f);
        float stain = TilingNoise(x, y, 4, 31);
        return c * (0.8f + stain * 0.3f) * (0.96f + Jitter(rng, 0.04f));
    }

    /// <summary>A loud old hotel carpet: nested diamonds in burgundy, orange and brown.</summary>
    static Color CarpetPatternPixels(int x, int y, System.Random rng)
    {
        float u = Mathf.Abs((x % 64) - 32f), v = Mathf.Abs((y % 64) - 32f);
        float d = u + v;
        var burgundy = new Color(0.36f, 0.05f, 0.05f);
        var orange = new Color(0.68f, 0.3f, 0.07f);
        var brown = new Color(0.18f, 0.07f, 0.04f);
        var gold = new Color(0.7f, 0.5f, 0.15f);
        Color c = burgundy;
        if (d < 7f) c = orange;
        else if (d > 13f && d < 17f) c = gold;
        else if (d > 24f && d < 30f) c = brown;
        else if (d > 56f) c = orange;
        if (Mathf.Abs(u - v) < 1.2f && d > 34f && d < 54f) c = brown;
        float wear = TilingNoise(x, y, 4, 32);
        return c * (0.75f + wear * 0.35f) * (0.92f + Jitter(rng, 0.08f));
    }

    /// <summary>Dark wood grain (panelling, doors, the hotel ceiling).</summary>
    static Color WoodPixels(int x, int y, System.Random rng)
    {
        float grain = Mathf.Sin(x * 0.35f + TilingNoise(x, y, 4, 33) * 14f) * 0.5f + 0.5f;
        float v = 0.28f + grain * 0.08f + Jitter(rng, 0.02f);
        if (x % 64 < 2) v *= 0.5f; // plank seams
        return new Color(v * 1.1f, v * 0.62f, v * 0.38f);
    }

    /// <summary>Hell's black rock: rough basalt, darker in the cracks.</summary>
    static Color HellRockPixels(int x, int y, System.Random rng)
    {
        float n = TilingNoise(x, y, 8, 41) * 0.6f + TilingNoise(x, y, 16, 42) * 0.4f;
        float crack = HellVein(x, y);
        float v = 0.09f + n * 0.13f + Jitter(rng, 0.02f);
        v *= 1f - crack * 0.7f;
        return new Color(v * 1.15f, v * 0.9f, v * 0.85f);
    }

    /// <summary>The glowing lines in Hell's rock (used as the emission map).</summary>
    static Color HellVeinPixels(int x, int y, System.Random rng)
    {
        // Thin cracks, and only where they run through hot patches of rock.
        float c = Mathf.Pow(HellVein(x, y), 4f);
        float hotRock = Mathf.SmoothStep(0f, 1f, (TilingNoise(x, y, 3, 45) - 0.35f) * 2.5f);
        float hot = c * hotRock;
        return new Color(hot, hot * 0.45f, hot * 0.12f);
    }

    static float HellVein(int x, int y)
    {
        float a = TilingNoise(x, y, 6, 43), b = TilingNoise(x + 91, y + 17, 6, 44);
        return Mathf.Clamp01(1f - Mathf.Abs(a - b) * 16f);
    }

    /// <summary>Lava: blinding orange-yellow under drifting plates of dark crust.</summary>
    static Color LavaPixels(int x, int y, System.Random rng)
    {
        float n = TilingNoise(x, y, 4, 51) * 0.65f + TilingNoise(x, y, 12, 52) * 0.35f;
        float ridge = Mathf.Clamp01(1f - Mathf.Abs(TilingNoise(x, y, 8, 53) - TilingNoise(x + 40, y + 9, 8, 54)) * 6f);
        Color lava = Color.Lerp(new Color(1f, 0.35f, 0.04f), new Color(1f, 0.85f, 0.35f), ridge);
        Color crust = new(0.12f, 0.03f, 0.01f);
        float crustAmount = Mathf.SmoothStep(0f, 1f, (n - 0.5f) * 5f);
        return Color.Lerp(lava, crust, crustAmount);
    }

    /// <summary>Small square pool tiles (8 per metre) with grey grout; the odd tile a shade off.</summary>
    static Color PoolTilePixels(int x, int y, System.Random rng)
    {
        if (x % 32 < 2 || y % 32 < 2) return Grey(0.62f + Jitter(rng, 0.03f));
        float v = 0.96f - Hash(x / 32, y / 32) * 0.06f + Jitter(rng, 0.012f);
        return Grey(v);
    }

    /// <summary>Caustic-like ripple pattern for the water (bright lines in alpha too).</summary>
    static Color WaterPixels(int x, int y, System.Random rng)
    {
        float a = TilingNoise(x, y, 8, 21), b = TilingNoise(x + 37, y + 11, 8, 22);
        float ridge = 1f - Mathf.Abs(a - b) * 4f; // bright where the two noise fields cross
        ridge = Mathf.Clamp01(ridge);
        float v = 0.75f + ridge * 0.25f;
        return new Color(v, v, v, 0.55f + ridge * 0.35f);
    }

    /// <summary>Damp carpet: fine pile noise and big darker wet patches.</summary>
    static Color CarpetPixels(int x, int y, System.Random rng)
    {
        float v = 0.86f + Jitter(rng, 0.09f);
        v -= Mathf.Max(0f, TilingNoise(x, y, 4, 3) - 0.55f) * 0.5f;    // wet patches
        v -= Mathf.Max(0f, TilingNoise(x, y, 12, 4) - 0.7f) * 0.25f;   // smaller stains
        return Grey(Mathf.Clamp01(v));
    }

    /// <summary>Suspended ceiling tiles with grid lines and the odd water-stained tile.</summary>
    static Color CeilingPixels(int x, int y, System.Random rng)
    {
        if (x % 64 < 2 || y % 64 < 2) return Grey(0.6f);
        float v = 0.93f + Jitter(rng, 0.04f);
        if (Hash(x / 64, y / 64) > 0.75f)
        {
            float cx = x % 64 - 32, cy = y % 64 - 32;
            float ring = Mathf.Sqrt(cx * cx + cy * cy) / 30f;
            if (ring < 1f) v -= (1f - ring) * 0.35f;                  // brown water ring
        }
        return Grey(v);
    }

    /// <summary>Bricks (8 rows per metre), alternate rows offset, dark mortar.</summary>
    static Color BrickPixels(int x, int y, System.Random rng)
    {
        int row = y / 32;
        int shifted = x + (row % 2) * 32;
        int brick = shifted / 64;
        if (y % 32 < 3 || shifted % 64 < 3) return Grey(0.3f + Jitter(rng, 0.03f));
        float tone = 0.65f + Hash(brick, row) * 0.35f;
        return Grey(tone + Jitter(rng, 0.06f));
    }

    /// <summary>Grainy asphalt; alpha = smoothness, with shiny dark puddles of irregular shape.</summary>
    static Color AsphaltPixels(int x, int y, System.Random rng)
    {
        // Two octaves of tiling value noise; puddles where it is high.
        float n = TilingNoise(x, y, 6, 11) * 0.65f + TilingNoise(x, y, 16, 23) * 0.35f;
        float puddle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.68f, n));
        float grain = 0.55f + Jitter(rng, 0.12f);
        float v = Mathf.Lerp(grain, 0.3f, puddle);
        return Grey(v, Mathf.Lerp(0.3f, 0.9f, puddle));
    }

    /// <summary>Smooth random value (0..1) that wraps around the 256 px texture edges.</summary>
    static float TilingNoise(int x, int y, int cells, int seed)
    {
        float fx = x / 256f * cells, fy = y / 256f * cells;
        int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
        float tx = Mathf.SmoothStep(0f, 1f, fx - x0), ty = Mathf.SmoothStep(0f, 1f, fy - y0);
        float V(int cx, int cy) => Hash(((cx % cells) + cells) % cells + seed * 101, ((cy % cells) + cells) % cells + seed);
        return Mathf.Lerp(Mathf.Lerp(V(x0, y0), V(x0 + 1, y0), tx), Mathf.Lerp(V(x0, y0 + 1), V(x0 + 1, y0 + 1), tx), ty);
    }

    /// <summary>A left-to-right fade (opaque to clear) used behind the menu title.</summary>
    public static Sprite FadeSprite()
    {
        EnsureFolder(TexDir);
        const string path = TexDir + "/MenuFade.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
        {
            var tex = new Texture2D(256, 4, TextureFormat.RGBA32, false);
            for (int x = 0; x < 256; x++)
            {
                float a = 0.8f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(90f, 255f, x));
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Glowing cracks (white on dark) used as the shifting walls' emission map.</summary>
    static Texture2D CrackTexture()
    {
        const string name = "Cracks";
        string path = $"{TexDir}/{name}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        const int size = 256;
        var v = new float[size, size];
        var rng = new System.Random(7);
        void Walk(float x, float y, float angle, int length, int depth)
        {
            for (int i = 0; i < length; i++)
            {
                angle += ((float)rng.NextDouble() - 0.5f) * 0.6f;
                x += Mathf.Cos(angle); y += Mathf.Sin(angle);
                for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    int px = ((int)x + dx + size) % size, py = ((int)y + dy + size) % size;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    v[px, py] = Mathf.Max(v[px, py], d < 1f ? 1f : Mathf.Clamp01(0.55f - d * 0.18f));
                }
                if (depth < 2 && rng.NextDouble() < 0.025)
                    Walk(x, y, angle + (rng.NextDouble() < 0.5 ? 0.9f : -0.9f), length / 2, depth + 1);
            }
        }
        for (int i = 0; i < 6; i++)
            Walk(rng.Next(size), rng.Next(size), (float)rng.NextDouble() * Mathf.PI * 2f, 140, 0);

        return SaveTexture(path, size, size, (x, y) => Grey(Mathf.Max(0.12f, v[x, y])), false);
    }

    /// <summary>A shoe print (sole + heel), white with alpha, toe pointing up.</summary>
    static Texture2D FootprintTexture()
    {
        string path = $"{TexDir}/Footprint.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        float Blob(float x, float y, float cx, float cy, float rx, float ry)
        {
            float d = Mathf.Sqrt(Mathf.Pow((x - cx) / rx, 2f) + Mathf.Pow((y - cy) / ry, 2f));
            return Mathf.Clamp01((1f - d) * 6f);
        }
        return SaveTexture(path, 128, 128, (x, y) =>
        {
            // Sole in the upper part, heel below; the print fills the middle half of the square.
            float a = Mathf.Max(Blob(x, y, 64, 78, 19, 34), Blob(x, y, 64, 26, 15, 17));
            return new Color(1f, 1f, 1f, a);
        }, true);
    }

    static Texture2D SaveTexture(string path, int w, int h, System.Func<int, int, Color> pixel, bool alpha)
    {
        EnsureFolder(TexDir);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            tex.SetPixel(x, y, pixel(x, y));
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = alpha ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.alphaIsTransparency = alpha;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>The extra post-processing blended in while the player stands still.</summary>
    public static VolumeProfile StressProfile()
    {
        const string path = ThemeDir + "/Stress_Volume.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }
        var grade = Get<ColorAdjustments>(profile);
        grade.saturation.Override(-90f);
        grade.contrast.Override(20f);
        grade.postExposure.Override(-0.35f);

        var vignette = Get<Vignette>(profile);
        vignette.color.Override(new Color(0.12f, 0f, 0.01f));
        vignette.intensity.Override(0.55f);
        vignette.smoothness.Override(0.4f);

        var blur = Get<DepthOfField>(profile);
        blur.mode.Override(DepthOfFieldMode.Gaussian);
        blur.gaussianStart.Override(0.5f);
        blur.gaussianEnd.Override(5f);
        blur.gaussianMaxRadius.Override(1.5f);

        Get<ChromaticAberration>(profile).intensity.Override(0.7f);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    // ============================================================== HELPERS

    static bool Walkable(string[] layout, int r, int c) =>
        r >= 0 && c >= 0 && r < layout.Length && c < layout[0].Length && layout[r][c] != '#' && layout[r][c] != 'l' && !char.IsDigit(layout[r][c]);

    static Vector3 CellPos(int r, int c, int rows) => new(c * Cell, 0f, (rows - 1 - r) * Cell);

    static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>Collider-free cube positioned in its parent's space.</summary>
    static GameObject Part(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
