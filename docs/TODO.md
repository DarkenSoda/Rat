# TODO

Priorities: **P0** = the game does not work without it. **P1** = part of the confirmed design. **P2** = stretch or polish.
Tasks are grouped by system, not by person, because team roles were not specified. Each system links back to [GAME_DESIGN.md](GAME_DESIGN.md).

## Day plan

| Day | Target by the end of the day |
|---|---|
| 1 | Greybox kitchen. Rat walks, jumps, carries cheese home. Camera follows. Climbing prototype works |
| 2 | Noise, homeowner, hiding and losing work. Push/pull works. Full level is playable in greybox |
| 3 | Final art, animation, audio, intro, menus, balance, Windows build. No new mechanics after midday |

## Before anything else

- [ ] **P0** Review the assumptions ([section 18](GAME_DESIGN.md#18-assumption-register)), especially A-3. Done for A-2, A-3, A-4, A-7, A-9, A-11, A-12; still open: A-1, A-5, A-6, A-8, A-10, A-13
- [ ] **P0** Share the working scale with the modellers: rat 1 unit, countertop about 6 rats
- [x] **P0** Import Third Person Starter Assets v2.0.2 (user), check it compiles with Cinemachine 3.1.8 and URP
- [x] **P0** Choose one input asset and set up Move, Jump and Grip
- [x] **P0** Commit the intended removal of `Core` and VContainer
- [x] **P1** Create a game scene; stop using `SampleScene` as the only scene in the build list

## Rat movement

- [x] **P0** Adapt the controller: four directions, jump, falling, one speed
- [x] **P0** Fix jump height, jump distance and speed, then write them in the tunable values
- [x] **P0** Bump loose props with physics

Done when: the rat crosses a greybox kitchen and its jump reach is known and stable.

## Camera

- [x] **P0** Follow left/right with damping
- [x] **P1** Depth zoom: deeper = in, closer = out
- [x] **P1** Vertical tracking while climbing
- [x] **P1** Keep the rat and nearby objects in view at the edges of the kitchen

Done when: nobody loses sight of the rat during a full run.

## Grip and objects

- [x] **P0** Grip: hold LMB, choose one target, release
- [x] **P0** Carry and place one light object
- [x] **P1** Push and pull a heavy object
- [x] **P1** Stepping blocks: placed objects can be stood on
- [x] **P1** A heavy object that opens a path

Done when: every grip in [CONTROLS_AND_UI.md](CONTROLS_AND_UI.md#what-is-allowed-in-each-state) behaves as listed.

## Climbing

- [x] **P0** Marked edges: grab, hang, pull up, let go
- [x] **P0** Marked surfaces: climb up and down
- [x] **P1** Move along edges
- [x] **P1** Jump off backwards with Space, and catch another edge in the air
- [ ] **P1** Decide O-3 (faces that point left or right)

Done when: chair to table, drawers to counter, and shelf to shelf can all be done repeatedly without getting stuck.

## Cheese, terrier, timer

- [x] **P0** Cheese as a silent light object
- [x] **P0** Terrier: auto-deliver and count
- [x] **P0** Countdown timer
- [x] **P1** Terrier counts as hidden
- [x] **P1** Return lost cheese to its start (A-8)

## Noise, homeowner, hiding

- [x] **P0** Loud impact detection with a threshold; cheese excluded
- [x] **P0** Homeowner visit: warning, lights on, leaving; new noise ignored
- [x] **P0** Angled directional ceiling light with readable shadows; the ceiling must not block it
- [x] **P0** Ray check and continuous exposure
- [x] **P0** Faint shadows all game that match the strong ones
- [x] **P1** Homeowner shadow on the back wall, always in view
- [ ] **P1** Tune impact threshold and warning time in playtests (F1 shows the stealth readout; values are on `Stealth` in the scene)

Done when: a tester can say why they were caught or safe.

## Game flow and UI

- [x] **P0** Win and lose conditions, full restart
- [x] **P0** HUD: timer, and the eye while the lights are on
- [x] **P1** HUD: cheese counter (A-11)
- [x] **P1** Title, main menu, settings, tutorial, game over and win screens from the designer's art (2026-11-28, [UI_IMPLEMENTATION.md](UI_IMPLEMENTATION.md))
- [ ] **P1** 3D kitchen as the title and main menu background, seen from different angles, replacing the solid placeholder colour (camera clear colour `#844131`). The title's rat-hole dive should then also move that camera into the hole
- [ ] **P2** Designer: re-export tutorial picture `Tutorial Screen/Asset 18` without the painted "05:00" (a patch with live "07:00" covers it today)
- [ ] **P2** Language dropdown: only English until Localization is added
- [x] **P1** Lose sequence with the closing circle
- [ ] **P1** Intro sequence, control handed over at the end

## Level

- [x] **P0** Greybox of all zones with working connections
- [x] **P0** 5 cheese locations, each with a carry-safe way home
- [x] **P0** A reachable shadow near every likely noise spot
- [x] **P1** Loose props placed where they create real risk

Done when: all 5 cheese can be returned inside the run time by someone who knows the level.

## Art and animation (made by the team; rat clips may come from Mixamo)

- [ ] **P0** Rat model and humanoid rig
- [x] **P0** Clips: idle, walk, jump, fall, land, carry, climb. Idle to land are Starter Assets, the rest Mixamo (`Rat / Build Rat Animator`)
- [x] **P1** Clips: push, pull, edge movement, pull up, jump off backwards, hiding, intro. Intro clips are imported but play nowhere until the intro sequence exists
- [ ] **P1** Kitchen set, cheese, terrier, homeowner silhouette
- [ ] **P1** Night lighting (door, refrigerator) and kitchen-light look
- [ ] **P2** Extra decoration and set dressing

Until the rat is ready, use a placeholder character so gameplay work is not blocked.

## Audio (sourced, see [AUDIO_ASSETS.md](AUDIO_ASSETS.md))

- [x] **P0** Impact sounds and homeowner footsteps
- [x] **P1** Light switch, cheese, rat actions, menus, win and lose
- [x] **P1** Night ambience and background music
- [ ] **P1** Listen to every sound group by ear and swap or retune cues (picks were chosen by measurement, not by ear); levels live in `RatAudioBuilder`

## Build

- [ ] **P0** Windows build tested on another PC
- [ ] **P2** Web build: fix the shadow issue in [PROJECT_STATUS.md](PROJECT_STATUS.md#known-issues-and-risks), check performance, hide Quit

## If time runs out

Proposed order of cuts. **Each needs team approval first**, because most of these are in the confirmed design.

1. Web build (already a stretch goal)
2. Extra set dressing
3. Stepping blocks (keep carrying for cheese and clearing)
4. Intro reduced to a short camera move
5. Jumping off backwards (keep letting go)
6. Moving along edges (keep grab and pull up)

Never cut: carry cheese home, noise, hiding, timer.
