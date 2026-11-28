# Audio Assets

This document lists every audio file in `Assets/_Game/Audio`, where it came from, its license and what was done to it.
All files are third-party. None of them is a placeholder.
The license texts are in `Assets/_Game/Audio/LICENSES/`.
The game plays these files through sound cues in `Assets/_Game/Audio/Cues/`, built by `Rat / Audio / Build Audio`; which cue fires when is in [GAMEPLAY_SYSTEMS.md](GAMEPLAY_SYSTEMS.md#audio).

## Summary

| Folder | Files | Channels | Loudness target | Content |
|---|---|---|---|---|
| `UI/` | 16 | Stereo | -18 LUFS max momentary | Hover, click, confirm, back, toggles, slider, popups, transition whoosh |
| `World/Impacts/` | 82 | Mono | -16 LUFS max momentary | 5 materials × 3 weights × 5 variations, plus glass and ceramic break layers |
| `World/Homeowner/` | 16 | Mono | -16 LUFS max momentary | 8 wood and 6 tile footsteps, light switch on and off |
| `Rat/` | 41 | Mono | -16 (vocals -20) LUFS max momentary | Squeaks, grab, steps, jump, land, climb, pick up, put down, hide, nibble, crate loop |
| `Stealth/` | 3 | Stereo | -17 / -16 LUFS max momentary | Caught sting, timer tick and tock |
| `Jingles/` | 8 | Stereo | -17 LUFS max momentary (birds -20) | Cheese delivered, star pops, win, lose, morning |
| `Ambience/` | 1 | Mono | -24 LUFS integrated | Fridge hum loop |
| `Music/` | 2 | Stereo | -20 LUFS integrated | Menu and gameplay tracks |

169 OGG files, 5.7 MB in total. All files are OGG Vorbis at 44.1 kHz.

## Processing

All files were processed with ffmpeg 9.0.1 and a small NumPy script. Raw downloads stayed outside the repository.

1. Cut the wanted part out of the source, when the source holds several events.
2. Pitch shift by resampling, only where the Edits column says so.
3. Trim leading and trailing silence (threshold 50 dB below the clip's loudest 5 ms, at least -70 dBFS). Keep 8 ms before the start and 40 ms after the end.
4. Short fades where the cut is not at silence: 2 ms in, 15 ms or more out.
5. Loops: the last part of the clip is crossfaded with its start (equal-power), so the file loops without a click.
6. One linear gain per file. No compression and no limiting.
7. Encode to OGG Vorbis (quality 6, music quality 5). Metadata removed.

### Loudness

| Category | Measured as | Target | Peak limit |
|---|---|---|---|
| UI | Max momentary loudness (400 ms window) | -18 LUFS | -1 dBTP |
| SFX | Max momentary loudness | -16 LUFS | -1 dBTP |
| Rat squeak and grab | Max momentary loudness | -20 LUFS | -1 dBTP |
| Jingles and stingers | Max momentary loudness | -17 LUFS | -1 dBTP |
| Music | Integrated loudness | -20 LUFS | -1 dBTP |
| Ambience | Integrated loudness | -24 LUFS | -1 dBTP |

- The gain is the smaller of "reach the target" and "stay at -1.6 dBTP before encoding". Every encoded file was measured again. All 169 files are at -1.0 dBTP or lower.
- Short, sharp sounds (clicks, impacts, footsteps) reach the peak limit before the loudness target. They end up between -20 and -30 LUFS momentary. The Edits column marks these with "capped by true-peak limit". Balance them with the mixer group gain, not by changing the files.
- The light, medium and heavy impact files are normalized the same way, so they are equally loud. Set the weight difference in the cue volume, for example light 0.5, medium 0.75, heavy 1.0.
- The squeaks were set to -20 LUFS so they do not sound louder than a falling plate.

### Quality checks

Every candidate was measured before it was picked: clipped samples, true peak, noise floor and length of the tail.
These candidates were rejected:

| Candidate | Reason |
|---|---|
| Kenney Impact Sounds `footstep_wood_*` | 70–100 clipped samples per file. Too short and bright for a slow adult walk |
| Kenney RPG Audio `metalPot*` | 560–1750 clipped samples per file |
| Pixabay "Plate Break 1" (freesound_community, 36468) | 298 clipped samples. Replaced by rubberduck's CC0 breaking sounds |
| Pixabay "Glass Shatter 3" (100155) | Clipped |
| Pixabay "Cartoon Rooster Sounds" (487663), "Rooster Crowing" (364473), "rooster" (106325) | Heavy clipping |
| Pixabay "Cartoon Reveal Sting — Little Surprise Wave" (500899) | 10 s long, constant noise floor around -39 dB, clipped |
| Pixabay "Happy Pop 2/3" (floraphonic), "Bonus Earned" (Universfield) | Clipped. The star pop uses a clean Kenney chime instead |
| Pixabay "Light switch On/Off Sound" (Alex_Jauk), second click | Clipped. Only its clean first click is used, as `light_switch_off` |
| Pixabay "Good Night - Lofi Cozy Chill Music" (FASSounds) | Marked "Content ID Registered" on Pixabay |

Most cozy lofi tracks on Pixabay are Content ID Registered (Ornave, andriih, AtlasAudio, ZephiraMusic, FASSounds and others). These were skipped.
Non-registered alternatives that were downloaded and measured but not used: "Lofi Study Rainy Night" and "Jazz Coffee Shop Music" (alex-morgan), "Warm Acoustic Guitar" (Universfield), "Cozy Lofi Beat - Split memmories" (IdoBerg).

**The picks were not checked by ear.** The selection is based on titles, tags, waveform statistics and pitch contour. Listen to each group before release.
Unchecked by ear in particular:
- `ui_toggle_on` and `ui_toggle_off` are two variations from the same Kenney set. Swap them if "off" sounds brighter.
- `impact_ceramic_break_*` uses rubberduck's generic `bfh1_breaking_*` sounds. The pack does not say which material they are.
- `rat_nibble_*` comes from a dry-food crunch recording. It may sound crunchier than cheese.
- `rat_step_*` comes from a cartoon human running recording, pitched up 1.25×.
- Music loops at the track's natural ending. The loop point is not beat-matched.

## Files

Lengths are after processing. Cut times in Edits refer to the original source file.

### UI

| File | Category | Intended use | Original title | Author | Source page | License | Length | Edits |
|---|---|---|---|---|---|---|---|---|
| `UI/ui_back_01.ogg` | UI | Back / cancel | Interface Sounds: `back_002.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.09 s | silence trimmed; stereo, 44.1 kHz; gain +2.4 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_back_02.ogg` | UI | Back / cancel | Interface Sounds: `back_003.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.09 s | silence trimmed; stereo, 44.1 kHz; gain +1.3 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_back_03.ogg` | UI | Back / cancel | Interface Sounds: `back_004.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.09 s | silence trimmed; stereo, 44.1 kHz; gain +3.5 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_click_01.ogg` | UI | Button click | Interface Sounds: `click_002.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.01 s | silence trimmed; stereo, 44.1 kHz; gain +8.8 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_click_02.ogg` | UI | Button click | Interface Sounds: `click_003.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.01 s | silence trimmed; stereo, 44.1 kHz; gain +7.3 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_click_03.ogg` | UI | Button click | Interface Sounds: `click_005.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.01 s | silence trimmed; stereo, 44.1 kHz; gain +1.9 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_confirm.ogg` | UI | Confirm, for example Play or Start | Interface Sounds: `confirmation_001.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.29 s | silence trimmed; stereo, 44.1 kHz; gain -4.6 dB to -18 LUFS max momentary |
| `UI/ui_hover_01.ogg` | UI | Button hover and keyboard/gamepad selection move | Interface Sounds: `select_007.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.06 s | silence trimmed; stereo, 44.1 kHz; gain +1.6 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_hover_02.ogg` | UI | Button hover and keyboard/gamepad selection move | Interface Sounds: `select_008.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.06 s | silence trimmed; stereo, 44.1 kHz; gain +3.7 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_popup_close.ogg` | UI | Popup or panel closes | Interface Sounds: `close_002.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.31 s | silence trimmed; stereo, 44.1 kHz; gain -3.7 dB to -18 LUFS max momentary |
| `UI/ui_popup_open.ogg` | UI | Popup or panel opens | Interface Sounds: `open_002.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.31 s | silence trimmed; stereo, 44.1 kHz; gain -3.2 dB to -18 LUFS max momentary |
| `UI/ui_slider_tick_01.ogg` | UI | Slider step while dragging | Interface Sounds: `tick_001.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.04 s | silence trimmed; stereo, 44.1 kHz; gain +8.7 dB to -18 LUFS max momentary (capped by true-peak limit) |
| `UI/ui_slider_tick_02.ogg` | UI | Slider step while dragging | Interface Sounds: `tick_004.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.06 s | silence trimmed; stereo, 44.1 kHz; gain +7.8 dB to -18 LUFS max momentary |
| `UI/ui_toggle_off.ogg` | UI | Toggle switched off | Interface Sounds: `toggle_003.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.14 s | silence trimmed; stereo, 44.1 kHz; gain -2.0 dB to -18 LUFS max momentary |
| `UI/ui_toggle_on.ogg` | UI | Toggle switched on | Interface Sounds: `toggle_001.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.14 s | silence trimmed; stereo, 44.1 kHz; gain -0.9 dB to -18 LUFS max momentary |
| `UI/ui_transition_whoosh.ogg` | UI | Dive-into-the-rat-hole scene transition | Slow Swoosh | Universfield | https://pixabay.com/sound-effects/film-special-effects-slow-swoosh-567191/ | Pixabay Content License | 2.18 s | silence trimmed; fade in 0.002 s / out 0.25 s; stereo, 44.1 kHz; gain -9.2 dB to -18 LUFS max momentary |

### World/Impacts

| File | Category | Intended use | Original title | Author | Source page | License | Length | Edits |
|---|---|---|---|---|---|---|---|---|
| `World/Impacts/impact_ceramic_break_01.ogg` | SFX 3D | Extra layer on very hard ceramic impacts only | 75 CC0 breaking / falling / hit sfx: `bfh1_breaking_01.ogg` | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 1.0 | 1.02 s | silence trimmed; mono, 44.1 kHz; gain -2.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_break_02.ogg` | SFX 3D | Extra layer on very hard ceramic impacts only | 75 CC0 breaking / falling / hit sfx: `bfh1_breaking_02.ogg` | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 1.0 | 0.45 s | silence trimmed; mono, 44.1 kHz; gain -1.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_break_03.ogg` | SFX 3D | Extra layer on very hard ceramic impacts only | 75 CC0 breaking / falling / hit sfx: `bfh1_breaking_03.ogg` | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 1.0 | 0.44 s | silence trimmed; mono, 44.1 kHz; gain +1.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_heavy_01.ogg` | SFX 3D | Prop impact, ceramic, heavy hit | Impact Sounds: `impactPlate_heavy_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.49 s | silence trimmed; mono, 44.1 kHz; gain -3.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_heavy_02.ogg` | SFX 3D | Prop impact, ceramic, heavy hit | Impact Sounds: `impactPlate_heavy_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.35 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_heavy_03.ogg` | SFX 3D | Prop impact, ceramic, heavy hit | Impact Sounds: `impactPlate_heavy_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.49 s | silence trimmed; mono, 44.1 kHz; gain -3.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_heavy_04.ogg` | SFX 3D | Prop impact, ceramic, heavy hit | Impact Sounds: `impactPlate_heavy_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.34 s | silence trimmed; mono, 44.1 kHz; gain -3.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_heavy_05.ogg` | SFX 3D | Prop impact, ceramic, heavy hit | Impact Sounds: `impactPlate_heavy_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.56 s | silence trimmed; mono, 44.1 kHz; gain -4.0 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_light_01.ogg` | SFX 3D | Prop impact, ceramic, light hit | Impact Sounds: `impactPlate_light_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.53 s | silence trimmed; mono, 44.1 kHz; gain -1.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_light_02.ogg` | SFX 3D | Prop impact, ceramic, light hit | Impact Sounds: `impactPlate_light_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.66 s | silence trimmed; mono, 44.1 kHz; gain -1.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_light_03.ogg` | SFX 3D | Prop impact, ceramic, light hit | Impact Sounds: `impactPlate_light_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.49 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_light_04.ogg` | SFX 3D | Prop impact, ceramic, light hit | Impact Sounds: `impactPlate_light_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.53 s | silence trimmed; mono, 44.1 kHz; gain -3.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_light_05.ogg` | SFX 3D | Prop impact, ceramic, light hit | Impact Sounds: `impactPlate_light_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.63 s | silence trimmed; mono, 44.1 kHz; gain -3.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_medium_01.ogg` | SFX 3D | Prop impact, ceramic, medium hit | Impact Sounds: `impactPlate_medium_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.61 s | silence trimmed; mono, 44.1 kHz; gain -1.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_medium_02.ogg` | SFX 3D | Prop impact, ceramic, medium hit | Impact Sounds: `impactPlate_medium_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.62 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_medium_03.ogg` | SFX 3D | Prop impact, ceramic, medium hit | Impact Sounds: `impactPlate_medium_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.52 s | silence trimmed; mono, 44.1 kHz; gain -0.8 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_medium_04.ogg` | SFX 3D | Prop impact, ceramic, medium hit | Impact Sounds: `impactPlate_medium_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.61 s | silence trimmed; mono, 44.1 kHz; gain -3.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_ceramic_medium_05.ogg` | SFX 3D | Prop impact, ceramic, medium hit | Impact Sounds: `impactPlate_medium_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.53 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_heavy_01.ogg` | SFX 3D | Prop impact, glass, heavy hit | Impact Sounds: `impactGlass_heavy_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.24 s | silence trimmed; mono, 44.1 kHz; gain -3.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_heavy_02.ogg` | SFX 3D | Prop impact, glass, heavy hit | Impact Sounds: `impactGlass_heavy_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.43 s | silence trimmed; mono, 44.1 kHz; gain -3.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_heavy_03.ogg` | SFX 3D | Prop impact, glass, heavy hit | Impact Sounds: `impactGlass_heavy_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.24 s | silence trimmed; mono, 44.1 kHz; gain -2.0 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_heavy_04.ogg` | SFX 3D | Prop impact, glass, heavy hit | Impact Sounds: `impactGlass_heavy_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.17 s | silence trimmed; mono, 44.1 kHz; gain -1.8 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_heavy_05.ogg` | SFX 3D | Prop impact, glass, heavy hit | Impact Sounds: `impactGlass_heavy_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.40 s | silence trimmed; mono, 44.1 kHz; gain -3.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_light_01.ogg` | SFX 3D | Prop impact, glass, light hit | Impact Sounds: `impactGlass_light_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.23 s | silence trimmed; mono, 44.1 kHz; gain -0.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_light_02.ogg` | SFX 3D | Prop impact, glass, light hit | Impact Sounds: `impactGlass_light_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.21 s | silence trimmed; mono, 44.1 kHz; gain -0.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_light_03.ogg` | SFX 3D | Prop impact, glass, light hit | Impact Sounds: `impactGlass_light_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.21 s | silence trimmed; mono, 44.1 kHz; gain -1.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_light_04.ogg` | SFX 3D | Prop impact, glass, light hit | Impact Sounds: `impactGlass_light_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.21 s | silence trimmed; mono, 44.1 kHz; gain -1.0 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_light_05.ogg` | SFX 3D | Prop impact, glass, light hit | Impact Sounds: `impactGlass_light_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.21 s | silence trimmed; mono, 44.1 kHz; gain -0.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_medium_01.ogg` | SFX 3D | Prop impact, glass, medium hit | Impact Sounds: `impactGlass_medium_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.54 s | silence trimmed; mono, 44.1 kHz; gain -2.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_medium_02.ogg` | SFX 3D | Prop impact, glass, medium hit | Impact Sounds: `impactGlass_medium_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.54 s | silence trimmed; mono, 44.1 kHz; gain -1.8 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_medium_03.ogg` | SFX 3D | Prop impact, glass, medium hit | Impact Sounds: `impactGlass_medium_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.54 s | silence trimmed; mono, 44.1 kHz; gain -2.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_medium_04.ogg` | SFX 3D | Prop impact, glass, medium hit | Impact Sounds: `impactGlass_medium_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.54 s | silence trimmed; mono, 44.1 kHz; gain -1.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_medium_05.ogg` | SFX 3D | Prop impact, glass, medium hit | Impact Sounds: `impactGlass_medium_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.54 s | silence trimmed; mono, 44.1 kHz; gain -0.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_shatter_01.ogg` | SFX 3D | Extra layer on very hard glass impacts only | 75 CC0 breaking / falling / hit sfx: `bfh1_glass_breaking_01.ogg` | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 1.0 | 0.51 s | silence trimmed; mono, 44.1 kHz; gain -0.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_shatter_02.ogg` | SFX 3D | Extra layer on very hard glass impacts only | 75 CC0 breaking / falling / hit sfx: `bfh1_glass_breaking_03.ogg` | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 1.0 | 0.66 s | silence trimmed; mono, 44.1 kHz; gain -2.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_shatter_03.ogg` | SFX 3D | Extra layer on very hard glass impacts only | 75 CC0 breaking / falling / hit sfx: `bfh1_glass_breaking_04.ogg` | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 1.0 | 0.66 s | silence trimmed; mono, 44.1 kHz; gain -2.8 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_glass_shatter_04.ogg` | SFX 3D | Extra layer on very hard glass impacts only | 75 CC0 breaking / falling / hit sfx: `bfh1_glass_breaking_06.ogg` | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 1.0 | 0.80 s | silence trimmed; mono, 44.1 kHz; gain -2.8 dB to -16 LUFS max momentary |
| `World/Impacts/impact_metal_heavy_01.ogg` | SFX 3D | Prop impact, metal, heavy hit | Impact Sounds: `impactMetal_heavy_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.17 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_heavy_02.ogg` | SFX 3D | Prop impact, metal, heavy hit | Impact Sounds: `impactMetal_heavy_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.36 s | silence trimmed; mono, 44.1 kHz; gain -3.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_heavy_03.ogg` | SFX 3D | Prop impact, metal, heavy hit | Impact Sounds: `impactMetal_heavy_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.11 s | silence trimmed; mono, 44.1 kHz; gain -3.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_heavy_04.ogg` | SFX 3D | Prop impact, metal, heavy hit | Impact Sounds: `impactMetal_heavy_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.20 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_heavy_05.ogg` | SFX 3D | Prop impact, metal, heavy hit | Impact Sounds: `impactMetal_heavy_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.13 s | silence trimmed; mono, 44.1 kHz; gain -3.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_light_01.ogg` | SFX 3D | Prop impact, metal, light hit | Impact Sounds: `impactMetal_light_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.37 s | silence trimmed; mono, 44.1 kHz; gain -2.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_light_02.ogg` | SFX 3D | Prop impact, metal, light hit | Impact Sounds: `impactMetal_light_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.25 s | silence trimmed; mono, 44.1 kHz; gain -3.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_light_03.ogg` | SFX 3D | Prop impact, metal, light hit | Impact Sounds: `impactMetal_light_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.23 s | silence trimmed; mono, 44.1 kHz; gain -2.0 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_light_04.ogg` | SFX 3D | Prop impact, metal, light hit | Impact Sounds: `impactMetal_light_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.39 s | silence trimmed; mono, 44.1 kHz; gain -2.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_light_05.ogg` | SFX 3D | Prop impact, metal, light hit | Impact Sounds: `impactMetal_light_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.21 s | silence trimmed; mono, 44.1 kHz; gain -2.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_medium_01.ogg` | SFX 3D | Prop impact, metal, medium hit | Impact Sounds: `impactMetal_medium_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.27 s | silence trimmed; mono, 44.1 kHz; gain +1.0 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_medium_02.ogg` | SFX 3D | Prop impact, metal, medium hit | Impact Sounds: `impactMetal_medium_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.14 s | silence trimmed; mono, 44.1 kHz; gain -0.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_medium_03.ogg` | SFX 3D | Prop impact, metal, medium hit | Impact Sounds: `impactMetal_medium_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.12 s | silence trimmed; mono, 44.1 kHz; gain +2.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_medium_04.ogg` | SFX 3D | Prop impact, metal, medium hit | Impact Sounds: `impactMetal_medium_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.25 s | silence trimmed; mono, 44.1 kHz; gain +0.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_metal_medium_05.ogg` | SFX 3D | Prop impact, metal, medium hit | Impact Sounds: `impactMetal_medium_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.11 s | silence trimmed; mono, 44.1 kHz; gain +1.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_heavy_01.ogg` | SFX 3D | Prop impact, soft / plastic, heavy hit | Impact Sounds: `impactSoft_heavy_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.53 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_heavy_02.ogg` | SFX 3D | Prop impact, soft / plastic, heavy hit | Impact Sounds: `impactSoft_heavy_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.57 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_heavy_03.ogg` | SFX 3D | Prop impact, soft / plastic, heavy hit | Impact Sounds: `impactSoft_heavy_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.57 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_heavy_04.ogg` | SFX 3D | Prop impact, soft / plastic, heavy hit | Impact Sounds: `impactSoft_heavy_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.54 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_heavy_05.ogg` | SFX 3D | Prop impact, soft / plastic, heavy hit | Impact Sounds: `impactSoft_heavy_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.50 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_light_01.ogg` | SFX 3D | Prop impact, soft / plastic, light hit | Impact Sounds: `impactGeneric_light_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.16 s | silence trimmed; mono, 44.1 kHz; gain +0.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_light_02.ogg` | SFX 3D | Prop impact, soft / plastic, light hit | Impact Sounds: `impactGeneric_light_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.12 s | silence trimmed; mono, 44.1 kHz; gain -2.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_light_03.ogg` | SFX 3D | Prop impact, soft / plastic, light hit | Impact Sounds: `impactGeneric_light_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.16 s | silence trimmed; mono, 44.1 kHz; gain -0.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_light_04.ogg` | SFX 3D | Prop impact, soft / plastic, light hit | Impact Sounds: `impactGeneric_light_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.14 s | silence trimmed; mono, 44.1 kHz; gain -2.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_light_05.ogg` | SFX 3D | Prop impact, soft / plastic, light hit | Impact Sounds: `impactGeneric_light_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.14 s | silence trimmed; mono, 44.1 kHz; gain -2.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_medium_01.ogg` | SFX 3D | Prop impact, soft / plastic, medium hit | Impact Sounds: `impactSoft_medium_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.12 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_medium_02.ogg` | SFX 3D | Prop impact, soft / plastic, medium hit | Impact Sounds: `impactSoft_medium_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.18 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_medium_03.ogg` | SFX 3D | Prop impact, soft / plastic, medium hit | Impact Sounds: `impactSoft_medium_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.13 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_medium_04.ogg` | SFX 3D | Prop impact, soft / plastic, medium hit | Impact Sounds: `impactSoft_medium_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.14 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_soft_medium_05.ogg` | SFX 3D | Prop impact, soft / plastic, medium hit | Impact Sounds: `impactSoft_medium_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.14 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_heavy_01.ogg` | SFX 3D | Prop impact, wood, heavy hit | Impact Sounds: `impactWood_heavy_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.31 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_heavy_02.ogg` | SFX 3D | Prop impact, wood, heavy hit | Impact Sounds: `impactWood_heavy_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.31 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_heavy_03.ogg` | SFX 3D | Prop impact, wood, heavy hit | Impact Sounds: `impactWood_heavy_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.31 s | silence trimmed; mono, 44.1 kHz; gain -3.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_heavy_04.ogg` | SFX 3D | Prop impact, wood, heavy hit | Impact Sounds: `impactWood_heavy_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.31 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_heavy_05.ogg` | SFX 3D | Prop impact, wood, heavy hit | Impact Sounds: `impactWood_heavy_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.31 s | silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_light_01.ogg` | SFX 3D | Prop impact, wood, light hit | Impact Sounds: `impactWood_light_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.16 s | silence trimmed; mono, 44.1 kHz; gain -2.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_light_02.ogg` | SFX 3D | Prop impact, wood, light hit | Impact Sounds: `impactWood_light_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.26 s | silence trimmed; mono, 44.1 kHz; gain +1.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_light_03.ogg` | SFX 3D | Prop impact, wood, light hit | Impact Sounds: `impactWood_light_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.18 s | silence trimmed; mono, 44.1 kHz; gain -2.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_light_04.ogg` | SFX 3D | Prop impact, wood, light hit | Impact Sounds: `impactWood_light_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.26 s | silence trimmed; mono, 44.1 kHz; gain +2.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_light_05.ogg` | SFX 3D | Prop impact, wood, light hit | Impact Sounds: `impactWood_light_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.26 s | silence trimmed; mono, 44.1 kHz; gain +1.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_medium_01.ogg` | SFX 3D | Prop impact, wood, medium hit | Impact Sounds: `impactWood_medium_000.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.33 s | silence trimmed; mono, 44.1 kHz; gain -2.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_medium_02.ogg` | SFX 3D | Prop impact, wood, medium hit | Impact Sounds: `impactWood_medium_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.33 s | silence trimmed; mono, 44.1 kHz; gain -2.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_medium_03.ogg` | SFX 3D | Prop impact, wood, medium hit | Impact Sounds: `impactWood_medium_002.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.33 s | silence trimmed; mono, 44.1 kHz; gain -2.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_medium_04.ogg` | SFX 3D | Prop impact, wood, medium hit | Impact Sounds: `impactWood_medium_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.33 s | silence trimmed; mono, 44.1 kHz; gain -1.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Impacts/impact_wood_medium_05.ogg` | SFX 3D | Prop impact, wood, medium hit | Impact Sounds: `impactWood_medium_004.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.33 s | silence trimmed; mono, 44.1 kHz; gain -3.0 dB to -16 LUFS max momentary (capped by true-peak limit) |

### World/Homeowner

| File | Category | Intended use | Original title | Author | Source page | License | Length | Edits |
|---|---|---|---|---|---|---|---|---|
| `World/Homeowner/homeowner_step_tile_01.ogg` | SFX 3D | Homeowner footstep, hard floor (tile), slow walk | Footsteps - Tall Man_Flat Sole_Hard Floor | MattiaMarcelli | https://pixabay.com/sound-effects/film-special-effects-footsteps-tall-man-flat-sole-hard-floor-535011/ | Pixabay Content License | 0.34 s | cut 1.78-2.3 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +16.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_tile_02.ogg` | SFX 3D | Homeowner footstep, hard floor (tile), slow walk | Footsteps - Tall Man_Flat Sole_Hard Floor | MattiaMarcelli | https://pixabay.com/sound-effects/film-special-effects-footsteps-tall-man-flat-sole-hard-floor-535011/ | Pixabay Content License | 0.44 s | cut 3.3-3.82 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +13.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_tile_03.ogg` | SFX 3D | Homeowner footstep, hard floor (tile), slow walk | Footsteps - Tall Man_Flat Sole_Hard Floor | MattiaMarcelli | https://pixabay.com/sound-effects/film-special-effects-footsteps-tall-man-flat-sole-hard-floor-535011/ | Pixabay Content License | 0.19 s | cut 5.63-6.15 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +17.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_tile_04.ogg` | SFX 3D | Homeowner footstep, hard floor (tile), slow walk | Footsteps - Tall Man_Flat Sole_Hard Floor | MattiaMarcelli | https://pixabay.com/sound-effects/film-special-effects-footsteps-tall-man-flat-sole-hard-floor-535011/ | Pixabay Content License | 0.46 s | cut 8.43-8.95 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +13.0 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_tile_05.ogg` | SFX 3D | Homeowner footstep, hard floor (tile), slow walk | Footsteps - Tall Man_Flat Sole_Hard Floor | MattiaMarcelli | https://pixabay.com/sound-effects/film-special-effects-footsteps-tall-man-flat-sole-hard-floor-535011/ | Pixabay Content License | 0.28 s | cut 9.46-9.98 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +18.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_tile_06.ogg` | SFX 3D | Homeowner footstep, hard floor (tile), slow walk | Footsteps - Tall Man_Flat Sole_Hard Floor | MattiaMarcelli | https://pixabay.com/sound-effects/film-special-effects-footsteps-tall-man-flat-sole-hard-floor-535011/ | Pixabay Content License | 0.44 s | cut 10.92-11.44 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +14.8 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_wood_01.ogg` | SFX 3D | Homeowner footstep, wood floor, slow walk | Footsteps on wood floor | freesound_community | https://pixabay.com/sound-effects/household-footsteps-on-wood-floor-14735/ | Pixabay Content License | 0.42 s | cut 0.83-1.45 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +4.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_wood_02.ogg` | SFX 3D | Homeowner footstep, wood floor, slow walk | Footsteps on wood floor | freesound_community | https://pixabay.com/sound-effects/household-footsteps-on-wood-floor-14735/ | Pixabay Content License | 0.40 s | cut 2.51-3.13 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +9.8 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_wood_03.ogg` | SFX 3D | Homeowner footstep, wood floor, slow walk | Footsteps on wood floor | freesound_community | https://pixabay.com/sound-effects/household-footsteps-on-wood-floor-14735/ | Pixabay Content License | 0.42 s | cut 4.06-4.68 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +4.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_wood_04.ogg` | SFX 3D | Homeowner footstep, wood floor, slow walk | Footsteps on wood floor | freesound_community | https://pixabay.com/sound-effects/household-footsteps-on-wood-floor-14735/ | Pixabay Content License | 0.36 s | cut 4.88-5.5 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +3.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_wood_05.ogg` | SFX 3D | Homeowner footstep, wood floor, slow walk | Footsteps on wood floor | freesound_community | https://pixabay.com/sound-effects/household-footsteps-on-wood-floor-14735/ | Pixabay Content License | 0.36 s | cut 7.18-7.8 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +7.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_wood_06.ogg` | SFX 3D | Homeowner footstep, wood floor, slow walk | Footsteps on wood floor | freesound_community | https://pixabay.com/sound-effects/household-footsteps-on-wood-floor-14735/ | Pixabay Content License | 0.39 s | cut 10.2-10.82 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +3.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_wood_07.ogg` | SFX 3D | Homeowner footstep, wood floor, slow walk | Footsteps on wood floor | freesound_community | https://pixabay.com/sound-effects/household-footsteps-on-wood-floor-14735/ | Pixabay Content License | 0.40 s | cut 12.5-13.12 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +5.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/homeowner_step_wood_08.ogg` | SFX 3D | Homeowner footstep, wood floor, slow walk | Footsteps on wood floor | freesound_community | https://pixabay.com/sound-effects/household-footsteps-on-wood-floor-14735/ | Pixabay Content License | 0.38 s | cut 13.28-13.9 s; silence trimmed; fade in 0.002 s / out 0.06 s; mono, 44.1 kHz; gain +5.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/light_switch_off.ogg` | SFX 3D | Homeowner switches the light off | Light switch On/Off Sound | Alex_Jauk | https://pixabay.com/sound-effects/film-special-effects-light-switch-onoff-sound-228103/ | Pixabay Content License | 0.40 s | cut 0.1-0.5 s; silence trimmed; mono, 44.1 kHz; gain +3.0 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `World/Homeowner/light_switch_on.ogg` | SFX 3D | Homeowner switches the kitchen light on | Light Switch | freesound_community | https://pixabay.com/sound-effects/film-special-effects-light-switch-81967/ | Pixabay Content License | 0.24 s | silence trimmed; mono, 44.1 kHz; gain +0.1 dB to -16 LUFS max momentary (capped by true-peak limit) |

### Rat

| File | Category | Intended use | Original title | Author | Source page | License | Length | Edits |
|---|---|---|---|---|---|---|---|---|
| `Rat/rat_climb_scratch_01.ogg` | SFX 3D | Climbing scratch | Interface Sounds: `scratch_001.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.14 s | silence trimmed; mono, 44.1 kHz; gain -2.0 dB to -16 LUFS max momentary |
| `Rat/rat_climb_scratch_02.ogg` | SFX 3D | Climbing scratch | Interface Sounds: `scratch_002.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.14 s | silence trimmed; mono, 44.1 kHz; gain -3.0 dB to -16 LUFS max momentary |
| `Rat/rat_climb_scratch_03.ogg` | SFX 3D | Climbing scratch | Interface Sounds: `scratch_003.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.12 s | silence trimmed; mono, 44.1 kHz; gain -1.5 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_climb_scratch_04.ogg` | SFX 3D | Climbing scratch | Interface Sounds: `scratch_004.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.33 s | silence trimmed; mono, 44.1 kHz; gain -0.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_climb_scratch_05.ogg` | SFX 3D | Climbing scratch | Interface Sounds: `scratch_005.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.33 s | silence trimmed; mono, 44.1 kHz; gain -2.7 dB to -16 LUFS max momentary |
| `Rat/rat_grab_01.ogg` | SFX 3D | Grab / effort squeak when gripping | Rat Squeaks 4 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396298/ | Pixabay Content License | 0.39 s | cut 0.36-0.76 s; silence trimmed; fade in 0.002 s / out 0.04 s; mono, 44.1 kHz; gain +19.7 dB to -20 LUFS max momentary |
| `Rat/rat_grab_02.ogg` | SFX 3D | Grab / effort squeak when gripping | Rat Squeaks 5 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396300/ | Pixabay Content License | 0.40 s | cut 0.24-0.66 s; silence trimmed; fade in 0.002 s / out 0.04 s; mono, 44.1 kHz; gain +20.2 dB to -20 LUFS max momentary |
| `Rat/rat_grab_03.ogg` | SFX 3D | Grab / effort squeak when gripping | Rat Squeaks 5 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396300/ | Pixabay Content License | 0.69 s | cut 2.58-3.28 s; silence trimmed; fade in 0.002 s / out 0.04 s; mono, 44.1 kHz; gain +26.4 dB to -20 LUFS max momentary |
| `Rat/rat_hide_rustle_01.ogg` | SFX 3D | Rat enters a hiding spot | heavy cloth rustle | freesound_community | https://pixabay.com/sound-effects/film-special-effects-heavy-cloth-rustle-106346/ | Pixabay Content License | 1.13 s | cut 0.0-1.15 s; silence trimmed; fade in 0.002 s / out 0.15 s; mono, 44.1 kHz; gain -1.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_hide_rustle_02.ogg` | SFX 3D | Rat enters a hiding spot | RPG Audio: `cloth1.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.64 s | silence trimmed; mono, 44.1 kHz; gain -0.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_hide_rustle_03.ogg` | SFX 3D | Rat enters a hiding spot | RPG Audio: `clothBelt.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.72 s | silence trimmed; mono, 44.1 kHz; gain -0.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_jump_01.ogg` | SFX 3D | Rat jump take-off | RPG Audio: `cloth2.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.41 s | silence trimmed; mono, 44.1 kHz; gain +5.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_jump_02.ogg` | SFX 3D | Rat jump take-off | RPG Audio: `cloth3.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.48 s | silence trimmed; mono, 44.1 kHz; gain +7.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_jump_03.ogg` | SFX 3D | Rat jump take-off | RPG Audio: `cloth4.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.38 s | silence trimmed; mono, 44.1 kHz; gain +11.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_land_01.ogg` | SFX 3D | Rat lands | RPG Audio: `dropLeather.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.36 s | silence trimmed; mono, 44.1 kHz; gain +3.2 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_land_02.ogg` | SFX 3D | Rat lands | Impact Sounds: `impactSoft_medium_001.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.16 s | pitched x1.15 (resampled, also shortens); silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_land_03.ogg` | SFX 3D | Rat lands | Impact Sounds: `impactSoft_medium_003.ogg` | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 | 0.12 s | pitched x1.15 (resampled, also shortens); silence trimmed; mono, 44.1 kHz; gain -3.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_nibble_01.ogg` | SFX 3D | Cheese nibble | Eating dry food | Kuzu420 | https://pixabay.com/sound-effects/people-eating-dry-food-249937/ | Pixabay Content License | 0.20 s | cut 0.9-1.28 s; silence trimmed; fade in 0.002 s / out 0.05 s; mono, 44.1 kHz; gain -3.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_nibble_02.ogg` | SFX 3D | Cheese nibble | Eating dry food | Kuzu420 | https://pixabay.com/sound-effects/people-eating-dry-food-249937/ | Pixabay Content License | 0.31 s | cut 3.98-4.36 s; silence trimmed; fade in 0.002 s / out 0.05 s; mono, 44.1 kHz; gain +13.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_nibble_03.ogg` | SFX 3D | Cheese nibble | Eating dry food | Kuzu420 | https://pixabay.com/sound-effects/people-eating-dry-food-249937/ | Pixabay Content License | 0.35 s | cut 13.98-14.36 s; silence trimmed; fade in 0.002 s / out 0.05 s; mono, 44.1 kHz; gain -1.8 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_nibble_04.ogg` | SFX 3D | Cheese nibble | Eating dry food | Kuzu420 | https://pixabay.com/sound-effects/people-eating-dry-food-249937/ | Pixabay Content License | 0.18 s | cut 14.44-14.82 s; silence trimmed; fade in 0.002 s / out 0.05 s; mono, 44.1 kHz; gain -1.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_nibble_05.ogg` | SFX 3D | Cheese nibble | Eating dry food | Kuzu420 | https://pixabay.com/sound-effects/people-eating-dry-food-249937/ | Pixabay Content License | 0.36 s | cut 15.4-15.78 s; silence trimmed; fade in 0.002 s / out 0.05 s; mono, 44.1 kHz; gain +2.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_pickup_01.ogg` | SFX 3D | Pick up a small object | RPG Audio: `handleSmallLeather.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.28 s | silence trimmed; mono, 44.1 kHz; gain +10.0 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_pickup_02.ogg` | SFX 3D | Pick up a small object | RPG Audio: `handleSmallLeather2.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.29 s | silence trimmed; mono, 44.1 kHz; gain +12.7 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_pickup_03.ogg` | SFX 3D | Pick up a small object | RPG Audio: `clothBelt2.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.62 s | silence trimmed; mono, 44.1 kHz; gain +2.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_push_crate_loop.ogg` | SFX 3D | Loop while pushing or pulling a wooden crate | Dragging huge wooden box on concrete floor | nematoki | https://pixabay.com/sound-effects/film-special-effects-dragging-huge-wooden-box-on-concrete-floor-618416/ | Pixabay Content License | 1.80 s | cut 2.5-4.6 s; made seamless loop (0.3 s equal-power crossfade of end into start); mono, 44.1 kHz; gain +0.6 dB to -16 LUFS max momentary |
| `Rat/rat_putdown_01.ogg` | SFX 3D | Put down a small object | RPG Audio: `bookPlace1.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.25 s | silence trimmed; mono, 44.1 kHz; gain -4.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_putdown_02.ogg` | SFX 3D | Put down a small object | RPG Audio: `bookPlace2.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.30 s | silence trimmed; mono, 44.1 kHz; gain -5.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_putdown_03.ogg` | SFX 3D | Put down a small object | RPG Audio: `bookPlace3.ogg` | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 | 0.26 s | silence trimmed; mono, 44.1 kHz; gain -5.3 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_squeak_01.ogg` | SFX 3D | Cute rat squeak | Rat Squeaks 1 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396297/ | Pixabay Content License | 0.45 s | cut 0.74-1.2 s; silence trimmed; fade in 0.002 s / out 0.03 s; mono, 44.1 kHz; gain +8.1 dB to -20 LUFS max momentary |
| `Rat/rat_squeak_02.ogg` | SFX 3D | Cute rat squeak | Rat Squeaks 4 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396298/ | Pixabay Content License | 0.28 s | cut 0.06-0.35 s; silence trimmed; fade in 0.002 s / out 0.03 s; mono, 44.1 kHz; gain +15.1 dB to -20 LUFS max momentary |
| `Rat/rat_squeak_03.ogg` | SFX 3D | Cute rat squeak | Rat Squeaks 3 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396299/ | Pixabay Content License | 0.38 s | cut 1.15-1.55 s; silence trimmed; fade in 0.002 s / out 0.03 s; mono, 44.1 kHz; gain +9.6 dB to -20 LUFS max momentary |
| `Rat/rat_squeak_04.ogg` | SFX 3D | Cute rat squeak | Rat Squeaks 5 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396300/ | Pixabay Content License | 0.50 s | cut 1.53-2.05 s; silence trimmed; fade in 0.002 s / out 0.03 s; mono, 44.1 kHz; gain +20.0 dB to -20 LUFS max momentary |
| `Rat/rat_squeak_05.ogg` | SFX 3D | Cute rat squeak | Rat Squeaks 2 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396301/ | Pixabay Content License | 0.50 s | cut 0.03-0.55 s; silence trimmed; fade in 0.002 s / out 0.03 s; mono, 44.1 kHz; gain +20.3 dB to -20 LUFS max momentary |
| `Rat/rat_squeak_06.ogg` | SFX 3D | Cute rat squeak | Rat Squeaks 2 FX | SOUND_GARAGE | https://pixabay.com/sound-effects/nature-rat-squeaks-1-fx-396301/ | Pixabay Content License | 0.28 s | cut 0.6-0.9 s; silence trimmed; fade in 0.002 s / out 0.03 s; mono, 44.1 kHz; gain +22.4 dB to -20 LUFS max momentary |
| `Rat/rat_step_01.ogg` | SFX 3D | Rat footstep (tiny tap) | Cartoon Running Footsteps | Universfield | https://pixabay.com/sound-effects/film-special-effects-cartoon-running-footsteps-250962/ | Pixabay Content License | 0.08 s | cut 0.06-0.15 s; pitched x1.25 (resampled, also shortens); silence trimmed; fade in 0.002 s / out 0.02 s; mono, 44.1 kHz; gain +3.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_step_02.ogg` | SFX 3D | Rat footstep (tiny tap) | Cartoon Running Footsteps | Universfield | https://pixabay.com/sound-effects/film-special-effects-cartoon-running-footsteps-250962/ | Pixabay Content License | 0.07 s | cut 0.35-0.44 s; pitched x1.25 (resampled, also shortens); silence trimmed; fade in 0.002 s / out 0.02 s; mono, 44.1 kHz; gain +7.6 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_step_03.ogg` | SFX 3D | Rat footstep (tiny tap) | Cartoon Running Footsteps | Universfield | https://pixabay.com/sound-effects/film-special-effects-cartoon-running-footsteps-250962/ | Pixabay Content License | 0.08 s | cut 0.45-0.54 s; pitched x1.25 (resampled, also shortens); silence trimmed; fade in 0.002 s / out 0.02 s; mono, 44.1 kHz; gain +5.4 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_step_04.ogg` | SFX 3D | Rat footstep (tiny tap) | Cartoon Running Footsteps | Universfield | https://pixabay.com/sound-effects/film-special-effects-cartoon-running-footsteps-250962/ | Pixabay Content License | 0.08 s | cut 0.65-0.74 s; pitched x1.25 (resampled, also shortens); silence trimmed; fade in 0.002 s / out 0.02 s; mono, 44.1 kHz; gain +7.9 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_step_05.ogg` | SFX 3D | Rat footstep (tiny tap) | Cartoon Running Footsteps | Universfield | https://pixabay.com/sound-effects/film-special-effects-cartoon-running-footsteps-250962/ | Pixabay Content License | 0.08 s | cut 0.75-0.84 s; pitched x1.25 (resampled, also shortens); silence trimmed; fade in 0.002 s / out 0.02 s; mono, 44.1 kHz; gain +7.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Rat/rat_step_06.ogg` | SFX 3D | Rat footstep (tiny tap) | Cartoon Running Footsteps | Universfield | https://pixabay.com/sound-effects/film-special-effects-cartoon-running-footsteps-250962/ | Pixabay Content License | 0.07 s | cut 0.96-1.05 s; pitched x1.25 (resampled, also shortens); silence trimmed; fade in 0.002 s / out 0.02 s; mono, 44.1 kHz; gain +12.0 dB to -16 LUFS max momentary (capped by true-peak limit) |

### Stealth

| File | Category | Intended use | Original title | Author | Source page | License | Length | Edits |
|---|---|---|---|---|---|---|---|---|
| `Stealth/stealth_caught_sting.ogg` | Stinger 2D | Caught! sting when exposure completes | Reveal Stinger | Universfield | https://pixabay.com/sound-effects/film-special-effects-reveal-stinger-153300/ | Pixabay Content License | 1.95 s | silence trimmed; fade in 0.002 s / out 0.3 s; stereo, 44.1 kHz; gain -2.0 dB to -17 LUFS max momentary |
| `Stealth/stealth_timer_tick_01.ogg` | Stinger 2D | Timer warning tick (alternate 01/02 as tick and tock) | Clock Tick | freesound_community | https://pixabay.com/sound-effects/household-clock-tick-101150/ | Pixabay Content License | 0.29 s | cut 0.07-0.36 s; silence trimmed; fade in 0.002 s / out 0.03 s; stereo, 44.1 kHz; gain +9.1 dB to -16 LUFS max momentary (capped by true-peak limit) |
| `Stealth/stealth_timer_tick_02.ogg` | Stinger 2D | Timer warning tick (alternate 01/02 as tick and tock) | Clock Tick | freesound_community | https://pixabay.com/sound-effects/household-clock-tick-101150/ | Pixabay Content License | 0.25 s | cut 0.39-0.66 s; silence trimmed; fade in 0.002 s / out 0.03 s; stereo, 44.1 kHz; gain +12.9 dB to -16 LUFS max momentary (capped by true-peak limit) |

### Jingles

| File | Category | Intended use | Original title | Author | Source page | License | Length | Edits |
|---|---|---|---|---|---|---|---|---|
| `Jingles/jingle_cheese_delivered.ogg` | Jingle 2D | Cheese delivered to the terrier | Music Jingles: `jingles_PIZZI02.ogg` | Kenney | https://kenney.nl/assets/music-jingles | CC0 1.0 | 0.95 s | silence trimmed; stereo, 44.1 kHz; gain -6.6 dB to -17 LUFS max momentary |
| `Jingles/jingle_lose.ogg` | Jingle 2D | Lose / game over stinger | Game Over Orchestral Stinger - Cartoon Defeat | Coghezzi | https://pixabay.com/sound-effects/musical-game-over-orchestral-stinger-cartoon-defeat-546515/ | Pixabay Content License | 2.47 s | silence trimmed; fade in 0.002 s / out 0.3 s; stereo, 44.1 kHz; gain -2.4 dB to -17 LUFS max momentary |
| `Jingles/jingle_morning_birds.ogg` | Jingle 2D | Morning arrived (birds, softer) | Peaceful Morning Birds | Virtual_Vibes | https://pixabay.com/sound-effects/nature-peaceful-morning-birds-383856/ | Pixabay Content License | 7.80 s | cut 11.6-19.4 s; silence trimmed; fade in 0.3 s / out 1.5 s; stereo, 44.1 kHz; gain -4.8 dB to -20 LUFS max momentary |
| `Jingles/jingle_morning_rooster.ogg` | Jingle 2D | Morning arrived (rooster) | Rooster crow | freesound_community | https://pixabay.com/sound-effects/nature-rooster-crow-105568/ | Pixabay Content License | 2.59 s | cut 1.2-3.8 s; silence trimmed; fade in 0.002 s / out 0.4 s; stereo, 44.1 kHz; gain -5.9 dB to -17 LUFS max momentary |
| `Jingles/jingle_star_pop_01.ogg` | Jingle 2D | Star pop on the results screen (01, 02, 03 rise in pitch) | Interface Sounds: `glass_005.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.11 s | silence trimmed; stereo, 44.1 kHz; gain +4.0 dB to -17 LUFS max momentary (capped by true-peak limit) |
| `Jingles/jingle_star_pop_02.ogg` | Jingle 2D | Star pop on the results screen (01, 02, 03 rise in pitch) | Interface Sounds: `glass_005.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.10 s | pitched x1.26 (resampled, also shortens); silence trimmed; stereo, 44.1 kHz; gain +4.4 dB to -17 LUFS max momentary (capped by true-peak limit) |
| `Jingles/jingle_star_pop_03.ogg` | Jingle 2D | Star pop on the results screen (01, 02, 03 rise in pitch) | Interface Sounds: `glass_005.ogg` | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 | 0.09 s | pitched x1.5 (resampled, also shortens); silence trimmed; stereo, 44.1 kHz; gain +5.0 dB to -17 LUFS max momentary (capped by true-peak limit) |
| `Jingles/jingle_win.ogg` | Jingle 2D | Win jingle | Fantasy Flute Stinger - Magical RPG Forest Victory | Coghezzi | https://pixabay.com/sound-effects/musical-fantasy-flute-stinger-magical-rpg-forest-victory-610812/ | Pixabay Content License | 2.80 s | silence trimmed; fade in 0.002 s / out 0.3 s; stereo, 44.1 kHz; gain +1.7 dB to -17 LUFS max momentary |

### Ambience

| File | Category | Intended use | Original title | Author | Source page | License | Length | Edits |
|---|---|---|---|---|---|---|---|---|
| `Ambience/amb_fridge_hum_loop.ogg` | Ambience 3D | Night kitchen fridge hum, seamless loop | Fridge buzz (loop) | freesound_community | https://pixabay.com/sound-effects/household-fridge-buzz-loop-39612/ | Pixabay Content License | 10.05 s | made seamless loop (1.0 s equal-power crossfade of end into start); mono, 44.1 kHz; gain +2.3 dB to -24 LUFS integrated |

### Music

| File | Category | Intended use | Original title | Author | Source page | License | Length | Edits |
|---|---|---|---|---|---|---|---|---|
| `Music/music_gameplay.ogg` | Music | Gameplay music | Lofi Restaurant | alex-morgan | https://pixabay.com/music/lofi-lofi-restaurant-568157/ | Pixabay Content License | 127.06 s | silence trimmed; fade in 0.002 s / out 0.5 s; stereo, 44.1 kHz; gain -10.1 dB to -20 LUFS integrated |
| `Music/music_menu.ogg` | Music | Menu music | Lofi Coffee Shop | alex-morgan | https://pixabay.com/music/lofi-lofi-coffee-shop-568150/ | Pixabay Content License | 113.86 s | silence trimmed; fade in 0.002 s / out 0.5 s; stereo, 44.1 kHz; gain -9.3 dB to -20 LUFS integrated |
## License notes

| License | Sources | Commercial use | Attribution | Redistribution of the files themselves |
|---|---|---|---|---|
| CC0 1.0 | Kenney packs: Interface Sounds, Impact Sounds, RPG Audio, Music Jingles. rubberduck: 75 CC0 breaking / falling / hit sfx | Yes | Not required | Allowed |
| Pixabay Content License | All files with a pixabay.com source page | Yes | Not required | **Not allowed on a standalone basis** |

- No file is CC-BY, CC-BY-NC, CC-BY-ND or "personal use only". No credit line is required.
- Pixabay does not allow selling or distributing its content "on a standalone basis", which means substantially unchanged and outside a work that adds creative effort. A built game is fine. A **public** repository with these OGG files would let anyone download them on their own. Before the repository goes public, move the Pixabay files out of version control (for example into a private submodule or a separate download step).
- Both music tracks were checked on their Pixabay pages on 2026-11-28 and are not "Content ID Registered". Videos of the game uploaded to YouTube should therefore not get Content ID claims for the music. Check again if a track is replaced.
- Pixabay files uploaded by `freesound_community` are Freesound recordings that Pixabay hosts under its own license. The Pixabay page is the source used here.
- Files were fetched on 2026-11-28. No source needed a login or CAPTCHA. Nothing was skipped for that reason.

### Optional credits

Credit is not required, but these lines can go into the game's credits screen:

```
Sound effects: Kenney (kenney.nl), CC0
Breaking sounds: rubberduck (opengameart.org), CC0
Sound effects from Pixabay: SOUND_GARAGE, Universfield, Coghezzi, Kuzu420, nematoki,
  MattiaMarcelli, Virtual_Vibes, Alex_Jauk, freesound_community
Music: "Lofi Coffee Shop" and "Lofi Restaurant" by alex-morgan (Pixabay)
```

### License files

| File | Covers |
|---|---|
| `LICENSES/Kenney_Interface_Sounds_License.txt` | Kenney Interface Sounds |
| `LICENSES/Kenney_Impact_Sounds_License.txt` | Kenney Impact Sounds |
| `LICENSES/Kenney_RPG_Audio_License.txt` | Kenney RPG Audio |
| `LICENSES/Kenney_Music_Jingles_License.txt` | Kenney Music Jingles |
| `LICENSES/OpenGameArt_rubberduck_75_CC0_Breaking_Falling_Hit_SFX.txt` | rubberduck pack (the zip has no license file, so this records the page's license) |
| `LICENSES/CC0_1.0_Universal_Legalcode.txt` | Full CC0 1.0 legal code |
| `LICENSES/Pixabay_Content_License.txt` | Summary and links for the Pixabay Content License |
