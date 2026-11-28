# UI Implementation

How the designed screens are built, imported and animated. What each screen does for the player is in [CONTROLS_AND_UI.md](CONTROLS_AND_UI.md).
Everything here was built on 2026-11-28 on branch `feature/ui-and-sfx`.

## Where things are

| What | Path |
|---|---|
| Designer art, one folder per screen | `Assets/_Game/Art/UI/UI Assets/UI Assets/<Screen>/Asset N.png` |
| Mockups (references only, not used in game) | `Assets/_Game/Art/UI/UI Assets/_Reference/` |
| Sprite atlases, one per screen | `Assets/_Game/Art/UI/Atlases/UI_*.spriteatlasv2` |
| Rubik font files, OFL license, TMP font assets | `Assets/_Game/Art/UI/Fonts/Rubik/` |
| Scenes | `Assets/_Game/Scenes/Title.unity`, `MainMenu.unity`, `RatMechanics.unity` (build order 0, 1, 2) |
| Prefabs | `Assets/_Game/Prefabs/UI/SettingsPopup.prefab`, `GameplayUI.prefab`; `Assets/_Game/Resources/RatSystems.prefab` |
| Scripts | `Assets/_Game/_Scripts/UI/`, `Game/SceneTransition.cs`, `Game/SceneFlow.cs`, `Game/RatSystems.cs` |
| Builders (editor) | `_Scripts/Editor/RatUIBuilder.cs`, `UIAssetImport.cs`, `UICapture.cs` |

**The screens are generated.** `Rat / UI / Build UI` rebuilds the Title and MainMenu scenes, both prefabs and RatSystems, then puts GameplayUI into RatMechanics. Change layouts in `RatUIBuilder.cs`, not by hand, or the next build overwrites the change. `Rat / Add Stealth and UI` places the same GameplayUI prefab.

## Screens and their assets

Asset numbers are the designer's file names in each screen folder.

| Screen | Where | Assets used |
|---|---|---|
| Title | Title scene | 1 arch with see-through middle, 2 mouse, 9 logo, 16 Start button, Shadow Under Start, 3 sparkle |
| Main menu | MainMenu scene | 9 logo; buttons Play 12, Options 11, Quit 10 (yellow); hover/selected art Play 15, Options 14, Quit 13 (cream) |
| Settings | SettingsPopup prefab (Main Menu, Options) | 61 panel, 60 ears, 49 header, 45 "Settings", 46 whiskers, 48 + 47 close; rows 54, 59, 53; toggle track 57 and knob 56; slider track 55, striped fill 51, cheese handle 50; dropdown 63 and arrow 62; Back 52, Quit 58 |
| Tutorial | GameplayUI | 16 panel, 15 cheese, 10 banner, cards 13 / 14 / 12, pictures 19 / 18 / 17, 11 Got it |
| HUD | GameplayUI | 10 cheese pill, 11 timer pill (12, the hearts pill, is not used: the game has no lives) |
| Win | GameplayUI | 43 panel, 41 and 42 cheese, 38 ribbon, 37 "YOU WIN!", 34 mouse, 36 line, 35 gold star, 40 Home, 39 Retry; tray 29 and empty stars 28 from Game Over |
| Game Over | GameplayUI | 22 panel, 26 and 27 cheese, 23 ribbon, 24 "Game Over!", 25 mouse, 32 line, 29 tray, 28 empty stars, 31 Home, 30 Retry |

Text that is not part of the art is TextMeshPro in Rubik. Differences from the mockups, all on purpose:

| Mockup | Game | Why |
|---|---|---|
| Brown background with the note "BG 3D environment" | Solid `#844131` (camera clear colour) | The 3D kitchen backdrop waits for the kitchen art (TODO.md) |
| "Start" in a non-Rubik font | Rubik Bold Italic | Rubik everywhere |
| "05:00" in the HUD and tutorial | 07:00 from `GameRun.runTime` | The run is 7:00 (GAME_DESIGN section 17). Picture 18 has "05:00" painted in: a cream patch and live text cover it until the designer re-exports it |
| "Level 2" | "Level 1" | One level |
| "You didn't mke it !", "You make it !" | "You didn't make it!", "You made it!" | Typos |
| Hearts pill in the HUD | Not shown | No lives (GAME_DESIGN section 20) |

## Layout method

Each screen is built in the pixel space of its mockup, the **artboard** (Settings is 2684 x 2791, the HUD and full screens 1920 x 1080). Every piece sits at the centre that matched its asset against the mockup (OpenCV feature and edge matching), at its native size. `ArtboardFit` then scales the whole artboard uniformly, so proportions and spacing stay as designed.

| Setting | Value | Effect |
|---|---|---|
| Canvas Scaler | Scale With Screen Size, 1920 x 1080, **Expand** | The canvas is never smaller than 1920 x 1080 in either direction |
| Full-screen boards (Title UI, Main Menu) | `ArtboardFit`, fit | The 16:9 design always fits; wider or taller screens get room around it |
| Title arch | `ArtboardFit`, envelope | Covers the screen at any aspect; at 21:9 and 4:3 the outer edges crop |
| Popups | `ArtboardFit`, fit, 92 to 95% of the screen | Same size relative to the screen on every resolution |
| HUD pills | Anchored to the top-left and top-centre | Stay in the corners on every aspect |

Checked at 1280 x 720, 1920 x 1080, 3840 x 2160, 2560 x 1080 and 1024 x 768 (see "Checking a screen").

## Import settings

`UIAssetImport` applies these on first import of anything under `UI Assets/`. Menu: `Rat / UI / Reapply UI Import Settings`.

| Setting | Source sprites | Atlases |
|---|---|---|
| Type | Sprite, single, full rect, alpha is transparency | Sprite Atlas V2, one per screen |
| Size | Native (max size = next power of two, up to 4096) | One 4096 page each (HUD 2048 x 1024) |
| Compression | None | BC7 (High Quality) |
| Mipmaps | Off | On, 8 px padding, alpha dilation, trilinear |

Why atlases: the art is drawn 2 to 4 times larger than it shows at 1080p, so it needs mipmaps to stay smooth when shrunk. Unity cannot BC7-compress a non-power-of-two texture that has mipmaps (it falls back to uncompressed RGBA32, 440 MB for this set). Atlas pages are powers of two, so they get both. Memory: about 21 MB per atlas, so Title 21 MB, Main Menu with Settings 42 MB, gameplay UI 65 MB. Builds ship the atlases, not the source files. The Editor uses atlases too (`Sprite Packer Mode: Sprite Atlas V2 - Enabled`). After the designer adds or replaces art, run `Rat / UI / Build Sprite Atlases`.

The Title and Main Menu logos are byte-identical copies; each scene uses the copy in its own folder, so a scene loads only its own atlas.

## Typography

Rubik from the Google Fonts static files (SIL Open Font License, `OFL.txt` beside the fonts). TMP font assets are static SDF atlases, 90 pt sampling, 9 px padding, 2048 x 2048, ASCII + Latin-1 + typographic quotes and dashes. Build them with `Rat / UI / Build Rubik Font Assets`. **Rubik SemiBold is the TMP default font**, with LiberationSans as fallback. Rich text `<b>` and `<i>` use the real Rubik faces.

Sizes were measured on the mockups (ink height and stroke width compared with rendered Rubik):

| Use | Weight | Size (artboard px) | Colour |
|---|---|---|---|
| Main menu buttons | SemiBold | 61 at 1920 x 1080 | `#622512` |
| Start | Bold Italic | 80 at 1920 x 1080 | `#622512` |
| Settings labels | Bold | 125 | `#692D2C` |
| ON / OFF | Bold | 97 | white / `#975648` |
| Language value | Bold | 98 | `#FAD197` |
| Popup buttons (Back, Quit) | Bold | 150 | `#692D2C` |
| Win / Game Over buttons | Bold | 120 | `#692D2C` |
| Level line | ExtraBold | 113 | `#692D2C` |
| Win / Game Over message | ExtraBold | 105, on a 22 px arc (`TextArc`) | `#692D2C` |
| Tutorial heading / body | Bold 66 / Regular 58 | | `#692D2C` |
| HUD counter and timer | ExtraBold | 44 / 48 at 1920 x 1080 | `#6E3219` |

## Button states

`UIButtonFeel` is on every button, toggle, slider and the dropdown.

| State | Look |
|---|---|
| Normal | Designed art |
| Hover (mouse) | Grows to 105%; main menu buttons swap to their cream art |
| Selected (keyboard or gamepad) | Same as hover, but only while the player is using keyboard or gamepad. With a mouse, the selected button looks normal, so the menu at rest matches the mockup |
| Pressed | Squashes to 93% and springs back; popup buttons tint slightly darker |
| Disabled | 50% opacity, no reaction |

Keyboard and gamepad: every screen selects its main button on open (Start, Play, Retry, Got it, the Music toggle), and arrow keys move between buttons. On the ON/OFF switch, Left and Right choose a side; Submit toggles. Escape or gamepad B closes Settings. Programmatic selection never plays the hover sound.

## Animation

All UI motion uses LitMotion on unscaled time.

| Element | Motion |
|---|---|
| Popup open | Backdrop fades in, panel pops from 82% with an overshoot (0.42 s), then rows / cards / buttons drop in one after another (60 ms apart) |
| Popup close | Fades out and shrinks to 90% (0.2 s) |
| Main menu arrival | Content settles from 106%; logo drops in; buttons pop in 90 ms apart |
| Title idle | Start breathes (2.5%), sparkle wiggles, logo bobs |
| Win stars | Each earned star pops onto its empty star with a twist, 0.28 s apart, each with its own chime |
| HUD | Fades in when play starts; the cheese pill punches on delivery; the timer turns red and pulses every second over the last 30 s |
| ON / OFF switch | Knob slides with an overshoot; label colours cross-fade |

## Scene transitions

`SceneTransition` (on RatSystems) runs every scene change: input is blocked (fade raycast blocker and the scene's EventSystem off), the next scene starts loading at once with activation held, the screen fades to `#1E0F0B` (0.45 s), the scene is switched in while black, and it fades back in (0.6 s). A request during a transition is ignored. The game also fades in from black when it starts.

| From | To | How |
|---|---|---|
| Title | Main Menu | The rat-hole dive (below) |
| Main Menu, Play | RatMechanics with the tutorial | Default fade; the tutorial pops in once the fade-in ends |
| Win / Game Over, Retry | RatMechanics without the tutorial | Default fade (Game Over starts from the lose circle's black) |
| Win / Game Over, Home | Main Menu | Default fade |

### Title to Main Menu: the rat-hole dive

One continuous move of about 2.6 s, timed in Play mode on 2026-11-28:

| Time | What happens |
|---|---|
| 0 | Start pressed: confirm click and whoosh. Main Menu starts loading. Further presses are ignored |
| 0 to 0.45 s | Start, its shadow and the sparkle shrink and fade (ease in-back); the logo drifts up and fades |
| 0.1 to 2.1 s | The arch and mouse zoom from 1x to 2.8x toward the hole. Scale follows t^2.4 (moving from the first frame, gathering speed); the hole's centre drifts to the screen centre on a softer in-out curve |
| 1.45 to 2.0 s | Fade to black while the zoom is still accelerating; the arch leaves the screen as the screen goes black |
| about 2.0 to 2.3 s | Main Menu is switched in under the black (the only frame hitch happens here, unseen) |
| 2.3 to 2.9 s | Main Menu fades in with a slight forward settle, then the logo and buttons arrive |

The menu music keeps playing through the dive. Tuning values are on `TitleScreen` (`holeCenter`, `zoomScale`, `zoomTime`, `fadeStart`, `fadeTime`). When the 3D kitchen backdrop exists, the hole will show it and the dive can also move that camera (TODO.md).

## Checking a screen

`UICapture.Capture(path, width, height)` renders the main camera and every canvas into a PNG at an exact size, in Edit or Play mode, independent of the Game view's size. Example through the Unity CLI:

```bash
unity command script eval 'return RatGame.EditorTools.UICapture.Capture(@"C:/tmp/menu_1440.png", 2560, 1440);'
```

`UICapture.CaptureSequence(folder, prefix, w, h, times...)` takes several captures while Play mode runs, for transitions. `AudioManager.logPlays` logs every sound cue that plays.

## Adding a screen or a button

1. Put the art in a new folder under `UI Assets/UI Assets/`; it imports with the rules above. Add the folder to the atlas list in `UIAssetImport.BuildAtlases` and run `Rat / UI / Build Sprite Atlases`.
2. Build the screen in `RatUIBuilder` with `Popup(...)` (modal) or `ScreenBoard(...)` (full screen), and place pieces with `Img(name, parent, sprite, centreX, centreY)` in mockup pixels.
3. Buttons: `ButtonImg(...)`, then `ButtonLabel(...)` and `Feel(..., sound)`. Sounds come from `UiSounds`, so no audio wiring is needed.
4. Change scenes only through `SceneTransition.Instance.Load(scene)`.
