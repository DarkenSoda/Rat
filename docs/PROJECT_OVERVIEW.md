# Project Overview

## The game in short

**Rat** (working title) is a 2.5D adventure and stealth game for a 3-day jam.
You are a tiny humanoid rat in a dark, cozy kitchen. Find cheese, carry it home to your terrier one piece at a time, and be back before morning. Make too much noise and the homeowner comes to check, the lights go on, and you had better be in a shadow.

Inspired by the scale and mood of Little Nightmares and Reanimal.

## Goals

1. A complete, playable loop from main menu to win or lose.
2. One interconnected kitchen that rewards exploration.
3. Stealth that is easy to understand: noise, warning, shadow, safe or caught.
4. A cozy look with tension created by light.

Anything that does not serve these goals is outside the jam scope. The list of excluded features is in [GAME_DESIGN.md, section 20](GAME_DESIGN.md#20-out-of-scope).

## Technical foundation

| Item | Version | State |
|---|---|---|
| Unity | 6000.3.23f1 | In use |
| Universal Render Pipeline | 17.3.0 | Installed, PC and Mobile quality tiers |
| Cinemachine | 3.1.8 | Installed |
| Input System | 1.20.1 | Installed |
| Timeline | 1.8.13 | Installed |
| uGUI (with TextMesh Pro) | 2.0.0 | Installed |
| Unity Pipeline package (for the CLI) | 1.0.1 | Installed |
| Third Person Starter Assets | 2.0.2 | **To be imported by the user** |

- Code uses plain Unity components. The earlier Command, EventBus and VContainer code was removed on purpose.
- LitMotion is used for all UI motion (since 2026-11-28). UniTask, Alchemy and UniText are installed and optional. No other packages are to be added without a clear reason.
- Platform: Windows first, web as a stretch goal. Keyboard and mouse.
- Models and textures are made by the team; UI art by the team's designer. Rat animation clips may come from Mixamo. Audio comes from free libraries with verified licenses ([AUDIO_ASSETS.md](AUDIO_ASSETS.md)); the UI font is Rubik (OFL).

## Repository layout

| Path | Content |
|---|---|
| `Assets/_Game/` | The game: `_Scripts`, Art (UI art, atlases and fonts under `Art/UI`), Audio (files and cues), Prefabs, Resources (RatSystems), Scenes (Title, MainMenu, RatMechanics), Settings |
| `Assets/External Assets/` | Third-party editor tools |
| `docs/` | These documents. Outside `Assets`, so Unity does not import them |

## Glossary

| Term | Meaning |
|---|---|
| Terrier | The rat's home. Start point and delivery point ([O-2](GAME_DESIGN.md#19-open-questions) covers the wording) |
| Grip | Holding left mouse to carry, push/pull or climb |
| Light object | Something the rat can carry |
| Heavy object | Something the rat can only push or pull |
| Noise | A hard impact that wakes the homeowner |
| Visit | Everything from the noise until the homeowner has left |
| Warning | The first part of a visit, before the lights come on |
| Exposed / hidden | In the ceiling light / shielded from it |

## Document map

| Document | Use it for |
|---|---|
| [GAME_DESIGN.md](GAME_DESIGN.md) | Rules, numbers, assumptions, open questions |
| [GAMEPLAY_SYSTEMS.md](GAMEPLAY_SYSTEMS.md) | Which system does what and how they connect |
| [CONTROLS_AND_UI.md](CONTROLS_AND_UI.md) | Inputs, HUD, screens, lose sequence |
| [UI_IMPLEMENTATION.md](UI_IMPLEMENTATION.md) | How the screens, transitions, import settings and fonts are built |
| [AUDIO_ASSETS.md](AUDIO_ASSETS.md) | Every audio file: source, author, license, edits |
| [TODO.md](TODO.md) | Tasks by priority and system |
| [PROJECT_STATUS.md](PROJECT_STATUS.md) | What exists today, risks, known issues |
