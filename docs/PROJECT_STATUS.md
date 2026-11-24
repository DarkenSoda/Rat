# Project Status

Last updated: **2026-11-25**. Update this file at the end of each jam day.

**Stage:** documentation complete and partly reviewed. No gameplay has been started.

## Completed

- Project inspected with the Unity CLI (read-only)
- Game design clarified in a Q&A; confirmed decisions are in [GAME_DESIGN.md](GAME_DESIGN.md)
- Documentation set written in `docs/`
- Assumptions 14 to 23 reviewed with the user on 2026-11-25 and turned into confirmed rules
- Scale and ceiling light type decided on 2026-11-25. Sizes may still be adjusted by the designers

## Pending

- Confirm or change the remaining assumptions, A-1 to A-13: [section 18](GAME_DESIGN.md#18-assumption-register)
- Answer the open questions: [section 19](GAME_DESIGN.md#19-open-questions)
- Import Third Person Starter Assets v2.0.2 (user)
- Everything in [TODO.md](TODO.md)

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
| Models, animations, game audio | None |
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
| 7 | Every model, clip and sound is made by the team in 3 days | Largest schedule risk | Placeholder rat, greybox first, P0 clips first |
| 8 | Climbing is the hardest system to make reliable | Could block the level | Prototype on Day 1; marked edges only |
| 9 | Loose physics props can behave unpredictably | Unfair noise | Tune the threshold; place risky props on purpose |
| 10 | Carrying blocks climbing | A cheese without a carry-safe way home makes the level unwinnable | Check each cheese route in greybox |

The Editor console contains a few "No command named ..." errors. They came from mistyped CLI commands during this inspection, not from the project, and can be cleared.
