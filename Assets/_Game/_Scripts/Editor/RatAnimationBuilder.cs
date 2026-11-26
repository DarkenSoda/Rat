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
    /// Clips are Humanoid and keep their root movement out of the pose; the rat's Animator does not apply root
    /// motion, so every clip plays in place and the rat scripts keep moving the rat.
    /// </summary>
    public static class RatAnimationBuilder
    {
        const string ClipFolder = "Assets/_Game/Art/Animation/Rat";
        const string ControllerPath = "Assets/_Game/Art/Animation/RatAnimator.controller";
        const string MaskPath = "Assets/_Game/Art/Animation/RatUpperBody.mask";
        const string StarterControllerPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";

        /// <summary>Mixamo file name (after the @), clip name in the project, loops.</summary>
        static readonly (string file, string clip, bool loop)[] Clips =
        {
            ("Box Idle", "CarryIdle", true),
            ("Picking Up", "PickUp", false),
            ("Putting Down", "PutDown", false),
            ("Push Start", "PushStart", false),
            ("Pushing", "Push", true),
            ("Pull Heavy Object", "Pull", true),
            ("Jump To Hang", "JumpToHang", false),
            ("Hanging Idle", "HangIdle", true),
            ("Left Shimmy", "ShimmyLeft", true),
            ("Right Shimmy", "ShimmyRight", true),
            ("Climbing Up Wall", "ClimbUp", true),
            ("Climbing Down Wall", "ClimbDown", true),
            ("Freehang Climb", "PullUp", false),
            ("Jump From Wall", "JumpOff", false),
            ("Crouching Idle", "Hide", true),
            ("Crouched Walking", "IntroCrawl", true),
            ("Crouched To Standing", "IntroStand", false),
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
            ("PullUp", 0.25f, 1.25f),
        };

        [MenuItem("Rat/Build Rat Animator")]
        public static void Build()
        {
            if (!ImportClips()) return;
            var controller = BuildController();

            var root = PrefabUtility.LoadPrefabContents(RatSceneBuilder.RatPrefabPath);
            if (ApplyToRat(root)) PrefabUtility.SaveAsPrefabAsset(root, RatSceneBuilder.RatPrefabPath);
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

            // Pushing and pulling: the clip plays as fast as the object moves and holds its pose when it stops.
            var grab = State(sm, "HeavyGrab", "PushStart", new Vector3(500, 300));
            var heavy = ac.CreateBlendTreeInController("Heavy", out var heavyTree, 0);
            heavyTree.blendParameter = "HeavyDir";
            heavyTree.AddChild(Clip("Pull"), -1f);
            heavyTree.AddChild(Clip("Push"), 1f);
            heavy.speedParameterActive = true;
            heavy.speedParameter = "HeavyRate";
            Place(sm, heavy, new Vector3(750, 300));
            Exit(grab, heavy, 0.85f);
            var startMoving = grab.AddTransition(heavy);
            Setup(startMoving, 0.15f);
            startMoving.AddCondition(AnimatorConditionMode.Greater, 0.1f, "HeavyRate");

            var climb = ac.CreateBlendTreeInController("Climb", out var climbTree, 0);
            climbTree.blendParameter = "ClimbDir";
            climbTree.AddChild(Clip("ClimbDown"), -1f);
            climbTree.AddChild(Clip("ClimbUp"), 1f);
            climb.speedParameterActive = true;
            climb.speedParameter = "ClimbRate";
            Place(sm, climb, new Vector3(500, 380));

            var hangEnter = State(sm, "HangEnter", "JumpToHang", new Vector3(500, 460), speed: 1.5f);
            var hang = ac.CreateBlendTreeInController("Hang", out var hangTree, 0);
            hangTree.blendParameter = "Shimmy";
            hangTree.AddChild(Clip("ShimmyLeft"), -1f);
            hangTree.AddChild(Clip("HangIdle"), 0f);
            hangTree.AddChild(Clip("ShimmyRight"), 1f);
            Place(sm, hang, new Vector3(750, 460));
            Exit(hangEnter, hang, 0.8f);

            // The pull-up clip is fitted to the time RatClimb takes to lift the rat.
            var pullUpClip = Clip("PullUp");
            var pullUp = State(sm, "PullUp", "PullUp", new Vector3(500, 540));
            float pullUpTime = PullUpTime();
            if (pullUpClip != null && pullUpTime > 0f) pullUp.speed = pullUpClip.length / pullUpTime;

            var hide = State(sm, "Hide", "Hide", new Vector3(500, 620));
            var jumpOff = State(sm, "JumpOff", "JumpOff", new Vector3(500, 700));
            Exit(jumpOff, inAir, 0.8f);

            // Mode changes come from RatAnimation. ModeChanged makes each one fire once, so states can chain.
            var t = sm.AddAnyStateTransition(jumpOff);
            Setup(t, 0.1f);
            t.AddCondition(AnimatorConditionMode.If, 0, "JumpOff");

            ModeEntry(sm, 1, grab, 0f);
            ModeEntry(sm, 2, climb, 0f);
            ModeEntry(sm, 3, hangEnter, 0.3f);
            ModeEntry(sm, 4, pullUp, 0f);
            ModeEntry(sm, 5, hide, 0f);

            var toGround = ModeEntry(sm, 0, locomotion, 0f);
            toGround.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            var toAir = ModeEntry(sm, 0, inAir, 0f);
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
            var pickUp = State(sm, "PickUp", "PickUp", new Vector3(550, 0), speed: 1.4f);
            var carry = State(sm, "Carry", "CarryIdle", new Vector3(800, 100));
            var putDown = State(sm, "PutDown", "PutDown", new Vector3(550, 200), speed: 1.4f);
            foreach (var s in new[] { empty, pickUp, carry, putDown }) s.writeDefaultValues = false;
            sm.defaultState = empty;

            When(empty, pickUp, true);
            Exit(pickUp, carry, 0.9f);
            When(pickUp, putDown, false);
            When(carry, putDown, false);
            Exit(putDown, empty, 0.9f);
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

        static float PullUpTime()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RatSceneBuilder.RatPrefabPath);
            var climb = prefab != null ? prefab.GetComponent<RatClimb>() : null;
            return climb != null ? climb.pullUpTime : 0.5f;
        }

        // ---- graph helpers ----------------------------------------------------------------------------------

        static AnimatorState State(AnimatorStateMachine sm, string name, string clip, Vector3 position, float speed = 1f)
        {
            var state = sm.AddState(name, position);
            state.motion = Clip(clip);
            state.speed = speed;
            return state;
        }

        static void Place(AnimatorStateMachine sm, AnimatorState state, Vector3 position)
        {
            var states = sm.states;
            for (int i = 0; i < states.Length; i++)
                if (states[i].state == state) states[i].position = position;
            sm.states = states;
        }

        static AnimatorStateTransition ModeEntry(AnimatorStateMachine sm, int mode, AnimatorState target, float offset)
        {
            var t = sm.AddAnyStateTransition(target);
            Setup(t, 0.22f);
            t.offset = offset;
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
            t.duration = duration;
            t.canTransitionToSelf = false;
        }
    }
}
#endif
