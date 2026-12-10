#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Turns the art kitchen (Gameplay.unity, a copy of SampleScene) into the playable level. The kitchen keeps its real
    /// size; the rat is scaled down to <see cref="RatHeight"/> and every rat setting scales with it (<see cref="RatSize"/>).
    ///  - Copies the game systems from RatMechanics: rat, camera rig, game run, terrier, homeowner, noise, audio, UI.
    ///  - Rat hole: the rat starts just outside the hole in the right wall; touching the hole delivers cheese.
    ///  - Props: loose kitchen items get physics and noise; small ones can be carried, big pots and pans are heavy. Props
    ///    and hollow furniture (the sink, open shelves) collide by their own meshes.
    ///  - Climbing: base cabinets, the side cabinet and the fridge have climbable fronts; every side of every chair leg is
    ///    climbable; the round table's rim is ledges almost all the way round; wooden planks reach the wall cabinets and
    ///    the fruit stand. Every cheese is left in plain sight and reachable.
    ///  - Camera: close 2.5D follow camera looking at the back wall (along -Z), turning or rising to keep the rat in view,
    ///    and a ringed circle showing the rat through whatever still hides it (<see cref="RatReveal"/>).
    ///
    /// Gameplay.unity is generated: every run starts from a fresh copy of SampleScene (the art and its stealth lights), so
    /// art changes go into SampleScene and hand edits to Gameplay are replaced on the next build.
    /// Menu: Rat / Build Gameplay Scene.
    /// </summary>
    public static class GameplaySceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Gameplay.unity";
        const string ArtScenePath = "Assets/_Game/Scenes/SampleScene.unity";
        const string SourceScenePath = "Assets/_Game/Scenes/RatMechanics.unity";

        /// <summary>Rat height in metres. 0.15 keeps the greybox proportions: counter 6 rat heights, table 5.</summary>
        public const float RatHeight = 0.15f;
        static float S => RatHeight;

        const int IgnoreRaycast = 2;

        static readonly string[] CopiedRoots =
            { "Main Camera", "Gameplay", "Rat", "CameraTarget", "RatCamera", "Stealth", "EventSystem", "Audio", "GameplayUI" };
        static readonly string[] BuiltRoots = { "Climb_Zones", "Level_Blockers" };
        static readonly string[] PropRoots = { "Props", "fruit", "Cheese" };

        // Rat hole: the hole in the right wall ("mouse wall (1)", z 3.61 to 3.89, found by raycasting the wall mesh). The
        // terrier covers the hole and a little of the floor in front of it: touching the hole delivers cheese. The rat
        // starts just outside, facing into the kitchen.
        static readonly Vector3 HoleZoneCenter = new Vector3(3.0f, 0.34f, 3.75f);
        static readonly Vector3 HoleZoneSize = new Vector3(0.5f, 0.36f, 0.36f);
        static readonly Vector3 RatStart = new Vector3(2.5f, 0.22f, 3.67f);

        /// <summary>The rat stays between the furniture and this depth (the art room is much deeper than the kitchen).</summary>
        const float FrontLimitZ = 9.5f;

        static Scene _scene;
        static readonly List<string> _report = new();

        [MenuItem("Rat/Build Gameplay Scene")]
        public static void Run()
        {
            var report = Build();
            Debug.Log("[GameplaySceneBuilder]\n" + report);
        }

        public static string Build()
        {
            _report.Clear();
            var art = EditorSceneManager.OpenScene(ArtScenePath, OpenSceneMode.Single);
            EditorSceneManager.SaveScene(art, ScenePath, true);
            _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            _report.Add("Gameplay regenerated from SampleScene");

            CopySystems();
            SetUpRat();
            SetUpCamera();
            SetUpRatHole();
            SetUpBlockers();
            HideArtMouse();
            SetUpStealth();
            SetUpFurniture();
            SetUpProps();
            SetUpClimbing();
            KeepCheeseInSight();
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(_scene);
            EditorSceneManager.SaveScene(_scene);
            return string.Join("\n", _report);
        }

        // ---- helpers ---------------------------------------------------------------------------------------

        static IEnumerable<GameObject> Roots() => _scene.GetRootGameObjects();
        static GameObject Root(string name) => Roots().FirstOrDefault(g => g.name == name);

        static Transform FindDeep(string name)
        {
            foreach (var root in Roots())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
            return null;
        }

        public static Bounds RendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static bool IsProp(Transform t)
        {
            foreach (string r in PropRoots)
            {
                var root = Root(r);
                if (root != null && t.IsChildOf(root.transform)) return true;
            }
            return false;
        }

        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static GameObject NewRoot(string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, _scene);
            return go;
        }

        // ---- game systems -------------------------------------------------------------------------------------

        /// <summary>
        /// Brings the systems over with their prefab links and the references between them: RatMechanics is loaded
        /// alongside, its system roots are moved into Gameplay, and it is closed without saving, so its file is unchanged.
        /// </summary>
        static void CopySystems()
        {
            var source = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Additive);
            var picked = source.GetRootGameObjects().Where(g => CopiedRoots.Contains(g.name)).ToArray();
            string names = string.Join(", ", picked.Select(p => p.name));
            foreach (var go in picked) SceneManager.MoveGameObjectToScene(go, _scene);
            EditorSceneManager.CloseScene(source, true);
            SceneManager.SetActiveScene(_scene);
            _report.Add($"Copied from RatMechanics: {names}");
        }

        static void SetUpRat()
        {
            var rat = Root("Rat");
            rat.transform.SetPositionAndRotation(RatStart, Quaternion.Euler(0f, -90f, 0f)); // outside the hole, facing the kitchen
            rat.transform.localScale = Vector3.one * (RatSize.ReferenceScale * RatHeight);

            // The CharacterController scales its radius and height with the transform, but not its skin and step.
            var cc = rat.GetComponent<CharacterController>();
            cc.skinWidth = 0.05f * S; // same share of the radius as the greybox
            cc.stepOffset = 0.02f; // low: the rat walks into cups and small plates (pushing them) instead of onto them
            cc.minMoveDistance = 0f;

            var exposure = rat.GetComponent<RatExposure>();
            exposure.rayLength = 10f;
            _report.Add($"Rat: {RatHeight} m tall at {RatStart}, scale {rat.transform.localScale.x:0.0000}");
        }

        static void SetUpCamera()
        {
            var vcam = Root("RatCamera");
            var rig = Root("CameraTarget").GetComponent<RatCameraRig>();
            var rat = Root("Rat").transform;

            // The kitchen's open side is +Z: the camera looks at the back wall along -Z. RatView follows this yaw.
            vcam.transform.rotation = Quaternion.Euler(8f, 180f, 0f);
            var cm = vcam.GetComponent<CinemachineCamera>();
            var lens = cm.Lens;
            lens.FieldOfView = 40f;
            lens.NearClipPlane = 0.02f;
            lens.FarClipPlane = 40f;
            cm.Lens = lens;

            var follow = vcam.GetComponent<CinemachineFollow>();
            rig.rat = rat;
            rig.follow = follow;
            rig.lookHeight = 0.9f * S;
            rig.cameraRise = 1.2f * S;
            rig.frontDistance = 9.5f * S; // a little closer than the greybox (10.5): the kitchen is explored, not overseen
            rig.backDistance = 8f * S;
            rig.lookMinY = 0.2f + 0.9f * S;
            rig.maxCameraY = 3.08f; // the ceiling's underside is at 3.15

            // Along the screen's right (world -X here): the walls are at x = 3.05 and x = -5.82. Half the frame is about
            // 0.9 m wide at the front distance, so the look point stops that far from each wall.
            rig.lookMinX = -3.05f + 0.9f;
            rig.lookMaxX = 5.82f - 0.9f;
            // Depth along the view (-Z): nearest the camera at the front limit, deepest at the counters.
            rig.depthNear = -FrontLimitZ;
            rig.depthFar = -3.6f;

            var target = Root("CameraTarget").transform;
            target.position = rat.position + Vector3.up * rig.lookHeight;
            vcam.transform.position = target.position + Vector3.up * rig.cameraRise + Vector3.forward * rig.frontDistance;

            var mainCam = Root("Main Camera");
            if (mainCam != null)
            {
                var cam = mainCam.GetComponent<Camera>();
                cam.nearClipPlane = 0.02f;
                mainCam.transform.SetPositionAndRotation(vcam.transform.position, vcam.transform.rotation);

                var reveal = GetOrAdd<RatReveal>(mainCam);
                reveal.rat = rat;
                reveal.rig = rig;
                reveal.circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Circle.png");
                if (reveal.circle == null) _report.Add("WARNING: Circle.png sprite not found for the rat reveal");
            }
            _report.Add("Camera: looks along -Z, close follow");
        }

        // ---- rat hole ------------------------------------------------------------------------------------------

        static void SetUpRatHole()
        {
            // The walls with holes use their own mesh as collider, so the holes are open.
            foreach (string n in new[] { "mouse wall", "mouse wall (1)" })
            {
                var wall = FindDeep(n);
                if (wall == null) { _report.Add($"MISSING {n}"); continue; }
                foreach (var box in wall.GetComponents<BoxCollider>()) Object.DestroyImmediate(box);
                var mc = GetOrAdd<MeshCollider>(wall.gameObject);
                mc.sharedMesh = wall.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = false;
            }

            var terrier = Root("Gameplay").transform.Find("Terrier");
            terrier.position = HoleZoneCenter;
            terrier.rotation = Quaternion.identity;
            terrier.localScale = Vector3.one;
            var zone = terrier.GetComponent<BoxCollider>();
            zone.center = Vector3.zero;
            zone.size = HoleZoneSize;
            _report.Add("Rat hole: touching it delivers cheese; the rat starts just outside");
        }

        static void SetUpBlockers()
        {
            var root = NewRoot("Level_Blockers");
            // In front of the kitchen: the art room is much deeper than the play area.
            Blocker(root.transform, "Barrier_Front", new Vector3(-1.4f, 1.5f, FrontLimitZ + 0.1f), new Vector3(9.5f, 3f, 0.2f));
        }

        /// <summary>The art has a static, unrigged mouse model standing on the floor as a size reference. Not in play.</summary>
        static void HideArtMouse()
        {
            var mouse = Root("mouse");
            if (mouse == null || !mouse.activeSelf) return;
            mouse.SetActive(false);
            _report.Add("The art's static 'mouse' model (0.3 m tall) is switched off in Gameplay");
        }

        static void Blocker(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.layer = IgnoreRaycast; // never shades the rat or blocks rays
            go.AddComponent<BoxCollider>().size = size;
        }

        // ---- stealth --------------------------------------------------------------------------------------------

        static void SetUpStealth()
        {
            var stealth = Root("Stealth");
            // Impact speed grows with the square root of the drop height: same "one rat height" drop as the greybox.
            var noiseSystem = stealth.GetComponent<NoiseSystem>();
            noiseSystem.loudImpactSpeed = 4.5f * Mathf.Sqrt(S);
            noiseSystem.startGrace = 2.5f; // many art props settle onto their surfaces in the first moments

            var shadow = stealth.GetComponentInChildren<HomeownerShadow>(true);
            var rat = Root("Rat").transform;
            shadow.rat = rat;
            // Projected into the front wall (the window wall) from the room. Placed at the rat when a visit starts.
            shadow.transform.SetPositionAndRotation(new Vector3(-1f, 1f, 2.87f), Quaternion.Euler(0f, 180f, 0f));
            shadow.transform.localScale = Vector3.one;
            shadow.aspect = 7f / 12.5f; // the picture's aspect
            var frontWall = new List<Collider>();
            foreach (string n in new[] { "Walls/wall.001 (1)", "Walls/window_wall.005", "Walls/wall.001" })
            {
                var w = GameObject.Find(n);
                var col = w != null ? w.GetComponent<Collider>() : null;
                if (col != null) frontWall.Add(col);
                else _report.Add($"WARNING: front wall part '{n}' has no collider; the homeowner shadow skips it");
            }
            shadow.frontWall = frontWall.ToArray();
            shadow.humanToRat = 16f; // bigger than the person: cast from a light behind them
            shadow.reachInFront = 1.3f; // over the counters (their fronts are about 0.9 in front of the wall)
            shadow.reachBehind = 0.3f;
            shadow.tiltDown = 0f; // level, so the feet stand on the floor in front of the counters too
            shadow.maxAlpha = 0.9f;
            shadow.stepBob = 0.25f * S;
            shadow.leaveDistance = 8f * S;
            shadow.tallFurniture = new[] { new Vector2(-5.61f, -4.59f) }; // the fridge
            EditorUtility.SetDirty(shadow);

            if (Object.FindObjectsByType<StealthLighting>(FindObjectsSortMode.None).Length == 0)
                _report.Add("WARNING: no StealthLighting in the scene; run Rat / Stealth / Set Up Stealth Lights");
            _report.Add($"Noise: loud from {4.5f * Mathf.Sqrt(S):0.00} m/s; homeowner shadow on the front wall");
        }

        // ---- furniture --------------------------------------------------------------------------------------------

        /// <summary>The sink and the wall cabinets collide by their own meshes, so the sink basin and open shelves are open.</summary>
        static void SetUpFurniture()
        {
            foreach (string n in HollowFurniture)
            {
                var t = FindDeep(n);
                if (t == null) { _report.Add($"MISSING {n}"); continue; }
                UseMeshColliders(t.gameObject, false);
            }
            Physics.SyncTransforms();
            _report.Add($"Mesh colliders on {string.Join(", ", HollowFurniture)}");
        }

        // ---- props ----------------------------------------------------------------------------------------------

        enum PropKind { Static, Carry, Loose, Heavy }

        /// <summary>Decor that holds other props (wall shelves, a shelf board): gets mesh colliders.</summary>
        static readonly string[] SupportNames = { "shelf", "ChamferBox", "hangerbardo" };

        // Fixed to the walls or holding other things: never physics.
        static readonly string[] DecorNames =
        {
            "shelf", "light", "toppp", "plate1.002", "hangerbardo", "ChamferBox", "SM_DishTray_02", "SM_DishTray_03",
            "SM_CuttingBoard", "fork for meat", "ladle", "Spatula", "Mixing spooni", "board",
            "SM_Plate_01.001", "SM_Plate_03.001", "SM_Plate_04.001", "SM_Plate_05.001" // dish racks
        };

        static void SetUpProps()
        {
            Physics.SyncTransforms();
            var env = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Where(c => c.enabled && !c.isTrigger && !IsProp(c.transform) && c.gameObject.scene == _scene
                            && c.GetComponentInParent<RatController>() == null && c.gameObject.layer != IgnoreRaycast)
                .ToList();

            var counts = new Dictionary<PropKind, int>();
            var embedded = new List<string>();
            var all = new List<(GameObject go, PropKind kind, float mass, bool fruit)>();
            foreach (string rootName in new[] { "Props", "fruit" })
            {
                var root = Root(rootName);
                if (root == null) { _report.Add($"MISSING {rootName}"); continue; }
                foreach (Transform t in root.transform.Cast<Transform>().ToList())
                {
                    var kind = Classify(t.gameObject, out float mass);
                    all.Add((t.gameObject, kind, mass, rootName == "fruit"));
                }
            }

            foreach (var (go, classified, mass, fruit) in all)
            {
                var kind = classified;
                // Props collide by their own shape (a box around a bowl or a lying spoon floats above the surface).
                // Moving ones need a convex hull; fixed ones keep the exact mesh.
                if (go.GetComponentInChildren<Collider>() != null) UseMeshColliders(go, kind != PropKind.Static);
                // Wall shelves and boards hold props but had no colliders: everything on them fell at the start.
                else if (SupportNames.Any(n => go.name.Contains(n))) UseMeshColliders(go, false);
                if (kind == PropKind.Static)
                {
                    // Nothing to do: it stays as the art placed it.
                }
                else if (fruit)
                {
                    // Fruit piled loosely in the stand rolls off within seconds and wakes the homeowner. Carryables wait
                    // where they are until picked up; others stay fixed.
                    if (kind != PropKind.Carry) kind = PropKind.Static;
                    MakePhysical(go, kind, mass, kinematic: true);
                }
                else if (!Settle(go, env))
                {
                    // Inside a cabinet's collider: physics would launch it. Carryables wait until picked up.
                    embedded.Add(go.name);
                    if (kind != PropKind.Carry) kind = PropKind.Static;
                    MakePhysical(go, kind, mass, kinematic: true);
                }
                else MakePhysical(go, kind, mass, kinematic: false);
                counts[kind] = counts.TryGetValue(kind, out int n) ? n + 1 : 1;
            }

            // Props the art placed inside each other (stacked plates, a pot in a pan) stop colliding with each other at start.
            GetOrAdd<PropOverlaps>(Root("Props"));

            // Cheese: silent carryables, delivered at the hole. They wait where they are until picked up.
            var cheeseRoot = Root("Cheese");
            int cheese = 0;
            if (cheeseRoot != null)
                foreach (Transform t in cheeseRoot.transform.Cast<Transform>().ToList())
                {
                    UseMeshColliders(t.gameObject, true);
                    bool free = Settle(t.gameObject, env);
                    var go = Wrap(t.gameObject);
                    BakePropCollider(go);
                    var body = go.AddComponent<Rigidbody>();
                    body.mass = 0.05f;
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                    body.collisionDetectionMode = CollisionDetectionMode.Discrete; // speculative contacts report impacts at ~0 m/s, so nothing would ever be loud
                    body.isKinematic = !free;
                    go.AddComponent<Cheese>().killY = -1f;
                    cheese++;
                }

            _report.Add($"Props: carry {Get(counts, PropKind.Carry)}, loose {Get(counts, PropKind.Loose)}, heavy {Get(counts, PropKind.Heavy)}, " +
                        $"static {Get(counts, PropKind.Static)}; cheese {cheese}");
            if (embedded.Count > 0) _report.Add($"Inside furniture colliders (kept still until picked up, or static): {string.Join(", ", embedded)}");
        }

        static int Get(Dictionary<PropKind, int> d, PropKind k) => d.TryGetValue(k, out int n) ? n : 0;

        static PropKind Classify(GameObject go, out float mass)
        {
            mass = 0f;
            if (go.GetComponentsInChildren<Collider>().Length == 0) return PropKind.Static;
            foreach (string d in DecorNames)
                if (go.name.Contains(d)) return PropKind.Static;

            Vector3 size = RendererBounds(go).size;
            float wide = Mathf.Max(size.x, size.z), tall = size.y;
            if (wide > 0.75f) return PropKind.Static;

            bool flat = tall <= 0.03f;
            if ((wide <= 0.25f && tall <= 0.3f) || (flat && wide <= 0.45f))
            {
                mass = Mathf.Clamp(size.x * size.y * size.z * 600f, 0.05f, 0.4f);
                return PropKind.Carry;
            }
            if (wide >= 0.3f && tall >= 0.1f)
            {
                mass = 8f; // more than RatController.pushMaxMass: bumping never moves it, it has to be gripped
                return PropKind.Heavy;
            }
            mass = 1.5f;
            return PropKind.Loose;
        }

        /// <summary>
        /// The art's props have their pivots far from their meshes, are imported at 100x and stand on a Blender rotation.
        /// Physics, carrying and gripping all work from the pivot and expect an upright object, so each moving prop gets a
        /// new parent at its centre, unrotated, that carries the physics; the art object is its child, unchanged.
        /// </summary>
        public static GameObject Wrap(GameObject art)
        {
            Bounds b = RendererBounds(art);
            var cols = art.GetComponentsInChildren<Collider>();
            if (cols.Length > 0)
            {
                b = cols[0].bounds;
                foreach (var c in cols) b.Encapsulate(c.bounds);
            }
            var wrapper = new GameObject(art.name);
            wrapper.transform.SetParent(art.transform.parent, false);
            wrapper.transform.SetSiblingIndex(art.transform.GetSiblingIndex());
            wrapper.transform.SetPositionAndRotation(b.center, Quaternion.identity);
            wrapper.transform.localScale = Vector3.one;
            art.transform.SetParent(wrapper.transform, true);
            return wrapper;
        }

        const string ColliderMeshFolder = "Assets/_Game/Art/Generated/PropColliders";

        /// <summary>
        /// Gives a moving prop a collision shape that matches what is drawn. The art meshes are stored at a hundredth of
        /// their size and scaled up 100x; Unity cooks a convex shape at the stored size, where small details merge, so a
        /// 15 cm glass got a 6 cm shape and sank into the counter (and the towel roll's failed and fell through the floor).
        /// The mesh is copied at its real size, in the physics object's own space, saved as an asset and used instead.
        /// </summary>
        public static MeshCollider BakePropCollider(GameObject body)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var mf in body.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                int start = vertices.Count;
                foreach (var v in mf.sharedMesh.vertices)
                    vertices.Add(body.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
                foreach (int i in mf.sharedMesh.triangles) triangles.Add(start + i);
            }
            if (vertices.Count < 4) return null;

            var mesh = new Mesh { name = body.name + "_Collider" };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            System.IO.Directory.CreateDirectory(ColliderMeshFolder);
            string safe = string.Concat(body.name.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_'));
            string path = AssetDatabase.GenerateUniqueAssetPath($"{ColliderMeshFolder}/{safe}.asset");
            AssetDatabase.CreateAsset(mesh, path);

            foreach (var c in body.GetComponentsInChildren<Collider>(true))
                if (!c.isTrigger) Object.DestroyImmediate(c);
            var collider = body.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            return collider;
        }

        static void MakePhysical(GameObject art, PropKind kind, float mass, bool kinematic)
        {
            if (kind == PropKind.Static) return;

            // A moving body needs convex colliders (the art gave a few props their full mesh).
            foreach (var mc in art.GetComponentsInChildren<MeshCollider>()) mc.convex = true;

            var go = Wrap(art);
            BakePropCollider(go);
            var body = GetOrAdd<Rigidbody>(go);
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            // Discrete: speculative contacts report impacts at ~0 m/s (nothing would be loud), and swept ones fling the art's
            // overlapping props across the room.
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = kinematic;

            var noise = GetOrAdd<NoiseMaker>(go);
            noise.material = NoiseMaker.GuessMaterial(art.name);

            if (kind == PropKind.Carry && go.GetComponent<Carryable>() == null) go.AddComponent<Carryable>();
            if (kind == PropKind.Heavy && go.GetComponent<HeavyObject>() == null) go.AddComponent<HeavyObject>();
            EditorUtility.SetDirty(go);
        }

        /// <summary>
        /// Lifts a prop out of the surface it was placed slightly into (the art sinks many by about a centimetre) and
        /// says whether it is then free to move. A prop deep inside furniture (a cabinet's box collider around its
        /// shelves) is not: physics would launch it.
        /// </summary>
        static bool Settle(GameObject go, List<Collider> env)
        {
            const float deep = 0.09f;
            // Wholly inside a box (a cabinet's collider around its open shelves): penetration depth is not reliable there.
            foreach (var c in go.GetComponentsInChildren<Collider>())
                foreach (var e in env)
                    if (e is BoxCollider && !c.isTrigger && e.bounds.Contains(c.bounds.center)) return false;

            for (int pass = 0; pass < 4; pass++)
            {
                Physics.SyncTransforms();
                float worst = 0f;
                Vector3 worstDir = Vector3.zero;
                foreach (var c in go.GetComponentsInChildren<Collider>())
                {
                    if (c.isTrigger) continue;
                    foreach (var e in env)
                    {
                        if (!c.bounds.Intersects(e.bounds)) continue;
                        if (Physics.ComputePenetration(c, c.transform.position, c.transform.rotation,
                                                       e, e.transform.position, e.transform.rotation, out Vector3 dir, out float d) && d > worst)
                        {
                            worst = d;
                            worstDir = dir;
                        }
                    }
                }
                if (worst < 0.003f) return true;
                if (worst >= deep) return false;
                // Sunk into a surface or pushed into a wall by a few centimetres: move it out the shortest way.
                go.transform.position += worstDir * (worst + 0.002f);
            }
            return true;
        }

        // ---- climbing -------------------------------------------------------------------------------------------

        static Transform _zones;
        static Transform _planks;
        const string WoodMaterialPath = "Assets/_Game/Art/Materials/Grey_Wood.mat";

        /// <summary>Furniture with hollows the rat should be able to get into: the sink, open shelves.</summary>
        static readonly string[] HollowFurniture = { "Kitchen_1", "Kitchen_5", "Kitchen_8", "Kitchen_6 (1)", "Kitchen_7" };

        static void SetUpClimbing()
        {
            _zones = NewRoot("Climb_Zones").transform;
            _planks = NewRoot("Climb_Planks").transform;
            Physics.SyncTransforms();

            // Base cabinets, the fridge and the side cabinet: every side the rat can stand in front of (the fronts, and the
            // ends of a run or a unit standing alone), not the sides against a wall or the next cabinet.
            foreach (string n in new[] { "Kitchen_2 (1)", "Kitchen_4 (1)", "Kitchen_1", "Stove_legs.014", "Kitchen_2", "Kitchen_3", "Kitchen_4 (2)" })
                ClimbableSides(n, 1.2f * S);
            ClimbableSides("Fridge.002", 1.5f * S);

            // Planks up to the wall cabinets: into the open shelf of the one holding cheese, onto the tops of the others.
            ShelfPlank("Kitchen_5");
            TopPlank("Kitchen_8", 1.62f);
            TopPlank("Kitchen_6 (1)", 2.2f);
            FruitStandPlank();

            foreach (string n in new[] { "chair", "chair (1)", "chair (2)" }) ChairLegs(n);
            TableLedges("table.003");
        }

        /// <summary>Replaces an art object's simple colliders with its own meshes, so hollows (a sink, open shelves) are open.</summary>
        static void UseMeshColliders(GameObject go, bool convex)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                if (!(c is MeshCollider)) Object.DestroyImmediate(c);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mc = GetOrAdd<MeshCollider>(mf.gameObject);
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = convex;
            }
        }

        static Bounds ColliderBounds(GameObject go)
        {
            var cols = go.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray();
            if (cols.Length == 0) return RendererBounds(go);
            Bounds b = cols[0].bounds;
            foreach (var c in cols) b.Encapsulate(c.bounds);
            return b;
        }

        /// <summary>
        /// Climbable faces on each side of a piece of furniture that the rat can get to: there must be floor space in front
        /// of most of the side (a side against a wall or the next cabinet has none). Each goes from the floor to the highest
        /// top found just behind it (the counter top over a cabinet sits above the cabinet's own top).
        /// </summary>
        static void ClimbableSides(string name, float pullUpDepth)
        {
            var t = FindDeep(name);
            if (t == null) { _report.Add($"MISSING climbable {name}"); return; }
            ClimbableSides(t, pullUpDepth);
        }

        /// <summary>
        /// Gives one placed piece of furniture (a microwave on the counter) the same climbable sides as the cabinets, in
        /// the open scene, without rebuilding the level. Replaces any climb zones it already had. Returns the report.
        /// </summary>
        public static string MakeClimbable(GameObject go, float pullUpDepth = 1.2f * RatHeight)
        {
            _scene = go.scene;
            _report.Clear();
            var zones = Root("Climb_Zones");
            var planks = Root("Climb_Planks");
            if (zones == null) return "No Climb_Zones in the scene: build the gameplay scene first";
            _zones = zones.transform;
            _planks = planks != null ? planks.transform : zones.transform;
            foreach (Transform old in _zones.Cast<Transform>().ToList())
                if (old.name.StartsWith($"Climb_{go.name}_")) Undo.DestroyObjectImmediate(old.gameObject);
            int before = _zones.childCount;
            Physics.SyncTransforms();
            ClimbableSides(go.transform, pullUpDepth);
            for (int i = before; i < _zones.childCount; i++) Undo.RegisterCreatedObjectUndo(_zones.GetChild(i).gameObject, "Make climbable");
            EditorSceneManager.MarkSceneDirty(_scene);
            return string.Join(", ", _report);
        }

        /// <summary>
        /// A hang edge along the front lip of an open wall-cabinet shelf (Kitchen_5, with the cheese): the rat jumps from
        /// below, catches the lip with LMB, shuffles along it and pulls up onto the shelf. The edge covers the clear stretch
        /// of the shelf around the cheese (or the middle), so the pull-up never lands in a canister. Replaces an earlier one.
        /// </summary>
        public static string AddShelfEdge(GameObject cabinet)
        {
            _scene = cabinet.scene;
            var zones = Root("Climb_Zones");
            if (zones == null) return "No Climb_Zones in the scene: build the gameplay scene first";
            _zones = zones.transform;
            var planks = Root("Climb_Planks");
            _planks = planks != null ? planks.transform : _zones;
            string name = $"Edge_Shelf_{cabinet.name}";
            var old = _zones.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            Physics.SyncTransforms();

            var t = cabinet.transform;
            Bounds b = ColliderBounds(cabinet);
            var cheese = CheeseInside(b);
            float x0 = cheese != null ? Mathf.Clamp(cheese.Value.x, b.min.x + 0.1f, b.max.x - 0.1f) : b.center.x;

            // The shelf floor: the first surface found going in from the front (as for the plank that used to reach it).
            float shelfY = 0f, shelfFront = 0f;
            bool found = false;
            for (float z = b.max.z - 0.01f; z > b.min.z + 0.05f && !found; z -= 0.01f)
            {
                float? y = TopAt(new Vector3(x0, 0f, z), b.min.y + 0.3f, b.min.y - 0.02f);
                if (y == null || y.Value < b.min.y - 0.01f) continue;
                shelfY = y.Value; shelfFront = z + 0.01f; found = true;
            }
            if (!found) return $"{cabinet.name}: no shelf found";

            // Clear along the lip: room for the rat to stand just inside it. Carried props and cheese do not count.
            float depth = 1.0f * S;
            bool Clear(float x)
            {
                var centre = new Vector3(x, shelfY + 0.55f * S, shelfFront - depth * 0.5f);
                return !Physics.OverlapBox(centre, new Vector3(0.01f, 0.45f * S, depth * 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                    .Any(c => c.GetComponentInParent<Carryable>() == null && c.GetComponentInParent<RatController>() == null
                              && c.gameObject.layer != IgnoreRaycast);
            }
            const float step = 0.01f;
            float start = x0;
            if (!Clear(start))
            {
                // The nearest clear spot to the cheese.
                bool any = false;
                for (float d = step; d < b.size.x && !any; d += step)
                    foreach (float x in new[] { x0 - d, x0 + d })
                        if (x > b.min.x && x < b.max.x && Clear(x)) { start = x; any = true; break; }
                if (!any) return $"{cabinet.name}: the shelf is full, no room along its lip";
            }
            float left = start, right = start;
            while (left - step > b.min.x && Clear(left - step)) left -= step;
            while (right + step < b.max.x && Clear(right + step)) right += step;
            float halfWidth = (right - left) * 0.5f;
            if (halfWidth < 0.03f) return $"{cabinet.name}: only {right - left:0.00} m of the lip is clear";

            var edge = Edge(name, Vector3.forward, new Vector3((left + right) * 0.5f, 0f, shelfFront), halfWidth, shelfY, depth);
            Undo.RegisterCreatedObjectUndo(edge.gameObject, "Add shelf edge");
            EditorSceneManager.MarkSceneDirty(_scene);
            return $"{cabinet.name}: hang edge on the shelf lip at {shelfY:0.00} m, front z {shelfFront:0.00}, x {left:0.00} to {right:0.00}";
        }

        /// <summary>
        /// On top of the fridge the normal view looks along the end wall: the plant shelf beside the fridge and the fruit
        /// stand past it are hidden behind the fridge's top. A <see cref="CameraZone"/> over the fridge top, the shelf and
        /// the stand swings the camera round to face the end wall, so the rat sees the way on (fridge, shelf, stand).
        /// Angle, height and distance as the rat hole's zone at the other end of the kitchen.
        /// </summary>
        public static string AddFridgeCornerView()
        {
            _scene = SceneManager.GetActiveScene();
            var fridge = FindDeep("Fridge.002");
            if (fridge == null) return "MISSING Fridge.002";
            Bounds f = RendererBounds(fridge.gameObject);
            Bounds area = f;
            float lowestTop = f.max.y;
            var parts = new List<string> { fridge.name };

            // The wall shelf: the flattest "shelf" next to the fridge.
            var shelf = Roots().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name.StartsWith("shelf") && t.GetComponentInChildren<Renderer>() != null)
                .Select(t => (t, b: RendererBounds(t.gameObject)))
                .Where(s => s.b.size.y < 0.6f && Vector3.Distance(s.b.ClosestPoint(f.center), f.center) < f.extents.magnitude + 0.6f)
                .OrderBy(s => Vector3.Distance(s.b.center, f.center)).FirstOrDefault();
            if (shelf.t != null) { area.Encapsulate(shelf.b); lowestTop = Mathf.Min(lowestTop, shelf.b.max.y); parts.Add(shelf.t.name); }
            var stand = FindDeep("Terbo");
            if (stand != null)
            {
                Bounds s = RendererBounds(stand.gameObject);
                area.Encapsulate(s);
                lowestTop = Mathf.Min(lowestTop, s.max.y);
                parts.Add(stand.name);
            }

            var root = Root("Camera_Zones") ?? NewRoot("Camera_Zones");
            const string name = "CameraZone_FridgeCorner";
            var old = root.transform.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            // The camera swings to the fridge's side of the corner and looks on along the wall, past the shelf to the stand.
            var rig = Object.FindFirstObjectByType<RatCameraRig>();
            if (rig != null && rig.follow != null) RatView.SetFrom(rig.follow.transform);
            Vector3 roomSide = stand != null ? Flat(f.center - RendererBounds(stand.gameObject).center) : RatView.BaseRight;
            float turn = Vector3.Dot(Quaternion.Euler(0f, 55f, 0f) * -RatView.BaseForward, roomSide)
                         >= Vector3.Dot(Quaternion.Euler(0f, -55f, 0f) * -RatView.BaseForward, roomSide) ? 55f : -55f;

            float bottom = lowestTop - 0.1f, top = f.max.y + 0.8f;
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Add fridge corner view");
            go.transform.SetParent(root.transform, false);
            go.transform.position = new Vector3(area.center.x, (bottom + top) * 0.5f, area.center.z);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(area.size.x + 0.3f, top - bottom, area.size.z + 0.3f);
            var zone = go.AddComponent<CameraZone>();
            zone.turn = turn;
            zone.rise = 2.2f;
            zone.distance = 1.25f;
            zone.ignoreWallLimits = true;
            EditorSceneManager.MarkSceneDirty(_scene);
            return $"Fridge corner view over {string.Join(", ", parts)}: turn {turn:0}, from {bottom:0.00} m to {top:0.00} m, "
                   + $"x {area.min.x - 0.15f:0.00} to {area.max.x + 0.15f:0.00}, z {area.min.z - 0.15f:0.00} to {area.max.z + 0.15f:0.00}";
        }

        /// <summary>
        /// The fruit stand is an open wire rack with no collider (the builder took it off so a board could cross it). The
        /// rat stands on its shelves through a thin invisible floor at the top of each tier of wires. The tiers are found
        /// from the mesh: heights where the vertices spread across the whole rack.
        /// </summary>
        public static string AddFruitStandFloors()
        {
            _scene = SceneManager.GetActiveScene();
            var stand = FindDeep("Terbo");
            if (stand == null) return "MISSING fruit stand (Terbo)";
            var planks = Root("Climb_Planks") ?? NewRoot("Climb_Planks");
            foreach (var old in planks.transform.Cast<Transform>().Where(t => t.name.StartsWith("Floor_FruitStand")).ToList())
                Undo.DestroyObjectImmediate(old.gameObject);

            Bounds b = RendererBounds(stand.gameObject);
            const float bin = 0.01f;
            int bins = Mathf.CeilToInt(b.size.y / bin) + 1;
            var count = new int[bins];
            var lo = Enumerable.Repeat(new Vector2(float.MaxValue, float.MaxValue), bins).ToArray();
            var hi = Enumerable.Repeat(new Vector2(float.MinValue, float.MinValue), bins).ToArray();
            foreach (var mf in stand.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    Vector3 w = mf.transform.TransformPoint(v);
                    int i = Mathf.Clamp(Mathf.FloorToInt((w.y - b.min.y) / bin), 0, bins - 1);
                    count[i]++;
                    lo[i] = Vector2.Min(lo[i], new Vector2(w.x, w.z));
                    hi[i] = Vector2.Max(hi[i], new Vector2(w.x, w.z));
                }
            }
            // A tier of wires spans the rack both ways; the corner posts do too, but with far fewer vertices.
            bool Wide(int i) => count[i] > 0 && hi[i].x - lo[i].x > 0.7f * b.size.x && hi[i].y - lo[i].y > 0.7f * b.size.z;
            int most = Enumerable.Range(0, bins).Where(Wide).Select(i => count[i]).DefaultIfEmpty(0).Max();
            bool Tier(int i) => Wide(i) && count[i] >= 0.25f * most;

            var tiers = new List<float>();
            for (int i = 0; i < bins; i++)
            {
                if (!Tier(i)) continue;
                int j = i;
                while (j + 1 < bins && Tier(j + 1)) j++;
                tiers.Add(b.min.y + (j + 1) * bin); // the top of that tier's wires
                i = j;
            }
            tiers.RemoveAll(y => y < b.min.y + 0.1f); // its feet on the floor
            // Wires closer above a shelf than the rat is tall are its rail (the top basket's raised back), not a shelf.
            for (int n = tiers.Count - 1; n > 0; n--)
                if (tiers[n] - tiers[n - 1] < 1.0f * S) tiers.RemoveAt(n);
            if (tiers.Count == 0) return $"{stand.name}: no shelves found in its mesh";

            // Inside the corner posts, so the floors do not stick out of what is drawn.
            Vector3 size = new Vector3(b.size.x - 0.03f, 0.01f, b.size.z - 0.03f);
            for (int n = 0; n < tiers.Count; n++)
            {
                var go = new GameObject($"Floor_FruitStand_{n + 1}");
                Undo.RegisterCreatedObjectUndo(go, "Add fruit stand floors");
                go.transform.SetParent(planks.transform, false);
                go.transform.position = new Vector3(b.center.x, tiers[n] - size.y * 0.5f, b.center.z);
                go.AddComponent<BoxCollider>().size = size;
            }
            EditorSceneManager.MarkSceneDirty(_scene);
            return $"{stand.name}: floors on {tiers.Count} shelves at {string.Join(", ", tiers.Select(y => y.ToString("0.00")))} m, "
                   + $"x {b.min.x:0.00} to {b.max.x:0.00}, z {b.min.z:0.00} to {b.max.z:0.00}";
        }

        static void ClimbableSides(Transform t, float pullUpDepth)
        {
            string name = t.name;
            Bounds b = ColliderBounds(t.gameObject);
            var sides = new List<string>();
            // Other furniture, by its bounds too: a hollow mesh collider (the sink cabinet) has empty space inside it.
            var furniture = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Where(c => !c.isTrigger && c.gameObject.scene == _scene && !c.transform.IsChildOf(t) && !IsProp(c.transform)
                            && c.GetComponentInParent<RatController>() == null && c.gameObject.layer != IgnoreRaycast
                            && c.bounds.size.y > 0.3f && c.bounds.size.x < 4f && c.bounds.size.z < 4f)
                .ToList();
            foreach (var outward in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
            {
                Vector3 right = Vector3.Cross(Vector3.up, -outward);
                float plane = Vector3.Dot(b.center, outward) + Mathf.Abs(Vector3.Dot(b.extents, outward));
                float halfWidth = Mathf.Abs(Vector3.Dot(b.extents, right)) - 0.03f;
                if (halfWidth < 0.05f) continue;
                Vector3 face = Flat(b.center) + outward * (plane - Vector3.Dot(b.center, outward));

                // Floor space in front of the side, at most sample points along it.
                int free = 0;
                for (int i = 0; i < 5; i++)
                {
                    Vector3 at = face + right * Mathf.Lerp(-halfWidth + 0.03f, halfWidth - 0.03f, i / 4f) + outward * 0.07f;
                    at.y = b.min.y + 0.1f;
                    bool blocked = Physics.OverlapBox(at, new Vector3(0.035f, 0.055f, 0.035f), Quaternion.LookRotation(outward), ~0, QueryTriggerInteraction.Ignore)
                        .Any(c => !c.transform.IsChildOf(t) && !IsProp(c.transform) && c.gameObject.layer != IgnoreRaycast);
                    blocked |= furniture.Any(c => c.bounds.Contains(at));
                    if (!blocked) free++;
                }
                if (free < 3) continue;

                // The top: the highest surface over the way the rat climbs onto it.
                float top = float.MinValue;
                for (float d = 0.04f; d <= pullUpDepth + 0.05f; d += 0.03f)
                {
                    float? y = TopAt(face - outward * d, b.max.y + 0.3f, b.min.y);
                    if (y != null && y.Value < b.max.y + 0.1f) top = Mathf.Max(top, y.Value);
                }
                if (top == float.MinValue) top = b.max.y;

                string side = SideName(outward);
                Surface($"Climb_{name}_{side}", outward, face, halfWidth, b.min.y, top, pullUpDepth);
                sides.Add(side);
            }
            _report.Add($"{name}: climbable {string.Join(", ", sides)}");
        }

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        /// <summary>Highest non-prop surface below <paramref name="from"/> at this point.</summary>
        static float? TopAt(Vector3 point, float from, float floor)
        {
            var hits = Physics.RaycastAll(new Vector3(point.x, from, point.z), Vector3.down, from - floor + 0.01f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !IsProp(h.collider.transform) && h.collider.GetComponentInParent<RatController>() == null && !h.collider.transform.IsChildOf(_planks))
                .OrderBy(h => h.distance);
            foreach (var h in hits) return h.point.y;
            return null;
        }

        // ---- planks -------------------------------------------------------------------------------------------------

        /// <summary>
        /// A wooden plank standing upright, its back against <paramref name="face"/>, from <paramref name="bottom"/> up to
        /// <paramref name="top"/>; its front is a climbable face leading over the top. Returns the plank's front face point.
        /// </summary>
        static Vector3 Plank(string name, Vector3 face, Vector3 outward, float bottom, float top, float pullUpDepth, float width = 0.1f)
        {
            const float thick = 0.02f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_planks, false);
            Vector3 mid = Flat(face) + outward * (thick * 0.5f + 0.002f);
            go.transform.SetPositionAndRotation(new Vector3(mid.x, (bottom + top) * 0.5f, mid.z), Quaternion.LookRotation(-outward));
            go.transform.localScale = new Vector3(width, top - bottom, thick);
            go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(WoodMaterialPath);
            Vector3 front = Flat(face) + outward * (thick + 0.002f);
            Surface($"Climb_{name}", outward, front, width * 0.5f, bottom, top, pullUpDepth);
            return front;
        }

        static GameObject Board(string name, Vector3 centre, Vector3 size, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_planks, false);
            go.transform.SetPositionAndRotation(centre, rotation);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(WoodMaterialPath);
            return go;
        }

        /// <summary>The counter top in front of a wall cabinet, at this point along it.</summary>
        static float? CounterBelow(Vector3 frontPoint, float cabinetBottom) => TopAt(frontPoint + Vector3.forward * 0.12f, cabinetBottom - 0.05f, 0.1f);

        /// <summary>
        /// A plank from the counter up into a wall cabinet's open bottom shelf, at the cheese on it (or the middle).
        /// The rat climbs over the plank's top onto the shelf.
        /// </summary>
        static void ShelfPlank(string cabinet)
        {
            var t = FindDeep(cabinet);
            if (t == null) { _report.Add($"MISSING {cabinet}"); return; }
            Bounds b = ColliderBounds(t.gameObject);
            var cheese = CheeseInside(b);
            float x = cheese != null ? Mathf.Clamp(cheese.Value.x, b.min.x + 0.1f, b.max.x - 0.1f) : b.center.x;

            // The shelf floor: the first surface found going in from the front at shelf height.
            float shelfY = 0f, shelfFront = 0f;
            bool found = false;
            for (float z = b.max.z - 0.01f; z > b.min.z + 0.05f && !found; z -= 0.01f)
            {
                float? y = TopAt(new Vector3(x, 0f, z), b.min.y + 0.3f, b.min.y - 0.02f);
                if (y == null || y.Value < b.min.y - 0.01f) continue;
                shelfY = y.Value; shelfFront = z; found = true;
            }
            float? counter = CounterBelow(new Vector3(x, 0f, b.max.z), b.min.y);
            if (!found || counter == null) { _report.Add($"Plank to {cabinet}: no shelf or counter found"); return; }

            Vector3 face = new Vector3(x, 0f, b.max.z);
            Vector3 front = Plank($"Plank_{cabinet}", face, Vector3.forward, counter.Value, shelfY, 0f);
            // Land a little past the shelf's front edge.
            var zone = _zones.Find($"Climb_Plank_{cabinet}").GetComponent<ClimbSurface>();
            zone.pullUpDepth = (front.z - shelfFront) + 0.07f;
            _report.Add($"Plank up to {cabinet}'s shelf at {shelfY:0.00} m from the counter at {counter.Value:0.00} m");
        }

        /// <summary>A plank from the counter up to the top of a closed wall cabinet.</summary>
        static void TopPlank(string cabinet, float atX)
        {
            var t = FindDeep(cabinet);
            if (t == null) { _report.Add($"MISSING {cabinet}"); return; }
            if (t.GetComponentInChildren<Collider>() == null) UseMeshColliders(t.gameObject, false);
            Physics.SyncTransforms();
            Bounds b = ColliderBounds(t.gameObject);
            float x = Mathf.Clamp(atX, b.min.x + 0.1f, b.max.x - 0.1f);
            float? counter = CounterBelow(new Vector3(x, 0f, b.max.z), b.min.y);
            float? top = TopAt(new Vector3(x, 0f, b.max.z - 0.1f), b.max.y + 0.2f, b.min.y);
            if (counter == null || top == null) { _report.Add($"Plank to {cabinet}: no counter or top found"); return; }
            Plank($"Plank_{cabinet}", new Vector3(x, 0f, b.max.z), Vector3.forward, counter.Value, top.Value, 0.15f);
            _report.Add($"Plank up to the top of {cabinet} at {top.Value:0.00} m");
        }

        /// <summary>
        /// The fruit stand is an open wire rack: nothing to stand on. A plank stands in front of it with a board laid
        /// across the rack at the cheese's height; the cheese is put on that board. Fruit in the board's way is removed.
        /// </summary>
        static void FruitStandPlank()
        {
            var stand = FindDeep("Terbo");
            if (stand == null) { _report.Add("MISSING fruit stand"); return; }
            Bounds b = ColliderBounds(stand.gameObject);
            var cheese = CheeseInside(b);
            if (cheese == null) { _report.Add("Fruit stand: no cheese on it, no plank"); return; }

            float floor = b.min.y;
            float boardTop = cheese.Value.y - 0.025f; // cheese centre sits about 2.5 cm above what it rests on
            // The rack's wires cross the board and the rat's way along it. It is set dressing (its fruit stays put until
            // picked up), so it stops colliding.
            foreach (var c in stand.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            float z = Mathf.Clamp(cheese.Value.z, b.min.z + 0.08f, b.max.z - 0.08f);
            Vector3 face = new Vector3(b.max.x + 0.01f, 0f, z);
            Vector3 front = Plank("Plank_FruitStand", face, Vector3.right, floor, boardTop, 0.12f, 0.12f);

            // The board: from the plank across the rack to the wall.
            float from = front.x, to = b.min.x + 0.03f;
            var board = Board("Board_FruitStand", new Vector3((from + to) * 0.5f, boardTop - 0.01f, z), new Vector3(from - to, 0.02f, 0.14f), Quaternion.identity);

            // Fruit where the board or the rat on it would be goes.
            Physics.SyncTransforms();
            var space = new Bounds(new Vector3((from + to) * 0.5f, boardTop + 0.09f, z), new Vector3(from - to, 0.2f, 0.18f));
            int removed = 0;
            var fruitRoot = Root("fruit");
            if (fruitRoot != null)
                foreach (Transform f in fruitRoot.transform.Cast<Transform>().ToList())
                    if (RendererBounds(f.gameObject).Intersects(space)) { f.gameObject.SetActive(false); removed++; }

            MoveCheese(cheese.Value, new Vector3(Mathf.Lerp(from, to, 0.7f), boardTop, z));
            _report.Add($"Fruit stand: plank to a board at {boardTop:0.00} m across the rack, cheese on the board, {removed} fruit cleared");
        }

        static Vector3? CheeseInside(Bounds b)
        {
            var root = Root("Cheese");
            if (root == null) return null;
            foreach (Transform t in root.transform)
            {
                Vector3 c = RendererBounds(t.gameObject).center;
                if (b.Contains(c)) return c;
            }
            return null;
        }

        /// <summary>Puts the cheese whose centre is at <paramref name="from"/> so it rests on the surface at <paramref name="restOn"/>.</summary>
        static void MoveCheese(Vector3 from, Vector3 restOn)
        {
            var root = Root("Cheese");
            foreach (Transform t in root.transform)
            {
                Bounds b = RendererBounds(t.gameObject);
                if ((b.center - from).sqrMagnitude > 1e-6f) continue;
                t.position += new Vector3(restOn.x, restOn.y + b.extents.y + 0.002f, restOn.z) - b.center;
                return;
            }
        }

        // ---- chairs and table -----------------------------------------------------------------------------------

        /// <summary>
        /// Every side of every chair leg is climbable, from the floor to the seat. The legs are read from the chair mesh
        /// (its vertices near the floor, in the chair's own frame), so the chair keeps the angle the art gave it. Climbing
        /// an outer side leads over onto the seat; the inner sides (under the seat) go up and back down.
        /// </summary>
        static void ChairLegs(string name)
        {
            var t = FindDeep(name);
            var col = t != null ? t.GetComponent<Collider>() : null;
            var mf = t != null ? t.GetComponent<MeshFilter>() : null;
            if (col == null || mf == null) { _report.Add($"MISSING chair {name}"); return; }

            Quaternion frame = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
            Vector3 origin = Flat(t.position);
            var world = mf.sharedMesh.vertices.Select(v => t.TransformPoint(v)).ToList();
            float floor = world.Min(v => v.y);
            var low = world.Where(v => v.y < floor + 0.12f).Select(v => Quaternion.Inverse(frame) * (Flat(v) - origin)).ToList();
            if (low.Count == 0) { _report.Add($"Chair {name}: no legs found"); return; }

            // Seat height: the most common height seen from above, on the chair only.
            Bounds b = col.bounds;
            var heights = new List<float>();
            for (float x = b.min.x; x <= b.max.x; x += 0.02f)
                for (float z = b.min.z; z <= b.max.z; z += 0.02f)
                    if (col.Raycast(new Ray(new Vector3(x, b.max.y + 0.1f, z), Vector3.down), out RaycastHit h, b.size.y + 0.2f))
                        heights.Add(h.point.y);
            float seat = heights.GroupBy(y => Mathf.Round(y / 0.02f)).OrderByDescending(g => g.Count()).First().Average();

            var legs = low.GroupBy(v => (Mathf.Sign(v.x), Mathf.Sign(v.z))).ToList();
            Vector3 seatCentre = new Vector3(legs.Average(g => g.Average(v => v.x)), 0f, legs.Average(g => g.Average(v => v.z)));
            int faces = 0;
            foreach (var leg in legs)
            {
                Vector3 min = new Vector3(leg.Min(v => v.x), 0f, leg.Min(v => v.z));
                Vector3 max = new Vector3(leg.Max(v => v.x), 0f, leg.Max(v => v.z));
                Vector3 centre = (min + max) * 0.5f, half = (max - min) * 0.5f;
                foreach (var local in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    Vector3 outward = frame * local;
                    float reach = Mathf.Abs(Vector3.Dot(half, local));
                    float across = Mathf.Abs(Vector3.Dot(half, new Vector3(local.z, 0f, local.x)));
                    Vector3 face = origin + frame * (centre + local * reach);
                    // Outer sides lead onto the seat (climbing toward its middle); inner sides do not.
                    bool outer = Vector3.Dot(-local, seatCentre - centre) > 0f;
                    var s = Surface($"Climb_{name}_Leg{faces / 4}_{SideName(local)}", outward, face, across + 0.005f, floor, seat,
                                    2f * reach + 0.06f);
                    s.allowPullUp = outer;
                    faces++;
                }
            }
            _report.Add($"Chair {name}: {legs.Count} legs, {faces} climbable leg sides up to the seat at {seat:0.00} m");
        }

        /// <summary>
        /// The round table's rim as short straight ledges all the way round (each looking at the table's centre), except
        /// where a chair stands in the way of hanging. Each ledge can be hung from, shimmied along when it faces the camera,
        /// and climbed over.
        /// </summary>
        static void TableLedges(string name)
        {
            var t = FindDeep(name);
            if (t == null) { _report.Add($"MISSING table {name}"); return; }
            Bounds b = RendererBounds(t.gameObject); // the table with its cloth
            Vector3 c = Flat(b.center);
            float radius = (b.extents.x + b.extents.z) * 0.5f;
            // The lip is the top of the cloth, measured well inside the rim (the cloth hangs straight down at the rim).
            float lip = TopAt(c + Vector3.forward * (radius * 0.4f), b.max.y + 0.3f, b.min.y) ?? b.max.y;

            const int segments = 28;
            float step = 360f / segments;
            float halfWidth = radius * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad);
            float inset = radius * Mathf.Cos(step * 0.5f * Mathf.Deg2Rad);
            int made = 0, blocked = 0;
            for (int i = 0; i < segments; i++)
            {
                Vector3 outward = Quaternion.Euler(0f, i * step, 0f) * Vector3.forward;
                Vector3 face = c + outward * inset;
                // Where the rat would hang (just outside the rim, below the lip) must be clear of chairs.
                Vector3 hang = face + outward * 0.06f + Vector3.up * (lip - 0.09f);
                var hits = Physics.OverlapBox(hang, new Vector3(halfWidth * 0.8f, 0.07f, 0.04f), Quaternion.LookRotation(-outward), ~0, QueryTriggerInteraction.Ignore);
                if (hits.Any(h => !h.transform.IsChildOf(t) && !IsProp(h.transform))) { blocked++; continue; }
                Edge($"Edge_Table_{i:00}", outward, face, halfWidth, lip, 1.0f * S);
                made++;
            }
            _report.Add($"Table: lip {lip:0.00} m, radius {radius:0.00} m; {made} of {segments} rim ledges ({blocked} blocked by chairs)");
        }

        static string SideName(Vector3 side) => side == Vector3.forward ? "Front" : side == Vector3.back ? "Back" : side == Vector3.right ? "Right" : "Left";

        /// <summary>
        /// A climb zone on the open side of a face. <paramref name="outward"/> points out of the face toward the rat (any
        /// level direction); the zone's forward points into it. <paramref name="face"/> is a point on the face, in the
        /// middle along it.
        /// </summary>
        static GameObject Zone(string name, Vector3 outward, Vector3 face, float halfWidth, float yMin, float yMax, float depth)
        {
            outward.y = 0f;
            outward.Normalize();
            var go = new GameObject(name);
            go.transform.SetParent(_zones, false);
            Vector3 centre = Flat(face) + outward * (depth * 0.5f);
            go.transform.SetPositionAndRotation(new Vector3(centre.x, (yMin + yMax) * 0.5f, centre.z), Quaternion.LookRotation(-outward));
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f * halfWidth, yMax - yMin, depth); // local: x along the face, z into it
            return go;
        }

        static ClimbSurface Surface(string name, Vector3 outward, Vector3 face, float halfWidth, float bottom, float top, float pullUpDepth)
        {
            var go = Zone(name, outward, face, halfWidth, bottom, top, 0.8f * S);
            var s = go.AddComponent<ClimbSurface>();
            s.pullUpDepth = pullUpDepth;
            return s;
        }

        static ClimbEdge Edge(string name, Vector3 outward, Vector3 face, float halfWidth, float lipY, float pullUpDepth)
        {
            // As in the greybox: 1.4 rat heights tall, reaching 0.4 above the lip and 1.0 below it.
            var go = Zone(name, outward, face, halfWidth, lipY - 1.0f * S, lipY + 0.4f * S, 0.9f * S);
            var e = go.AddComponent<ClimbEdge>();
            e.lipY = lipY;
            e.pullUpDepth = pullUpDepth;
            return e;
        }

        // ---- cheese ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Every cheese must be in plain sight: one placed inside something (a pot on the stove) is moved to the nearest
        /// free spot on the same surface, nearest first, out to 40 cm.
        /// </summary>
        static void KeepCheeseInSight()
        {
            var root = Root("Cheese");
            if (root == null) return;
            Physics.SyncTransforms();
            // The space each prop takes (a cheese whose centre is in a pot's is inside the pot).
            var props = new[] { "Props", "fruit" }.Select(Root).Where(r => r != null)
                .SelectMany(r => r.transform.Cast<Transform>())
                .Where(p => p.gameObject.activeInHierarchy && p.GetComponentInChildren<Collider>() != null) // not decor such as "toppp"
                .Select(p => RendererBounds(p.gameObject)).ToList();

            foreach (Transform cheese in root.transform)
            {
                Bounds b = RendererBounds(cheese.gameObject);
                // Clear of every prop's space, not only with its centre (half in a pot is still hidden).
                bool Inside(Vector3 at) => props.Any(pb => pb.Intersects(new Bounds(at, b.size * 0.9f)));
                var own = cheese.GetComponentsInChildren<Collider>();
                // Something really overlaps the cheese there (not just its bounding box: a cabinet around a shelf).
                bool Covered(Vector3 at)
                {
                    Vector3 shift = at - b.center;
                    foreach (var o in Physics.OverlapBox(at, b.extents * 1.05f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (o.transform.IsChildOf(cheese)) continue;
                        foreach (var c in own)
                            if (Physics.ComputePenetration(c, c.transform.position + shift, c.transform.rotation,
                                                           o, o.transform.position, o.transform.rotation, out _, out float d) && d > 0.004f)
                                return true;
                    }
                    return false;
                }

                if (!Inside(b.center) && !Covered(b.center)) continue;

                float surface = b.min.y;
                Vector3? best = null;
                for (float r = 0.08f; r <= 0.4f && best == null; r += 0.04f)
                    for (float a = 0f; a < 360f && best == null; a += 20f)
                    {
                        Vector3 p = b.center + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                        float? y = TopAt(p, surface + 0.15f, surface - 0.05f);
                        if (y == null || Mathf.Abs(y.Value - surface) > 0.03f) continue;
                        Vector3 at = new Vector3(p.x, y.Value + b.extents.y + 0.003f, p.z);
                        if (Inside(at) || Covered(at)) continue;
                        best = at;
                    }
                if (best == null) { _report.Add($"WARNING: {cheese.name} is hidden and no free spot was found near it"); continue; }
                cheese.position += best.Value - b.center;
                _report.Add($"{cheese.name}: moved out of hiding to {best.Value.ToString("F2")}");
            }
        }

        // ---- build settings ------------------------------------------------------------------------------------

        static void AddToBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Any(s => s.path == ScenePath)) return;
            int menu = list.FindIndex(s => s.path.EndsWith("MainMenu.unity"));
            list.Insert(menu >= 0 ? menu + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            _report.Add("Gameplay added to Build Settings");
        }
    }
}
#endif
