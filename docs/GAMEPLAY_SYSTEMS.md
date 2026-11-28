# Gameplay Systems

What each system is responsible for and how they connect. Rules and numbers are in [GAME_DESIGN.md](GAME_DESIGN.md); this file does not repeat them. Names are descriptive, not class names. Built so far (2026-11-25): everything except Intro, Audio, the main menu and the final animations.

## Systems at a glance

| System | Responsible for | Needs | Tells | GDD |
|---|---|---|---|---|
| Game Flow | Menu, intro, play, win, lose states; locking player control; full restart | Timer, Cheese and Terrier, Exposure | Everything | [12](GAME_DESIGN.md#12-game-flow), [13](GAME_DESIGN.md#13-win-and-lose-conditions) |
| Timer | Counting down the run | Game Flow | Game Flow, UI | [12](GAME_DESIGN.md#12-game-flow) |
| Rat Movement | Walk, jump, gravity, falling, facing | Input | Animation, Camera | [5](GAME_DESIGN.md#5-character-mechanics-and-animations) |
| Grip | Reading LMB and choosing one target: light object, heavy object, edge or surface | Input, Movement | Carry, Push/Pull, Climb | [8](GAME_DESIGN.md#8-object-interaction-system) |
| Carry | Holding and placing one light object | Grip | Movement, Animation | [8](GAME_DESIGN.md#8-object-interaction-system) |
| Push/Pull | Moving a gripped heavy object | Grip | Movement, Animation | [8](GAME_DESIGN.md#8-object-interaction-system) |
| Climb | Hanging, moving along edges, climbing surfaces, pulling up, letting go | Grip | Movement, Animation, Camera | [9](GAME_DESIGN.md#9-climbing-and-platforming) |
| Props and Noise | Loose physics props; deciding when an impact is loud; ignoring cheese | Physics | Homeowner, Audio | [11](GAME_DESIGN.md#11-noise-and-homeowner-behavior) |
| Homeowner | Running one visit at a time: warning, lights on, leaving | Noise | Lighting, Exposure, Audio, UI | [11](GAME_DESIGN.md#11-noise-and-homeowner-behavior) |
| Exposure | Ray check to the ceiling light, terrier safety, continuous exposure count | Homeowner, Rat, Terrier | Game Flow, UI, Animation | [10](GAME_DESIGN.md#10-stealth-and-hiding-mechanics) |
| Cheese and Terrier | Cheese positions, delivery, count, returning lost cheese, terrier safe area | Carry | Game Flow, UI, Exposure | [12](GAME_DESIGN.md#12-game-flow) |
| Camera | Follow, depth zoom, vertical tracking, intro framing | Movement, Climb, Game Flow | - | [6](GAME_DESIGN.md#6-camera-behavior) |
| Animation | Playing the right clip for the rat's state | All rat systems | - | [5](GAME_DESIGN.md#5-character-mechanics-and-animations) |
| UI | HUD, menus, tutorial, win and game over panels, lose circle | Timer, Cheese, Exposure, Game Flow | Game Flow | [CONTROLS_AND_UI.md](CONTROLS_AND_UI.md), [UI_IMPLEMENTATION.md](UI_IMPLEMENTATION.md) |
| Scene Transition | Every scene change: block input, load, fade through black, reveal | Game Flow, UI | UI, Audio | [UI_IMPLEMENTATION.md](UI_IMPLEMENTATION.md#scene-transitions) |
| Audio | Playing sounds for events from the other systems; music; player volume settings | All | - | [15](GAME_DESIGN.md#15-audio-requirements), [Audio](#audio) below |

## How they connect

```mermaid
flowchart LR
  Input --> Movement[Rat Movement]
  Input --> Grip
  Grip --> Carry
  Grip --> PushPull["Push / Pull"]
  Grip --> Climb
  Movement -- bumps --> Props[Props and Noise]
  Carry -- drops --> Props
  PushPull -- drops --> Props
  Props -- loud impact --> Homeowner
  Homeowner -- lights on/off --> Exposure
  Exposure -- caught --> Flow[Game Flow]
  Carry -- cheese --> Terrier[Cheese and Terrier]
  Terrier -- all delivered --> Flow
  Terrier -- safe area --> Exposure
  Timer -- morning --> Flow
  Flow --> UI
  Exposure --> UI
  Timer --> UI
  Terrier --> UI
  Movement --> Camera
  Climb --> Camera
```

Two rules keep this manageable for a jam:

- **Only Grip decides what LMB does.** Carry, Push/Pull and Climb never read the mouse themselves, so they cannot conflict.
- **Only Game Flow ends a run.** Exposure, Timer and Terrier report to it. The first report wins and later ones are ignored.

## State: run

```mermaid
stateDiagram-v2
  [*] --> Title
  Title --> MainMenu: Start (rat-hole dive)
  MainMenu --> Intro: Play
  Intro --> Playing: Got it! (tutorial closed)
  Playing --> Won: all cheese delivered
  Playing --> LoseSequence: caught or morning
  LoseSequence --> GameOver: screen black
  GameOver --> Playing: Retry
  GameOver --> MainMenu: Home
  Won --> Playing: Retry
  Won --> MainMenu: Home
```

The player has control only in Playing. In code: `GameRun.State` (`RunState.Intro` while the tutorial is up; `BeginPlay()` hands over control and starts the timer). `SceneFlow.PlayIntroOnNextRun` is set by Play and read once by GameRun, so Retry skips the tutorial. Title and Main Menu are their own scenes; every scene change goes through `SceneTransition`.

## Session systems

`RatSystems` instantiates `Resources/RatSystems.prefab` before the first scene loads and keeps it for the whole session. It holds:

| Component | Job |
|---|---|
| `SceneTransition` | `Load(scene, outro)` and `Reload()`: input blocked, next scene loaded with activation held, fade to black (or a custom outro such as the title dive), switch, fade in. Requests during a transition are ignored. Events: `Started`, `Revealing`, `Finished` |
| `AudioManager` | Pooled AudioSources for all sound cues, two music sources that crossfade, music ducking, player volumes from `AudioPrefs` |

Any scene can be played straight from the Editor and still gets both.

## Audio

Sounds are `SfxCue` assets (clips plus level, pitch spread, 2D/3D, cooldown and voice limit) in `Assets/_Game/Audio/Cues/`, built by `Rat / Audio / Build Audio` (`RatAudioBuilder`, the one place where levels are set). Code plays cues through `AudioManager`, never clips. The cooldown and voice limit per cue stop repeated events from stacking. A cue picks a random clip, never the same one twice in a row; with **Alternate** on it takes turns between the first and second half of its clips (the rat's steps: heavier foot, lighter foot).

Audio listens to the other systems; no gameplay system calls audio, except `RatController` raising a `Footstep` event from its animation event.

| Component | Where | Listens to | Plays |
|---|---|---|---|
| `RatAudio` | Rat prefab | Rat state: `Grounded`, `RatGrip.Held` / `HeavyReady` / pick-up and put-down progress, `HeavyIntent`, `RatClimb.CurrentMode`, `RatHidePose.Hiding`, `RatController.Footstep` | Steps (falls back to distance if the walk sends no events), jump, land, squeaks, pick up, put down, heavy grab, drag loop, climb scratches, hide rustle |
| `ImpactAudio` | RatMechanics `Audio` | `NoiseSystem.Impact` (every impact after the start grace) | Light / medium / heavy set for the prop's `NoiseMaker.material`; crack / shatter layer for glass and ceramic at loud speed |
| `HomeownerAudio` | RatMechanics `Audio` | `Homeowner.PhaseChanged`, `PhaseProgress`, `HomeownerShadow.stepRate` | Footsteps on the shadow's step beat (wood far, tile near, getting louder / quieter), light switch on / off, music duck during a visit |
| `GameplayAudio` | RatMechanics `Audio` | `GameRun.StateChanged`, `Delivered`, `TimeLeft` | Delivery chime and nibble, ticks over the last 30 s, caught sting or morning rooster and birds, win jingle, game over stinger, fridge-hum ambience |
| `SceneMusic` | Each scene | Scene start | Its track; the same track keeps playing across scenes, a different one crossfades |
| `UIButtonFeel`, `UIPopup`, `SegmentedToggle`, `SliderSound`, `StarRow`, `TitleScreen` | UI | UI events | Shared `UiSounds`: hover, click, confirm, back, toggle on/off, slider tick, popup open/close, dive whoosh, star chimes |

New events added for audio: `NoiseSystem.Impact`, `RatController.Footstep`. New field: `NoiseMaker.material` (set from the object's name by the scene builder).

## State: rat

```mermaid
stateDiagram-v2
  [*] --> Locked
  Locked --> Grounded: control given
  Grounded --> Airborne: jump or walk off
  Airborne --> Grounded: land
  Grounded --> Gripping: LMB on heavy object
  Gripping --> Grounded: release LMB
  Grounded --> Climbing: LMB on edge or surface, hands empty
  Airborne --> Climbing: LMB on edge or surface, hands empty
  Climbing --> Airborne: release LMB or jump off
  Climbing --> Grounded: pull up or reach the floor
  Grounded --> Locked: win or lose
```

- **Carrying** is a flag on Grounded and Airborne, not a separate state. It blocks Gripping and Climbing.
- **Locked** can be entered from any state when the run ends.
- **Hiding** is a pose over Grounded, not a state. It never blocks input.

## State: homeowner

```mermaid
stateDiagram-v2
  [*] --> Asleep
  Asleep --> Warning: loud impact
  Warning --> LightsOn: warning over
  LightsOn --> Leaving: light time over
  Leaving --> Asleep: gone
```

Noise is accepted only in Asleep. A run ending stops the visit.

## Fit with Starter Assets

To be verified after import. The package is not in the project yet.

| Need | Expected from Starter Assets | To build or change |
|---|---|---|
| Walk, jump, gravity, ground check | Yes | Tune for a tiny rat; remove sprint |
| Movement direction | Camera-relative | Works with a fixed camera direction; confirm W/S is depth |
| Camera | Mouse-controlled | Replace with the automated camera; ignore Look input |
| Input asset | Brings its own | Keep one input asset only, see [CONTROLS_AND_UI.md](CONTROLS_AND_UI.md#mapping-to-the-existing-input-asset) |
| Bumping props | Not by default: a Unity CharacterController does not push rigidbodies on its own | Build, or check for an included push helper |
| Carry, push/pull, climb | No | Build |
| Cinemachine 3 | Unknown | Check that it compiles and works with 3.1.8 |

## Fit with Cinemachine 3

| Need | Candidate approach |
|---|---|
| Horizontal and vertical follow with damping | One `CinemachineCamera` with screen-space composition and damping |
| Depth zoom | Change camera distance or field of view from the rat's depth |
| Intro | A second camera and a blend, optionally driven by Timeline |

## Technical note for jumping off a climb

LMB is usually still held when Space is pressed. Grip must ignore the surface the rat just left for a moment, or the rat would grab it again at once and the jump would cancel itself.

## Technical notes for the stealth check

- The same light must create the visible shadows **and** be the target of the rays, or the player will see one thing and the game will decide another.
- The ceiling light is one angled directional light, used as the URP main light. Its direction is the same everywhere, so every ray goes the same way.
- The ceiling and any wall between the light and the kitchen must not cast shadows or block the rays, or the whole kitchen counts as hidden.
- Shadows stay faintly visible all game. Simplest candidate: keep the same light on at very low strength and raise it during a visit, so faint and strong shadows always match.
- The low-strength light never counts for exposure. Homeowner decides when exposure counts, not the light's brightness.
- Rays must ignore the rat itself and whatever it carries.
- Web shadow quality is lower: see [PROJECT_STATUS.md](PROJECT_STATUS.md#known-issues-and-risks).

## Technical note for scale

The sizes are working values and may change when models arrive. Keep speeds, jump height, reach, ray points, impact threshold and camera ranges as editable settings, so a size change means retuning, not rewriting.
