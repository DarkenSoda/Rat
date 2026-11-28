# Project Status

Last updated: **2026-11-28**. Update this file at the end of each jam day.

**Stage:** Gameplay, UI screens, scene transitions and audio are in. Kitchen art, the 3D menu background, the intro camera and a Windows build are next.

## Completed

- Project inspected with the Unity CLI (read-only)
- Game design clarified in a Q&A; confirmed decisions are in [GAME_DESIGN.md](GAME_DESIGN.md)
- Documentation set written in `docs/`
- Assumptions 14 to 23 reviewed with the user on 2026-11-25 and turned into confirmed rules
- Scale and ceiling light type decided on 2026-11-25. Sizes may still be adjusted by the designers

**Day 1** (2026-11-25): greybox kitchen, rat movement, camera, carry, push/pull, climbing, cheese, terrier, timer. Scene `RatMechanics`.

**Day 2** (2026-11-25)

- Noise, homeowner visit, ceiling light with faint and strong shadows, hidden check, exposure, hiding pose (placeholder squash), homeowner silhouette (placeholder shape)
- Win, caught, morning, lose circle, full restart; HUD with timer, cheese counter and eye; game over and win screens
- Loose props are light objects now, and 5 more stand on edges the rat crosses. Light objects can only be picked up from the ground, as designed
- Checked in Play mode with scripted scenarios: silent cheese, silent put-down, loud falls, noise ignored during a visit, exposure reset, terrier safety, caught, morning, win during a visit, Retry and Play Again
- Checked with the game's own ray test: from every spot the rat can stand on, a shadow is at most 3.6 s away by walking and dropping; next to props and cheese at most 1.9 s. Loose props and stepping blocks were not counted as shade

Not done on Day 2: playtests by people, a Windows build, any audio (the events are there: `NoiseSystem.LoudImpact`, `Homeowner.PhaseChanged`, `GameRun.StateChanged`).

**Rat animation** (2026-11-26)

- 17 Mixamo clips in `Assets/_Game/Art/Animation/Rat`, set up and wired into `RatAnimator.controller` by `Rat / Build Rat Animator`
- Pick up, carry and put down play on the upper body over the normal walk and jump, as the design suggests, so Mixamo's carry-walk clip was not needed
- Pushing, pulling and climbing play as fast as the rat moves and hold still when it stops. The pull-up and push-start clips are cut to their main second
- The body is still the Starter Assets robot; the final rat needs a Humanoid rig to use these clips
- Checked in Play mode with a close-up camera; not play-tested by people

**Feel pass** (2026-11-26)

- Heavy objects: grab any side, push and pull along that side's line until something blocks the object. The old grip stalled because the object copied the rat's speed while the rat was blocked by the object
- Hand IK: hands on the lip when hanging, on the face of a pushed object, around a carried object; carried objects sit centred in front of the chest
- Hanging: the body is 0.16 from the face and low enough for straight arms (`RatClimb` edge settings)
- Camera at about 10 units instead of 22; the homeowner silhouette is smaller, cast at the rat's level and holds still while the rat is hidden
- Scene hand edits made in the Editor on 2026-11-26 (rat climb distance 0.2, table edge zone) were kept as they are

**Animation sync** (2026-11-26)

- One-off actions show the clip frame for the action's own progress (Animator time parameters): catching an edge, pulling up, taking hold of a heavy object, picking up and putting down. The rat steps in to reach an object, the object moves with the hands, and it is let go when it touches the surface
- Moving actions play at the rate that keeps hands and feet planted: rat speed divided by how far the clip travels per second (from its root motion, checked to within 8%)
- Pull-up takes 2.4 s and follows the clip's own path: pull, knee on the top, stand up
- Transitions use fixed durations in seconds

**Animation feel** (2026-11-27)

- Walk plays at moveSpeed / (2 x rat scale), about 3.6x: the planted foot slides about 1 unit/s instead of 3.2 (measured in Play mode)
- Pulling is steady at heavyPullSpeed (0.6) and the pull clip loops at the matching rate (tugs were tried first and replaced the same day)
- End of the pull-up: the clip holds the body about 0.15 units high, so from 80% of the pull-up until the rat stands again the body is lowered until the lower foot rests on the top (soles within 1 cm, measured in Play mode)

**Climbing: root motion and IK** (2026-11-27)

- Climbing up and down a face and shimmying along a lip move the rat by the clips' own root motion (RatClimb.OnAnimatorMove), kept on the face and inside the zone; input sets the playback rate. The catch into a hang follows the catch clip's root path (RatClimb.hangCatchPath, baked), as the pull-up already did
- All climbing clips now carry the body at one height above the rat (centre-of-mass based, Rat / Build Rat Animator). Before, climbing down sat 0.75 units higher than climbing up and the catch ended 0.35 above the hang, so the body jumped between them
- IK: hands on the lip (each keeps its place along it, so shimmying goes hand over hand) and on a climbed face; feet on a climbed face, on a wall under a lip (pantry) and on the ground (steps and props)
- Hang distances fitted to the clips: 0.08 from the lip (was 0.16; the hang clip holds the hands almost straight up), top of a climbable face 1.12 below the top (was 0.95), and a pull-up from a face first closes in to the hang distance. Hands leave the lip at 50% of the pull-up (was 60%)
- A face shorter than the hang (Climb_ChairBack, 0.15 tall) is held under its top instead of above it
- Checked in Play mode on all 11 zones (catch or climb, hang, shimmy, climb down, pull-up, stand): hands within 2 cm of the lip, toes within 1 cm of climbed faces, soles within 3 mm of every top
- Scene fix: Climb_ChairFront's lip was 5 (the table's) on a chair seat at 3, so the rat pulled up into the air and fell; now 3
- Not fixed, level layout: Edge_TableLeft's middle lands on Prop_Cup_Table, so a pull-up there ends standing on the cup

**Slower rat** (2026-11-27)

- Every rat speed x0.75 and every rat action time x4/3: walk 3, push 1.35, pull 0.45, climb 1.2, shimmy 1.5 units/s; acceleration, turning, hide pose and climb snapping to match; pull-up 3.2 s, catch 0.53 s, grab 0.47 s, pick up and put down 1.07 s. Values are on the Rat prefab (and the code defaults); PullUpSeconds in RatAnimationBuilder is 3.2
- Jumping is unchanged (height, gravity, jump-off). Running jumps reach about 1.9 units instead of 2.5, still over the 1.5 gaps
- The clips follow by themselves: walk 2.7x, climb 3.6x, shimmy 10x, push 6.6x, pull 3.5x

### Working on the scene

- `Rat / Add Stealth and UI` adds or refreshes Day 2 in the open scene and keeps hand edits outside the `Stealth`, `UI` and `EventSystem` roots. Anything edited inside those three is rebuilt.
- `Rat / Rebuild RatMechanics Greybox` regenerates the whole kitchen and **discards hand edits**, including the climb zones tuned by hand on the chair and table. Do not run it unless that is wanted.

**UI and audio** (2026-11-28, branch `feature/ui-and-sfx`)

- Title, main menu, settings, tutorial, HUD, win and game over built from the designer's art, laid out at the mockup positions ([UI_IMPLEMENTATION.md](UI_IMPLEMENTATION.md)). Rubik font, per-screen BC7 sprite atlases with mipmaps
- Scene transitions through black for every scene change; the title dives into the rat hole. Tutorial before runs started with Play; win stars by time left
- 169 sourced sound files (CC0 / Pixabay) and a cue-based AudioManager wired to rat actions, impacts, homeowner, run events and UI ([AUDIO_ASSETS.md](AUDIO_ASSETS.md))
- Checked in Play mode with scripted runs and captures at 720p, 1080p, 4K, 21:9 and 4:3; not play-tested by people; sounds not reviewed by ear

## Pending

- Confirm or change the remaining assumptions, A-1, A-5, A-6, A-8, A-10, A-13: [section 18](GAME_DESIGN.md#18-assumption-register)
- Answer the open questions: [section 19](GAME_DESIGN.md#19-open-questions)
- Unchecked items in [TODO.md](TODO.md)

Not provided so far: team size and roles, jam start and deadline.

## Project snapshot

Inspected on 2026-11-24.

| Item | Found |
|---|---|
| Unity | 6000.3.23f1, Editor open and responding to the CLI, no compile failure |
| Unity CLI | 1.0.0-beta.13. Beta.17 is available; update with `unity self-update` if wanted |
| Render pipeline | URP 17.3.0, PC and Mobile tiers |
| Build modules | Windows, Web, Android |
| Scenes | Only `Assets/_Game/Scenes/SampleScene.unity`: camera, light, volume |
| Game folders | Art, Audio, Prefabs and ScriptableObjects exist and are empty |
| Models, animations, game audio | None (inspected 2026-11-24; rat clips added 2026-11-26) |
| Game scripts | None |
| Input | `InputSystem_Actions.inputactions`, default actions |
| Tags and layers | Unity defaults |

### Packages

| Use | Packages |
|---|---|
| Required for this game | Cinemachine 3.1.8, Input System 1.20.1, URP 17.3.0, uGUI 2.0.0 |
| Useful, already there | Timeline 1.8.13, Pipeline 1.0.1 (CLI), Test Framework 1.6.0 |
| Optional, already there | UniTask 2.5.11, LitMotion 2.0.2, Alchemy 2.1.1, UniText 1.0.0 |
| Not needed by the design | AI Navigation 2.0.17 (no pathfinding), 2D feature set, Multiplayer Center, Version Control |
| Missing | Third Person Starter Assets |

Editor tools in `Assets/External Assets`: HueFolders, IntuitiveAudioAdjust, CodePreview, SceneSwitcherPro.

### Removed before this documentation

- `Assets/_Game/_Scripts/Core` (Command, EventBus): **confirmed intentional**
- VContainer from the package manifest: **confirmed intentional**
- A few `ProjectSettings` files may show as modified in git; the difference is line endings only

## Known issues and risks

| # | Issue | Effect | Action |
|---|---|---|---|
| 1 | Starter Assets is not installed. Only the First Person package is cached on this PC | Rat movement cannot start | User imports [v2.0.2](https://assetstore.unity.com/packages/essentials/starter-assets-third-person-character-controller-196526) |
| 2 | The store page lists Starter Assets 2.0.2 for Unity 6000.3 with URP, but does not state its Cinemachine version | Possible compile errors with 3.1.8 | Check straight after import |
| 3 | **Web builds use the Mobile tier by default.** Directional (main light) shadows are enabled there (not tested yet), but with lower resolution (1024, one cascade) and no soft edges. Door and refrigerator lights cast no shadows there | Hiding shadows on web look harder and coarser than on Windows, and the two builds look different | Check early in the web stretch task; raise the web quality tier if needed |
| 4 | URP shadow distance is 50 units, measured from the camera | Distant shadows may disappear when the camera is far back or if the kitchen grows | Check in greybox, and again after any size change |
| 5 | Exposure must be continuous, with 3 s of light and a 2 s limit | Being caught may be rare | See the balance note in [section 10](GAME_DESIGN.md#10-stealth-and-hiding-mechanics) |
| 6 | Faint shadows must be readable in the dark, match the strong ones, and not be confused with shadows from the door and refrigerator light | Players may hide in the wrong place | One light for both strengths; test early in greybox |
| 7 | Every model and sound is made by the team in 3 days; rat clips may come from Mixamo | Largest schedule risk | Placeholder rat, greybox first, P0 clips first |
| 8 | Climbing is the hardest system to make reliable | Could block the level | Prototype on Day 1; marked edges only |
| 9 | Loose physics props can behave unpredictably | Unfair noise | Tune the threshold; place risky props on purpose |
| 10 | Carrying blocks climbing | A cheese without a carry-safe way home makes the level unwinnable | Check each cheese route in greybox |

The Editor console contains a few "No command named ..." errors. They came from mistyped CLI commands during this inspection, not from the project, and can be cleared.
