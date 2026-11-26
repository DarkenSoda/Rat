#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Adds Day 2 to RatMechanics: noise, homeowner, ceiling light, exposure, HUD and end screens.
    /// Works on the existing scene and keeps everything else in it. Re-running replaces only its own roots
    /// ("Stealth", "UI", "EventSystem") and adds what is missing elsewhere; tuned values on existing components stay.
    /// Menu: Rat / Add Stealth and UI. The full greybox rebuild calls it too.
    /// </summary>
    public static class RatStealthBuilder
    {
        const string CirclePath = "Assets/_Game/Art/UI/Circle.png";
        const string SilhouettePath = "Assets/_Game/Art/Textures/HomeownerSilhouette.png";
        const string SilhouetteMaterialPath = "Assets/_Game/Art/Materials/HomeownerShadow.mat";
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
            foreach (string n in new[] { "Stealth", "UI", "EventSystem" })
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
                if (go.GetComponent<NoiseMaker>() == null) go.AddComponent<NoiseMaker>();
            }
        }

        // ---- homeowner shadow ------------------------------------------------------------------------------

        static void BuildHomeownerShadow(Transform parent, Transform rat)
        {
            const float width = 7f, height = 12.5f; // the head stays in view at every camera zoom

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "HomeownerShadow";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(rat.position.x, height * 0.5f, 9.97f); // just in front of the back wall
            go.transform.localScale = new Vector3(width, height, 1f);

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = SilhouetteMaterial();
            renderer.enabled = false;

            go.AddComponent<HomeownerShadow>().rat = rat;
        }

        static Material SilhouetteMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SilhouetteMaterialPath);
            if (mat != null) return mat;

            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetTexture("_BaseMap", SilhouetteTexture());
            mat.SetColor("_BaseColor", new Color(0.01f, 0.01f, 0.02f, 0.7f));
            AssetDatabase.CreateAsset(mat, SilhouetteMaterialPath);
            return mat;
        }

        /// <summary>Placeholder person shape (head, neck, shoulders, body, legs) until the team's silhouette exists.</summary>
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
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d / 0.35f)); // soft edge
            });
        }

        static float Box(Vector2 p, Vector2 center, Vector2 half, float round)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - half + Vector2.one * round;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
        }

        // ---- UI -------------------------------------------------------------------------------------------

        static void BuildUI(Transform rat)
        {
            var canvasObject = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasObject.transform;

            var ui = canvasObject.AddComponent<GameUI>();

            // HUD: cheese top left, timer top right, eye bottom middle (CONTROLS_AND_UI.md sketch).
            var hud = Stretch(new GameObject("HUD", typeof(RectTransform)), root);
            ui.hud = hud.gameObject;
            Backing("CheeseBacking", hud, new Vector2(0, 1), new Vector2(28, -24), new Vector2(290, 78));
            Backing("TimerBacking", hud, new Vector2(1, 1), new Vector2(-28, -24), new Vector2(170, 78));
            ui.cheese = Text("Cheese", hud, "Cheese 0/5", 44, TextAlignmentOptions.TopLeft,
                new Vector2(0, 1), new Vector2(48, -36), new Vector2(500, 60));
            ui.timer = Text("Timer", hud, "7:00", 52, TextAlignmentOptions.TopRight,
                new Vector2(1, 1), new Vector2(-48, -32), new Vector2(300, 70));
            BuildEye(hud, rat);

            // Lose circle: above the HUD, below the menus.
            var circle = Stretch(new GameObject("LoseCircle", typeof(Image), typeof(LoseCircle)), root);
            var circleImage = circle.GetComponent<Image>();
            circleImage.color = Color.black;
            circleImage.material = WipeMaterial();
            circleImage.raycastTarget = false;
            ui.loseCircle = circle.GetComponent<LoseCircle>();
            ui.loseCircle.rat = rat;

            ui.gameOverScreen = EndScreen(root, "GameOver", "Game Over", new Color(0, 0, 0, 1), "Retry", out ui.retryButton);
            ui.winScreen = EndScreen(root, "Win", "You Win", new Color(0.02f, 0.02f, 0.04f, 0.8f), "Play Again", out ui.playAgainButton);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        /// <summary>Keeps the HUD text readable when the kitchen lights are on.</summary>
        static void Backing(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = Place(new GameObject(name, typeof(RectTransform), typeof(Image)), parent, anchor, position, size).GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.4f);
            image.raycastTarget = false;
        }

        static void BuildEye(RectTransform hud, Transform rat)
        {
            var eye = Place(new GameObject("Eye", typeof(RectTransform), typeof(EyeView)), hud,
                new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(150, 80));
            var view = eye.GetComponent<EyeView>();
            view.rat = rat.GetComponent<RatExposure>();

            var visuals = Stretch(new GameObject("Visuals", typeof(RectTransform)), eye);
            view.visuals = visuals.gameObject;

            Sprite circle = CircleSprite();
            var lids = Stretch(new GameObject("Lids", typeof(RectTransform), typeof(Image)), visuals);
            lids.GetComponent<Image>().sprite = circle;
            lids.GetComponent<Image>().color = new Color(0.93f, 0.92f, 0.86f);
            view.lids = lids;

            var fill = Stretch(new GameObject("Fill", typeof(RectTransform), typeof(Image)), lids).GetComponent<Image>();
            fill.sprite = circle;
            fill.color = new Color(0.85f, 0.18f, 0.12f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            fill.fillAmount = 0f;
            view.fill = fill;

            var pupil = Place(new GameObject("Pupil", typeof(RectTransform), typeof(Image)), visuals,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            pupil.GetComponent<Image>().sprite = circle;
            pupil.GetComponent<Image>().color = new Color(0.06f, 0.05f, 0.05f);
            view.pupil = pupil.gameObject;

            foreach (var image in eye.GetComponentsInChildren<Image>()) image.raycastTarget = false;
            visuals.gameObject.SetActive(false);
        }

        static GameObject EndScreen(Transform root, string name, string title, Color background, string buttonText, out Button button)
        {
            var screen = Stretch(new GameObject(name, typeof(RectTransform), typeof(Image)), root);
            screen.GetComponent<Image>().color = background;

            Text("Title", screen, title, 110, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1200, 160));

            var rect = Place(new GameObject("Button_" + buttonText.Replace(" ", ""), typeof(RectTransform), typeof(Image), typeof(Button)),
                screen, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(380, 96));
            button = rect.GetComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = new Color(0.85f, 0.72f, 0.45f);
            colors.highlightedColor = colors.selectedColor = new Color(1f, 0.87f, 0.58f);
            colors.pressedColor = new Color(0.7f, 0.58f, 0.34f);
            button.colors = colors;

            var label = Text("Label", rect, buttonText, 46, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 96));
            label.color = new Color(0.1f, 0.07f, 0.04f);

            screen.gameObject.SetActive(false);
            return screen.gameObject;
        }

        static TMP_Text Text(string name, Transform parent, string text, float size, TextAlignmentOptions align,
            Vector2 anchor, Vector2 position, Vector2 box)
        {
            var rect = Place(new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)), parent, anchor, position, box);
            var tmp = rect.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = new Color(1f, 0.96f, 0.88f);
            tmp.raycastTarget = false;
            return tmp;
        }

        static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        static RectTransform Stretch(GameObject go, Transform parent)
        {
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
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
