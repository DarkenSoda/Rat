# Controls and UI

Keyboard and mouse. Rules behind these inputs are in [GAME_DESIGN.md](GAME_DESIGN.md).

## Controls

| Input | On the ground | Holding a heavy object | Climbing |
|---|---|---|---|
| **W** | Move deeper, away from the camera | Push or pull, depending on facing | Climb up, pull up at the top |
| **S** | Move closer to the camera | Push or pull, depending on facing | Climb down |
| **A / D** | Move left / right | Push or pull, depending on facing | Move along the edge |
| **Space** | Jump | Nothing | Jump off backwards |
| **Hold LMB** | Grip what the rat faces (A-10) | Keep holding | Keep holding |
| **Release LMB** | Put down what is carried | Let go | Let go and fall |
| **Arrows (hold)** | Shift the camera a little; Down only when off the floor | Same | Same |

There is no run key and no pause key. The arrow keys only shift the camera (they no longer move the rat); see [GAME_DESIGN.md section 6](GAME_DESIGN.md#6-camera-behavior).

## What hold LMB does

The rat's situation decides, checked in this order:

1. Already holding something: keep holding.
2. Facing a light object in reach: pick it up.
3. Facing a heavy object in reach: grab it.
4. Facing a marked edge or climbable surface with empty hands: grab it.
5. Nothing in reach: nothing happens.

The rat's facing decides first (A-10). The order of 2 to 4 settles what is left.
In the air only 4 applies: the rat catches the first marked edge or surface it reaches.

## What is allowed in each state

| State | Move | Jump | Pick up | Push/pull | Climb |
|---|---|---|---|---|---|
| Empty hands, on the ground | Yes | Yes | Yes | Yes | Yes |
| Empty hands, in the air | Yes | No | No | No | Yes, can catch an edge |
| Carrying | Yes | Yes | No | No | **No** |
| Gripping a heavy object | Facing axis only | No | No | Yes | No |
| Climbing | Climb directions | Backwards, off the surface | No | No | Yes |
| Intro (tutorial), win, lose, menus | No | No | No | No | No |

## Mapping to the existing input asset

`Assets/_Game/Settings/InputSystem_Actions.inputactions`, Player map, as found on 2026-11-24:

| Action | Current binding | Plan |
|---|---|---|
| Move | WASD, arrows, gamepad | Use |
| Jump | Space, gamepad | Use |
| Attack | Left mouse, Enter, gamepad, touch | Becomes **Grip**, left mouse only, needs press and release |
| Look, Interact, Crouch, Previous, Next, Sprint | Various | Not used |

Starter Assets is expected to bring its own input asset. Pick one and remove the other from use, so Space and LMB are not read twice.

## HUD

Visible only during play. Built from the designer's HUD art (2026-11-28); how it is built is in [UI_IMPLEMENTATION.md](UI_IMPLEMENTATION.md).

```text
+----------------------------------------------------------+
|  [cheese 2/5]           [clock 05:42]                    |
|                                                          |
|                                                          |
|                                                          |
|                         (eye)                            |
+----------------------------------------------------------+
```

| Element | Behavior |
|---|---|
| Timer | Clock pill, top centre. Counts down from the run time as mm:ss. Turns red and pulses each second over the last 30 s |
| Cheese counter | Cheese pill, top left. Delivered out of total; the pill bounces on each delivery |
| Eye | Appears only while the kitchen lights are on. Closed when hidden. Opens and fills with continuous exposure; empties at once when hidden |

The HUD mockup also has a hearts pill; it is not shown, because the game has no lives. Control prompts are not part of the HUD.

## Screens

| Screen | Appears | Options |
|---|---|---|
| Title | On start | Start: dives into the rat hole to the main menu |
| Main menu | After the title | Play, Options, Quit |
| Settings | Options on the main menu | Music on/off and volume, Sound Effects on/off and volume, Language (English only), Back or X to close, Quit |
| Tutorial | Before a run started with Play | Find the Cheese, Beat the Time, Stay Hidden; Got it! starts the run |
| Game over | After the lose sequence | Home, Retry |
| Win | After the last delivery | Stars (by time left), Home, Retry |

- Retry starts a fresh run without the tutorial. Play from the main menu always shows the tutorial, which takes the intro's place in the flow ([GAME_DESIGN.md section 12](GAME_DESIGN.md#12-game-flow)); the timer and control start when it closes.
- Home goes back to the main menu.
- Quit is hidden in a web build, on the main menu and in Settings.
- Settings are saved between sessions (PlayerPrefs). Nothing else is saved.
- Every scene change fades through black; Title to main menu zooms into the rat hole first. Details in [UI_IMPLEMENTATION.md](UI_IMPLEMENTATION.md#scene-transitions).

### Menu controls

Mouse, or keyboard and gamepad: arrows / D-pad move between buttons, Enter / Space / A presses, Escape / B closes Settings. On an ON/OFF switch, Left and Right pick a side.

## Lose sequence

```mermaid
flowchart LR
  A[Player loses] --> B[Control locked, HUD hidden]
  B --> C[Circle closes on the rat, outside is dark]
  C --> D[Hold on the rat]
  D --> E[Full black]
  E --> F[Game over menu]
```

- The circle is centered on the rat's position **on screen**.
- The same sequence plays for being caught and for morning.
- Hold time is in the [tunable values](GAME_DESIGN.md#17-tunable-values).
- The HUD hides at the start so the circle reads cleanly.

## Stealth cues outside the HUD

| Cue | Where |
|---|---|
| Footsteps | Audio, warning and leaving phases |
| Homeowner shadow | Projected (URP decal) onto the front (window) wall and everything in front of it (counter fronts and tops, what stands on them), level with the floor so its feet stand on the floor at the wall and at every counter, at the rat's side-to-side position when the visit starts; 16 rats tall on the wall, feet on the floor; stays put until it leaves |
| Faint shadows | World, all game. They show where to hide |
| Kitchen lights and strong shadows | World, while the lights are on |
| Hiding pose | Rat |
