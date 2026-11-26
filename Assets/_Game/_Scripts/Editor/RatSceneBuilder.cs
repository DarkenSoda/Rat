#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Builds the Day 1 greybox of RatMechanics: ProBuilder kitchen, marked climb zones, cheese, terrier,
    /// the Rat prefab variant (Third Person Starter Assets rig), camera and run state.
    /// Re-running replaces everything it created, then adds Day 2 again through <see cref="RatStealthBuilder"/>.
    /// Menu: Rat / Rebuild RatMechanics Greybox.
    ///
    /// Scale: rat = 1 unit tall. Jump height 1.5, one speed of 4 u/s, jump reach about 2.5 u.
    /// Level rules used below: gaps between platforms are at most 1.5 u, steps up are at most 2.2 u when
    /// the rat has to jump and catch a lip, and every cheese has a walk/jump/drop way home.
    /// </summary>
    public static class RatSceneBuilder
    {
        internal const string ScenePath = "Assets/_Game/Scenes/RatMechanics.unity";
        const string BasePrefabPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerArmature.prefab";
        internal const string RatPrefabPath = "Assets/_Game/Prefabs/Rat.prefab";
        const string MaterialFolder = "Assets/_Game/Art/Materials";

        const float RatScale = 1f / 1.8f; // PlayerArmature is 1.8 tall, the rat is 1 unit

        static readonly string[] RootNames =
        {
            "Kitchen_Greybox", "Climb_Zones", "Light_Objects", "Gameplay", "Rat", "CameraTarget", "RatCamera"
        };

        static Transform _greybox;
        static readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        [MenuItem("Rat/Rebuild RatMechanics Greybox")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            _materials.Clear();

            foreach (string n in RootNames)
            {
                var old = GameObject.Find(n);
                while (old != null)
                {
                    Object.DestroyImmediate(old);
                    old = GameObject.Find(n);
                }
            }

            _greybox = new GameObject("Kitchen_Greybox").transform;
            var zones = new GameObject("Climb_Zones").transform;
            var items = new GameObject("Light_Objects").transform;
            var gameplay = new GameObject("Gameplay").transform;

            BuildShell();
            BuildTerrier(gameplay);
            BuildChairAndTable(zones);
            BuildCounterAndShelves(zones);
            BuildFridge(zones);
            BuildPantry(zones);
            BuildLooseProps();
            BuildLightObjects(items);

            var rat = BuildRat();
            BuildCamera(rat.transform);

            var run = new GameObject("GameRun");
            run.transform.SetParent(gameplay, false);
            run.AddComponent<GameRun>();
            run.AddComponent<DebugHud>();

            SetUpLight();
            RatStealthBuilder.Apply();
            AddSceneToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[RatSceneBuilder] RatMechanics greybox rebuilt and saved.");
        }

        // ---- shell ----------------------------------------------------------------------------------------

        static void BuildShell()
        {
            Slab("Floor", -33, 41, -0.5f, 0, -1.5f, 10.5f, "Floor");
            Slab("Wall_Back", -33, 41, 0, 18, 10, 10.5f, "Wall");
            Slab("Wall_Left", -33.5f, -33, 0, 18, -1.5f, 10.5f, "Wall");
            Slab("Wall_Right", 41, 41.5f, 0, 18, -1.5f, 10.5f, "Wall");

            // Invisible front barrier keeps the rat on the floor strip.
            var barrier = new GameObject("Barrier_Front");
            barrier.transform.SetParent(_greybox, false);
            barrier.transform.position = new Vector3(4f, 9f, -1.25f);
            var box = barrier.AddComponent<BoxCollider>();
            box.size = new Vector3(80f, 18f, 0.5f);
        }

        static void BuildTerrier(Transform parent)
        {
            // Opening at floor level, facing the camera.
            Slab("Terrier_Left", -31.5f, -31f, 0, 2.6f, 5, 10, "Terrier");
            Slab("Terrier_Right", -26.5f, -26f, 0, 2.6f, 5, 10, "Terrier");
            Slab("Terrier_Top", -31.5f, -26f, 2.6f, 3f, 5, 10, "Terrier");
            Slab("Terrier_Floor", -31f, -26.5f, 0.001f, 0.05f, 5, 10, "TerrierInside", collider: false);

            var go = new GameObject("Terrier");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-28.75f, 1.2f, 7.75f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(4.2f, 2.4f, 4.4f);
            go.AddComponent<Terrier>();
        }

        // ---- table zone -------------------------------------------------------------------------------------

        static void BuildChairAndTable(Transform zones)
        {
            // Chair: seat top 3.0, back top 5.4
            foreach (float x in new[] { -17f, -14.4f })
                foreach (float z in new[] { 3f, 6.6f })
                    Slab("Chair_Leg", x, x + 0.6f, 0, 2.7f, z, z + 0.4f, "Wood");
            Slab("Chair_Seat", -17, -14, 2.7f, 3f, 3, 7, "Wood");
            Slab("Chair_Back", -17, -14, 3f, 5.4f, 6.3f, 7.1f, "Wood");

            Surface(zones, "Climb_ChairFront", new Vector3(-15.5f, 1.5f, 2.6f), new Vector3(3f, 3f, 0.8f), Vector3.forward, 1.0f);
            Surface(zones, "Climb_ChairBack", new Vector3(-15.5f, 4.2f, 5.9f), new Vector3(3f, 2.4f, 0.8f), Vector3.forward, 0.4f);

            // Table: top 5.0
            Slab("Table_Top", -12.5f, -3.5f, 4.6f, 5f, 2, 8, "Wood");
            foreach (float x in new[] { -12.5f, -4f })
                foreach (float z in new[] { 2f, 7.5f })
                    Slab("Table_Leg", x, x + 0.5f, 0, 4.6f, z, z + 0.5f, "Wood");

            Edge(zones, "Edge_TableLeft", new Vector3(-12.95f, 4.7f, 5f), new Vector3(0.9f, 1.4f, 6f), Vector3.right, 5f);
            Edge(zones, "Edge_TableFront", new Vector3(-8f, 4.7f, 1.55f), new Vector3(9f, 1.4f, 0.9f), Vector3.forward, 5f);
        }

        // ---- counter and wall shelves ----------------------------------------------------------------------

        static void BuildCounterAndShelves(Transform zones)
        {
            Slab("Counter_Body", 2, 24, 0, 5.6f, 5, 10, "Cabinet");
            Slab("Counter_Top", 2, 24, 5.6f, 6f, 5, 10, "Counter");
            foreach (float x in new[] { 3f, 9f, 15f })
                Slab("Counter_Drawer", x, x + 5f, 3.3f, 5.3f, 4.97f, 5f, "Drawer", collider: false);

            Surface(zones, "Climb_CounterDrawers", new Vector3(9.5f, 3f, 4.6f), new Vector3(9f, 6f, 0.8f), Vector3.forward, 1.2f);

            // Wall shelves. S1 and S3 are 2.2 above the counter, S2 is 2.2 above S1.
            Slab("Shelf_1", 4, 10, 7.9f, 8.2f, 7, 10, "Shelf");
            Slab("Shelf_2", 11.5f, 18, 10.1f, 10.4f, 7, 10, "Shelf");
            Slab("Shelf_3", 19.5f, 24, 7.9f, 8.2f, 7, 10, "Shelf");

            Edge(zones, "Edge_Shelf1Front", new Vector3(7f, 7.9f, 6.55f), new Vector3(6f, 1.4f, 0.9f), Vector3.forward, 8.2f);
            Edge(zones, "Edge_Shelf2Left", new Vector3(11.05f, 10.1f, 8.5f), new Vector3(0.9f, 1.4f, 3f), Vector3.right, 10.4f);
            Edge(zones, "Edge_Shelf2Front", new Vector3(14.75f, 10.1f, 6.55f), new Vector3(6.5f, 1.4f, 0.9f), Vector3.forward, 10.4f);
            Edge(zones, "Edge_Shelf3Front", new Vector3(21.75f, 7.9f, 6.55f), new Vector3(4.5f, 1.4f, 0.9f), Vector3.forward, 8.2f);
        }

        // ---- fridge and pantry -----------------------------------------------------------------------------

        static void BuildFridge(Transform zones)
        {
            Slab("Fridge", 25.5f, 30.5f, 0, 12, 4, 10, "Fridge");
            Surface(zones, "Climb_FridgeFront", new Vector3(28f, 6f, 3.6f), new Vector3(5f, 12f, 0.8f), Vector3.forward, 1.5f);
        }

        static void BuildPantry(Transform zones)
        {
            // Blocked area: the shelf lip (4.5) is out of reach from the floor. A heavy crate pushed under it is the way up.
            Slab("Pantry_Cabinet", 36f, 40.5f, 0, 4.5f, 5, 10, "Cabinet");
            Edge(zones, "Edge_PantryFront", new Vector3(38.25f, 4.2f, 4.55f), new Vector3(4.5f, 1.4f, 0.9f), Vector3.forward, 4.5f);

            var crate = Cube("Heavy_Crate", new Vector3(33f, 1.1f, 4f), new Vector3(2f, 2.2f, 2f), "Heavy");
            var body = crate.gameObject.AddComponent<Rigidbody>();
            body.mass = 60f;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            crate.gameObject.AddComponent<HeavyObject>();
        }

        // ---- props -----------------------------------------------------------------------------------------

        /// <summary>Adds the loose props that are not in the scene yet. Each one sits where careless movement knocks it off.</summary>
        internal static void BuildLooseProps()
        {
            if (_greybox == null) _greybox = GameObject.Find("Kitchen_Greybox").transform;

            Prop("Prop_Jar", new Vector3(20.5f, 6.6f, 7f), new Vector3(0.9f, 1.2f, 0.9f), 0.4f, "Prop", cylinder: true);
            Prop("Prop_Jar_2", new Vector3(16.5f, 6.6f, 8.5f), new Vector3(0.9f, 1.2f, 0.9f), 0.4f, "Prop", cylinder: true);
            Prop("Prop_Plate", new Vector3(-5.5f, 5.1f, 6.5f), new Vector3(1.8f, 0.15f, 1.8f), 0.3f, "Prop", cylinder: true);
            Prop("Prop_Fork", new Vector3(12.5f, 6.08f, 7f), new Vector3(0.15f, 0.08f, 1.2f), 0.1f, "Prop");
            Prop("Prop_Spoon", new Vector3(-9f, 5.08f, 3.5f), new Vector3(0.15f, 0.08f, 1.0f), 0.1f, "Prop");

            // Day 2: on edges the rat crosses or drops from.
            Prop("Prop_Cup_Table", new Vector3(-11.9f, 5.45f, 5f), new Vector3(0.8f, 0.9f, 0.8f), 0.3f, "Prop", cylinder: true);
            Prop("Prop_Jar_3", new Vector3(7.5f, 6.6f, 5.7f), new Vector3(0.9f, 1.2f, 0.9f), 0.4f, "Prop", cylinder: true);
            Prop("Prop_Cup_Shelf1", new Vector3(9.3f, 8.6f, 7.8f), new Vector3(0.7f, 0.8f, 0.7f), 0.3f, "Prop", cylinder: true);
            Prop("Prop_Pot_Shelf2", new Vector3(16.6f, 10.9f, 7.7f), new Vector3(1f, 1f, 1f), 0.5f, "Prop", cylinder: true);
            Prop("Prop_Can_Pantry", new Vector3(37.2f, 5f, 5.7f), new Vector3(0.8f, 1f, 0.8f), 0.4f, "Prop", cylinder: true);
        }

        static void BuildLightObjects(Transform parent)
        {
            // Cheese: table, countertop, wall shelves, refrigerator, blocked area (A-13).
            Cheese(parent, "Cheese_Table", new Vector3(-8f, 5.25f, 5f));
            Cheese(parent, "Cheese_Counter", new Vector3(18f, 6.25f, 7.5f));
            Cheese(parent, "Cheese_Shelf", new Vector3(14.75f, 10.65f, 8.5f));
            Cheese(parent, "Cheese_Fridge", new Vector3(28f, 12.25f, 7f));
            Cheese(parent, "Cheese_Pantry", new Vector3(38.25f, 4.75f, 8f));

            // Stepping blocks: light, so the rat can carry them and use them as steps.
            Block(parent, "StepBlock_1", new Vector3(-21f, 0.55f, 1.5f));
            Block(parent, "StepBlock_2", new Vector3(0f, 0.55f, 2.5f));
        }

        static void Cheese(Transform parent, string name, Vector3 pos)
        {
            var mesh = Cube(name, pos, new Vector3(0.8f, 0.5f, 0.55f), "Cheese");
            mesh.transform.SetParent(parent, true);
            var body = mesh.gameObject.AddComponent<Rigidbody>();
            body.mass = 0.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            mesh.gameObject.AddComponent<Cheese>();
        }

        static void Block(Transform parent, string name, Vector3 pos)
        {
            var mesh = Cube(name, pos, new Vector3(1.1f, 1.1f, 1.1f), "Block");
            mesh.transform.SetParent(parent, true);
            var body = mesh.gameObject.AddComponent<Rigidbody>();
            body.mass = 0.5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            mesh.gameObject.AddComponent<Carryable>();
        }

        static void Prop(string name, Vector3 pos, Vector3 size, float mass, string mat, bool cylinder = false)
        {
            if (_greybox.Find(name) != null) return;

            ProBuilderMesh mesh;
            if (cylinder)
            {
                mesh = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 16, size.x * 0.5f, size.y, 0);
                mesh.transform.SetParent(_greybox, false);
                mesh.transform.position = pos;
                mesh.name = name;
                Finish(mesh, mat, true);
            }
            else
            {
                mesh = Cube(name, pos, size, mat);
            }
            var body = mesh.gameObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        // ---- rat, camera, light ------------------------------------------------------------------------------

        static GameObject BuildRat()
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = "Rat";
            instance.transform.position = new Vector3(-23f, 0.05f, 3f);
            instance.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            // Starter Assets third person scripts are replaced by the 2.5D rat scripts.
            var removeNames = new[] { "StarterAssets.ThirdPersonController", "StarterAssets.StarterAssetsInputs", "StarterAssets.BasicRigidBodyPush" };
            foreach (string typeName in removeNames)
            {
                foreach (var c in instance.GetComponents<Component>())
                {
                    if (c != null && c.GetType().FullName == typeName) Object.DestroyImmediate(c);
                }
            }

            instance.transform.localScale = Vector3.one * RatScale;

            var cc = instance.GetComponent<CharacterController>();
            cc.radius = 0.4f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.93f, 0f);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.05f;

            var animator = instance.GetComponent<Animator>();
            if (animator != null) animator.applyRootMotion = false;

            var playerInput = instance.GetComponent<PlayerInput>();
            if (playerInput != null) playerInput.notificationBehavior = PlayerNotifications.SendMessages;

            if (instance.GetComponent<RatInput>() == null) instance.AddComponent<RatInput>();
            if (instance.GetComponent<RatController>() == null) instance.AddComponent<RatController>();
            if (instance.GetComponent<RatClimb>() == null) instance.AddComponent<RatClimb>();
            if (instance.GetComponent<RatGrip>() == null) instance.AddComponent<RatGrip>();

            Directory.CreateDirectory(Path.GetDirectoryName(RatPrefabPath));
            // The instance is a Prefab instance of PlayerArmature, so this saves a Prefab Variant.
            var saved = PrefabUtility.SaveAsPrefabAssetAndConnect(instance, RatPrefabPath, InteractionMode.AutomatedAction);
            Debug.Log($"[RatSceneBuilder] Saved Prefab Variant {RatPrefabPath} (base: {PrefabUtility.GetCorrespondingObjectFromSource(saved)?.name})");
            return instance;
        }

        static void BuildCamera(Transform rat)
        {
            var mainCam = Camera.main;
            if (mainCam != null && mainCam.GetComponent<CinemachineBrain>() == null) mainCam.gameObject.AddComponent<CinemachineBrain>();

            var target = new GameObject("CameraTarget");
            target.transform.position = rat.position + Vector3.up * 1.5f;

            var vcam = new GameObject("RatCamera");
            vcam.transform.position = target.transform.position + new Vector3(0f, 1.2f, -10.5f);
            vcam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);

            var cm = vcam.AddComponent<CinemachineCamera>();
            cm.Target.TrackingTarget = target.transform;
            var lens = cm.Lens;
            lens.FieldOfView = 40f;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 150f;
            cm.Lens = lens;

            var follow = vcam.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 1.2f, -10.5f);
            var tracker = follow.TrackerSettings;
            tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.6f, 0.8f, 1.0f);
            follow.TrackerSettings = tracker;

            var rig = target.AddComponent<RatCameraRig>();
            rig.rat = rat;
            rig.follow = follow;
            rig.depthNear = -0.8f;
        }

        static void SetUpLight()
        {
            // One main shadow-casting light, angled, so every shadow falls the same way (stealth rules, Day 2).
            var light = Object.FindFirstObjectByType<Light>();
            if (light == null || light.type != LightType.Directional) return;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            light.shadows = LightShadows.Soft;
        }

        static void AddSceneToBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ---- marking helpers ---------------------------------------------------------------------------------

        static void Surface(Transform parent, string name, Vector3 center, Vector3 size, Vector3 forward, float pullUpDepth)
        {
            var go = Zone(parent, name, center, size, forward);
            var s = go.AddComponent<ClimbSurface>();
            s.pullUpDepth = pullUpDepth;
        }

        static void Edge(Transform parent, string name, Vector3 center, Vector3 size, Vector3 forward, float lipY)
        {
            var go = Zone(parent, name, center, size, forward);
            var e = go.AddComponent<ClimbEdge>();
            e.lipY = lipY;
        }

        static GameObject Zone(Transform parent, string name, Vector3 center, Vector3 size, Vector3 forward)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.LookRotation(forward);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            // size is given in world axes; the zone may be rotated about Y by 90 degrees.
            bool sideways = Mathf.Abs(forward.x) > 0.5f;
            box.size = sideways ? new Vector3(size.z, size.y, size.x) : size;
            return go;
        }

        // ---- ProBuilder helpers ------------------------------------------------------------------------------

        static ProBuilderMesh Slab(string name, float xMin, float xMax, float yMin, float yMax, float zMin, float zMax, string mat, bool collider = true)
        {
            var size = new Vector3(xMax - xMin, yMax - yMin, zMax - zMin);
            var center = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, (zMin + zMax) * 0.5f);
            return Cube(name, center, size, mat, collider);
        }

        static ProBuilderMesh Cube(string name, Vector3 center, Vector3 size, string mat, bool collider = true)
        {
            var mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            mesh.name = name;
            mesh.transform.SetParent(_greybox, false);
            mesh.transform.position = center;
            Finish(mesh, mat, collider);
            return mesh;
        }

        static void Finish(ProBuilderMesh mesh, string mat, bool collider)
        {
            mesh.ToMesh();
            mesh.Refresh();
            mesh.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial(mat);
            if (collider)
            {
                var box = mesh.gameObject.AddComponent<BoxCollider>();
                var bounds = mesh.GetComponent<MeshFilter>().sharedMesh.bounds;
                box.center = bounds.center;
                box.size = bounds.size;
            }
        }

        static Material GetMaterial(string key)
        {
            if (_materials.TryGetValue(key, out var cached) && cached != null) return cached;

            Directory.CreateDirectory(MaterialFolder);
            string path = $"{MaterialFolder}/Grey_{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            Color color = key switch
            {
                "Floor" => new Color(0.62f, 0.55f, 0.46f),
                "Wall" => new Color(0.82f, 0.72f, 0.58f),
                "Wood" => new Color(0.5f, 0.34f, 0.2f),
                "Cabinet" => new Color(0.42f, 0.29f, 0.2f),
                "Counter" => new Color(0.72f, 0.74f, 0.76f),
                "Drawer" => new Color(0.52f, 0.37f, 0.25f),
                "Shelf" => new Color(0.56f, 0.42f, 0.28f),
                "Fridge" => new Color(0.84f, 0.88f, 0.9f),
                "Terrier" => new Color(0.3f, 0.2f, 0.14f),
                "TerrierInside" => new Color(0.1f, 0.07f, 0.05f),
                "Cheese" => new Color(1f, 0.82f, 0.2f),
                "Block" => new Color(0.85f, 0.5f, 0.5f),
                "Heavy" => new Color(0.35f, 0.38f, 0.45f),
                "Prop" => new Color(0.4f, 0.65f, 0.75f),
                _ => Color.gray
            };
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            _materials[key] = mat;
            return mat;
        }
    }
}
#endif
