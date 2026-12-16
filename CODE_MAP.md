# Sprint or Shift: code map

You move. The maze shifts behind you. The Watcher finds a path to you. The GameManager decides what happens.

## The 6 core scripts (`Assets/Scripts/Core`)

| Script | What it does | Function to show |
|---|---|---|
| `FirstPersonController` | Moves the player. Sends them back to Start if they stand still too long. | `HandleStillness()` |
| `DynamicMazeWall` | A wall that opens or closes only when it's behind you. | `Update()` |
| `Watcher` | Chases you, but freezes while you can see it. | `Update()`, `CanPlayerSee()` |
| `MazeGrid` | The map as a grid of letters. Finds the shortest path. | `FindPath()` |
| `GameManager` | Lives, winning, losing, pausing, next level. | `OnPlayerTeleported()`, `OnPortalReached()` |
| `GameRules` | Every rule as an on/off switch. Press Tab in a level to change them. | the list of fields |

How they connect:

- Standing still and being caught both end in `FirstPersonController.TeleportToStart()`.
- That calls `GameManager.OnPlayerTeleported()`, which resets the walls, hides the Watcher and takes a life.
- `Watcher` asks `MazeGrid` for a path four times a second.
- Scripts read `GameRules.Active` to see whether a rule is on.

## Everything else, one line each

**Watcher**
- `Jumpscare`: the face, screech, shake and cut to black when you're caught.
- `WatcherAudio`: its footsteps and growl.
- `WatcherFace`: moves the jaw and lights the eyes.
- `WatcherLightDrain`: dims the lamps near it.

**Player**
- `FlowStreak`: rewards running without slowing down.
- `SpeedIsLight`: the faster you move, the brighter your light.
- `Footprints`: glowing prints behind you.
- `PlayerBreathing`: breathing that gets heavier as you run.
- `Wading`: slows you down in water.
- `GhostReplay`: replays your last attempt as a ghost (off by default).

**Effects**
- `CameraFeel`: camera bob, wider view at speed, shaking.
- `GameFeel`: dust, light bursts, near-miss slow motion.
- `StressEffects`: the screen gets worse while you stand still.
- `LightFlicker`: a lamp that stutters.

**Audio**
- `AudioManager`: all music and sound effects.
- `DistantNoises`: knocks and slams from far away.
- `PropImpactSound`: boxes thud when they hit something.

**UI**
- `UIManager`: everything on screen during a level.
- `MainMenu`, `SettingsPanel`: the menus.
- `GameSettings`: saves volume, sensitivity and best times.
- `RulesDebugMenu`: the Tab menu.
- `MenuCameraDrift`: the moving menu background.

**Level**
- `LevelTheme`: the look of one level (colours, lights, fog, props).
- `SceneLoader`: every scene change, with the fade.
- `NeonSign`: the text and style of a wall sign.
- `WaterSurface`, `LavaPit`: moving water, glowing lava.

## Editor tools (`Assets/Editor`)

These never run in the game. They build it: each level is a text map, and the tools turn the letters into walls, signs, lights and props.

- `SprintOrShiftLevelBuilder`: text map to scene, plus the prefabs.
- `ThemeBuilder`: textures, materials and props for each theme.
- `SoundSynth`, `AudioSetup`: generate our sounds and connect them.
- `SubmissionTools`: screenshots and the Mac build.

Map letters: `#` wall, `.` floor, `S` start, `F` finish, `> < ^ v` one-way gates, `t` / `T` shifting wall (starts open / closed), `w` water, `l` lava, digits are signs.

## Likely questions

**How does the Watcher know you're looking?**
`Watcher.CanPlayerSee()` makes two checks. Is its body inside the camera's view? If so, is there a clear straight line from the camera to its head or chest, with no wall in the way?

**How does it find you?**
`MazeGrid.FindPath()` uses breadth-first search. It spreads out one cell at a time from the Watcher until it reaches you. Every step costs the same, so the first path it finds is a shortest one.

**Why can it walk through the purple walls?**
On purpose. The path only counts permanent walls, so a shifting wall never protects you.

**How does a wall know it's behind you?**
`DynamicMazeWall.IsBehindPlayer()` measures the angle between where you look and where the wall is. Over 110 degrees counts as behind. You must also have seen it first, and not be standing right next to it.

**How do you detect standing still?**
By the speed the player really moved, not by the keys pressed. Running into a wall counts as standing still.

**How would you add a level?**
Write a text map and its signs in `SprintOrShiftLevelBuilder`, pick a theme, add one `BuildLevel()` call, then run the menu item Sprint or Shift > Rebuild Prefabs + Scenes.
