using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// EDITOR-ONLY helper: builds the prefabs, the Main Menu and every level.
/// Menu: Sprint or Shift > Build All Scenes        (uses the existing prefabs)
///       Sprint or Shift > Rebuild Prefabs + Scenes (overwrites the prefabs first)
///
/// The levels are made of PREFAB instances (Assets/Prefabs), so editing a prefab
/// (e.g. the Wall or the Sign) updates every level at once. Prefabs are only
/// created when missing, so hand edits to them are kept by "Build All Scenes".
///
/// Layout legend (row 0 = north / far end of the maze):
///   #  wall            .  floor
///   S  start point     F  finish portal
///   > < ^ v  one-way gate (DynamicMazeWall, CloseBehindPlayer) - arrow = travel direction
///   T  Toggle wall that starts CLOSED     t  Toggle wall that starts OPEN
///   1-9  wall with a glowing sign (text + facing set in the sign list)
/// </summary>
public static class SprintOrShiftLevelBuilder
{
    public const float Cell = 4f;          // metres per grid square
    public const float WallHeight = 3.5f;
    const string PrefabDir = "Assets/Prefabs";

    // ------------------------------------------------------------- LEVEL DATA

    static readonly string[] Level1Layout =
    {
        "#####3#####",
        "#F....#####",
        "#####^#####",
        "#.....6####",
        "#.#######2#",
        "5.......<.#",
        "#1#######.#",
        "#.........4",
        "#.#########",
        "#S#########",
        "###########",
    };

    static readonly Dictionary<char, (string text, char facing, Color color)> Level1Signs = new()
    {
        // Printed notices taped to the walls (the office uses paper signs).
        { '1', ("STAFF MUST KEEP\nMOVING AT ALL TIMES", 'S', Neon.Yellow) },
        { '4', ("YOU ARE BEING\nWATCHED", 'W', Neon.Red) },
        { '2', ("IT ONLY MOVES WHEN\nYOU LOOK AWAY", 'S', Neon.Red) },
        { '5', ("IF YOU HEAR\nFOOTSTEPS, TURN AROUND", 'E', Neon.Red) },
        { '6', ("DO NOT LET IT\nGET CLOSE", 'W', Neon.Yellow) },
        { '3', ("EXIT", 'S', Neon.Green) },
    };

    static readonly string[] Level2Layout =
    {
        "#######4#########",
        "#...###F#...<...#",
        "#.#.###^#.#####.#",
        "#.#.###.#.#.....#",
        "#.#####.#.#.#.#.#",
        "#.....#.<.t.#.#.#",
        "#####.###5#.###.#",
        "#####.....t.....#",
        "#####.#####.#.###",
        "#####.....3^#...#",
        "#####.2####.#####",
        "#S..>.......1####",
        "#################",
    };

    static readonly Dictionary<char, (string text, char facing, Color color)> Level2Signs = new()
    {
        { '1', ("IT'S RIGHT\nBEHIND YOU", 'W', Neon.Red) },
        { '2', ("KEEP MOVING", 'S', Neon.Cyan) },
        { '3', ("DEAD END", 'W', Neon.Red) },
        { '4', ("EXIT", 'S', Neon.Cyan) },
        { '5', ("TRUST NOTHING", 'N', Neon.Yellow) },
    };

    // Level 3, Deep End: an abandoned pool complex. Snaking locker corridors at the
    // bottom, a pillared pool hall in the middle with a flooded pool across it, and a
    // flooded channel up to the exit. 'w' = water: walkable, but you wade at half
    // speed (and so does the Watcher). The quick way to the exit runs past a shifting
    // wall; if it shuts behind you, the only way left is through the water.
    static readonly string[] Level3Layout =
    {
        "#5#################",
        "#F..#.....#.......#",
        "#w4t#.###.#.#####.#",
        "#ww.#...#...#...#.#",
        "#ww.###.#####.#.#.#",
        "3ww...........#...#",
        "#.#.#.#wwwww#.#.#.#",
        "#.....wwwwwww..T..#",
        "#.#.#.#wwwww#.#.#.#",
        "2...........t.....6",
        "#1############.####",
        "#.....#.....#.....#",
        "#.###.#.###.#.###.#",
        "#S..#...#.....#...#",
        "###################",
    };

    // Painted straight onto the tiles, like real pool signage.
    static readonly Dictionary<char, (string text, char facing, Color color)> Level3Signs = new()
    {
        { '1', ("NO RUNNING", 'S', Neon.Red) },
        { '2', ("DEEP END", 'E', Neon.Cyan) },
        { '3', ("NO DIVING", 'E', Neon.Red) },
        { '4', ("1.8 M", 'S', Neon.Cyan) },
        { '5', ("EXIT", 'S', Neon.Green) },
        { '6', ("IT'S BEHIND YOU", 'W', Neon.Red) },
    };

    // The Hotel: long, straight corridors that double back on themselves, lined with
    // rooms that go nowhere. The long sight lines mean you can see it coming from the
    // far end of a hallway, if you turn round. Shifting walls at the back of two rooms
    // open shortcuts between floors.
    static readonly string[] HotelLayout =
    {
        "######1##############",
        "#S..................3",
        "###.###.###.###.###.#",
        "###.###.###.###.###.#",
        "###2#######t#######.#",
        "4.........<.........#",
        "#.###.###.###.###.###",
        "#.###.###.###.###.###",
        "#.#######T###########",
        "#...........>......F6",
        "##########5##########",
    };

    static readonly Dictionary<char, (string text, char facing, Color color)> HotelSigns = new()
    {
        { '1', ("GUESTS ARE ASKED\nTO KEEP MOVING", 'S', Neon.Yellow) },
        { '3', ("IT IS ALWAYS CLOSER\nTHAN IT SOUNDS", 'W', Neon.Yellow) },
        { '2', ("DO NOT DISTURB", 'N', Neon.Yellow) },
        { '4', ("LOOK BEHIND YOU", 'E', Neon.Yellow) },
        { '5', ("NO VACANCY", 'N', Neon.Yellow) },
        { '6', ("EXIT", 'W', Neon.Green) },
    };

    // Hell: three blocks of black rock around lava lakes ('l'). You can't cross lava,
    // but you can see across it, so this is the one place you can watch it coming
    // from far away. The long way runs right round the lakes; the short way is a
    // narrow bridge over the lava, behind a shifting wall.
    static readonly string[] HellLayout =
    {
        "#######1#############",
        "#.....#.......#.....#",
        "#.ll..#.lllll.#.lll.#",
        "#.ll....lllll...lll.#",
        "#.ll..#.lllll.#.lll.#",
        "#.....#.......#.....#",
        "###.#5####T######.###",
        "#.....llll.llll.....#",
        "#.###.llll.llll.###.#",
        "2.#...llll.llll...#.3",
        "#.#.#####.v.#####.#.#",
        "#.........F.....#.S.#",
        "##########4##########",
    };

    static readonly Dictionary<char, (string text, char facing, Color color)> HellSigns = new()
    {
        { '3', ("DON'T STOP", 'W', Neon.Red) },
        { '1', ("WATCH IT\nACROSS THE FIRE", 'S', Neon.Red) },
        { '5', ("TURN AROUND", 'N', Neon.Red) },
        { '2', ("IT NEVER\nSTOPS", 'E', Neon.Red) },
        { '4', ("EXIT", 'N', Neon.Green) },
    };

    // Main menu backdrop: a straight corridor the camera glides down (pattern repeats every 4 rows).
    static readonly string[] MenuLayout =
    {
        "#.#", "1.#", "#.#", "#.2", "#.#", "1.#", "#.#", "#.2",
        "#.#", "1.#", "#.#", "#.2", "#.#", "1.#", "#.#", "#.2", "#.#",
    };

    static readonly Dictionary<char, (string text, char facing, Color color)> MenuSigns = new()
    {
        { '1', ("DON'T STOP", 'E', Neon.Yellow) },
        { '2', ("YOU'RE BEING WATCHED", 'W', Neon.Red) },
    };

    static class Neon
    {
        public static readonly Color Yellow = new(1f, 0.85f, 0.15f);
        public static readonly Color Red = new(1f, 0.15f, 0.3f);
        public static readonly Color Cyan = new(0.2f, 0.95f, 1f);
        public static readonly Color Green = new(0.25f, 1f, 0.4f);
    }

    /// <summary>The prefab assets every scene is built from.</summary>
    class Prefabs
    {
        public GameObject wall, gate, toggle, sign, start, portal, player, gameUI, mannequin, creature, coatFigure, ghost, shiftDust, teleportBurst;
    }

    // ----------------------------------------------------------------- ENTRY

    [MenuItem("Sprint or Shift/Build All Scenes")]
    public static void BuildAll() => Build(rebuildPrefabs: false);

    [MenuItem("Sprint or Shift/Rebuild Prefabs + Scenes")]
    public static void RebuildAll() => Build(rebuildPrefabs: true);

    static void Build(bool rebuildPrefabs)
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Scenes");
        EnsureFolder(PrefabDir);
        EnsureFolder("Assets/Resources");
        EnsureRulesAsset();

        // Prefabs are assembled in a throwaway scene.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        AudioSetup.BuildAudioManager(); // mixer + AudioManager prefab (the prefabs below use the mixer)
        var p = BuildPrefabs(rebuildPrefabs);

        // Themes: one look per level. Swap the theme passed to a level to restyle it.
        // (Passed by asset name: opening a new scene can unload the in-memory copies.)
        ThemeBuilder.NightShift(rebuildPrefabs, p.creature);
        ThemeBuilder.NeonRain(rebuildPrefabs, p.coatFigure);
        ThemeBuilder.DeepEnd(rebuildPrefabs, p.creature);
        ThemeBuilder.Hotel(rebuildPrefabs, p.creature);
        ThemeBuilder.Hell(rebuildPrefabs, p.creature);
        AudioSetup.AssignThemeSound(ThemeBuilder.Load("Hotel"), AudioSetup.HotelMusic, "hotel_loop", 0.7f);
        AudioSetup.AssignThemeSound(ThemeBuilder.Load("Hell"), AudioSetup.HellMusic, "hell_loop", 0.7f);
        AudioSetup.AssignThemeSound(ThemeBuilder.Load("DeepEnd"), AudioSetup.DeepEndMusic, "pool_loop", 0.6f);
        AudioSetup.AssignThemeSound(ThemeBuilder.Load("NightShift"), AudioSetup.NightShiftMusic, "hum_loop", 0.45f);
        AudioSetup.AssignThemeSound(ThemeBuilder.Load("NeonRain"), AudioSetup.NeonRainMusic, "rain_loop", 0.55f);
        const string nightShift = "NightShift", neonRain = "NeonRain", deepEnd = "DeepEnd", hotel = "Hotel", hell = "Hell";

        var menu = BuildMainMenu(p, hotel);
        // The run: the office, the hotel, then hell.
        var level1 = BuildLevel("Level1", Level1Layout, Level1Signs, p, nightShift,
            "LEVEL 1", "Hotel", toggleCooldown: 2f);
        var hotelScene = BuildLevel("Hotel", HotelLayout, HotelSigns, p, hotel,
            "LEVEL 2", "Hell", toggleCooldown: 1.2f);
        var hellScene = BuildLevel("Hell", HellLayout, HellSigns, p, hell,
            "LEVEL 3", "", toggleCooldown: 1.2f);
        // Neon Rain and Deep End are kept (and still built) but left out of the run.
        var level2 = BuildLevel("Level2", Level2Layout, Level2Signs, p, neonRain,
            "LEVEL 2", "Level3", toggleCooldown: 0.6f);
        var level3 = BuildLevel("Level3", Level3Layout, Level3Signs, p, deepEnd,
            "LEVEL 3", "", toggleCooldown: 1f);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(menu, true),
            new EditorBuildSettingsScene(level1, true),
            new EditorBuildSettingsScene(hotelScene, true),
            new EditorBuildSettingsScene(hellScene, true),
            new EditorBuildSettingsScene(level2, false),
            new EditorBuildSettingsScene(level3, false),
        };

        EditorSceneManager.OpenScene(menu);
        Debug.Log("[Sprint or Shift] Built MainMenu, Level1, Hotel, Hell (plus the unused Level2/Level3) and set the build scene list.");
    }

    static void EnsureRulesAsset()
    {
        const string path = "Assets/Resources/GameRules.asset";
        if (AssetDatabase.LoadAssetAtPath<GameRules>(path) != null) return;
        AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameRules>(), path);
    }

    // ================================================================ PREFABS

    static Prefabs BuildPrefabs(bool rebuild)
    {
        var p = new Prefabs();
        p.wall = MakePrefab("Wall", rebuild, () =>
        {
            var go = CreateCube("Wall", null, Vector3.zero, new Vector3(Cell, WallHeight, Cell), Mat("Wall", new Color(0.26f, 0.22f, 0.52f)));
            go.isStatic = true;
            return go;
        });
        p.gate = MakePrefab("OneWayGate", rebuild, () => DynamicWall("OneWayGate", DynamicMazeWall.ShiftMode.CloseBehindPlayer));
        p.toggle = MakePrefab("ToggleWall", rebuild, () => DynamicWall("ToggleWall", DynamicMazeWall.ShiftMode.Toggle));
        p.sign = MakePrefab("Sign", rebuild, SignPrefab);
        p.start = MakePrefab("StartPoint", rebuild, () => StartPrefab(p.sign));
        p.portal = MakePrefab("FinishPortal", rebuild, PortalPrefab);
        p.player = MakePrefab("Player", rebuild, PlayerPrefab);
        p.gameUI = MakePrefab("GameUI", rebuild, GameUIPrefab);
        p.mannequin = MakePrefab("Watcher_Mannequin", rebuild, MannequinPrefab);
        p.creature = MakePrefab("Watcher_Creature", rebuild, CreaturePrefab);
        p.coatFigure = MakePrefab("Watcher_CoatFigure", rebuild, CoatFigurePrefab);
        p.ghost = MakePrefab("Ghost", rebuild, GhostPrefab);
        p.shiftDust = MakePrefab("FX_ShiftDust", rebuild, ShiftDustPrefab);
        p.teleportBurst = MakePrefab("FX_TeleportBurst", rebuild, TeleportBurstPrefab);
        return p;
    }

    /// <summary>Loads Assets/Prefabs/name.prefab, creating it from build() if missing (or rebuild).</summary>
    static GameObject MakePrefab(string name, bool rebuild, System.Func<GameObject> build)
    {
        string path = $"{PrefabDir}/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && !rebuild) return existing;

        var go = build();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    /// <summary>A purple shifting wall, centred on its cell (pivot at floor level).</summary>
    /// <summary>
    /// A shifting wall: the root holds the collider and the Animator; the visible cube
    /// ("Mesh") slides up out of / down into the floor; "FloorMark" glows on the floor
    /// while the wall is open.
    /// </summary>
    static GameObject DynamicWall(string name, DynamicMazeWall.ShiftMode mode)
    {
        var root = new GameObject(name);
        root.transform.localScale = new Vector3(Cell, WallHeight, Cell);
        root.AddComponent<BoxCollider>();

        var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mesh.name = "Mesh";
        Object.DestroyImmediate(mesh.GetComponent<Collider>());
        mesh.transform.SetParent(root.transform, false);
        mesh.GetComponent<MeshRenderer>().sharedMaterial =
            Mat("DynamicWall", new Color(0.3f, 0.12f, 0.32f), new Color(0.25f, 0.02f, 0.15f));

        var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mark.name = "FloorMark";
        Object.DestroyImmediate(mark.GetComponent<Collider>());
        mark.transform.SetParent(root.transform, false);
        mark.transform.localPosition = new Vector3(0f, -0.5f + 0.004f, 0f);
        mark.transform.localScale = new Vector3(0.92f, 0.004f, 0.92f);
        mark.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        root.AddComponent<Animator>().runtimeAnimatorController = ShiftWallController();
        var wall = root.AddComponent<DynamicMazeWall>();
        wall.mode = mode;
        wall.wallRenderer = mesh.GetComponent<Renderer>();
        wall.floorMark = mark.GetComponent<Renderer>();
        return root;
    }

    /// <summary>
    /// Animator Controller for shifting walls: bool "Closed" switches between
    /// "Closed" (the cube slams up out of the floor) and "Open" (it sinks away).
    /// </summary>
    static RuntimeAnimatorController ShiftWallController()
    {
        EnsureFolder("Assets/Animations");
        const string path = "Assets/Animations/ShiftWall.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null) return existing;

        const float sunk = -1.02f; // in the wall's own units: just below the floor
        var rise = WallClip("WallRise", new Keyframe(0f, sunk), new Keyframe(0.12f, 0.03f), new Keyframe(0.18f, 0f));
        var sink = WallClip("WallSink", new Keyframe(0f, 0f), new Keyframe(0.08f, 0.02f), new Keyframe(0.55f, sunk));

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Closed", AnimatorControllerParameterType.Bool);
        var machine = controller.layers[0].stateMachine;
        var closed = machine.AddState("Closed");
        closed.motion = rise;
        var open = machine.AddState("Open");
        open.motion = sink;
        machine.defaultState = closed;

        var toOpen = closed.AddTransition(open);
        toOpen.hasExitTime = false; toOpen.duration = 0f;
        toOpen.AddCondition(AnimatorConditionMode.IfNot, 0f, "Closed");
        var toClosed = open.AddTransition(closed);
        toClosed.hasExitTime = false; toClosed.duration = 0f;
        toClosed.AddCondition(AnimatorConditionMode.If, 0f, "Closed");

        AssetDatabase.SaveAssets();
        return controller;
    }

    static AnimationClip WallClip(string name, params Keyframe[] keys)
    {
        var clip = new AnimationClip { name = name };
        AnimationUtility.SetEditorCurve(clip,
            EditorCurveBinding.FloatCurve("Mesh", typeof(Transform), "m_LocalPosition.y"), new AnimationCurve(keys));
        AssetDatabase.CreateAsset(clip, $"Assets/Animations/{name}.anim");
        return clip;
    }

    /// <summary>A puff of dust at the foot of a wall as it rises or sinks.</summary>
    static GameObject ShiftDustPrefab()
    {
        var go = new GameObject("FX_ShiftDust");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.duration = 0.3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
        main.startColor = new Color(0.55f, 0.45f, 0.6f, 0.35f);
        main.gravityModifier = -0.05f;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.rotation = new Vector3(-90f, 0f, 0f); // emit upwards
        shape.scale = new Vector3(Cell, Cell, 0.1f);
        FadeOut(ps);
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ThemeBuilder.ParticleMaterialPath);
        return go;
    }

    /// <summary>Sparks where the player reappears after being sent back.</summary>
    static GameObject TeleportBurstPrefab()
    {
        var go = new GameObject("FX_TeleportBurst");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new Color(0.3f, 1f, 0.95f, 1f);
        main.gravityModifier = 0.4f;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.4f;
        FadeOut(ps);
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = ThemeBuilder.GlowParticleMaterial();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.04f;
        return go;
    }

    /// <summary>Particles fade to nothing over their lifetime.</summary>
    static void FadeOut(ParticleSystem ps)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    /// <summary>A glowing neon frame + dark plate + TextMeshPro text. Faces its -Z side.</summary>
    static GameObject SignPrefab()
    {
        var sign = new GameObject("Sign");
        var neon = sign.AddComponent<NeonSign>();

        var frame = CreateCube("Frame", sign.transform, Vector3.zero, Vector3.one, Mat("Neon", Color.white * 0.5f, Color.white * 3f));
        frame.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        frame.transform.localScale = new Vector3(3.5f, 1.25f, 0.04f);
        Object.DestroyImmediate(frame.GetComponent<Collider>());

        var plate = CreateCube("Plate", sign.transform, Vector3.zero, Vector3.one, Mat("SignPlate", new Color(0.01f, 0.01f, 0.02f)));
        plate.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        plate.transform.localScale = new Vector3(3.2f, 0.9f, 0.04f);
        Object.DestroyImmediate(plate.GetComponent<Collider>());

        var tmp = new GameObject("Text").AddComponent<TextMeshPro>();
        tmp.transform.SetParent(sign.transform, false);
        tmp.transform.localPosition = new Vector3(0f, 0f, -0.08f);
        tmp.rectTransform.sizeDelta = new Vector2(3f, 0.8f);
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 1f;
        tmp.fontSizeMax = 7f;

        neon.frame = frame.GetComponent<Renderer>();
        neon.plate = plate.GetComponent<Renderer>();
        neon.label = tmp;
        neon.Apply();
        return sign;
    }

    /// <summary>Spawn point: glowing pad + "START" sign on the wall behind. Faces +Z (the way to run).</summary>
    static GameObject StartPrefab(GameObject signPrefab)
    {
        var start = new GameObject("StartPoint");
        CreateCube("StartPad", start.transform, Vector3.up * 0.02f, new Vector3(Cell * 0.8f, 0.05f, Cell * 0.8f),
            Mat("StartPad", Neon.Green * 0.4f, Neon.Green * 2.5f));

        var sign = (GameObject)PrefabUtility.InstantiatePrefab(signPrefab, start.transform);
        // Readable side (-Z) faces back down the corridor, like the wall signs.
        sign.transform.SetLocalPositionAndRotation(new Vector3(0f, 2.1f, -Cell / 2f), Quaternion.Euler(0f, 180f, 0f));
        SetSign(sign, "START", Neon.Green);
        return start;
    }

    /// <summary>Glowing portal facing +Z, with a deep trigger so running into it always counts.</summary>
    static GameObject PortalPrefab()
    {
        var portal = CreateCube("FinishPortal", null, Vector3.zero, new Vector3(Cell * 0.7f, 3.2f, 0.4f),
            Mat("Portal", new Color(0.1f, 0.8f, 1f), new Color(0.2f, 1.6f, 3f) * 2f));
        portal.tag = "Finish";
        var box = portal.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1f, 1f, Cell / 0.4f);

        var glow = new GameObject("PortalLight").AddComponent<Light>();
        glow.transform.SetParent(portal.transform, false);
        glow.type = LightType.Point;
        glow.color = Neon.Cyan;
        glow.range = 10f;
        glow.intensity = 6f;

        // Light spilling out of the portal down the corridor towards the player.
        var spill = new GameObject("PortalSpill").AddComponent<Light>();
        spill.transform.SetParent(portal.transform, false);
        spill.transform.localPosition = new Vector3(0f, 0.3f, 1.5f);
        spill.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        spill.type = LightType.Spot;
        spill.color = Neon.Cyan;
        spill.range = 22f;
        spill.spotAngle = 70f;
        spill.intensity = 9f;
        spill.shadows = LightShadows.None;

        // Motes drifting up through the portal (child undoes the portal's scale).
        var motes = new GameObject("PortalMotes");
        motes.transform.SetParent(portal.transform, false);
        motes.transform.localScale = new Vector3(1f / (Cell * 0.7f), 1f / 3.2f, 1f / 0.4f);
        var ps = motes.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = new Color(0.4f, 0.95f, 1f, 1f);
        main.maxParticles = 200;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 35f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(Cell * 0.8f, 3f, 1.2f);
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        FadeOut(ps);
        motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = ThemeBuilder.GlowParticleMaterial();
        return portal;
    }

    /// <summary>CharacterController body + camera child + flashlight.</summary>
    static GameObject PlayerPrefab()
    {
        var player = new GameObject("Player");
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f);
        var fpc = player.AddComponent<FirstPersonController>();

        var camGO = new GameObject("PlayerCamera");
        camGO.tag = "MainCamera";
        camGO.transform.SetParent(player.transform, false);
        camGO.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.05f);
        cam.fieldOfView = 75f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 120f;
        camGO.AddComponent<AudioListener>();
        camGO.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        fpc.cameraPivot = camGO.transform;

        var flashlight = new GameObject("Flashlight").AddComponent<Light>();
        flashlight.transform.SetParent(camGO.transform, false);
        flashlight.type = LightType.Spot;
        flashlight.range = 22f; flashlight.spotAngle = 75f; flashlight.intensity = 12f;
        flashlight.color = new Color(1f, 0.95f, 0.85f);

        player.AddComponent<SpeedIsLight>().flashlight = flashlight;
        camGO.AddComponent<CameraFeel>().player = fpc;
        player.AddComponent<FlowStreak>();
        player.AddComponent<PlayerBreathing>();
        player.AddComponent<Wading>();

        // Footprints: a world-space particle system the Footprints script emits into.
        var printsGO = new GameObject("Footprints");
        printsGO.transform.SetParent(player.transform, false);
        var prints = printsGO.AddComponent<ParticleSystem>();
        var main = prints.main;
        main.startLifetime = 7f;
        main.startSpeed = 0f;
        main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startRotation3D = true;
        var emission = prints.emission;
        emission.rateOverTime = 0f;
        var shape = prints.shape;
        shape.enabled = false;
        FadeOut(prints);
        var printRenderer = printsGO.GetComponent<ParticleSystemRenderer>();
        printRenderer.alignment = ParticleSystemRenderSpace.World;
        printRenderer.shadowCastingMode = ShadowCastingMode.Off;
        player.AddComponent<Footprints>().prints = prints;
        return player;
    }

    /// <summary>
    /// The Watcher: a pale mannequin that is slightly wrong. A little too tall,
    /// too thin, arms hanging past its knees, a long neck, and a blank face with
    /// two dark sockets. The head sits on a pivot so it can lock onto the player
    /// at a tilted angle (Watcher.headPivot). No colliders (it must never push the
    /// player or block the walls' line-of-sight checks).
    /// </summary>
    static GameObject MannequinPrefab()
    {
        var root = new GameObject("Watcher_Mannequin");
        var watcher = root.AddComponent<Watcher>();
        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);

        Material skin = Mat("WatcherSkin", new Color(0.8f, 0.78f, 0.73f));
        Material joint = Mat("WatcherJoint", new Color(0.45f, 0.43f, 0.4f));
        Material socket = Mat("WatcherSocket", new Color(0.01f, 0.01f, 0.01f));

        // Long, narrow torso with a slight forward hunch.
        var torso = Part(PrimitiveType.Capsule, "Torso", body.transform, new Vector3(0f, 1.35f, 0.03f), new Vector3(0.48f, 0.62f, 0.3f), skin);
        torso.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
        Part(PrimitiveType.Sphere, "Hips", body.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 0.22f, 0.28f), joint);
        Part(PrimitiveType.Capsule, "Neck", body.transform, new Vector3(0f, 2.08f, 0.06f), new Vector3(0.1f, 0.2f, 0.1f), skin);

        // Head on a pivot at the top of the neck.
        var pivot = new GameObject("HeadPivot").transform;
        pivot.SetParent(body.transform, false);
        pivot.localPosition = new Vector3(0f, 2.26f, 0.06f);
        Part(PrimitiveType.Sphere, "Head", pivot, new Vector3(0f, 0.17f, 0f), new Vector3(0.3f, 0.42f, 0.33f), skin);
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Sphere, "Socket", pivot, new Vector3(0.065f * side, 0.2f, 0.15f), new Vector3(0.07f, 0.05f, 0.04f), socket);

        foreach (float side in new[] { -1f, 1f })
        {
            // Arms hang too long, past the knees, angled slightly out.
            Part(PrimitiveType.Sphere, "Shoulder", body.transform, new Vector3(0.3f * side, 1.82f, 0.03f), new Vector3(0.14f, 0.14f, 0.14f), joint);
            var upper = Part(PrimitiveType.Capsule, "UpperArm", body.transform, new Vector3(0.34f * side, 1.48f, 0.04f), new Vector3(0.1f, 0.34f, 0.1f), skin);
            upper.transform.localRotation = Quaternion.Euler(0f, 0f, 5f * side);
            var lower = Part(PrimitiveType.Capsule, "Forearm", body.transform, new Vector3(0.38f * side, 0.86f, 0.06f), new Vector3(0.08f, 0.34f, 0.08f), skin);
            lower.transform.localRotation = Quaternion.Euler(-4f, 0f, 3f * side);
            Part(PrimitiveType.Sphere, "Hand", body.transform, new Vector3(0.39f * side, 0.46f, 0.07f), new Vector3(0.09f, 0.16f, 0.06f), skin);

            Part(PrimitiveType.Capsule, "Leg", body.transform, new Vector3(0.12f * side, 0.45f, 0f), new Vector3(0.14f, 0.47f, 0.14f), skin);
        }

        watcher.body = body;
        watcher.headPivot = pivot;
        AudioSetup.AddWatcherSteps(root);
        return root;
    }

    /// <summary>
    /// The Watcher: an original horror creature, over three metres tall, hunched so
    /// its head nearly scrapes the ceiling. Starved grey skin stretched over ribs and
    /// a ridged spine, legs that bend the wrong way, one arm dragging its long
    /// fingers along the floor and the other reaching out for you. Its face is a
    /// long skull with two mismatched sockets, pin-prick eyes that burn red, and a
    /// hanging jaw full of needle teeth that gapes wider as it gets closer
    /// (WatcherFace). Built from primitives; no colliders.
    /// </summary>
    static GameObject CreaturePrefab()
    {
        var root = new GameObject("Watcher_Creature");
        var watcher = root.AddComponent<Watcher>();
        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        var b = body.transform;

        Material skin = Mat("CreatureSkin", new Color(0.13f, 0.12f, 0.12f));
        Material flesh = Mat("CreatureFlesh", new Color(0.22f, 0.02f, 0.02f));
        Material throat = Mat("CreatureThroat", new Color(0.05f, 0.005f, 0.005f));
        Material boneMat = Mat("CreatureBone", new Color(0.62f, 0.57f, 0.47f));
        // Pure unlit black: the sockets and mouth read as holes, whatever light hits them.
        Material voidMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CreatureVoid.mat");
        if (voidMat == null || voidMat.shader.name != "Universal Render Pipeline/Unlit")
        {
            if (voidMat != null) AssetDatabase.DeleteAsset("Assets/Materials/CreatureVoid.mat");
            voidMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(voidMat, "Assets/Materials/CreatureVoid.mat");
        }
        voidMat.SetColor("_BaseColor", Color.black);
        EditorUtility.SetDirty(voidMat);
        Material claw = Mat("CreatureClaw", new Color(0.05f, 0.04f, 0.04f));
        Material eyeMat = Mat("CreatureEye", Color.black, new Color(3f, 0.35f, 0.25f));

        // Hips and backwards-bending legs.
        Part(PrimitiveType.Sphere, "Pelvis", b, new Vector3(0f, 1.45f, 0f), new Vector3(0.42f, 0.26f, 0.3f), skin);
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 hip = new(0.17f * side, 1.42f, 0f), knee = new(0.24f * side, 0.85f, 0.32f);
            Vector3 ankle = new(0.22f * side, 0.32f, -0.14f), toe = new(0.22f * side, 0.04f, 0.22f);
            Bone("Thigh", b, hip, knee, new Vector2(0.15f, 0.15f), skin);
            Part(PrimitiveType.Sphere, "Knee", b, knee, Vector3.one * 0.12f, boneMat);
            Bone("Shin", b, knee, ankle, new Vector2(0.09f, 0.09f), skin);
            Bone("Foot", b, ankle, toe, new Vector2(0.08f, 0.08f), skin);
            for (int i = -1; i <= 1; i++)
                Bone("ToeClaw", b, toe, toe + new Vector3(i * 0.07f, -0.02f, 0.2f), new Vector2(0.025f, 0.025f), claw);
        }

        // Spine: a thin waist, a hunched ribcage, a long neck pushing the head forward.
        Vector3 s0 = new(0f, 1.45f, 0f), s1 = new(0f, 2.0f, 0.12f), s2 = new(0f, 2.6f, 0.45f), s3 = new(0f, 2.86f, 0.86f);
        Bone("Waist", b, s0, s1, new Vector2(0.24f, 0.18f), skin);
        Bone("Chest", b, s1, s2, new Vector2(0.56f, 0.36f), skin);
        Bone("Neck", b, s2, s3, new Vector2(0.11f, 0.11f), skin);
        foreach (float side in new[] { -1f, 1f })
            Bone("Tendon", b, s2 + new Vector3(0.09f * side, -0.02f, 0f), s3 + new Vector3(0.04f * side, -0.04f, 0f), new Vector2(0.04f, 0.04f), skin);

        // Ribs pushing through the skin, and a ridge of vertebrae down the back.
        Vector3 along = (s2 - s1).normalized, front = Vector3.Cross(along, Vector3.right).normalized;
        if (front.z < 0f) front = -front;
        for (int i = 0; i < 5; i++)
        {
            Vector3 c = Vector3.Lerp(s1, s2, 0.12f + i * 0.17f) + front * 0.19f;
            float w = 0.3f - i * 0.015f;
            foreach (float side in new[] { -1f, 1f })
                Bone("Rib", b, c, c + new Vector3(w * side, -0.06f, -0.12f), new Vector2(0.045f, 0.045f), boneMat);
        }
        Bone("Sternum", b, Vector3.Lerp(s1, s2, 0.1f) + front * 0.2f, Vector3.Lerp(s1, s2, 0.85f) + front * 0.2f, new Vector2(0.05f, 0.05f), boneMat);
        // Open wounds: raw red gashes in the stomach and across one shoulder.
        var gash1 = Part(PrimitiveType.Sphere, "Wound", b, Vector3.Lerp(s0, s1, 0.55f) + front * 0.1f + Vector3.right * 0.03f, new Vector3(0.09f, 0.3f, 0.05f), flesh);
        gash1.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
        var gash2 = Part(PrimitiveType.Sphere, "Wound", b, s2 + new Vector3(0.2f, -0.08f, 0.1f), new Vector3(0.24f, 0.06f, 0.08f), flesh);
        gash2.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
        for (int i = 0; i < 9; i++)
        {
            float t = i / 8f;
            Vector3 p = t < 0.5f ? Vector3.Lerp(s0, s1, t * 2f) : Vector3.Lerp(s1, s2, t * 2f - 1f);
            Part(PrimitiveType.Sphere, "Vertebra", b, p - front * 0.17f, Vector3.one * (0.07f + 0.02f * Mathf.Sin(t * Mathf.PI)), boneMat);
        }
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Sphere, "ShoulderBlade", b, s2 + new Vector3(0.18f * side, -0.12f, -0.12f), new Vector3(0.16f, 0.2f, 0.07f), skin);

        // Arms: the right one hangs so low its fingers drag on the floor; the left reaches for you.
        Vector3 rShoulder = new(0.33f, 2.52f, 0.4f), rElbow = new(0.52f, 1.72f, 0.52f), rWrist = new(0.47f, 0.86f, 0.7f);
        Vector3 lShoulder = new(-0.33f, 2.52f, 0.4f), lElbow = new(-0.58f, 2.15f, 0.9f), lWrist = new(-0.44f, 1.86f, 1.5f);
        Arm(b, rShoulder, rElbow, rWrist, reach: false, skin, boneMat, claw);
        Arm(b, lShoulder, lElbow, lWrist, reach: true, skin, boneMat, claw);

        // The head, on a pivot at the end of the neck.
        var pivot = new GameObject("HeadPivot").transform;
        pivot.SetParent(b, false);
        pivot.localPosition = s3 + new Vector3(0f, 0.04f, 0.08f);
        Part(PrimitiveType.Sphere, "Skull", pivot, new Vector3(0f, 0.06f, 0.06f), new Vector3(0.34f, 0.5f, 0.42f), skin);
        Part(PrimitiveType.Sphere, "Brow", pivot, new Vector3(0f, 0.2f, 0.18f), new Vector3(0.3f, 0.1f, 0.18f), skin);
        var eyes = new List<Renderer>();
        // Mismatched sockets: one large and high, one small and low. A burning pin-prick in each.
        (Vector3 at, Vector3 size)[] sockets =
        {
            (new Vector3(-0.075f, 0.13f, 0.245f), new Vector3(0.11f, 0.13f, 0.06f)),
            (new Vector3(0.08f, 0.095f, 0.25f), new Vector3(0.075f, 0.085f, 0.05f)),
        };
        foreach (var (at, size) in sockets)
        {
            Part(PrimitiveType.Sphere, "Socket", pivot, at, size, voidMat);
            eyes.Add(Part(PrimitiveType.Sphere, "Eye", pivot, at + new Vector3(0f, 0f, 0.022f), Vector3.one * 0.028f, eyeMat).GetComponent<Renderer>());
        }
        Part(PrimitiveType.Sphere, "Maw", pivot, new Vector3(0f, -0.13f, 0.2f), new Vector3(0.24f, 0.26f, 0.08f), voidMat);
        for (int i = 0; i < 9; i++)
        {
            float x = -0.1f + i * 0.025f;
            var tooth = Part(PrimitiveType.Cube, "Tooth", pivot, new Vector3(x, -0.07f, 0.255f - x * x * 3f),
                new Vector3(0.014f, 0.085f + (i % 3) * 0.02f, 0.014f), boneMat);
            tooth.transform.localRotation = Quaternion.Euler(-8f, 0f, x * 60f);
        }

        // The jaw hangs from a hinge behind the mouth (WatcherFace opens it).
        var jaw = new GameObject("Jaw").transform;
        jaw.SetParent(pivot, false);
        jaw.localPosition = new Vector3(0f, -0.06f, 0.02f);
        Part(PrimitiveType.Sphere, "Jawbone", jaw, new Vector3(0f, -0.1f, 0.13f), new Vector3(0.23f, 0.045f, 0.28f), skin);
        Part(PrimitiveType.Sphere, "Throat", jaw, new Vector3(0f, -0.075f, 0.08f), new Vector3(0.18f, 0.05f, 0.26f), throat);
        for (int i = 0; i < 8; i++)
        {
            float x = -0.088f + i * 0.025f;
            var tooth = Part(PrimitiveType.Cube, "Tooth", jaw, new Vector3(x, -0.05f, 0.255f - x * x * 3f),
                new Vector3(0.014f, 0.075f + (i % 2) * 0.025f, 0.014f), boneMat);
            tooth.transform.localRotation = Quaternion.Euler(8f, 0f, -x * 60f);
        }

        // A dim red glow on its face: in the dark it's the brightest thing in the corridor.
        var faceLight = new GameObject("FaceLight").AddComponent<Light>();
        faceLight.transform.SetParent(pivot, false);
        faceLight.transform.localPosition = new Vector3(0f, 0.05f, 0.7f);
        faceLight.type = LightType.Point;
        faceLight.color = new Color(1f, 0.22f, 0.12f);
        faceLight.range = 3.2f;
        faceLight.intensity = 1.4f;

        var face = root.AddComponent<WatcherFace>();
        face.jaw = jaw;
        face.eyes = eyes.ToArray();
        face.faceLight = faceLight;
        root.AddComponent<WatcherLightDrain>();

        watcher.body = body;
        watcher.headPivot = pivot;
        watcher.strideLength = 2.4f;
        watcher.headTilt = 28f;
        watcher.hiddenSize = new Vector3(1.4f, 3.3f, 1.4f);
        AudioSetup.AddWatcherSteps(root);
        return root;
    }

    /// <summary>A long arm: upper arm, forearm, a bony hand and four long clawed fingers.</summary>
    static void Arm(Transform b, Vector3 shoulder, Vector3 elbow, Vector3 wrist, bool reach, Material skin, Material boneMat, Material claw)
    {
        float side = Mathf.Sign(shoulder.x);
        Part(PrimitiveType.Sphere, "Shoulder", b, shoulder, Vector3.one * 0.15f, skin);
        Bone("UpperArm", b, shoulder, elbow, new Vector2(0.1f, 0.1f), skin);
        Part(PrimitiveType.Sphere, "Elbow", b, elbow, Vector3.one * 0.1f, boneMat);
        Bone("Forearm", b, elbow, wrist, new Vector2(0.075f, 0.075f), skin);
        Vector3 down = reach ? (wrist - elbow).normalized : Vector3.down;
        Part(PrimitiveType.Sphere, "Hand", b, wrist + down * 0.06f, new Vector3(0.11f, 0.11f, 0.11f), skin);
        for (int f = 0; f < 4; f++)
        {
            float spread = (f - 1.5f) * 0.045f;
            Vector3 knuckle = wrist + down * 0.1f + new Vector3(spread * side, 0f, reach ? 0f : spread * 0.5f);
            Vector3 tip = reach
                ? knuckle + down * 0.5f + new Vector3(spread * 3f * side, (f - 1.5f) * 0.06f, 0f)
                : new Vector3(knuckle.x + spread * 2.5f * side, 0.12f, knuckle.z + 0.18f + spread);
            Vector3 mid = Vector3.Lerp(knuckle, tip, 0.55f) + (reach ? Vector3.up * 0.04f : Vector3.forward * 0.06f);
            Bone("Finger", b, knuckle, mid, new Vector2(0.026f, 0.026f), skin);
            Bone("Finger", b, mid, tip, new Vector2(0.022f, 0.022f), skin);
            Bone("Claw", b, tip, tip + (tip - mid).normalized * 0.13f, new Vector2(0.018f, 0.018f), claw);
        }
    }

    /// <summary>A capsule stretched from a to b (thickness: x across, y front-to-back).</summary>
    static GameObject Bone(string name, Transform parent, Vector3 a, Vector3 b, Vector2 thickness, Material mat)
    {
        Vector3 d = b - a;
        var go = Part(PrimitiveType.Capsule, name, parent, (a + b) / 2f, new Vector3(thickness.x, d.magnitude / 2f + thickness.x * 0.25f, thickness.y), mat);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
        return go;
    }

    /// <summary>
    /// Neon Rain's Watcher: a tall faceless figure in a long coat and a wide hat.
    /// No eyes, just the orange ember of a cigarette where a mouth should be.
    /// </summary>
    static GameObject CoatFigurePrefab()
    {
        var root = new GameObject("Watcher_CoatFigure");
        var watcher = root.AddComponent<Watcher>();
        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);

        Material coat = Mat("CoatFabric", new Color(0.06f, 0.055f, 0.07f));
        Material skin = Mat("CoatSkin", new Color(0.2f, 0.19f, 0.2f));
        Material ember = Mat("CoatEmber", Color.black, new Color(4f, 1.2f, 0.2f));

        var hem = Part(PrimitiveType.Cylinder, "CoatHem", body.transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.78f, 0.6f, 0.6f), coat);
        Part(PrimitiveType.Capsule, "CoatTop", body.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.7f, 0.55f, 0.46f), coat);
        Part(PrimitiveType.Capsule, "Collar", body.transform, new Vector3(0f, 1.88f, 0f), new Vector3(0.34f, 0.14f, 0.32f), coat);
        var pivot = new GameObject("HeadPivot").transform;
        pivot.SetParent(body.transform, false);
        pivot.localPosition = new Vector3(0f, 1.95f, 0f);
        Part(PrimitiveType.Sphere, "Head", pivot, new Vector3(0f, 0.13f, 0f), new Vector3(0.32f, 0.4f, 0.34f), skin);
        Part(PrimitiveType.Cylinder, "HatBrim", pivot, new Vector3(0f, 0.31f, 0f), new Vector3(0.82f, 0.015f, 0.82f), coat);
        Part(PrimitiveType.Cylinder, "HatCrown", pivot, new Vector3(0f, 0.42f, 0f), new Vector3(0.38f, 0.1f, 0.38f), coat);
        Part(PrimitiveType.Sphere, "Ember", pivot, new Vector3(0.05f, 0.03f, 0.2f), new Vector3(0.035f, 0.035f, 0.035f), ember);
        watcher.headPivot = pivot;
        foreach (float side in new[] { -1f, 1f })
        {
            var arm = Part(PrimitiveType.Capsule, "Sleeve", body.transform, new Vector3(0.4f * side, 1.25f, 0.02f), new Vector3(0.17f, 0.5f, 0.17f), coat);
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, 5f * side);
            Part(PrimitiveType.Capsule, "Leg", body.transform, new Vector3(0.14f * side, 0.2f, 0f), new Vector3(0.15f, 0.22f, 0.15f), coat);
        }
        hem.transform.localScale = new Vector3(0.78f, 0.6f, 0.6f);

        var glow = new GameObject("EmberLight").AddComponent<Light>();
        glow.transform.SetParent(body.transform, false);
        glow.transform.localPosition = new Vector3(0.05f, 1.98f, 0.35f);
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.45f, 0.15f);
        glow.range = 1.5f;
        glow.intensity = 1.2f;

        watcher.body = body;
        AudioSetup.AddWatcherSteps(root);
        return root;
    }

    /// <summary>The ghost: a see-through cyan figure with a fading trail. No colliders.</summary>
    static GameObject GhostPrefab()
    {
        var root = new GameObject("Ghost");
        var ghost = root.AddComponent<GhostReplay>();
        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);

        Material mat = TransparentMat("Ghost", new Color(0.35f, 0.9f, 1f, 0.28f));
        Part(PrimitiveType.Capsule, "Figure", body.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), mat);

        var trail = body.AddComponent<TrailRenderer>();
        trail.time = 1.6f;
        trail.startWidth = 0.5f;
        trail.endWidth = 0f;
        trail.sharedMaterial = mat;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.alignment = LineAlignment.View;
        trail.minVertexDistance = 0.2f;

        ghost.body = body;
        ghost.trail = trail;
        return root;
    }

    /// <summary>A collider-free primitive used to build figures.</summary>
    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // ================================================================= SCENES

    static string BuildLevel(string sceneName, string[] layout,
        Dictionary<char, (string text, char facing, Color color)> signs, Prefabs p, string themeName,
        string levelNumber, string nextScene, float toggleCooldown)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        LevelTheme theme = ThemeBuilder.Load(themeName);
        ThemeBuilder.Atmosphere(theme);

        var gameManagerGO = new GameObject("GameManager");
        Transform startPoint = BuildMaze(layout, signs, p, theme, toggleCooldown, out Transform mazeRoot);
        int seed = sceneName.GetHashCode();
        ThemeBuilder.Ceiling(theme, layout, mazeRoot, seed);
        ThemeBuilder.WallProps(theme, layout, mazeRoot, seed);
        ThemeBuilder.LooseProps(theme, layout, mazeRoot, seed);

        // Stress: extra post-processing blended in while the player stands still.
        var stress = new GameObject("Stress Volume").AddComponent<Volume>();
        stress.isGlobal = true;
        stress.priority = 10f;
        stress.weight = 0f;
        stress.sharedProfile = ThemeBuilder.StressProfile();
        stress.gameObject.AddComponent<StressEffects>();

        if (theme.style == LevelTheme.Style.Office || theme.style == LevelTheme.Style.Hotel)
            gameManagerGO.AddComponent<DistantNoises>();
        var feel = gameManagerGO.AddComponent<GameFeel>();
        feel.shiftDustPrefab = p.shiftDust.GetComponent<ParticleSystem>();
        feel.teleportBurstPrefab = p.teleportBurst.GetComponent<ParticleSystem>();

        // The grid the Watcher walks on, copied from this layout.
        var grid = mazeRoot.gameObject.AddComponent<MazeGrid>();
        grid.layout = layout;
        grid.cellSize = Cell;

        Place(theme.watcherPrefab != null ? theme.watcherPrefab : p.mannequin, null, startPoint.position, startPoint.rotation);
        Place(p.ghost, null, startPoint.position, startPoint.rotation);

        var player = Place(p.player, null, startPoint.position, startPoint.rotation);
        player.GetComponentInChildren<Light>().color = theme.flashlightColor;
        player.GetComponent<Footprints>().prints.GetComponent<ParticleSystemRenderer>().sharedMaterial = ThemeBuilder.FootprintMaterial(theme);
        ThemeBuilder.Weather(theme, player.transform);
        var ui = Place(p.gameUI, null, Vector3.zero, Quaternion.identity);

        var gm = gameManagerGO.AddComponent<GameManager>();
        gm.theme = theme;
        gm.levelTitle = $"{levelNumber}: {theme.displayName}";
        gm.levelSubtitle = theme.tagline;
        gm.nextSceneName = nextScene;
        gm.player = player.GetComponent<FirstPersonController>();
        gm.startPoint = startPoint;
        gm.ui = ui.GetComponent<UIManager>();

        string path = $"Assets/Scenes/{sceneName}.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    /// <summary>Places walls, gates, signs, start and portal from a text layout. Returns the start point.</summary>
    static Transform BuildMaze(string[] layout, Dictionary<char, (string text, char facing, Color color)> signs,
        Prefabs p, LevelTheme theme, float toggleCooldown, out Transform mazeRoot)
    {
        Material wallMat = ThemeBuilder.WallMaterial(theme);
        Material shiftMat = ThemeBuilder.ShiftWallMaterial(theme);
        Material markMat = ThemeBuilder.FloorMarkMaterial(theme);
        int rows = layout.Length, cols = layout[0].Length;

        var environment = new GameObject("Environment").transform;
        mazeRoot = new GameObject("Maze").transform;
        var staticWalls = Group("Walls", mazeRoot);
        var dynamicWalls = Group("DynamicWalls", mazeRoot);
        var signRoot = Group("Signs", mazeRoot);

        // Floor covering the whole grid (top surface at y = 0).
        var floor = CreateCube("Floor", environment,
            new Vector3((cols - 1) * Cell / 2f, -0.25f, (rows - 1) * Cell / 2f),
            new Vector3(cols * Cell, 0.5f, rows * Cell), ThemeBuilder.FloorMaterial(theme, new Vector2(cols * Cell, rows * Cell)));
        floor.isStatic = true;

        Transform startPoint = null;
        Transform waterRoot = Group("Water", mazeRoot);
        Material waterMat = null, lavaMat = null;
        for (int r = 0; r < rows; r++)
        for (int c = 0; c < cols; c++)
        {
            char ch = layout[r][c];
            Vector3 pos = CellToWorld(r, c, rows);
            Vector3 wallCentre = pos + Vector3.up * WallHeight / 2f;

            if (ch == '#' || char.IsDigit(ch))
            {
                var wall = Place(p.wall, staticWalls, wallCentre, Quaternion.identity);
                wall.name = $"Wall_{r}_{c}";
                wall.GetComponent<Renderer>().sharedMaterial = wallMat;

                if (char.IsDigit(ch) && signs.TryGetValue(ch, out var s))
                {
                    Vector3 facing = FacingToDir(s.facing);
                    var sign = Place(p.sign, signRoot, pos + facing * (Cell / 2f) + Vector3.up * 2.1f,
                        Quaternion.LookRotation(-facing)); // the sign reads from its -Z side
                    SetSign(sign, s.text, s.color);
                }
            }
            else if (ch == 'S')
            {
                startPoint = Place(p.start, environment, pos, Quaternion.LookRotation(FirstOpenDirection(layout, r, c))).transform;
            }
            else if (ch == 'F')
            {
                Place(p.portal, null, pos + Vector3.up * 1.7f, Quaternion.LookRotation(FirstOpenDirection(layout, r, c)));
            }
            else if ("><^v".IndexOf(ch) >= 0)
            {
                var gate = Place(p.gate, dynamicWalls, wallCentre, Quaternion.LookRotation(ArrowToDir(ch)));
                gate.name = $"Gate_{r}_{c}";
                ThemeWall(gate, shiftMat, markMat, theme);
            }
            else if (ch == 'l')
            {
                // Lava pit: glowing, impassable (an invisible wall on the Ignore Raycast
                // layer, so it never blocks the Watcher's line of sight).
                var lava = CreateCube($"Lava_{r}_{c}", waterRoot, pos + Vector3.up * 0.03f, new Vector3(Cell, 0.02f, Cell),
                    lavaMat ??= ThemeBuilder.LavaMaterial());
                Object.DestroyImmediate(lava.GetComponent<Collider>());
                var flow = lava.AddComponent<WaterSurface>();
                flow.drift = new Vector2(0.012f, 0.006f);
                flow.bob = 0f;
                var barrier = new GameObject($"LavaBarrier_{r}_{c}");
                barrier.transform.SetParent(waterRoot, false);
                barrier.transform.position = pos + Vector3.up * 1.5f;
                barrier.layer = 2; // Ignore Raycast
                barrier.AddComponent<BoxCollider>().size = new Vector3(Cell, 3f, Cell);
                barrier.isStatic = true;
                if ((r + c) % 2 == 0)
                {
                    var glow = new GameObject("LavaLight").AddComponent<Light>();
                    glow.transform.SetParent(lava.transform, false);
                    glow.transform.position = pos + Vector3.up * 1.2f;
                    glow.type = LightType.Point;
                    glow.color = new Color(1f, 0.38f, 0.08f);
                    glow.range = 7.5f;
                    glow.intensity = 2.4f;
                    glow.shadows = LightShadows.None;
                    lava.AddComponent<LavaPit>().glow = glow;
                }
            }
            else if (ch == 'w')
            {
                // Flooded cell: a see-through rippling water surface at knee height.
                var water = CreateCube($"Water_{r}_{c}", waterRoot, pos + Vector3.up * 0.32f, new Vector3(Cell, 0.02f, Cell),
                    waterMat ??= ThemeBuilder.WaterMaterial(theme));
                Object.DestroyImmediate(water.GetComponent<Collider>());
                water.AddComponent<WaterSurface>();
            }
            else if (ch == 'T' || ch == 't')
            {
                var toggle = Place(p.toggle, dynamicWalls, wallCentre, Quaternion.identity);
                toggle.name = $"ShiftWall_{r}_{c}";
                ThemeWall(toggle, shiftMat, markMat, theme);
                var shifter = toggle.GetComponent<DynamicMazeWall>();
                shifter.startsClosed = ch == 'T';
                shifter.shiftCooldown = toggleCooldown;
            }
        }

        // Signs take the theme's look (neon / paper notices / painted on the tiles).
        var rng = new System.Random(rows * 31 + cols);
        foreach (var sign in environment.GetComponentsInChildren<NeonSign>().Concat(mazeRoot.GetComponentsInChildren<NeonSign>()))
            StyleSign(sign, theme, rng);
        return startPoint;
    }

    static void StyleSign(NeonSign sign, LevelTheme theme, System.Random rng)
    {
        sign.style = theme.signStyle;
        var t = sign.transform;
        if (theme.signStyle == LevelTheme.SignStyle.Paper)
        {
            if (sign.text == "EXIT")
            {
                // The one thing that still glows in the office: a small green exit sign.
                sign.style = LevelTheme.SignStyle.Neon;
                t.localScale = Vector3.one * 0.42f;
                t.position += Vector3.up * 0.6f;
            }
            else
            {
                // A printed notice, a bit crooked, held up with two strips of tape.
                t.localScale = new Vector3(0.55f, 0.75f, 1f);
                t.rotation *= Quaternion.Euler(0f, 0f, ((float)rng.NextDouble() - 0.5f) * 5f);
                t.position += Vector3.down * 0.45f;
                var tape = Mat("PaperTape", new Color(0.85f, 0.82f, 0.65f));
                foreach (float side in new[] { -1.4f, 1.4f })
                {
                    var strip = CreateCube("Tape", t, Vector3.zero, Vector3.one, tape);
                    Object.DestroyImmediate(strip.GetComponent<Collider>());
                    strip.transform.localPosition = new Vector3(side, 0.45f, -0.075f);
                    strip.transform.localScale = new Vector3(0.45f, 0.14f, 0.01f);
                    strip.transform.localRotation = Quaternion.Euler(0f, 0f, side * 12f);
                }
            }
        }
        else if (theme.signStyle == LevelTheme.SignStyle.Plaque)
        {
            if (sign.text == "EXIT")
            {
                sign.style = LevelTheme.SignStyle.Neon;
                t.localScale = Vector3.one * 0.42f;
                t.position += Vector3.up * 0.6f;
            }
            else
            {
                // A small brass-on-wood plaque at eye height.
                t.localScale = new Vector3(0.6f, 0.6f, 1f);
                t.position += Vector3.down * 0.35f;
            }
        }
        else if (theme.signStyle == LevelTheme.SignStyle.Painted)
        {
            t.localScale = Vector3.one * 1.15f;
        }
        sign.Apply();
        // Script changes to a prefab copy are only saved with the scene if recorded.
        PrefabUtility.RecordPrefabInstancePropertyModifications(sign);
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
    }

    static void ThemeWall(GameObject go, Material wallMat, Material markMat, LevelTheme theme)
    {
        var wall = go.GetComponent<DynamicMazeWall>();
        wall.wallRenderer.sharedMaterial = wallMat;
        wall.floorMark.sharedMaterial = markMat;
        wall.glowColor = theme.shiftWallGlow;
    }

    static string BuildMainMenu(Prefabs p, string themeName)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        LevelTheme theme = ThemeBuilder.Load(themeName);
        ThemeBuilder.Atmosphere(theme);

        // Backdrop corridor (no gameplay scripts) with a drifting camera.
        BuildMaze(MenuLayout, MenuSigns, p, theme, 0f, out Transform menuRoot);
        ThemeBuilder.WallProps(theme, MenuLayout, menuRoot, 7);

        var camGO = new GameObject("MenuCamera");
        camGO.tag = "MainCamera";
        camGO.transform.SetPositionAndRotation(CellToWorld(MenuLayout.Length - 1, 1, MenuLayout.Length) + Vector3.up * 1.6f, Quaternion.identity);
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        cam.fieldOfView = 70f;
        camGO.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        camGO.AddComponent<AudioListener>();
        camGO.AddComponent<MenuCameraDrift>().loopLength = Cell * 4f;

        var light = new GameObject("Flashlight").AddComponent<Light>();
        light.transform.SetParent(camGO.transform, false);
        light.type = LightType.Spot;
        light.range = 24f; light.spotAngle = 80f; light.intensity = 10f;
        light.color = theme.flashlightColor;
        ThemeBuilder.Weather(theme, camGO.transform);

        BuildMenuUI();

        const string path = "Assets/Scenes/MainMenu.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }


    // ===================================================================== UI

    static readonly Color PanelDim = new(0.01f, 0.01f, 0.03f, 0.85f);

    /// <summary>The in-level canvas: HUD, feedback and all panels, wired to a UIManager.</summary>
    static GameObject GameUIPrefab()
    {
        var canvasGO = NewCanvas("GameUI");
        var ui = canvasGO.AddComponent<UIManager>();
        Transform root = canvasGO.transform;

        // --- HUD
        var hud = NewRect("HUD", root); Stretch(hud);
        ui.hud = hud.gameObject;

        ui.levelText = CreateUIText("LevelText", hud, "LEVEL 1", 34f, Neon.Cyan);
        Anchor(ui.levelText.rectTransform, new Vector2(0f, 1f), new Vector2(60f, -50f), new Vector2(600f, 50f));
        ui.levelText.alignment = TextAlignmentOptions.Left;

        var lives = NewRect("Lives", hud);
        Anchor(lives, new Vector2(0f, 1f), new Vector2(60f, -105f), new Vector2(300f, 40f));
        var row = lives.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 22f; row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = row.childControlHeight = false;
        row.padding.left = 8;
        ui.livesRoot = lives;

        ui.timerText = CreateUIText("TimerText", hud, "0:00.0", 40f, Color.white);
        Anchor(ui.timerText.rectTransform, new Vector2(1f, 1f), new Vector2(-60f, -50f), new Vector2(300f, 50f));
        ui.timerText.alignment = TextAlignmentOptions.Right;

        ui.flowText = CreateUIText("FlowText", hud, "", 46f, Color.white);
        Anchor(ui.flowText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(700f, 70f));

        var crosshair = CreateUIImage("Crosshair", hud, new Color(1f, 1f, 1f, 0.7f));
        Anchor(crosshair.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));

        // --- Feedback: stillness overlay + centre messages
        var overlay = CreateUIImage("StillnessOverlay", root, new Color(0.7f, 0f, 0.08f, 0.45f));
        Stretch(overlay.rectTransform);
        var group = overlay.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        ui.stillnessOverlay = group;
        ui.stillnessText = CreateUIText("WarningText", overlay.transform, "DON'T STOP!", 150f, Color.white);
        Stretch(ui.stillnessText.rectTransform);

        ui.messageText = CreateUIText("MessageText", root, "", 110f, Neon.Yellow);
        Stretch(ui.messageText.rectTransform);
        ui.messageText.rectTransform.anchorMin = new Vector2(0f, 0.55f);

        // --- Pause
        var pause = Panel("PausePanel", root, "PAUSED", Color.white, out var pauseButtons);
        ui.pausePanel = pause;
        ui.resumeButton = CreateButton("Resume", pauseButtons);
        ui.restartButton = CreateButton("Restart Level", pauseButtons);
        ui.settingsButton = CreateButton("Settings", pauseButtons);
        ui.pauseMenuButton = CreateButton("Main Menu", pauseButtons);

        // --- Game Over
        var gameOver = Panel("GameOverPanel", root, "GAME OVER", Neon.Red, out var gameOverButtons,
            "You stopped one time too many.");
        ui.gameOverPanel = gameOver;
        ui.retryButton = CreateButton("Retry", gameOverButtons);
        ui.gameOverMenuButton = CreateButton("Main Menu", gameOverButtons);

        // --- Victory
        var victory = Panel("VictoryPanel", root, "YOU ESCAPED!", Neon.Cyan, out var victoryButtons,
            "You never stopped. You never looked back.");
        ui.victoryPanel = victory;
        ui.victoryDetails = CreateUIText("Details", victory.transform, "", 40f, Color.white);
        Anchor(ui.victoryDetails.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1000f, 120f));
        ui.playAgainButton = CreateButton("Play Again", victoryButtons);
        ui.victoryMenuButton = CreateButton("Main Menu", victoryButtons);

        // --- Settings (opened from Pause)
        ui.settingsPanel = SettingsPanelUI(root);

        foreach (var p in new[] { pause, gameOver, victory }) p.SetActive(false);
        AddEventSystem(root);
        return canvasGO;
    }

    static void BuildMenuUI()
    {
        var canvasGO = NewCanvas("MenuUI");
        Transform root = canvasGO.transform;
        var menu = canvasGO.AddComponent<MainMenu>();

        // A soft dark gradient on the left so the title reads over the corridor.
        var shade = CreateUIImage("Shade", root, new Color(0.01f, 0.01f, 0.03f, 1f));
        shade.sprite = ThemeBuilder.FadeSprite();
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = new Vector2(0.6f, 1f);
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;

        var main = NewRect("MainPanel", root); Stretch(main);
        menu.mainPanel = main.gameObject;

        var title = CreateUIText("Title", main, "SPRINT\nOR SHIFT", 130f, Color.white);
        Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(120f, -110f), new Vector2(900f, 330f));
        title.alignment = TextAlignmentOptions.TopLeft;
        title.lineSpacing = -20f;

        var tagline = CreateUIText("Tagline", main, "Don't stop. Don't look back.", 38f, Neon.Cyan);
        Anchor(tagline.rectTransform, new Vector2(0f, 1f), new Vector2(124f, -450f), new Vector2(900f, 60f));
        tagline.alignment = TextAlignmentOptions.Left;
        tagline.fontStyle = FontStyles.Italic;

        var buttons = ButtonColumn("Buttons", main);
        Anchor(buttons, new Vector2(0f, 0f), new Vector2(120f, 170f), new Vector2(420f, 320f));
        buttons.pivot = new Vector2(0f, 0f);
        menu.playButton = CreateButton("Play", buttons);
        menu.settingsButton = CreateButton("Settings", buttons);
        menu.quitButton = CreateButton("Quit", buttons);

        var best = CreateUIText("BestTimes", main, "", 30f, new Color(1f, 1f, 1f, 0.75f));
        Anchor(best.rectTransform, new Vector2(1f, 0f), new Vector2(-80f, 80f), new Vector2(500f, 120f));
        best.alignment = TextAlignmentOptions.BottomRight;
        best.fontStyle = FontStyles.Normal;
        menu.bestTimesText = best;

        menu.settingsPanel = SettingsPanelUI(root);
        AddEventSystem(root);
    }

    static SettingsPanel SettingsPanelUI(Transform root)
    {
        var panel = Panel("SettingsPanel", root, "SETTINGS", Color.white, out var column);
        var settings = panel.AddComponent<SettingsPanel>();

        var label = CreateUIText("SensitivityLabel", column, "Mouse sensitivity", 32f, Color.white);
        label.rectTransform.sizeDelta = new Vector2(420f, 50f);
        settings.sensitivitySlider = CreateSlider("SensitivitySlider", column);
        settings.sensitivityValue = CreateUIText("SensitivityValue", column, "0.45", 28f, Neon.Cyan);
        settings.sensitivityValue.rectTransform.sizeDelta = new Vector2(420f, 40f);

        settings.musicLabel = CreateUIText("MusicLabel", column, "Music 80%", 32f, Color.white);
        settings.musicLabel.rectTransform.sizeDelta = new Vector2(420f, 50f);
        settings.musicSlider = CreateSlider("MusicSlider", column);
        settings.sfxLabel = CreateUIText("SfxLabel", column, "Sound effects 80%", 32f, Color.white);
        settings.sfxLabel.rectTransform.sizeDelta = new Vector2(420f, 50f);
        settings.sfxSlider = CreateSlider("SfxSlider", column);

        settings.backButton = CreateButton("Back", column);

        panel.SetActive(false);
        return settings;
    }

    /// <summary>Full-screen dim panel with a title, optional subtitle and a button column.</summary>
    static GameObject Panel(string name, Transform parent, string title, Color titleColor,
        out RectTransform column, string subtitle = null)
    {
        var bg = CreateUIImage(name, parent, PanelDim);
        Stretch(bg.rectTransform);

        var t = CreateUIText("Title", bg.transform, title, 120f, titleColor);
        Anchor(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(1400f, 160f));

        if (subtitle != null)
        {
            var s = CreateUIText("Subtitle", bg.transform, subtitle, 36f, new Color(1f, 1f, 1f, 0.8f));
            s.fontStyle = FontStyles.Italic;
            Anchor(s.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -375f), new Vector2(1400f, 60f));
        }

        column = ButtonColumn("Buttons", bg.transform);
        Anchor(column, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(420f, 420f));
        column.pivot = new Vector2(0.5f, 0f);
        return bg.gameObject;
    }

    static RectTransform ButtonColumn(string name, Transform parent)
    {
        var col = NewRect(name, parent);
        var layout = col.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.LowerCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        return col;
    }

    static Button CreateButton(string label, Transform parent)
    {
        var img = CreateUIImage(label + "Button", parent, Color.white);
        img.raycastTarget = true;
        img.rectTransform.sizeDelta = new Vector2(420f, 78f);

        var button = img.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = new Color(0.1f, 0.09f, 0.2f, 0.92f);
        colors.highlightedColor = new Color(0.12f, 0.55f, 0.62f, 1f);
        colors.pressedColor = new Color(0.25f, 0.9f, 0.95f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var text = CreateUIText("Label", img.transform, label.ToUpper(), 34f, Color.white);
        Stretch(text.rectTransform);
        return button;
    }

    static Slider CreateSlider(string name, Transform parent)
    {
        var root = NewRect(name, parent);
        root.sizeDelta = new Vector2(420f, 36f);

        var bg = CreateUIImage("Background", root, new Color(1f, 1f, 1f, 0.15f));
        Stretch(bg.rectTransform);
        bg.rectTransform.offsetMin = new Vector2(0f, 12f);
        bg.rectTransform.offsetMax = new Vector2(0f, -12f);

        var fillArea = NewRect("Fill Area", root); Stretch(fillArea);
        fillArea.offsetMin = new Vector2(0f, 12f); fillArea.offsetMax = new Vector2(0f, -12f);
        var fill = CreateUIImage("Fill", fillArea, Neon.Cyan);
        Stretch(fill.rectTransform);

        var handleArea = NewRect("Handle Slide Area", root); Stretch(handleArea);
        var handle = CreateUIImage("Handle", handleArea, Color.white);
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(24f, 0f);

        var slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        return slider;
    }

    static GameObject NewCanvas(string name)
    {
        var canvasGO = new GameObject(name);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        return canvasGO;
    }

    static void AddEventSystem(Transform parent)
    {
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.transform.SetParent(parent, false);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image CreateUIImage(string name, Transform parent, Color color)
    {
        var img = NewRect(name, parent).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI CreateUIText(string name, Transform parent, string text, float size, Color color)
    {
        var tmp = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    /// <summary>Anchors and pivots to one point (e.g. top-left), then offsets and sizes from there.</summary>
    static void Anchor(RectTransform rt, Vector2 point, Vector2 offset, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = point;
        rt.anchoredPosition = offset;
        rt.sizeDelta = size;
    }

    // --------------------------------------------------------------- HELPERS

    static GameObject Place(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);
        return go;
    }

    static void SetSign(GameObject sign, string text, Color color)
    {
        var neon = sign.GetComponent<NeonSign>();
        neon.text = text;
        neon.color = color;
        neon.Apply();
        if (PrefabUtility.IsPartOfPrefabInstance(neon)) PrefabUtility.RecordPrefabInstancePropertyModifications(neon);
        sign.name = $"Sign_{text}";
    }

    static Transform Group(string name, Transform parent)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent);
        return t;
    }

    static Vector3 CellToWorld(int r, int c, int rows) => new(c * Cell, 0f, (rows - 1 - r) * Cell);

    static Vector3 FacingToDir(char f) => f switch
    {
        'N' => Vector3.forward, 'S' => Vector3.back, 'E' => Vector3.right, _ => Vector3.left,
    };

    static Vector3 ArrowToDir(char a) => a switch
    {
        '^' => Vector3.forward, 'v' => Vector3.back, '>' => Vector3.right, _ => Vector3.left,
    };

    /// <summary>Direction (N, E, S, W order) of the first walkable neighbour cell.</summary>
    static Vector3 FirstOpenDirection(string[] layout, int r, int c)
    {
        (int dr, int dc, Vector3 dir)[] options =
        {
            (-1, 0, Vector3.forward), (0, 1, Vector3.right), (1, 0, Vector3.back), (0, -1, Vector3.left),
        };
        foreach (var o in options)
        {
            int nr = r + o.dr, nc = c + o.dc;
            if (nr < 0 || nr >= layout.Length || nc < 0 || nc >= layout[0].Length) continue;
            char n = layout[nr][nc];
            if (n != '#' && n != 'l' && !char.IsDigit(n)) return o.dir;
        }
        return Vector3.forward;
    }

    static GameObject CreateCube(string name, Transform parent, Vector3 localPosition, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>Loads (or creates) a see-through URP Unlit material (colour alpha = opacity).</summary>
    static Material TransparentMat(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Surface", 1f);   // transparent
        mat.SetFloat("_Blend", 0f);     // alpha blend
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Loads (or creates) a URP Lit material in Assets/Materials. Emission is optional.</summary>
    static Material Mat(string name, Color baseColor, Color? emission = null)
    {
        string path = $"Assets/Materials/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Smoothness", 0.05f);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            // URP keeps the _EMISSION keyword only if the material is flagged as emissive.
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }


    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
