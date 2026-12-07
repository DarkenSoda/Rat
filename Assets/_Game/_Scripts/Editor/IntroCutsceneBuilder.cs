#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Builds the intro cutscene in the open Gameplay scene (see <see cref="IntroCutscene"/>). Re-running replaces what
    /// an earlier run built. Menu: Rat / Intro Cutscene / Build In Scene.
    ///  - Sets up the Mixamo clips in Art/Animation/Intro (downloaded on the MOUSE character, without skin) and builds the
    ///    family's Animator controller.
    ///  - Bakes the chat cloud sprite (cream fill, brown outline, like the HUD art); the cheese on it is the tutorial's.
    ///  - Inside the terrier: a copy of the kitchen table and chairs, scaled to rat size; the rat (an actor copy of the
    ///    player's rat model) and four children (smaller copies) seated around it; a chat cloud over each child; the
    ///    walk path to the opening; a warm lamp; and the four camera shots.
    /// Layout values are below; the shots and path points are plain scene objects and can be moved by hand afterwards
    /// (re-running the builder puts them back).
    /// </summary>
    public static class IntroCutsceneBuilder
    {
        const string ClipFolder = "Assets/_Game/Art/Animation/Intro";
        const string ControllerPath = ClipFolder + "/RatFamily.controller";
        const string CloudPath = "Assets/_Game/Art/UI/IntroCutscene/ChatCloud.png";
        const string CheeseSpritePath = "Assets/_Game/Art/UI/UI Assets/UI Assets/Tutorial Screen/Asset 15.png";
        const string UnlitSpriteMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        const string RootName = "IntroCutscene";

        /// <summary>The gameplay rat's own upright walk, shared with its locomotion (its import settings are left alone).</summary>
        const string WalkClipPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/Locomotion--Walk_N.anim.fbx";

        /// <summary>Mixamo file name (after the @), or a full asset path for a shared clip; state name, loops, root travel kept (walks) or baked into the pose.</summary>
        static readonly (string file, string state, bool loop, bool travel)[] Clips =
        {
            ("Seated Idle", "SitIdle", true, false),
            ("Asking Question", "AskQuestion", false, false),
            ("Sitting Clap", "AskClap", false, false),
            ("Stand Up", "StandUp", false, false),
            (WalkClipPath, "Walk", true, true),
            ("Sneak Walk", "Sneak", true, true),
            ("Nervously Look Around", "LookAround", true, false),
        };

        // ---- Layout (world units; the terrier interior is about x 3.33..4.93, z 2.94..4.56, floor y 0.196) ----
        static readonly Vector3 TableCentre = new Vector3(4.22f, 0f, 3.75f);
        /// <summary>Table copy scale relative to the kitchen table: wider than tall so five rats fit around it.</summary>
        const float TableScaleXZ = 0.15f, TableScaleY = 0.1f;
        const float ParentChairScale = 0.1f, ChildChairScale = 0.08f;
        /// <summary>Distance from the table centre to each chair's middle.</summary>
        const float ParentChairRadius = 0.17f, ChildChairRadius = 0.165f;
        /// <summary>Seat angles around the table (degrees, 0 = +X, 90 = +Z). The family shot looks in from about 217°, so the
        /// side toward it stays open and each child has its own place across the screen.</summary>
        const float ParentAngle = -48f;
        static readonly float[] ChildAngles = { -3f, 37f, 77f, 122f };
        /// <summary>Child size relative to the player's rat.</summary>
        const float ChildScale = 0.62f;
        /// <summary>Hips above the seat top, in sitter heights (the hip joint sits inside the body).</summary>
        const float HipsAboveSeat = 0.1f;
        /// <summary>Chat cloud width in world units, and how far its tail tip sits above a child's head bone.</summary>
        const float CloudWidth = 0.1f;
        const float CloudAboveHead = 0.07f;
        /// <summary>Each cloud leans this far out from the table, so neighbouring clouds do not cover each other.</summary>
        const float CloudOutward = 0.035f;

        /// <summary>The stand spot: this far out from the table centre, and this far to the side of the rat's chair.</summary>
        const float StandOut = 0.19f, StandSide = 0.08f;

        static readonly Vector3[] WalkPath = { new Vector3(3.75f, 0f, 3.52f), new Vector3(3.42f, 0f, 3.73f) };

        [MenuItem("Rat/Intro Cutscene/Build In Scene")]
        public static void BuildInScene()
        {
            ImportClips();
            var controller = BuildController();
            var cloud = BakeCloudSprite();
            BuildScene(controller, cloud);
        }

        [MenuItem("Rat/Intro Cutscene/Rebuild Animator Only")]
        public static void BuildAnimatorOnly()
        {
            ImportClips();
            BuildController();
        }

        // ------------------------------------------------------------------ clips and controller

        static string PathFor(string file) => $"{ClipFolder}/Mouse@{file}.fbx";

        static void ImportClips()
        {
            foreach (var c in Clips)
            {
                if (IsShared(c.file)) continue;
                string path = PathFor(c.file);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) { Debug.LogError($"[IntroCutsceneBuilder] Missing Mixamo clip {path}"); continue; }

                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = true;
                importer.clipAnimations = new ModelImporterClipAnimation[0];
                importer.SaveAndReimport();

                var source = importer.defaultClipAnimations;
                if (source.Length == 0) { Debug.LogError($"[IntroCutsceneBuilder] No animation in {path}"); continue; }
                var clip = source[0];
                clip.name = c.state;
                clip.loopTime = c.loop;
                clip.loopPose = false;
                clip.lockRootRotation = true;      // facing comes from the cutscene, not the clip
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = true;       // the take's height stays in the pose (seated hips stay up)
                clip.keepOriginalPositionY = true;
                clip.heightFromFeet = false;
                // Walks keep their travel as root motion (read by the cutscene for the pace); the rest stay in place.
                clip.lockRootPositionXZ = !c.travel;
                clip.keepOriginalPositionXZ = !c.travel;
                importer.clipAnimations = new[] { clip };
                importer.SaveAndReimport();
            }
        }

        static bool IsShared(string file) => file.StartsWith("Assets/");

        static AnimationClip LoadClip(string file)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(IsShared(file) ? file : PathFor(file)))
                if (o is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
            return null;
        }

        static AnimatorController BuildController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = controller.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            float y = 0f;
            foreach (var c in Clips)
            {
                var state = sm.AddState(c.state, new Vector3(300f, y, 0f));
                y += 60f;
                state.motion = LoadClip(c.file);
                states[c.state] = state;
            }
            sm.defaultState = states["SitIdle"];

            // The children's asks play once and settle back to sitting.
            foreach (var ask in new[] { "AskQuestion", "AskClap" })
            {
                var back = states[ask].AddTransition(states["SitIdle"]);
                back.hasExitTime = true;
                back.exitTime = 0.95f;
                back.duration = 0.3f;
                back.hasFixedDuration = true;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        // ------------------------------------------------------------------ chat cloud sprite

        /// <summary>The cloud: overlapping puffs with a tail of two little puffs at the bottom left (the pivot).</summary>
        static readonly Vector3[] Puffs =
        {
            new Vector3(160, 250, 85), new Vector3(260, 285, 100), new Vector3(365, 250, 90), new Vector3(425, 190, 65),
            new Vector3(320, 175, 95), new Vector3(200, 165, 85), new Vector3(100, 190, 60),
            new Vector3(95, 70, 24), new Vector3(58, 30, 13),
        };
        const int CloudW = 512, CloudH = 416;
        const float Outline = 14f;
        static readonly Vector2 CloudPivotPx = new Vector2(58, 30);
        static readonly Vector2 CloudBodyCentrePx = new Vector2(268, 222);

        static Sprite BakeCloudSprite()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CloudPath));
            var fill = new Color32(0xFF, 0xF4, 0xDF, 0xFF);
            var shade = new Color32(0xF6, 0xD9, 0xAA, 0xFF);
            var line = new Color32(0x5A, 0x2A, 0x14, 0xFF);

            var tex = new Texture2D(CloudW, CloudH, TextureFormat.RGBA32, false);
            var pixels = new Color32[CloudW * CloudH];
            for (int py = 0; py < CloudH; py++)
            for (int px = 0; px < CloudW; px++)
            {
                var p = new Vector2(px + 0.5f, py + 0.5f);
                float d = Distance(p, Vector2.zero, 0f);                 // < 0 inside the cloud
                float lit = Distance(p, new Vector2(-8f, 12f), 12f);    // the upper part catches the light
                float outer = Mathf.Clamp01(Outline - d + 0.5f);        // coverage of cloud + outline
                float inner = Mathf.Clamp01(-d + 0.5f);                 // coverage of the cloud itself
                Color body = Color.Lerp(shade, fill, Mathf.Clamp01(-lit + 0.5f));
                Color c = Color.Lerp(line, body, inner);
                c.a = outer;
                pixels[py * CloudW + px] = c;
            }
            tex.SetPixels32(pixels);
            File.WriteAllBytes(CloudPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(CloudPath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(CloudPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.spritePixelsPerUnit = 100f;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(CloudPivotPx.x / CloudW, CloudPivotPx.y / CloudH);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(CloudPath);
        }

        /// <summary>Signed distance (pixels) to the union of the puffs, moved by <paramref name="offset"/> and shrunk by <paramref name="shrink"/>.</summary>
        static float Distance(Vector2 p, Vector2 offset, float shrink)
        {
            float d = float.MaxValue;
            foreach (var c in Puffs)
                d = Mathf.Min(d, Vector2.Distance(p, new Vector2(c.x, c.y) + offset) - (c.z - shrink));
            return d;
        }

        // ------------------------------------------------------------------ scene

        static void BuildScene(AnimatorController controller, Sprite cloudSprite)
        {
            var scene = EditorSceneManager.GetActiveScene();
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);

            var playerRat = Object.FindFirstObjectByType<RatController>(FindObjectsInactive.Include);
            var kitchenTable = GameObject.Find("Enveronment_test2/Kitchen/table.003");
            var kitchenChair = GameObject.Find("Enveronment_test2/Kitchen/chair");
            if (playerRat == null || kitchenTable == null || kitchenChair == null)
            {
                Debug.LogError("[IntroCutsceneBuilder] Needs the Rat, Enveronment_test2/Kitchen/table.003 and .../chair in the open scene.");
                return;
            }
            var ratModel = playerRat.transform.Find("MouseModel");
            float floorY = FloorBelow(playerRat.transform.position);
            Vector3 centre = new Vector3(TableCentre.x, floorY, TableCentre.z);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Intro Cutscene");
            var cutscene = root.AddComponent<IntroCutscene>();
            cutscene.playerRat = playerRat.transform;

            // Furniture: copies of the kitchen's own table and chair, rat-sized.
            var furniture = new GameObject("Furniture").transform;
            furniture.SetParent(root.transform, false);
            var table = CopyPrefabInstance(kitchenTable, furniture, "Family Table");
            var s = kitchenTable.transform.localScale;
            table.transform.localScale = new Vector3(s.x * TableScaleXZ, s.y * TableScaleXZ, s.z * TableScaleY); // the model's Z is up
            PlaceOnFloor(table, centre);

            float chairFacing = FacingOf(kitchenChair.transform, kitchenTable.transform.position);
            var seats = new List<(Transform chair, Vector3 facing)>();
            seats.Add(MakeChair(kitchenChair, chairFacing, furniture, "Chair Rat", centre, ParentAngle, ParentChairRadius, ParentChairScale));
            for (int i = 0; i < ChildAngles.Length; i++)
                seats.Add(MakeChair(kitchenChair, chairFacing, furniture, $"Chair Child {i + 1}", centre, ChildAngles[i], ChildChairRadius, ChildChairScale));
            Physics.SyncTransforms();
            cutscene.parentChair = seats[0].chair;
            cutscene.table = table.transform;

            // The family.
            var cast = new GameObject("Family").transform;
            cast.SetParent(root.transform, false);
            float ratScale = ratModel.lossyScale.y;
            var parent = MakeSitter(ratModel, cast, "Rat (actor)", ratScale, controller, seats[0]);
            var children = new Animator[ChildAngles.Length];
            for (int i = 0; i < children.Length; i++)
                children[i] = MakeSitter(ratModel, cast, $"Child {i + 1}", ratScale * ChildScale, controller, seats[i + 1]);
            parent.gameObject.AddComponent<CutsceneActorMotion>();
            cutscene.parent = parent;
            cutscene.children = children;

            // Chat clouds over the children.
            var cheese = AssetDatabase.LoadAssetAtPath<Sprite>(CheeseSpritePath);
            var spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMaterial);
            var cloudRoot = new GameObject("Chat Clouds").transform;
            cloudRoot.SetParent(root.transform, false);
            cutscene.clouds = new ChatCloud[children.Length];
            for (int i = 0; i < children.Length; i++)
                cutscene.clouds[i] = MakeCloud(cloudRoot, i, children[i], centre, cloudSprite, cheese, spriteMaterial);

            // The walk to the opening.
            var path = new GameObject("Walk Path").transform;
            path.SetParent(root.transform, false);
            cutscene.walkPath = new Transform[WalkPath.Length];
            for (int i = 0; i < WalkPath.Length; i++)
            {
                var point = new GameObject($"Point {i}").transform;
                point.SetParent(path, false);
                point.position = new Vector3(WalkPath[i].x, floorY, WalkPath[i].z);
                cutscene.walkPath[i] = point;
            }
            cutscene.peekShotFrom = 1;

            // Beside the rat's chair, on the opening's side: it steps down there as it stands up.
            Vector3 seatOut = new Vector3(Mathf.Cos(ParentAngle * Mathf.Deg2Rad), 0f, Mathf.Sin(ParentAngle * Mathf.Deg2Rad));
            Vector3 side = Vector3.Cross(Vector3.up, seatOut); // a quarter turn, toward the opening for this seat
            var stand = new GameObject("Stand Spot").transform;
            stand.SetParent(path, false);
            stand.SetAsFirstSibling();
            stand.position = centre + seatOut * StandOut + side * StandSide;
            cutscene.standSpot = stand;

            // A warm lamp over the table: the terrier is a home.
            var lamp = new GameObject("Terrier Lamp").AddComponent<Light>();
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.position = centre + new Vector3(0f, 0.55f, 0f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.78f, 0.5f);
            lamp.range = 1.4f;
            lamp.intensity = 1.2f;
            lamp.shadows = LightShadows.Soft;

            // Shots.
            var shots = new GameObject("Shots").transform;
            shots.SetParent(root.transform, false);
            Vector3 tableTop = centre + new Vector3(0f, 0.09f, 0f);
            cutscene.familyShot = MakeShot(shots, "Shot Family", new Vector3(3.62f, floorY + 0.2f, 3.3f), tableTop + new Vector3(0f, 0.04f, 0f), 36f, null);
            cutscene.exitShot = MakeShot(shots, "Shot Exit", new Vector3(3.62f, floorY + 0.3f, 4.38f), tableTop, 45f, parent.transform);
            Vector3 hole = playerRat.transform.position;
            cutscene.peekShot = MakeShot(shots, "Shot Peek", hole + new Vector3(-0.62f, 0.12f, -0.34f), hole + new Vector3(0f, 0.08f, 0f), 35f, null);
            cutscene.kitchenShot = MakeShot(shots, "Shot Kitchen", new Vector3(1.2f, 2.7f, 9.5f), new Vector3(-0.5f, 1f, 4.5f), 66f, null); // all five cheese in view

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            Debug.Log("[IntroCutsceneBuilder] Intro cutscene built.");
        }

        static float FloorBelow(Vector3 p)
        {
            foreach (var hit in SortedHits(p + Vector3.up * 0.15f, 2f))
                if (hit.collider.GetComponentInParent<RatController>() == null) return hit.point.y;
            return p.y;
        }

        static RaycastHit[] SortedHits(Vector3 origin, float length)
        {
            var hits = Physics.RaycastAll(origin, Vector3.down, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            return hits;
        }

        /// <summary>A copy of a scene prefab instance that keeps its prefab link and its overrides.</summary>
        static GameObject CopyPrefabInstance(GameObject original, Transform parent, string name)
        {
            GameObject copy;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(original);
            if (source != null && PrefabUtility.IsAnyPrefabInstanceRoot(original))
            {
                copy = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
                PrefabUtility.SetPropertyModifications(copy, PrefabUtility.GetPropertyModifications(original));
                copy.transform.SetParent(parent, false);
            }
            else copy = Object.Instantiate(original, parent);
            copy.name = name;
            copy.transform.rotation = original.transform.rotation;
            copy.transform.localScale = original.transform.localScale;
            return copy;
        }

        /// <summary>Which way a chair faces (degrees around Y): toward the table it stands at.</summary>
        static float FacingOf(Transform chair, Vector3 table)
        {
            var b = chair.GetComponent<Renderer>().bounds.center;
            var d = table - b;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        static (Transform, Vector3) MakeChair(GameObject kitchenChair, float kitchenFacing, Transform parent, string name,
            Vector3 centre, float angle, float radius, float scale)
        {
            var chair = CopyPrefabInstance(kitchenChair, parent, name);
            chair.transform.localScale = kitchenChair.transform.localScale * scale;
            Vector3 outward = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector3 facing = -outward;
            float yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
            chair.transform.rotation = Quaternion.Euler(0f, yaw - kitchenFacing, 0f) * kitchenChair.transform.rotation;
            PlaceOnFloor(chair, centre + outward * radius);
            return (chair.transform, facing);
        }

        /// <summary>Moves <paramref name="go"/> so its bounds stand on the floor at <paramref name="spot"/> (x, z; y is the floor).</summary>
        static void PlaceOnFloor(GameObject go, Vector3 spot)
        {
            var b = Bounds(go);
            go.transform.position += new Vector3(spot.x - b.center.x, spot.y - b.min.y, spot.z - b.center.z);
        }

        static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>A copy of the rat model with its own Animator, seated on a chair: hips on the seat, facing the table.</summary>
        static Animator MakeSitter(Transform ratModel, Transform parent, string name, float scale, AnimatorController controller,
            (Transform chair, Vector3 facing) seat)
        {
            var go = Object.Instantiate(ratModel.gameObject, parent);
            go.name = name;
            go.transform.localScale = Vector3.one * scale;
            var animator = go.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var b = seat.chair.GetComponent<Renderer>().bounds;
            go.transform.SetPositionAndRotation(new Vector3(b.center.x, b.min.y, b.center.z), Quaternion.LookRotation(seat.facing, Vector3.up));

            // Pose it seated, then lift it so the hips rest on the seat top (found by a ray down onto the chair).
            var sit = LoadClip("Seated Idle");
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (sit != null && hips != null)
            {
                Vector3 at = go.transform.position;
                Quaternion facing = go.transform.rotation;
                sit.SampleAnimation(go, 0f);
                go.transform.SetPositionAndRotation(at, facing);
                float height = scale / RatSize.ReferenceScale;
                float seatTop = b.min.y + b.size.y * 0.4f;
                var collider = seat.chair.GetComponent<Collider>();
                if (collider != null && collider.Raycast(new Ray(new Vector3(hips.position.x, b.max.y + 0.1f, hips.position.z), Vector3.down), out var hit, 2f))
                    seatTop = hit.point.y;
                go.transform.position += Vector3.up * (seatTop + HipsAboveSeat * height - hips.position.y);
            }
            return animator;
        }

        static ChatCloud MakeCloud(Transform parent, int index, Animator child, Vector3 tableCentre, Sprite cloudSprite, Sprite cheese, Material material)
        {
            var go = new GameObject($"Chat Cloud {index + 1}");
            go.transform.SetParent(parent, false);
            var head = child.GetBoneTransform(HumanBodyBones.Head);
            Vector3 above = (head != null ? head.position : child.transform.position) + Vector3.up * CloudAboveHead * (index % 2 == 0 ? 1f : 1.6f);
            Vector3 outward = child.transform.position - tableCentre;
            outward.y = 0f;
            go.transform.position = above + outward.normalized * CloudOutward;

            var bubble = go.AddComponent<SpriteRenderer>();
            bubble.sprite = cloudSprite;
            if (material != null) bubble.sharedMaterial = material;
            bubble.sortingOrder = 10 + index * 2;

            var picture = new GameObject("Cheese").AddComponent<SpriteRenderer>();
            picture.transform.SetParent(go.transform, false);
            picture.sprite = cheese;
            if (material != null) picture.sharedMaterial = material;
            picture.sortingOrder = bubble.sortingOrder + 1;
            float ppu = cloudSprite.pixelsPerUnit;
            picture.transform.localPosition = new Vector3((CloudBodyCentrePx.x - CloudPivotPx.x) / ppu, (CloudBodyCentrePx.y - CloudPivotPx.y) / ppu, -0.01f);
            float cheeseWidth = cheese != null ? cheese.bounds.size.x : 1f;
            picture.transform.localScale = Vector3.one * (CloudW * 0.5f / ppu / cheeseWidth);

            var cloud = go.AddComponent<ChatCloud>();
            cloud.shownScale = Vector3.one * (CloudWidth / (CloudW / ppu));
            go.transform.localScale = cloud.shownScale;
            go.SetActive(false);
            return cloud;
        }

        static CinemachineCamera MakeShot(Transform parent, string name, Vector3 position, Vector3 lookAt, float fov, Transform track)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position, Vector3.up));
            var cam = go.AddComponent<CinemachineCamera>();
            cam.Priority = 50;
            var lens = cam.Lens;
            lens.FieldOfView = fov;
            lens.NearClipPlane = 0.01f;
            cam.Lens = lens;
            if (track != null)
            {
                cam.Target.TrackingTarget = track;
                var composer = go.AddComponent<CinemachineRotationComposer>();
                composer.TargetOffset = new Vector3(0f, 0.07f, 0f); // about the rat's chest
                composer.Damping = new Vector2(0.6f, 0.6f);
            }
            go.SetActive(false);
            return cam;
        }
    }
}
#endif
