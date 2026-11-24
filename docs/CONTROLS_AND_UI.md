# Controls and UI

Keyboard and mouse. Rules behind these inputs are in [GAME_DESIGN.md](GAME_DESIGN.md).

## Controls

| Input | On the ground | Holding a heavy object | Climbing |
|---|---|---|---|
| **W** | Move deeper, away from the camera | Push or pull, depending on facing | Climb up, pull up at the top |
| **S** | Move closer to the camera | Push or pull, depending on facing | Climb down |
| **A / D** | Move left / right | Push or pull, depending on facing | Move along the edge |
| **Space** | Jump | Nothing (A-5) | Jump off backwards |
| **Hold LMB** | Grip what the rat faces (A-10) | Keep holding | Keep holding |
| **Release LMB** | Put down what is carried | Let go | Let go and fall |

There is no run key, no pause key and no camera control.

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
| Intro, win, lose, menus | No | No | No | No | No |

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

Visible only during play.

```text
+----------------------------------------------------------+
|  cheese 2/5                                        5:42  |
|                                                          |
|                                                          |
|                                                          |
|                         (eye)                            |
+----------------------------------------------------------+
```

| Element | Behavior |
|---|---|
| Timer | Counts down from the run time to 0:00 |
| Cheese counter | Delivered out of total (A-11) |
| Eye | Appears only while the kitchen lights are on. Closed when hidden. Opens and fills with continuous exposure; empties at once when hidden |

Positions are only a sketch. Control prompts are not part of the HUD.

## Screens

| Screen | Appears | Options |
|---|---|---|
| Main menu | On start | Play, Quit |
| Game over | After the lose sequence | Retry, Main Menu |
| Win | After the last delivery | Play Again, Main Menu |

Retry and Play Again start a fresh run without the intro (Play Again: A-11). Play from the main menu always shows the intro. Quit has no use in a browser and should be hidden in a web build.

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
| Homeowner shadow | On the back wall behind the rat, always in view |
| Faint shadows | World, all game. They show where to hide |
| Kitchen lights and strong shadows | World, while the lights are on |
| Hiding pose | Rat |
