#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Builds the sound cues from the files in Assets/_Game/Audio and wires them into the game (docs/AUDIO_ASSETS.md,
    /// docs/GAMEPLAY_SYSTEMS.md "Audio"). Menu: Rat / Audio / Build Audio.
    /// - One SfxCue per sound event in Audio/Cues/(group)/, with its clips, level, pitch spread, 2D/3D and repeat limits.
    ///   The table below is the one place where relative levels are set (the files themselves are levelled per category).
    /// - The UiSounds asset used by every button and popup.
    /// - RatMechanics: an "Audio" object with GameplayAudio, HomeownerAudio, ImpactAudio and the gameplay music, the
    ///   fridge ambience, and an impact material on every NoiseMaker.
    /// - The Rat prefab: RatAudio.
    /// Re-running updates the cues in place (their GUIDs stay), so hand-tuned cue values are overwritten: tune them here.
    /// </summary>
    public static class RatAudioBuilder
    {
        const string Root = AudioImport.AudioRoot;
        const string CueRoot = Root + "Cues/";

        // 3D settings: the camera (and the listener) sit about 10 units from the rat.
        const float RatBlend = 0.35f, WorldBlend = 0.5f, OwnerBlend = 0.3f;

        [MenuItem("Rat/Audio/Build Audio")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;

            BuildUiSounds();
            ApplyToRatPrefab();

            var scene = EditorSceneManager.OpenScene(RatSceneBuilder.ScenePath);
            PlaceSceneAudio();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (!string.IsNullOrEmpty(previous) && File.Exists(previous) && previous != RatSceneBuilder.ScenePath)
                EditorSceneManager.OpenScene(previous);
            AssetDatabase.SaveAssets();
            Debug.Log("[RatAudioBuilder] Cues built and wired into RatMechanics, the Rat prefab and the UI.");
        }

        // ---- cues ---------------------------------------------------------------------------------------------

        static SfxCue Cue(string group, string name, string clipPattern, AudioBus bus, float volume,
            float spatial = 0f, float cooldown = 0.05f, int voices = 3, float pitchJitter = 0.04f, bool loop = false,
            float volumeJitter = 0.05f, float minDistance = 4f, float maxDistance = 32f, bool alternate = false)
        {
            string folder = CueRoot + group;
            EnsureFolder(folder);
            string path = $"{folder}/Cue_{name}.asset";
            var cue = AssetDatabase.LoadAssetAtPath<SfxCue>(path);
            if (cue == null)
            {
                cue = ScriptableObject.CreateInstance<SfxCue>();
                AssetDatabase.CreateAsset(cue, path);
            }
            cue.clips = Clips(clipPattern);
            if (cue.clips.Length == 0) Debug.LogError($"[RatAudioBuilder] No clips match {clipPattern}");
            cue.bus = bus;
            cue.volume = volume;
            cue.volumeJitter = loop ? 0f : volumeJitter;
            cue.pitch = 1f;
            cue.pitchJitter = loop ? 0f : pitchJitter;
            cue.spatialBlend = spatial;
            cue.minDistance = minDistance;
            cue.maxDistance = maxDistance;
            cue.cooldown = cooldown;
            cue.maxVoices = voices;
            cue.loop = loop;
            cue.alternate = alternate;
            EditorUtility.SetDirty(cue);
            return cue;
        }

        /// <summary>Clips by path pattern relative to the audio root, e.g. "Rat/rat_step_*".</summary>
        static AudioClip[] Clips(string pattern)
        {
            string dir = Path.GetDirectoryName(Root + pattern).Replace('\\', '/');
            string file = Path.GetFileName(pattern);
            if (!Directory.Exists(dir)) return new AudioClip[0];
            return Directory.GetFiles(dir, file + (file.EndsWith(".ogg") ? "" : ".ogg"))
                .Select(p => p.Replace('\\', '/'))
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .Where(c => c != null)
                .ToArray();
        }

        static void BuildUiSounds()
        {
            var ui = AssetDatabase.LoadAssetAtPath<UiSounds>(RatUIBuilder.UiSoundsPath);
            if (ui == null)
            {
                EnsureFolder(Path.GetDirectoryName(RatUIBuilder.UiSoundsPath).Replace('\\', '/'));
                ui = ScriptableObject.CreateInstance<UiSounds>();
                AssetDatabase.CreateAsset(ui, RatUIBuilder.UiSoundsPath);
            }
            ui.hover = Cue("UI", "Hover", "UI/ui_hover_*", AudioBus.Ui, 0.32f, cooldown: 0.06f, voices: 2, pitchJitter: 0.05f);
            ui.click = Cue("UI", "Click", "UI/ui_click_*", AudioBus.Ui, 0.6f, cooldown: 0.05f, voices: 2);
            ui.back = Cue("UI", "Back", "UI/ui_back_*", AudioBus.Ui, 0.55f, cooldown: 0.05f, voices: 2);
            ui.confirm = Cue("UI", "Confirm", "UI/ui_confirm", AudioBus.Ui, 0.6f, cooldown: 0.1f, voices: 1, pitchJitter: 0f);
            ui.toggleOn = Cue("UI", "ToggleOn", "UI/ui_toggle_on", AudioBus.Ui, 0.6f, cooldown: 0.05f, voices: 2);
            ui.toggleOff = Cue("UI", "ToggleOff", "UI/ui_toggle_off", AudioBus.Ui, 0.6f, cooldown: 0.05f, voices: 2);
            ui.sliderTick = Cue("UI", "SliderTick", "UI/ui_slider_tick_*", AudioBus.Ui, 0.3f, cooldown: 0.04f, voices: 2, pitchJitter: 0f);
            ui.popupOpen = Cue("UI", "PopupOpen", "UI/ui_popup_open", AudioBus.Ui, 0.5f, cooldown: 0.15f, voices: 1);
            ui.popupClose = Cue("UI", "PopupClose", "UI/ui_popup_close", AudioBus.Ui, 0.45f, cooldown: 0.15f, voices: 1);
            ui.dive = Cue("UI", "Dive", "UI/ui_transition_whoosh", AudioBus.Ui, 0.75f, cooldown: 1f, voices: 1, pitchJitter: 0f);
            ui.stars = new[]
            {
                Cue("UI", "Star1", "Jingles/jingle_star_pop_01", AudioBus.Ui, 0.7f, cooldown: 0f, voices: 1, pitchJitter: 0f),
                Cue("UI", "Star2", "Jingles/jingle_star_pop_02", AudioBus.Ui, 0.7f, cooldown: 0f, voices: 1, pitchJitter: 0f),
                Cue("UI", "Star3", "Jingles/jingle_star_pop_03", AudioBus.Ui, 0.75f, cooldown: 0f, voices: 1, pitchJitter: 0f),
            };
            EditorUtility.SetDirty(ui);
        }

        static void ApplyToRatPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(RatSceneBuilder.RatPrefabPath);
            var rat = root.GetComponent<RatAudio>();
            if (rat == null) rat = root.AddComponent<RatAudio>();
            const string g = "Rat";
            // Cartoon walk (heavier foot a, lighter foot b, alternating). rat_step_* is the earlier cartoon-run set, kept as a swap.
            rat.step = Cue(g, "Step", "Rat/rat_walk_*", AudioBus.Sfx, 0.45f, RatBlend, cooldown: 0.08f, voices: 3, pitchJitter: 0.06f, volumeJitter: 0.12f, alternate: true);
            rat.jump = Cue(g, "Jump", "Rat/rat_jump_*", AudioBus.Sfx, 0.5f, RatBlend, cooldown: 0.2f, voices: 1, pitchJitter: 0.06f);
            rat.land = Cue(g, "Land", "Rat/rat_land_*", AudioBus.Sfx, 0.6f, RatBlend, cooldown: 0.15f, voices: 1);
            rat.squeak = Cue(g, "Squeak", "Rat/rat_squeak_*", AudioBus.Sfx, 0.45f, RatBlend, cooldown: 1.5f, voices: 1, pitchJitter: 0.08f);
            rat.pickUp = Cue(g, "PickUp", "Rat/rat_pickup_*", AudioBus.Sfx, 0.6f, RatBlend, cooldown: 0.2f, voices: 1);
            rat.putDown = Cue(g, "PutDown", "Rat/rat_putdown_*", AudioBus.Sfx, 0.6f, RatBlend, cooldown: 0.2f, voices: 1);
            rat.grab = Cue(g, "Grab", "Rat/rat_grab_*", AudioBus.Sfx, 0.5f, RatBlend, cooldown: 0.5f, voices: 1, pitchJitter: 0.06f);
            rat.dragLoop = Cue(g, "DragLoop", "Rat/rat_push_crate_loop", AudioBus.Sfx, 0.45f, RatBlend, cooldown: 0f, voices: 1, loop: true);
            rat.climb = Cue(g, "Climb", "Rat/rat_climb_scratch_*", AudioBus.Sfx, 0.45f, RatBlend, cooldown: 0.12f, voices: 2, pitchJitter: 0.1f);
            rat.hide = Cue(g, "Hide", "Rat/rat_hide_rustle_*", AudioBus.Sfx, 0.5f, RatBlend, cooldown: 1f, voices: 1);
            PrefabUtility.SaveAsPrefabAsset(root, RatSceneBuilder.RatPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---- scene ---------------------------------------------------------------------------------------------

        /// <summary>Adds the run audio to the open RatMechanics scene, replacing its own "Audio" root. Saving is up to the caller.</summary>
        public static void PlaceSceneAudio()
        {
            var old = GameObject.Find("Audio");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Audio");

            var music = root.AddComponent<SceneMusic>();
            music.track = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Music/music_gameplay.ogg");

            const string w = "World", s = "Stealth", j = "Jingles";
            var run = root.AddComponent<GameplayAudio>();
            run.cheeseDelivered = Cue(j, "CheeseDelivered", "Jingles/jingle_cheese_delivered", AudioBus.Ui, 0.75f, cooldown: 0.3f, voices: 1, pitchJitter: 0f);
            run.nibble = Cue("Rat", "Nibble", "Rat/rat_nibble_*", AudioBus.Sfx, 0.55f, cooldown: 0.3f, voices: 1, pitchJitter: 0.08f);
            run.tick = Cue(s, "Tick", "Stealth/stealth_timer_tick_01", AudioBus.Ui, 0.5f, cooldown: 0.3f, voices: 1, pitchJitter: 0f);
            run.tock = Cue(s, "Tock", "Stealth/stealth_timer_tick_02", AudioBus.Ui, 0.5f, cooldown: 0.3f, voices: 1, pitchJitter: 0f);
            run.caught = Cue(s, "Caught", "Stealth/stealth_caught_sting", AudioBus.Ui, 0.85f, cooldown: 1f, voices: 1, pitchJitter: 0f);
            run.morning = Cue(j, "Morning", "Jingles/jingle_morning_rooster", AudioBus.Ui, 0.7f, cooldown: 1f, voices: 1, pitchJitter: 0f);
            run.morningBirds = Cue(j, "MorningBirds", "Jingles/jingle_morning_birds", AudioBus.Ambience, 0.5f, cooldown: 1f, voices: 1, pitchJitter: 0f);
            run.win = Cue(j, "Win", "Jingles/jingle_win", AudioBus.Ui, 0.8f, cooldown: 1f, voices: 1, pitchJitter: 0f);
            run.lose = Cue(j, "Lose", "Jingles/jingle_lose", AudioBus.Ui, 0.75f, cooldown: 1f, voices: 1, pitchJitter: 0f);
            run.ambience = Cue("Ambience", "FridgeHum", "Ambience/amb_fridge_hum_loop", AudioBus.Ambience, 0.6f, 0.7f, cooldown: 0f, voices: 1,
                loop: true, minDistance: 6f, maxDistance: 45f);
            var fridge = GameObject.Find("Fridge");
            run.ambienceSource = fridge != null ? fridge.transform : null;

            var owner = root.AddComponent<HomeownerAudio>();
            const string h = "World/Homeowner/";
            owner.footstepFar = Cue("Homeowner", "StepWood", h + "homeowner_step_wood_*", AudioBus.Sfx, 0.9f, OwnerBlend, cooldown: 0.2f, voices: 2, pitchJitter: 0.04f);
            owner.footstepNear = Cue("Homeowner", "StepTile", h + "homeowner_step_tile_*", AudioBus.Sfx, 0.9f, OwnerBlend, cooldown: 0.2f, voices: 2, pitchJitter: 0.04f);
            owner.switchOn = Cue("Homeowner", "SwitchOn", h + "light_switch_on", AudioBus.Sfx, 0.95f, OwnerBlend, cooldown: 0.5f, voices: 1, pitchJitter: 0f);
            owner.switchOff = Cue("Homeowner", "SwitchOff", h + "light_switch_off", AudioBus.Sfx, 0.9f, OwnerBlend, cooldown: 0.5f, voices: 1, pitchJitter: 0f);
            owner.shadow = Object.FindFirstObjectByType<HomeownerShadow>();

            // Files are levelled alike; weight is set here: light 0.45, medium 0.7, heavy 1.
            var impacts = root.AddComponent<ImpactAudio>();
            var sets = new List<ImpactAudio.MaterialCues>();
            foreach (var (material, name) in new[] { (ImpactMaterial.Soft, "soft"), (ImpactMaterial.Glass, "glass"),
                         (ImpactMaterial.Ceramic, "ceramic"), (ImpactMaterial.Metal, "metal"), (ImpactMaterial.Wood, "wood") })
            {
                string title = char.ToUpper(name[0]) + name.Substring(1);
                string f = $"World/Impacts/impact_{name}";
                var set = new ImpactAudio.MaterialCues
                {
                    material = material,
                    light = Cue(w, $"{title}Light", f + "_light_*", AudioBus.Sfx, 0.45f, WorldBlend, cooldown: 0.06f, voices: 3, pitchJitter: 0.07f),
                    medium = Cue(w, $"{title}Medium", f + "_medium_*", AudioBus.Sfx, 0.7f, WorldBlend, cooldown: 0.06f, voices: 3, pitchJitter: 0.06f),
                    heavy = Cue(w, $"{title}Heavy", f + "_heavy_*", AudioBus.Sfx, 1f, WorldBlend, cooldown: 0.08f, voices: 3, pitchJitter: 0.05f),
                };
                if (material == ImpactMaterial.Glass)
                    set.breakLayer = Cue(w, "GlassShatter", "World/Impacts/impact_glass_shatter_*", AudioBus.Sfx, 0.85f, WorldBlend, cooldown: 0.3f, voices: 2);
                if (material == ImpactMaterial.Ceramic)
                    set.breakLayer = Cue(w, "CeramicCrack", "World/Impacts/impact_ceramic_break_*", AudioBus.Sfx, 0.85f, WorldBlend, cooldown: 0.3f, voices: 2);
                sets.Add(set);
            }
            impacts.materials = sets.ToArray();

            foreach (var maker in Object.FindObjectsByType<NoiseMaker>(FindObjectsSortMode.None))
            {
                maker.material = NoiseMaker.GuessMaterial(maker.name);
                EditorUtility.SetDirty(maker);
            }
        }

        static void EnsureFolder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
