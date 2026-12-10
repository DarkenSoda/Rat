#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Adds Day 2 to RatMechanics: noise, homeowner, ceiling light, exposure, and the gameplay UI prefab.
    /// Works on the existing scene and keeps everything else in it. Re-running replaces only its own roots
    /// ("Stealth", "GameplayUI", "Audio", "EventSystem") and adds what is missing elsewhere; tuned values on existing components stay.
    /// Menu: Rat / Add Stealth and UI. The full greybox rebuild calls it too.
    /// </summary>
    public static class RatStealthBuilder
    {
        const string CirclePath = "Assets/_Game/Art/UI/Circle.png";
        const string SilhouettePath = "Assets/_Game/Art/Textures/HomeownerShadowDecal.png";
        const string SilhouetteMaterialPath = "Assets/_Game/Art/Materials/HomeownerShadowDecal.mat";
        const string WipeMaterialPath = "Assets/_Game/Art/Materials/CircleWipe.mat";
        const string WipeShader = "RatGame/UI/CircleWipe";

        // Layer 2. Physics still collides with it, only rays skip it.
        const int IgnoreRaycast = 2;

        [MenuItem("Rat/Add Stealth and UI")]
        public static void Run()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != RatSceneBuilder.ScenePath)
            {
                Debug.LogError("[RatStealthBuilder] Open RatMechanics first.");
                return;
            }

            Apply();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[RatStealthBuilder] Stealth and UI added to RatMechanics and saved.");
        }

        /// <summary>Adds Day 2 to the open scene. Saving is up to the caller.</summary>
        public static void Apply()
        {
            foreach (string n in new[] { "Stealth", "UI", "GameplayUI", "EventSystem" })
            {
                var old = GameObject.Find(n);
                if (old != null) Object.DestroyImmediate(old);
            }

            AddRatComponents();
            var rat = GameObject.Find("Rat").transform;

            SetUpLight();
            SetUpWalls();
            RatSceneBuilder.BuildLooseProps();
            AddNoiseMakers();

            var stealth = new GameObject("Stealth").transform;
            stealth.gameObject.AddComponent<NoiseSystem>();
            stealth.gameObject.AddComponent<Homeowner>();
            BuildHomeownerShadow(stealth, rat);

            BuildUI(rat);
            RatAudioBuilder.PlaceSceneAudio();
        }

        // ---- rat ----------------------------------------------------------------------------------------

        static void AddRatComponents()
        {
            var root = PrefabUtility.LoadPrefabContents(RatSceneBuilder.RatPrefabPath);
            bool changed = false;
            if (root.GetComponent<RatExposure>() == null) { root.AddComponent<RatExposure>(); changed = true; }
            if (root.GetComponent<RatHidePose>() == null) { root.AddComponent<RatHidePose>(); changed = true; }
            changed |= RatAnimationBuilder.ApplyToRat(root);
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, RatSceneBuilder.RatPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---- light and walls ------------------------------------------------------------------------------

        static void SetUpLight()
        {
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;
                var kitchen = light.GetComponent<KitchenLight>();
                if (kitchen == null) kitchen = light.gameObject.AddComponent<KitchenLight>();
                light.useColorTemperature = false;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 1f;
                RenderSettings.sun = light;
                kitchen.Apply(0f);
                break;
            }

            // Night: nothing but the faint ceiling light and the ambient color may light the kitchen.
            RenderSettings.reflectionIntensity = 0.15f;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.02f, 0.02f, 0.035f);
            }
        }

        static void SetUpWalls()
        {
            // The walls and the invisible barrier stand between the light and the kitchen: they must not shade anything.
            foreach (string n in new[] { "Wall_Back", "Wall_Left", "Wall_Right", "Barrier_Front" })
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                go.layer = IgnoreRaycast;
                var renderer = go.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---- noise ----------------------------------------------------------------------------------------

        static void AddNoiseMakers()
        {
            foreach (var body in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                var go = body.gameObject;
                if (go.GetComponent<Cheese>() != null) continue; // cheese is always silent
                if (go.GetComponent<RatController>() != null) continue;

                // Small props are light objects: the rat can clear them off a path.
                bool heavy = go.GetComponent<HeavyObject>() != null;
                if (!heavy && go.GetComponent<Carryable>() == null) go.AddComponent<Carryable>();
                if (go.GetComponent<NoiseMaker>() == null) go.AddComponent<NoiseMaker>().material = NoiseMaker.GuessMaterial(go.name);
            }
        }

        // ---- homeowner shadow ------------------------------------------------------------------------------

        static void BuildHomeownerShadow(Transform parent, Transform rat)
        {
            var go = new GameObject("HomeownerShadow");
            go.transform.SetParent(parent, false);
            // Facing into the back wall: the decal projects along +Z.
            go.transform.SetPositionAndRotation(new Vector3(rat.position.x, 6f, 9.97f), Quaternion.identity);
            AddShadowDecal(go);
            go.AddComponent<HomeownerShadow>().rat = rat;
        }

        static void AddShadowDecal(GameObject go)
        {
            var decal = go.GetComponent<DecalProjector>();
            if (decal == null) decal = go.AddComponent<DecalProjector>();
            decal.material = SilhouetteMaterial();
            decal.scaleMode = DecalScaleMode.ScaleInvariant;
            decal.fadeFactor = 0f;
            decal.enabled = false;
        }

        /// <summary>
        /// Rat / Stealth / Use Decal Homeowner Shadow: adds the Decal renderer feature to the game's URP renderers and
        /// turns the open scene's homeowner shadow (the old flat picture on the wall) into the projected decal, which
        /// also lands on the counters in front of the wall. Safe to run again.
        /// </summary>
        [MenuItem("Rat/Stealth/Use Decal Homeowner Shadow")]
        public static void UseDecalShadow()
        {
            foreach (string path in RendererPaths) AddDecalFeature(path);

            var shadow = Object.FindFirstObjectByType<HomeownerShadow>(FindObjectsInactive.Include);
            if (shadow == null)
            {
                Debug.LogWarning("[RatStealthBuilder] No HomeownerShadow in the open scene; only the renderers were updated.");
                return;
            }
            var go = shadow.gameObject;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) Object.DestroyImmediate(renderer);
            var filter = go.GetComponent<MeshFilter>();
            if (filter != null) Object.DestroyImmediate(filter);
            go.transform.localScale = Vector3.one; // the decal's own size is used
            AddShadowDecal(go);
            EditorUtility.SetDirty(go);
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[RatStealthBuilder] Homeowner shadow is now a decal. Save the scene.");
        }

        static readonly string[] RendererPaths =
        {
            "Assets/_Game/Settings/PC_Renderer.asset",
            "Assets/_Game/Settings/Mobile_Renderer.asset",
        };

        /// <summary>
        /// Adds a screen-space Decal feature (cheap, works on web and mobile) the same way the renderer's inspector does.
        /// </summary>
        static void AddDecalFeature(string path)
        {
            var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
            if (data == null)
            {
                Debug.LogWarning($"[RatStealthBuilder] No renderer at {path}");
                return;
            }
            foreach (var f in data.rendererFeatures)
                if (f is DecalRendererFeature) return;

            var feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
            feature.name = "Decal";
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);

            var featureSo = new SerializedObject(feature);
            featureSo.FindProperty("m_Settings.technique").enumValueIndex = 2; // ScreenSpace
            featureSo.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(data);
            var list = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
        }

        static Material SilhouetteMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SilhouetteMaterialPath);
            if (mat != null) return mat;

            mat = new Material(Shader.Find("Shader Graphs/Decal"));
            mat.SetTexture("Base_Map", SilhouetteTexture());
            mat.SetFloat("Normal_Blend", 0f); // darkens only; the surfaces keep their own normals
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, SilhouetteMaterialPath);
            return mat;
        }

        /// <summary>
        /// Placeholder person shape (head, neck, shoulders, body, legs) until the team's silhouette exists.
        /// Black where the person is, so the decal darkens what it lands on.
        /// </summary>
        static Texture2D SilhouetteTexture()
        {
            const int w = 288, h = 512;
            return SavedTexture(SilhouettePath, w, h, false, (x, y) =>
            {
                // Units: 9 wide, 16 high, origin at the middle of the floor.
                var p = new Vector2((x + 0.5f) / w * 9f - 4.5f, (y + 0.5f) / h * 16f);
                float d = Vector2.Distance(p, new Vector2(0f, 14.1f)) - 1.35f;       // head
                d = Mathf.Min(d, Box(p, new Vector2(0f, 12.4f), new Vector2(0.45f, 0.6f), 0.1f));
                d = Mathf.Min(d, Box(p, new Vector2(0f, 8.9f), new Vector2(2.1f, 3.2f), 1f));      // torso
                d = Mathf.Min(d, Box(p, new Vector2(-2.6f, 8.4f), new Vector2(0.55f, 3.2f), 0.5f)); // arms
                d = Mathf.Min(d, Box(p, new Vector2(2.6f, 8.4f), new Vector2(0.55f, 3.2f), 0.5f));
                d = Mathf.Min(d, Box(p, new Vector2(-1.05f, 3f), new Vector2(0.85f, 3.2f), 0.3f)); // legs
                d = Mathf.Min(d, Box(p, new Vector2(1.05f, 3f), new Vector2(0.85f, 3.2f), 0.3f));
                return new Color(0f, 0f, 0f, Mathf.Clamp01(0.5f - d / 0.35f)); // soft edge
            });
        }

        static float Box(Vector2 p, Vector2 center, Vector2 half, float round)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - half + Vector2.one * round;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
        }

        // ---- UI -------------------------------------------------------------------------------------------

        /// <summary>
        /// The gameplay UI is the designed GameplayUI prefab (RatUIBuilder, Rat / UI / Build UI). This places it and links
        /// it to the rat. The circle sprite and wipe material it uses are generated here if missing.
        /// </summary>
        static void BuildUI(Transform rat)
        {
            CircleSprite();
            WipeMaterial();
            RatUIBuilder.PlaceGameplayUI(rat);
        }

        // ---- generated assets -------------------------------------------------------------------------------

        static Material WipeMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(WipeMaterialPath);
            if (mat != null) return mat;
            mat = new Material(Shader.Find(WipeShader));
            AssetDatabase.CreateAsset(mat, WipeMaterialPath);
            return mat;
        }

        static Sprite CircleSprite()
        {
            const int n = 256;
            SavedTexture(CirclePath, n, n, true, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * (n * 0.5f));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(n * 0.5f - 1f - d));
            });
            return AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
        }

        static Texture2D SavedTexture(string path, int width, int height, bool sprite, System.Func<int, int, Color> pixel)
        {
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        texture.SetPixel(x, y, pixel(x, y));
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
#endif
