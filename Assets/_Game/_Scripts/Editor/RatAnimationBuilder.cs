#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Sets up the Mixamo clips in Art/Animation/Rat and builds the rat's Animator controller from the Starter Assets
    /// one: its locomotion and jump states stay, the climbing, pushing, hiding and carrying states are added.
    /// Re-running rebuilds the controller from scratch. Menu: Rat / Build Rat Animator.
    ///
    /// Clips are Humanoid and keep their root movement out of the pose. The Animator never moves the rat by itself:
    /// RatClimb takes the climbing clips' root motion while climbing and shimmying (OnAnimatorMove), and the other
    /// scripts move the rat everywhere else.
    ///
    /// The climbing clips carry the body at one shared height above the rat's position (centre of mass based, see
    /// ClimbBodyHeight), so moving between them never makes the body jump. Before, each kept the height its take started
    /// at, and climbing down sat 0.75 units higher than climbing up.
    /// </summary>
    public static class RatAnimationBuilder
    {
        const string ClipFolder = "Assets/_Game/Art/Animation/Rat";
        const string ControllerPath = "Assets/_Game/Art/Animation/RatAnimator.controller";
        const string MaskPath = "Assets/_Game/Art/Animation/RatUpperBody.mask";
        const string StarterControllerPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";

        /// <summary>Mixamo file name (after the @), clip name in the project, loops, climbing (shares the climbing body height).</summary>
        static readonly (string file, string clip, bool loop, bool climb)[] Clips =
        {
            ("Box Idle", "CarryIdle", true, false),
            ("Picking Up", "PickUp", false, false),
            ("Putting Down", "PutDown", false, false),
            ("Push Start", "PushStart", false, false),
            ("Pushing", "Push", true, false),
            ("Pull Heavy Object", "Pull", true, false),
            ("Jump To Hang", "JumpToHang", false, true),
            ("Hanging Idle", "HangIdle", true, true),
            ("Left Shimmy", "ShimmyLeft", true, true),
            ("Right Shimmy", "ShimmyRight", true, true),
            ("Climbing Up Wall", "ClimbUp", true, true),
            ("Climbing Down Wall", "ClimbDown", true, true),
            ("Freehang Climb", "PullUp", false, true),
            ("Jump From Wall", "JumpOff", false, true),
            ("Crouching Idle", "Hide", true, false),
            ("Crouched Walking", "IntroCrawl", true, false),
            ("Crouched To Standing", "IntroStand", false, false),
        };

        /// <summary>Long Mixamo clips cut down to the bend and back, seconds either side of the lowest point.</summary>
        static readonly (string clip, float before, float after)[] TrimAroundLowest =
        {
            ("PickUp", 0.9f, 0.7f),
            ("PutDown", 0.9f, 0.7f),
        };

        /// <summary>Clips cut to a fixed window (seconds). The pull-up keeps only the main lift: RatClimb is quick.</summary>
        static readonly (string clip, float from, float to)[] TrimToWindow =
        {
            ("PushStart", 0f, 1.2f),
            ("PullUp", 0.2f, 99f),     // the whole climb over the top and the stand-up
            ("JumpToHang", 0.6f, 1.8f), // from the hands reaching the lip to hanging still
        };

        /// <summary>Seconds the rat takes to pull up onto a ledge (2.4 chosen 2026-11-26; 3.2 on 2026-11-27, when the whole rat became 25% slower).</summary>
        const float PullUpSeconds = 3.2f;

        /// <summary>
        /// Height of the body's centre of mass above the rat's position in every climbing clip (Humanoid units, which the
        /// avatar scales to about 0.56 for the rat). 1.21 keeps the hips where the hang clip already had them (0.65 above
        /// the rat), so the hang heights RatClimb uses (edgeHangDrop) still put the hands on the lip. Measured in Play mode.
        /// </summary>
        const float ClimbBodyHeight = 1.21f;

        [MenuItem("Rat/Build Rat Animator")]
        public static void Build()
        {
            if (!ImportClips()) return;
            var controller = BuildController();

            var root = PrefabUtility.LoadPrefabContents(RatSceneBuilder.RatPrefabPath);
            ApplyToRat(root);
            BakeTimings(root);
            PrefabUtility.SaveAsPrefabAsset(root, RatSceneBuilder.RatPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);

            AssetDatabase.SaveAssets();
            Debug.Log($"[RatAnimationBuilder] Built {ControllerPath} with {controller.layers.Length} layers and gave it to the Rat prefab.");
        }

        /// <summary>Gives the rat the controller and the component that drives it. True when something changed.</summary>
        public static bool ApplyToRat(GameObject rat)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) return false;

            bool changed = false;
            var animator = rat.GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != controller)
            {
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                changed = true;
            }
            if (rat.GetComponent<RatAnimation>() == null)
            {
                rat.AddComponent<RatAnimation>();
                changed = true;
            }
            return changed;
        }

        /// <summary>
        /// Gives the rat scripts the timing the clips need: the pull-up path (share of height and of forward move over
        /// time, read from the clip's root motion), the catch path into a hang, and the moment the hands touch the
        /// object in pick-up and put-down.
        /// </summary>
        static void BakeTimings(GameObject rat)
        {
            var climb = rat.GetComponent<RatClimb>();
            var pullUp = Clip("PullUp");
            if (climb != null && pullUp != null)
            {
                climb.pullUpTime = PullUpSeconds;
                climb.pullUpRise = Normalised(pullUp, "RootT.y", 0f);
                climb.pullUpForward = Normalised(pullUp, "RootT.z", 0f); // the clip's small lean back is left out
            }
            var catchClip = Clip("JumpToHang");
            if (climb != null && catchClip != null) climb.hangCatchPath = Normalised(catchClip, "RootT.y", -0.5f);

            var grip = rat.GetComponent<RatGrip>();
            if (grip != null)
            {
                grip.pickUpContact = LowestShare(Clip("PickUp"), grip.pickUpContact);
                grip.putDownContact = LowestShare(Clip("PutDown"), grip.putDownContact);
            }
        }

        /// <summary>A root curve rescaled to go from 0 at the start to 1 at the end, sampled into keys over 0..1.</summary>
        static AnimationCurve Normalised(AnimationClip clip, string property, float floor)
        {
            var curve = RootCurve(clip, property);
            var result = new AnimationCurve();
            if (curve == null) { result.AddKey(0f, 0f); result.AddKey(1f, 1f); return result; }

            float start = curve.Evaluate(0f), end = curve.Evaluate(clip.length);
            float range = Mathf.Abs(end - start) < 0.001f ? 1f : end - start;
            const int samples = 30;
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                result.AddKey(t, Mathf.Max(floor, (curve.Evaluate(t * clip.length) - start) / range));
            }
            for (int i = 0; i < result.length; i++) result.SmoothTangents(i, 0f);
            return result;
        }

        /// <summary>Share of the clip at which the body is lowest: where the hands reach the floor.</summary>
        static float LowestShare(AnimationClip clip, float fallback)
        {
            var curve = clip != null ? RootCurve(clip, "RootT.y") : null;
            if (curve == null || clip.length <= 0f) return fallback;
            float lowest = Extreme(curve, 0f, clip.length, lowestValue: true);
            return Mathf.Clamp01(lowest / clip.length);
        }

        static AnimationCurve RootCurve(AnimationClip clip, string property)
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                if (binding.propertyName == property) return AnimationUtility.GetEditorCurve(clip, binding);
            return null;
        }

        // ---- clips ----------------------------------------------------------------------------------------

        static string PathFor(string file)
        {
            foreach (string path in Directory.GetFiles(ClipFolder, "*.fbx"))
                if (Path.GetFileNameWithoutExtension(path).EndsWith("@" + file)) return path.Replace('\\', '/');
            return null;
        }

        static bool ImportClips()
        {
            bool ok = true;
            foreach (var c in Clips)
            {
                string path = PathFor(c.file);
                if (path == null)
                {
                    Debug.LogError($"[RatAnimationBuilder] Missing Mixamo clip '{c.file}' in {ClipFolder}");
                    ok = false;
                    continue;
                }

                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = true;
                importer.clipAnimations = new ModelImporterClipAnimation[0]; // measure trims on the full take, also on re-runs
                importer.SaveAndReimport();

                var source = importer.defaultClipAnimations;
                if (source.Length == 0) { Debug.LogError($"[RatAnimationBuilder] No animation in {path}"); ok = false; continue; }

                var clip = source[0];
                clip.name = c.clip;
                clip.loopTime = c.loop;
                clip.loopPose = false;
                clip.lockRootRotation = true;          // facing comes from the rat, not the clip
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = false;          // height and travel stay out of the pose: the scripts move the rat
                clip.lockRootPositionXZ = false;
                clip.heightFromFeet = false;
                // Climbing clips: the body sits at one shared height (centre of mass based); the others keep their take's.
                clip.keepOriginalPositionY = !c.climb;
                clip.heightOffset = c.climb ? -ClimbBodyHeight : 0f; // a negative offset raises the body
                Trim(path, c.clip, ref clip);

                importer.clipAnimations = new[] { clip };
                importer.SaveAndReimport();
            }
            return ok;
        }

        static void Trim(string path, string name, ref ModelImporterClipAnimation clip)
        {
            var source = LoadClip(path);
            if (source == null) return;
            float fps = source.frameRate;
            float first = clip.firstFrame / fps, last = clip.lastFrame / fps;

            foreach (var t in TrimToWindow)
            {
                if (t.clip != name) continue;
                clip.firstFrame = Mathf.Clamp(t.from, first, last) * fps;
                clip.lastFrame = Mathf.Clamp(t.to, first, last) * fps;
            }

            var height = BodyHeight(source);
            if (height == null) return;

            foreach (var t in TrimAroundLowest)
            {
                if (t.clip != name) continue;
                float lowest = Extreme(height, 0f, float.MaxValue, lowestValue: true);
                clip.firstFrame = Mathf.Max(first, lowest - t.before) * fps;
                clip.lastFrame = Mathf.Min(last, lowest + t.after) * fps;
            }
        }

        static AnimationCurve BodyHeight(AnimationClip source)
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
                if (binding.propertyName == "RootT.y")
                {
                    var curve = AnimationUtility.GetEditorCurve(source, binding);
                    return curve != null && curve.length > 0 ? curve : null;
                }
            return null;
        }

        /// <summary>Time of the lowest or highest key between two times.</summary>
        static float Extreme(AnimationCurve curve, float from, float to, bool lowestValue)
        {
            float time = from, best = lowestValue ? float.MaxValue : float.MinValue;
            foreach (var key in curve.keys)
            {
                if (key.time < from || key.time > to) continue;
                if (lowestValue ? key.value < best : key.value > best) { best = key.value; time = key.time; }
            }
            return time;
        }

        static AnimationClip LoadClip(string path)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
            return null;
        }

        static AnimationClip Clip(string name)
        {
            foreach (var c in Clips)
                if (c.clip == name) return LoadClip(PathFor(c.file));
            return null;
        }

        // ---- controller -----------------------------------------------------------------------------------

        static AnimatorController BuildController()
        {
            string guid = AssetDatabase.AssetPathToGUID(ControllerPath);
            AssetDatabase.DeleteAsset(ControllerPath);
            AssetDatabase.CopyAsset(StarterControllerPath, ControllerPath);
            KeepGuid(ControllerPath, guid);
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

            ac.AddParameter("Mode", AnimatorControllerParameterType.Int);
            ac.AddParameter("ModeChanged", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("JumpOff", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Carrying", AnimatorControllerParameterType.Bool);
            ac.AddParameter(Float("HeavyDir", 1f));
            ac.AddParameter("HeavyRate", AnimatorControllerParameterType.Float);
            ac.AddParameter(Float("ClimbDir", 1f));
            ac.AddParameter("ClimbRate", AnimatorControllerParameterType.Float);
            ac.AddParameter("Shimmy", AnimatorControllerParameterType.Float);
            ac.AddParameter(Float("HangRate", 1f));
            // Progress (0 to 1) of one-off actions; the matching states show the clip frame for that progress.
            ac.AddParameter(Float("PullUpTime", 0f));
            ac.AddParameter(Float("HangCatchTime", 1f));
            ac.AddParameter(Float("GrabTime", 1f));
            ac.AddParameter(Float("PickUpTime", 1f));
            ac.AddParameter(Float("PutDownTime", 1f));

            BuildBaseLayer(ac);
            BuildCarryLayer(ac);

            // Hand IK (RatAnimation.OnAnimatorIK) runs on the base layer and on the carry layer, which owns the arms.
            var layers = ac.layers;
            foreach (var i in new[] { 0, layers.Length - 1 }) layers[i].iKPass = true;
            ac.layers = layers;

            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
            return ac;
        }

        /// <summary>A rebuilt asset keeps the ID of the one it replaces, so the prefab and anything else that uses it stay linked.</summary>
        static void KeepGuid(string path, string oldGuid)
        {
            string newGuid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(oldGuid) || newGuid == oldGuid) return;
            string meta = path + ".meta";
            File.WriteAllText(meta, File.ReadAllText(meta).Replace(newGuid, oldGuid));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        static AnimatorControllerParameter Float(string name, float value) =>
            new AnimatorControllerParameter { name = name, type = AnimatorControllerParameterType.Float, defaultFloat = value };

        static void BuildBaseLayer(AnimatorController ac)
        {
            var sm = ac.layers[0].stateMachine;
            AnimatorState locomotion = null, inAir = null;
            foreach (var s in sm.states)
            {
                if (s.state.name == "Idle Walk Run Blend") locomotion = s.state;
                if (s.state.name == "InAir") inAir = s.state;
            }

            // Taking hold follows RatGrip's grab progress; pushing and pulling play at the rate that matches the speed.
            var grab = TimedState(sm, "HeavyGrab", "PushStart", "GrabTime", new Vector3(500, 300));
            var heavy = ac.CreateBlendTreeInController("Heavy", out var heavyTree, 0);
            heavyTree.blendParameter = "HeavyDir";
            heavyTree.AddChild(Clip("Pull"), -1f);
            heavyTree.AddChild(Clip("Push"), 1f);
            heavy.speedParameterActive = true;
            heavy.speedParameter = "HeavyRate";
            Place(sm, heavy, new Vector3(750, 300));
            Done(grab, heavy, "GrabTime", 0.1f);

            var climb = ac.CreateBlendTreeInController("Climb", out var climbTree, 0);
            climbTree.blendParameter = "ClimbDir";
            climbTree.AddChild(Clip("ClimbDown"), -1f);
            climbTree.AddChild(Clip("ClimbUp"), 1f);
            climb.speedParameterActive = true;
            climb.speedParameter = "ClimbRate";
            Place(sm, climb, new Vector3(500, 380));

            var hangEnter = TimedState(sm, "HangEnter", "JumpToHang", "HangCatchTime", new Vector3(500, 460));
            var hang = ac.CreateBlendTreeInController("Hang", out var hangTree, 0);
            hangTree.blendParameter = "Shimmy";
            hangTree.AddChild(Clip("ShimmyLeft"), -1f);
            hangTree.AddChild(Clip("HangIdle"), 0f);
            hangTree.AddChild(Clip("ShimmyRight"), 1f);
            hang.speedParameterActive = true;
            hang.speedParameter = "HangRate";
            Place(sm, hang, new Vector3(750, 460));
            Done(hangEnter, hang, "HangCatchTime", 0.1f);

            // The pull-up shows the frame for RatClimb's progress; RatClimb moves the rat along the clip's own path.
            var pullUp = TimedState(sm, "PullUp", "PullUp", "PullUpTime", new Vector3(500, 540));

            var hide = State(sm, "Hide", "Hide", new Vector3(500, 620));
            var jumpOff = State(sm, "JumpOff", "JumpOff", new Vector3(500, 700));
            Exit(jumpOff, inAir, 0.8f);

            // Mode changes come from RatAnimation. ModeChanged makes each one fire once, so states can chain.
            // Durations are fixed seconds. Progress-driven states blend in fast so the shown frame is the real one.
            var t = sm.AddAnyStateTransition(jumpOff);
            Setup(t, 0.1f);
            t.AddCondition(AnimatorConditionMode.If, 0, "JumpOff");

            ModeEntry(sm, 1, grab, 0.08f);
            ModeEntry(sm, 2, climb, 0.15f);
            ModeEntry(sm, 3, hangEnter, 0.08f);
            ModeEntry(sm, 4, pullUp, 0.08f);
            ModeEntry(sm, 5, hide, 0.25f);

            var toGround = ModeEntry(sm, 0, locomotion, 0.2f);
            toGround.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            var toAir = ModeEntry(sm, 0, inAir, 0.15f);
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
        }

        static void BuildCarryLayer(AnimatorController ac)
        {
            ac.AddLayer("Carry");
            var layers = ac.layers;
            int index = layers.Length - 1;
            layers[index].defaultWeight = 0f; // RatAnimation fades it in while carrying
            layers[index].avatarMask = UpperBodyMask();
            layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
            ac.layers = layers;

            var sm = ac.layers[index].stateMachine;
            var empty = sm.AddState("Empty", new Vector3(300, 100));
            var pickUp = TimedState(sm, "PickUp", "PickUp", "PickUpTime", new Vector3(550, 0));
            var carry = State(sm, "Carry", "CarryIdle", new Vector3(800, 90));
            var putDown = TimedState(sm, "PutDown", "PutDown", "PutDownTime", new Vector3(550, 200));
            foreach (var s in new[] { empty, pickUp, carry, putDown }) s.writeDefaultValues = false;
            sm.defaultState = empty;
            sm.exitPosition = new Vector3(850, 190);

            // Pick-up and put-down show the frame for RatGrip's progress; the object moves with the hands.
            When(empty, pickUp, true);
            Done(pickUp, carry, "PickUpTime", 0.12f);
            When(pickUp, putDown, false);
            When(carry, putDown, false);
            Done(putDown, empty, "PutDownTime", 0.1f);
            When(putDown, pickUp, true);
        }

        static AvatarMask UpperBodyMask()
        {
            AssetDatabase.DeleteAsset(MaskPath);
            var mask = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                // The torso belongs to the carry pose too: the walk's sway would otherwise swing the held arms.
                bool upper = part is AvatarMaskBodyPart.Body or AvatarMaskBodyPart.Head or AvatarMaskBodyPart.LeftArm or AvatarMaskBodyPart.RightArm
                    or AvatarMaskBodyPart.LeftFingers or AvatarMaskBodyPart.RightFingers
                    or AvatarMaskBodyPart.LeftHandIK or AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            AssetDatabase.CreateAsset(mask, MaskPath);
            return mask;
        }


        // ---- graph helpers ----------------------------------------------------------------------------------

        static AnimatorState State(AnimatorStateMachine sm, string name, string clip, Vector3 position, float speed = 1f)
        {
            var state = sm.AddState(name, position);
            state.motion = Clip(clip);
            state.speed = speed;
            return state;
        }

        /// <summary>A state whose clip frame is set by a 0..1 parameter instead of by time.</summary>
        static AnimatorState TimedState(AnimatorStateMachine sm, string name, string clip, string timeParameter, Vector3 position)
        {
            var state = State(sm, name, clip, position);
            state.timeParameterActive = true;
            state.timeParameter = timeParameter;
            return state;
        }

        /// <summary>Leave a progress-driven state when its progress parameter reaches the end.</summary>
        static void Done(AnimatorState from, AnimatorState to, string timeParameter, float duration)
        {
            var t = from.AddTransition(to);
            Setup(t, duration);
            t.AddCondition(AnimatorConditionMode.Greater, 0.99f, timeParameter);
        }

        static void Place(AnimatorStateMachine sm, AnimatorState state, Vector3 position)
        {
            var states = sm.states;
            for (int i = 0; i < states.Length; i++)
                if (states[i].state == state) states[i].position = position;
            sm.states = states;
        }

        static AnimatorStateTransition ModeEntry(AnimatorStateMachine sm, int mode, AnimatorState target, float duration)
        {
            var t = sm.AddAnyStateTransition(target);
            Setup(t, duration);
            t.AddCondition(AnimatorConditionMode.Equals, mode, "Mode");
            t.AddCondition(AnimatorConditionMode.If, 0, "ModeChanged");
            return t;
        }

        static void Exit(AnimatorState from, AnimatorState to, float exitTime)
        {
            var t = from.AddTransition(to);
            Setup(t, 0.15f);
            t.hasExitTime = true;
            t.exitTime = exitTime;
        }

        static void When(AnimatorState from, AnimatorState to, bool carrying)
        {
            var t = from.AddTransition(to);
            Setup(t, 0.12f);
            t.AddCondition(carrying ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "Carrying");
        }

        static void Setup(AnimatorStateTransition t, float duration)
        {
            t.hasExitTime = false;
            t.hasFixedDuration = true; // seconds, whatever the clip length or playback rate
            t.duration = duration;
            t.canTransitionToSelf = false;
        }
    }
}
#endif
