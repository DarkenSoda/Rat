#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Import rules for Assets/_Game/Audio (docs/AUDIO_ASSETS.md):
    /// music streams from disk (Vorbis, loaded in the background) so two tracks never sit in memory;
    /// sound effects decompress on load so they start instantly; the ambience loop stays compressed in memory.
    /// The files are already mono or stereo as needed and levelled, so nothing is resampled or forced to mono here.
    /// Applied on first import only. Menu: Rat / Audio / Reapply Audio Import Settings.
    /// </summary>
    public class AudioImport : AssetPostprocessor
    {
        public const string AudioRoot = "Assets/_Game/Audio/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot) || !assetImporter.importSettingsMissing) return;
            Apply((AudioImporter)assetImporter, assetPath);
        }

        static void Apply(AudioImporter importer, string path)
        {
            bool music = path.Contains("/Music/");
            bool ambience = path.Contains("/Ambience/");
            var settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = !music;
            if (music)
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.quality = 0.6f;
            }
            else if (ambience)
            {
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.quality = 0.6f;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.quality = 0.7f;
            }
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = music;
        }

        [MenuItem("Rat/Audio/Reapply Audio Import Settings")]
        public static void ReapplyAll()
        {
            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot.TrimEnd('/') });
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(path) is not AudioImporter importer) continue;
                    Apply(importer, path);
                    importer.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[AudioImport] Reapplied audio import settings to {guids.Length} clips.");
        }
    }
}
#endif
