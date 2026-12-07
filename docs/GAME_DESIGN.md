# Game Design Document

Working title: **Rat** (see [O-1](#19-open-questions)). Scope: 3-day game jam.

**How to read this document**

| Marking | Meaning |
|---|---|
| Plain text | Confirmed, from the brief or the design Q&A of 2026-11-24 and 2026-11-25 |
| **[A-n]** | Assumption. Reasonable default, not confirmed. Listed in [section 18](#18-assumption-register) |
| **[O-n]** | Open question. Nobody has decided yet. Listed in [section 19](#19-open-questions) |

This file is the only place that defines rules and numbers. Other documents link here.
Numbers marked "tunable" are starting values and live in [section 17](#17-tunable-values).

---

## 1. Game overview and concept

A 2.5D adventure and stealth game. The player is a tiny humanoid rat living in a kitchen.
At night the rat leaves its terrier, explores the kitchen, finds cheese, and carries it home before morning.
The homeowners are asleep. Noise wakes them, the lights come on, and the rat must be in a shadow.

- **Inspiration:** Little Nightmares and Reanimal, for scale and mood only.
- **Art direction:** cozy, warm and detailed, with tension coming from light and stealth.
- **Player fantasy:** being very small in a familiar place that is far too big.

**Design pillars, in priority order**

1. Explore the kitchen as a tiny rat.
2. Walk, jump, climb and interact with objects.
3. Collect and carry cheese.
4. Avoid noise and hide in shadows.
5. Return the cheese to the terrier before morning.

## 2. Core gameplay loop

1. Leave the terrier and look for a cheese piece.
2. Reach it by jumping, climbing, moving heavy objects, or placing light objects as steps.
3. Pick it up. Hands are now full, so climbing is off.
4. Find a way home by walking, jumping and dropping down.
5. Enter the terrier. The cheese is delivered.
6. Repeat until all 5 are home or time runs out.

If something falls and hits hard at any point, the homeowner comes. The player has a short warning to reach a hiding place, waits out the light, then continues.

The tension comes from three things pulling against each other: the timer (hurry), loose props (be careful), and full hands (the way out is not the way in).

## 3. Main character

- A small humanoid rat that walks upright.
- Proportions and movement reference: Jerry from *Tom and Jerry*. **Reference only.** The rat is an original character with its own design.
- Tiny compared to the kitchen. Working scale: the rat is 1 Unity unit tall and the countertop is about 6 rats tall. Designers may adjust both later to suit the models.
- One movement speed. No run key.
- Safe in falls: no damage and no noise from any height.

## 4. Player controls

| Input | Action |
|---|---|
| WASD | Move. Also push/pull direction and climb direction |
| Space | Jump. While climbing: jump off backwards |
| Left mouse (hold) | Grip: carry light objects, grab heavy objects, grab edges and climbable surfaces |
| Arrow keys (hold) | Shift the camera a little (see [section 6](#6-camera-behavior)). Arrows do not move the rat |

Hold LMB to grip, release to let go. There is no toggle.
Full context rules, the input-by-state table and UI are in [CONTROLS_AND_UI.md](CONTROLS_AND_UI.md).

## 5. Character mechanics and animations

### Mechanics

| Mechanic | Rule |
|---|---|
| Move | A/D left and right, W away from the camera, S toward the camera |
| Jump | Space, from the ground. Allowed while carrying. While climbing, Space jumps off backwards |
| Carry | Hold LMB on a light object. One object at a time. Walk and jump only |
| Push / pull | Hold LMB on a heavy object and move. See [section 8](#8-object-interaction-system) |
| Climb | Hold LMB on a marked edge or surface with empty hands. See [section 9](#9-climbing-and-platforming) |
| Fall | Letting go, walking off an edge, or jumping down. Always safe and silent |
| Hide | No button. Happens by standing in shadow. See [section 10](#10-stealth-and-hiding-mechanics) |

The rat's own footsteps, jumps and landings make no noise that can wake the homeowner.

### Animation list

| Group | Clips |
|---|---|
| Locomotion | Idle, walk (blends with speed; a run-style scurry only if the single speed needs it) |
| Air | Jump start, in air / falling, land |
| Light objects | Pick up, carry idle, carry walk, put down |
| Heavy objects | Grab, push, pull |
| Climbing | Edge grab / hang, move along edge, climb up, climb down, pull up onto a surface, jump off backwards |
| Stealth | Hiding pose |
| Intro | Cutscene: the family sits at the table (seated idle); the children ask for cheese (asking, clapping); the rat stands up, walks out and looks around. Mixamo clips on the MOUSE character, in Art/Animation/Intro; the walk out is the rat's own gameplay walk, at its gameplay speed (changed 2026-12-07) |

Tip: carry clips can be an upper-body layer over the normal locomotion and jump clips, which avoids separate carry-jump animations.

## 6. Camera behavior

Automated with Cinemachine. Side-scroller feel with a front-facing perspective. The only player control is a small look shift with the arrow keys (added 2026-12-06 at the user's request).

| Rat does | Camera does |
|---|---|
| Moves left / right | Follows horizontally |
| Moves deeper (W) | Eases **in** slightly |
| Moves closer (S) | Eases **out** slightly, showing more kitchen |
| Climbs up / down | Follows vertically to show what is above or below |
| Intro | Cutscene shots: the family at the table inside the terrier, the rat leaving, the opening from the kitchen, then a wide view of the whole kitchen (all five cheese pieces in view, no markers) while the rat looks around, then back to the play camera. Player has no control |

All motion is smooth and damped. The rat and nearby interactive areas must stay visible.

**Arrow-key look (confirmed 2026-12-06).** While an arrow is held the view slides up to about 2 rat heights that way; on release it glides back to the rat. Up, Left and Right shift only as far as nothing (furniture, a wall, the kitchen ends, the ceiling) blocks the camera. Down works only while the rat is up off the kitchen floor (on furniture or climbing), and also stops at anything below the camera. No shift during the intro or after the run ends.

**Landing shake (added 2026-12-06 at the user's request).** When the rat lands after dropping from a height, the view jolts briefly (mostly up and down, gone in under half a second). Longer drops jolt harder. It is camera feel only: falls stay safe and silent (section 3), and the shake changes nothing in play. Starting values (not play-tested): no shake below a drop of 3 rat heights, full strength from 8 rat heights. Letting go of a climb counts as a drop from where the rat let go; climbing down does not.

## 7. Kitchen environment and level design

The whole game takes place in one interconnected kitchen.

### Contents

Tables and chairs, countertops, cabinets and drawers, shelves, plates and plate holders, jars and jar holders, cutlery and utensils, food and small props, a partially opened refrigerator, and other typical kitchen props.

### Zones and connections

| Zone | Main way in |
|---|---|
| Floor and terrier | Start area |
| Table | Climb a chair, jump to the table |
| Countertop | Climb drawers |
| Wall shelves | Climb or jump from a nearby surface; jump from shelf to shelf |
| Refrigerator | Climb onto it and explore its shelves |
| Blocked area | Open a path by moving or dropping a heavy object |

The terrier opening is at floor level.

Proposed cheese placement: one each on the table, the countertop, the wall shelves, the refrigerator, and the blocked area **[A-13]**.

### Level rules that follow from the mechanics

- Every cheese needs a **carry-safe way home**: walking, jumping and dropping only. Cheese may be dropped to a lower level safely because it is silent.
- Every likely noise spot needs a shadow the rat can reach within the warning time.
- Heavy objects that must be dropped need a hiding place nearby, because the drop is loud.
- Anything placeable as a step must be recoverable, or the route must not depend on it alone.
- Jump height and distance must be fixed before the level is laid out.

## 8. Object interaction system

All interaction uses hold LMB. When several things are in reach, the rat grips the one it faces **[A-10]**; if that is still unclear, light objects come first, then heavy objects, then edges. Objects are gripped from the ground only. Holding LMB in the air catches the first marked edge or surface the rat reaches.

### Lightweight objects

- Pick up, hold and carry. One at a time.
- Release LMB to put it down in front of the rat **[A-6]**. No throwing.
- Uses: **cheese**, **clearing** noisy props off a path, and **stepping blocks** or small bridges to reach new places.

### Heavy objects

- Hold LMB to grab, then WASD to push or pull depending on facing and movement direction.
- The rat can grab any side. Moving toward the object pushes it, away pulls it, along the line of the grabbed side, as far as the space allows: it stops when the object or the rat would hit something. Slower than walking, and no jumping while gripping.
- Bumping a heavy object without gripping it does not move it.
- Some must be moved, or pushed off an edge, to open a path. A hard landing is noise.

## 9. Climbing and platforming

- Designers mark **edges** (hang, move along, pull up) and **climbable surfaces** such as drawer fronts or chair legs (climb up and down). Nothing else can be climbed.
- Hands must be empty. Releasing LMB during a climb means falling.
- W climbs up, or pulls up at the top. S climbs down. A/D move along the edge.
- Space jumps off backwards, away from the surface. With LMB held, the rat can then catch another marked edge or surface.
- How A/D should feel on faces that point left or right is open **[O-3]**.

Platforming is jumping between chairs, table, counters and shelves, combined with climbs and placed objects.

## 10. Stealth and hiding mechanics

Hiding matters only while the kitchen lights are on. Light from the refrigerator and the door never exposes the rat.

**Shadows.** The hiding shadows are **faintly visible in the dark for the whole game** and become strong when the kitchen lights turn on. The player can plan hiding places before and during the warning. The faint and the strong shadows must be the same shadows, in the same places.

**Hidden check.** One main shadow-casting ceiling light, made with an **angled directional light**, so all hiding shadows fall the same way. Rays go from the rat's body toward that light. If objects block them, the rat is hidden. Moved objects create real hiding places, but whatever the rat is carrying does not shield it. Starting rule: 3 body points (head, chest, feet), hidden when at least 2 are blocked.

**Exposure.** Counted as **continuous** time in the light. At 2 seconds the rat is noticed and the player loses. Reaching shadow resets the count to zero.

**Terrier.** Being inside always counts as hidden.

**While busy.** The rat can be hidden while carrying or climbing; the same check applies.

**Feedback**

- The faint shadows show where to hide before the lights turn on.
- HUD eye: appears only while the lights are on. Fills during exposure, closes when hidden.
- The rat takes a hiding pose automatically when it stands still in shadow during a visit; moving breaks the pose.

> **Balance note (rule unchanged).** With about 3 s of light and a continuous 2 s limit, the rat is caught only if unbroken exposure starts within the first second of light. One touch of shadow after that makes the rest of the visit safe. If playtests feel too easy, change the light duration or the exposure limit first.

## 11. Noise and homeowner behavior

### Noise

- Small props are loose physics objects. Bumping pushes them.
- Noise happens when an object **hits something harder than a set impact speed**. This covers jars, forks, knives, plates and other small props, dropped or knocked stepping blocks, and heavy objects.
- Gently putting something down, or a tiny drop, is silent.
- **Cheese is always silent.**

### Homeowner visit

The homeowner is never seen. They exist as footsteps, a shadow and the light switch.

| Phase | Length | What happens |
|---|---|---|
| 1. Asleep | - | Listening for noise |
| 2. Warning | about 4 s | Footsteps approach. The homeowner's shadow appears on the back wall **behind wherever the rat is**, so it is always in view. While the rat is hidden the shadow holds still; it follows again when the rat is exposed |
| 3. Lights on | about 3 s | Kitchen lights on, faint shadows become strong, the eye appears, exposure counts |
| 4. Leaving | about 2 s | Lights off, homeowner walks away. Back to phase 1 |

New noise during phases 2 to 4 is ignored.

## 12. Game flow

1. **Title, then main menu.** Start dives into the rat hole to the main menu: Play, Options (settings), Quit.
2. **Intro (confirmed 2026-12-07).** First the intro cutscene: inside the terrier the rat sits at the table with its four children; one after another each child asks for cheese (a chat cloud with a cheese picture over each child, in turn). The rat stands up, its chair sliding back from the table, and walks out through the opening (its normal gameplay walk, no sneaking; changed 2026-12-07), turning its head to check the kitchen is empty; meanwhile the camera pulls back over the whole kitchen, then returns to the rat. The cutscene cannot be skipped by any key, click or gamepad button (changed 2026-12-07). Then the tutorial screen (find the cheese, beat the time, stay hidden), closed with "Got it!". No player control in either. Play from the main menu always shows both; Retry skips both.
3. **Play.** Control and the timer start together **[A-1]**, when the intro ends. The timer keeps running during homeowner visits.
4. **Cheese delivery.** Walking into the terrier while holding cheese delivers it automatically.
5. **End.** Win screen or lose sequence.

If cheese leaves the playable area it returns to its start position **[A-8]**.

## 13. Win and lose conditions

**Win:** all 5 cheese pieces returned before the timer reaches zero. The run ends at the fifth delivery, even during a visit. Win screen: Home, Retry. Retry skips the intro.

**Win stars** (decided 2026-11-28): the win screen shows 1 to 3 stars from the time left at the fifth delivery: 3 stars with at least 3:00 left, 2 with at least 1:30, otherwise 1. They are shown only; nothing else uses them. The game over screen shows three empty stars.

**Lose, either of:**

- Morning arrives (timer at 0:00) before all 5 are returned.
- The rat is exposed for 2 continuous seconds while the kitchen lights are on.

**Lose sequence, same for both**

1. A circle closes in on the rat while everything outside it goes dark.
2. It holds on the rat for a few seconds (about 2 s to start).
3. The whole screen goes black.
4. The game over menu appears: Home, Retry.

**Retry** restarts the whole run: fresh timer, all 5 cheese back in place, intro skipped. There are no checkpoints.

## 14. Art direction and atmosphere

- Cozy, warm, detailed and inviting kitchen. Readable silhouettes at rat scale.
- The kitchen starts partially dark, with small light from a **partially opened door** and a **partially opened refrigerator**.
- Hiding shadows stay faintly visible in the dark and become strong in the kitchen light.
- Guideline: the shadows cast by the door and refrigerator light should not be mistaken for hiding shadows.
- Guideline: the kitchen light should contrast clearly with the night look, and its shadows should be large and easy to read, because they are gameplay.
- Lighting and stealth situations create the tension.

## 15. Audio requirements

| Sound | Needed for |
|---|---|
| Falling / impact, per material (glass, metal, ceramic, wood) | Noise event. Must be clearly recognizable |
| Homeowner footsteps, approaching and leaving | Warning and leaving phases. Main gameplay cue |
| Light switch on / off | Lights phase |
| Cheese pick-up and delivery | Progress feedback |
| Rat actions: footsteps, jump, land, grab, drag heavy object | Character feel only. Never wakes the homeowner |
| Menu buttons, lose sequence, win | Screens |
| Night kitchen ambience | Atmosphere. Removed: the fridge-hum loop sounded like static under the music |
| Background music | Atmosphere |

**Implemented 2026-11-28** with sourced, license-checked files (CC0 and Pixabay Content License): every row above, plus UI sounds, the rat-hole whoosh, a "caught" sting, a morning rooster with birds, last-30-seconds clock ticks and win-screen star chimes. Files, sources and licenses: [AUDIO_ASSETS.md](AUDIO_ASSETS.md). How sounds are triggered: [GAMEPLAY_SYSTEMS.md](GAMEPLAY_SYSTEMS.md#audio).

- Music is cozy lo-fi: one track for the title and menu, one for play. It ducks during a homeowner visit so the footsteps, the main cue, are clear.
- The homeowner's steps are synced to the wall shadow's walk and get louder as they approach (wooden hallway, then the kitchen's hard floor).
- Props never break. A loud impact on glass or ceramic adds a crack / shatter layer to its impact sound (decided 2026-11-28).
## 16. Required assets and Unity tools

All models, rigs and textures are **made by the team**. Rat animation clips may come from **Mixamo** (decided 2026-11-26). UI art comes from the team's designer. Audio is sourced from free libraries with verified licenses (decided 2026-11-28, see [AUDIO_ASSETS.md](AUDIO_ASSETS.md)). The UI font is Rubik (SIL Open Font License).

| Asset | Notes |
|---|---|
| Rat model and rig | Humanoid rig is recommended so it fits the Starter Assets animator |
| Rat animations | See [section 5](#animation-list). Mixamo clips allowed |
| Kitchen set | See [section 7](#contents) |
| Cheese, terrier | Cheese must be readable from a distance in the dark |
| Homeowner shadow | A silhouette only, no character model |
| UI art | Delivered 2026-11-28 for title, main menu, settings, tutorial, HUD, win and game over ([UI_IMPLEMENTATION.md](UI_IMPLEMENTATION.md)). The eye is still the placeholder |
| Audio | Done 2026-11-28, see [section 15](#15-audio-requirements) |

| Tool | Role | State |
|---|---|---|
| Unity 6000.3.23f1, URP 17.3.0 | Engine and renderer | In project |
| Third Person Starter Assets v2.0.2 | Starting point for the rat controller | **Not in project**; user imports it |
| Cinemachine 3.1.8 | Camera | In project |
| Input System 1.20.1 | Input | In project |
| Timeline 1.8.13 | Not used: the intro cutscene is a script (IntroCutscene) with Cinemachine shots | In project |
| Unity CLI | Project inspection and verification | Working |

Starter Assets does not cover climbing, carrying, push/pull or 2.5D rules. Those must be built. No other packages are needed; see [PROJECT_STATUS.md](PROJECT_STATUS.md) for what is installed.

**Platform:** Windows is the main build. Web is a stretch goal.

## 17. Tunable values

| Value | Start | Status |
|---|---|---|
| Run time | 7:00 | Confirmed starting value. The UI mockups show 5:00; 7:00 stays (confirmed 2026-11-28) |
| Win stars | 3 stars at 3:00 left or more, 2 at 1:30 or more, else 1 | Chosen 2026-11-28 (`GameRun.threeStarTimeLeft`, `twoStarTimeLeft`), not play-tested |
| Cheese pieces | 5, all required | Confirmed |
| Warning before lights | about 4 s | Confirmed starting value |
| Lights on | about 3 s | Confirmed |
| Exposure limit | 2 s continuous | Confirmed |
| Leaving phase | about 2 s | Confirmed |
| Circle hold on rat | about 2 s | Confirmed |
| Body points / blocked needed | 3 (at 0.1, 0.5 and 0.9 units) / 2 | Confirmed. Heights set on Day 2 |
| Hard impact speed | 4.5 units/s (a free fall of about 1 unit) | Set on Day 2, not play-tested by people yet |
| Landing shake | From a 3 rat-height drop (full at 8), up to 0.4 rat heights for 0.45 s (made stronger 2026-12-06) (`RatCameraRig` shake fields) | Set 2026-12-06, not play-tested |
| Move speed | 3 units/s (was 4) | Set on Day 1, play-tested 2026-11-25; 25% slower on 2026-11-27, with every rat speed and action time |
| Jump height | 1.5 units | Set on Day 1, play-tested 2026-11-25 |
| Jump distance | about 1.9 units at the slower walk (was 2.5; level gaps are at most 1.5). Jump height and gravity unchanged | Set on Day 1, play-tested 2026-11-25; distance follows the walk since 2026-11-27 |
| Heavy object speed | Push 1.35 units/s (walking is 3). Pull 0.45 units/s, steady | Push confirmed rule (slower than walking), value set on Day 1 and 25% slower on 2026-11-27. Pull chosen 2026-11-27, not play-tested by people yet |
| Camera distance | about 10.5 units at the front, 8.5 when the rat is deepest | Chosen 2026-11-26 (was 22 / 18); not play-tested by people yet |
| Pull-up onto a ledge | about 3.2 s (2.4 before 2026-11-27, 0.5 before 2026-11-26) | Chosen 2026-11-26; the rat climbs over and stands up slowly |
| Climb, shimmy and push speeds | unchanged; animations play faster to match (about 3.6x climbing, 6.6x pushing, 10x shimmying). Climbing and shimmying move the rat by the clips' own root motion at those speeds | Chosen 2026-11-26; root motion 2026-11-27 |
| Walk animation | the walk clip only, played about 2.7x so the feet keep up with 3 units/s (no run clip) | Chosen 2026-11-27 |
| Pull animation | the pull clip loops without stopping at the rate that matches 0.45 units/s (about 3.5x) | Chosen 2026-11-27 (tugs tried the same day, replaced) |
| Rat height | 1 unit | Confirmed starting value, may change with the models |
| Countertop height | about 6 rats | Confirmed starting value, may change with the models |
| Ceiling light angle | 50 degrees down, from the front right (shadows fall back and left) | Set on Day 2, not play-tested by people yet |
| Faint shadow strength | night light 0.28, kitchen light 1.5 | Set on Day 2, not play-tested by people yet |

## 18. Assumption register

Approving the documentation plan did not turn these into confirmed decisions. Strike or confirm them here.
A-2, A-3, A-4, A-7, A-9, A-11 and A-12 were confirmed as written on 2026-11-25. The others are still open.

| ID | Assumption |
|---|---|
| A-1 | The timer starts when control is handed over and keeps running during homeowner visits |
| A-2 | **Confirmed.** Exposure counts only while the kitchen lights are on. Fridge, door and ambient light never expose the rat. The rat can hide while carrying or climbing |
| A-3 | **Confirmed.** 3 body points (head, chest, feet). Hidden when at least 2 are blocked |
| A-4 | **Confirmed.** The hiding pose plays when standing still in shadow during a visit. Moving breaks it |
| A-5 | **Confirmed 2026-11-26, changed.** Gripping a heavy object: slower, no jump; grab any side and move along that side's line (toward = push, away = pull) as far as the space allows |
| A-6 | Releasing LMB puts a light object down in front of the rat. No throwing |
| A-7 | **Confirmed.** The rat's footsteps, jumps and landings never count as noise |
| A-8 | Cheese that leaves the playable area returns to its start position |
| A-9 | **Confirmed.** The leaving phase is about 2 s. The circle holds on the rat about 2 s |
| A-10 | With several targets in reach, LMB takes the one the rat faces. Edges and surfaces only with empty hands |
| A-11 | **Confirmed.** The HUD shows a cheese counter (0/5) beside the timer and eye. Play Again (now Retry on the win screen) skips the intro |
| A-12 | **Confirmed.** The fifth delivery wins at once, even during a visit. 0:00 loses at once |
| A-13 | One cheese each on table, countertop, wall shelves, refrigerator and blocked area |

Numbers 14 to 23 were reviewed on 2026-11-25 and are now confirmed in the sections above. Number 14 (scale) is a working scale that designers may adjust. Two others changed in the review: shadows are faintly visible all game instead of an eye preview, and Space jumps off a climb backwards instead of doing nothing.

## 19. Open questions

| ID | Question | Needed by |
|---|---|---|
| O-1 | Final game title. "Rat" is only the project name | Main menu |
| O-2 | Should player-facing text say "terrier"? English readers may think of the dog breed; "burrow" or "mouse hole" are alternatives. These documents keep "terrier" | Any text in the game |
| O-3 | On climbable faces that point left or right, what do A/D do? | Climbing prototype |

## 20. Out of scope

Not requested or explicitly declined. Do not add without approval.

Run or sprint key, throwing, stamina, health or fall damage, inventory, checkpoints, pause menu, on-screen control prompts, player-controlled camera, visible homeowner character, homeowner AI or pathfinding, other enemies, scoring, difficulty modes, saving, multiple levels, gamepad support.

The player-controlled camera is limited to the arrow-key look shift in [section 6](#6-camera-behavior) (approved 2026-12-06); free camera control is still out of scope.

Approved exceptions (2026-11-28): the win-screen stars (display only, not a score system), saving the audio settings, and keyboard / gamepad navigation in menus. Gameplay is still keyboard and mouse only.
