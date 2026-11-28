#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Import rules for the designer's UI art (docs/UI_IMPLEMENTATION.md, "Import settings").
    /// Every PNG under the UI art folder becomes a single uncropped sprite at its native size (never upscaled, never shrunk).
    /// The sources stay uncompressed without mipmaps: they are only the input for the per-screen Sprite Atlases, which do
    /// the compression and mipmapping. Unity cannot BC7-compress a non-power-of-two texture that has mipmaps, and the art
    /// needs mipmaps because it is drawn 2 to 4 times larger than it shows at 1080p. Atlas pages are powers of two, so
    /// they get both. Builds ship the atlases, not the sources.
    /// Applied on first import only, so a hand-tuned texture keeps its settings. Menu: Rat / UI / Reapply UI Import Settings.
    /// Also builds the atlases (Rat / UI / Build Sprite Atlases) and the Rubik TMP font assets (Rat / UI / Build Rubik Font Assets).
    /// </summary>
    public class UIAssetImport : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/_Game/Art/UI/UI Assets/";
        public const string ScreensRoot = ArtRoot + "UI Assets/";
        public const string AtlasRoot = "Assets/_Game/Art/UI/Atlases/";
        public const string FontRoot = "Assets/_Game/Art/UI/Fonts/Rubik/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot) || !assetImporter.importSettingsMissing) return;
            Apply((TextureImporter)assetImporter);
        }

        static void Apply(TextureImporter importer)
        {
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.Max(width, height)), 32, 4096);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.ClearPlatformTextureSettings("Standalone");

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // UI draws rects; no outline mesh needed
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
        }

        // ---- atlases ------------------------------------------------------------------------------------------

        /// <summary>One atlas per screen folder, so a scene loads only the art it shows.</summary>
        static readonly (string atlas, string folder)[] Atlases =
        {
            ("UI_Title", "Title Screen"),
            ("UI_MainMenu", "Main Menu Screen"),
            ("UI_Settings", "Setting Screen"),
            ("UI_Tutorial", "Tutorial Screen"),
            ("UI_HUD", "Game Play Screen"),
            ("UI_Win", "Win Screen"),
            ("UI_GameOver", "Game Over Screen"),
        };

        /// <summary>
        /// Sprite Atlas V2 per screen: power-of-two pages up to 4096, BC7 (high quality), mipmaps with 8 px padding so the
        /// small mips do not bleed between sprites, trilinear filtering and a slight negative bias to stay crisp.
        /// </summary>
        [MenuItem("Rat/UI/Build Sprite Atlases")]
        public static void BuildAtlases()
        {
            if (!AssetDatabase.IsValidFolder(AtlasRoot.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/_Game/Art/UI", "Atlases");
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2; // the Editor shows what builds ship

            foreach (var (name, folder) in Atlases)
            {
                string path = AtlasRoot + name + ".spriteatlasv2";
                var folderAsset = AssetDatabase.LoadAssetAtPath<Object>(ScreensRoot + folder);
                if (folderAsset == null) { Debug.LogError($"[UIAssetImport] Missing folder {ScreensRoot}{folder}"); continue; }

                if (!File.Exists(path))
                {
                    var asset = new SpriteAtlasAsset();
                    asset.Add(new[] { folderAsset });
                    SpriteAtlasAsset.Save(asset, path);
                    AssetDatabase.ImportAsset(path);
                }

                var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
                importer.includeInBuild = true;
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    blockOffset = 1,
                    padding = 8,
                    enableRotation = false,
                    enableTightPacking = false,
                    enableAlphaDilation = true,
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false,
                    generateMipMaps = true,
                    sRGB = true,
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 1,
                };
                var platform = importer.GetPlatformSettings("DefaultTexturePlatform");
                platform.maxTextureSize = 4096;
                platform.format = TextureImporterFormat.Automatic;
                platform.textureCompression = TextureImporterCompression.CompressedHQ;
                platform.crunchedCompression = false;
                importer.SetPlatformSettings(platform);
                importer.SaveAndReimport();
            }
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            Debug.Log("[UIAssetImport] UI sprite atlases built and packed.");
        }

        [MenuItem("Rat/UI/Reapply UI Import Settings")]
        public static void ReapplyAll()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot.TrimEnd('/') });
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var guid in guids)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                    Apply(importer);
                    importer.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[UIAssetImport] Reapplied UI import settings to {guids.Length} textures.");
        }

        // ---- fonts ------------------------------------------------------------------------------------------

        /// <summary>Characters baked into the static Rubik atlases: ASCII, Latin-1 and common typographic marks.</summary>
        static string CharacterSet()
        {
            var chars = new System.Text.StringBuilder();
            for (int c = 32; c < 127; c++) chars.Append((char)c);
            for (int c = 160; c < 256; c++) chars.Append((char)c);
            chars.Append("‘’“”…–—•×");
            return chars.ToString();
        }

        [MenuItem("Rat/UI/Build Rubik Font Assets")]
        public static void BuildFonts()
        {
            string[] weights = { "Regular", "SemiBold", "Bold", "ExtraBold", "BoldItalic" };
            TMP_FontAsset regular = null, bold = null, boldItalic = null, semiBold = null, extraBold = null;
            foreach (var weight in weights)
            {
                var asset = BuildFont($"Rubik-{weight}");
                if (asset == null) continue;
                switch (weight)
                {
                    case "Regular": regular = asset; break;
                    case "SemiBold": semiBold = asset; break;
                    case "Bold": bold = asset; break;
                    case "ExtraBold": extraBold = asset; break;
                    case "BoldItalic": boldItalic = asset; break;
                }
            }

            // Rich text <b> and <i> pick the real Rubik faces instead of faking them.
            foreach (var asset in new[] { regular, semiBold, bold, extraBold })
            {
                if (asset == null) continue;
                var table = asset.fontWeightTable;
                table[6].regularTypeface = semiBold;
                table[7].regularTypeface = bold;
                table[7].italicTypeface = boldItalic;
                table[8].regularTypeface = extraBold;
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[UIAssetImport] Rubik font assets built.");
        }

        static TMP_FontAsset BuildFont(string name)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontRoot + name + ".ttf");
            if (font == null)
            {
                Debug.LogError($"[UIAssetImport] Missing {FontRoot}{name}.ttf");
                return null;
            }

            string path = FontRoot + name + " SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing; // keep GUIDs stable: delete the asset to rebuild it

            // 90 pt sampling with 9 px padding: crisp from small HUD text up to 4K headings.
            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, false);
            asset.name = name + " SDF";
            asset.TryAddCharacters(CharacterSet(), out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning($"[UIAssetImport] {name} lacks: {missing}");
            asset.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.CreateAsset(asset, path);
            asset.atlasTexture.name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>Makes Rubik the project's default TMP font, with LiberationSans as fallback for anything missing.</summary>
        [MenuItem("Rat/UI/Use Rubik As Default Font")]
        public static void SetDefaultFont()
        {
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            var rubik = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRoot + "Rubik-SemiBold SDF.asset");
            if (settings == null || rubik == null)
            {
                Debug.LogError("[UIAssetImport] TMP Settings or Rubik-SemiBold SDF not found.");
                return;
            }
            var so = new SerializedObject(settings);
            var oldDefault = so.FindProperty("m_defaultFontAsset").objectReferenceValue as TMP_FontAsset;
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = rubik;
            if (oldDefault != null && oldDefault != rubik)
            {
                var fallbacks = so.FindProperty("m_fallbackFontAssets");
                bool present = false;
                for (int i = 0; i < fallbacks.arraySize; i++)
                    present |= fallbacks.GetArrayElementAtIndex(i).objectReferenceValue == oldDefault;
                if (!present)
                {
                    fallbacks.InsertArrayElementAtIndex(fallbacks.arraySize);
                    fallbacks.GetArrayElementAtIndex(fallbacks.arraySize - 1).objectReferenceValue = oldDefault;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[UIAssetImport] Rubik SemiBold is now the default TMP font.");
        }

        /// <summary>The Final.png mockups are references, not game art: they live apart so nobody wires them up by mistake.</summary>
        [MenuItem("Rat/UI/Move Reference Mockups")]
        public static void MoveReferences()
        {
            const string target = ArtRoot + "_Reference";
            if (!AssetDatabase.IsValidFolder(target.TrimEnd('/')))
                AssetDatabase.CreateFolder(ArtRoot.TrimEnd('/'), "_Reference");
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/_Reference/")) continue;
                string file = Path.GetFileNameWithoutExtension(path);
                string screen = Path.GetFileName(Path.GetDirectoryName(path));
                bool isReference = file == "Final" || (screen == "Game Play Screen" && !file.StartsWith("Asset"))
                                   || (screen == "Tutorial Screen" && file == "Asset 21");
                if (!isReference) continue;
                string name = screen == "Game Play Screen" ? "Game Play Screen - HUD mockup" :
                              screen == "Tutorial Screen" ? "Tutorial Screen - Final" : screen + " - Final";
                string error = AssetDatabase.MoveAsset(path, $"{target}/{name}.png");
                if (!string.IsNullOrEmpty(error)) Debug.LogError($"[UIAssetImport] {path}: {error}");
            }
            AssetDatabase.Refresh();
        }
    }
}
#endif
