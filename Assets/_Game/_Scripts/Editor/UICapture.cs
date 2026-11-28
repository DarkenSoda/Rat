#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Renders the main camera plus every overlay canvas into a PNG at an exact resolution, independent of the Game
    /// view's size. Used to check UI layout and scaling at 720p, 1080p, 1440p, 4K, ultrawide and 4:3
    /// (docs/UI_IMPLEMENTATION.md, "Checking a screen"). Works in Edit and Play mode.
    /// Example (script eval): RatGame.EditorTools.UICapture.Capture("C:/tmp/menu_1440.png", 2560, 1440);
    /// </summary>
    public static class UICapture
    {
        /// <summary>
        /// Captures several frames while the game keeps running (Play mode), at the given seconds after the call.
        /// Files are named prefix_00.png, prefix_01.png... Used to check transitions frame by frame.
        /// </summary>
        public static string CaptureSequence(string folder, string prefix, int width, int height, params float[] times)
        {
            double start = UnityEditor.EditorApplication.timeSinceStartup;
            int next = 0;
            void Tick()
            {
                if (next >= times.Length || !Application.isPlaying)
                {
                    UnityEditor.EditorApplication.update -= Tick;
                    return;
                }
                if (UnityEditor.EditorApplication.timeSinceStartup - start < times[next]) return;
                Capture(Path.Combine(folder, $"{prefix}_{next:00}.png"), width, height);
                next++;
            }
            UnityEditor.EditorApplication.update += Tick;
            return $"scheduled {times.Length} captures";
        }

        /// <summary>Aspect ratio fitters and artboards only react to size changes on the next frame: update them now.</summary>
        static void RefreshLayout()
        {
            // CanvasScaler recomputes its scale in Update; re-enabling it applies the capture size now.
            foreach (var scaler in Object.FindObjectsByType<UnityEngine.UI.CanvasScaler>(FindObjectsSortMode.None))
            {
                if (!scaler.enabled) continue;
                scaler.enabled = false;
                scaler.enabled = true;
            }
            Canvas.ForceUpdateCanvases();
            foreach (var fitter in Object.FindObjectsByType<UnityEngine.UI.AspectRatioFitter>(FindObjectsSortMode.None))
            {
                if (!fitter.enabled) continue;
                fitter.enabled = false;
                fitter.enabled = true;
            }
            Canvas.ForceUpdateCanvases();
            foreach (var fit in Object.FindObjectsByType<ArtboardFit>(FindObjectsSortMode.None)) fit.Fit();
            Canvas.ForceUpdateCanvases();
        }

        public static string Capture(string path, int width, int height)
        {
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;

            // URP does not composite a second "don't clear" camera, so the canvases are drawn by the main camera itself
            // (Screen Space - Camera) in one render: world, then UI in sort order.
            var cam = Camera.main;
            GameObject temp = null;
            if (cam == null)
            {
                temp = new GameObject("UICaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
                cam = temp.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }
            int mask = cam.cullingMask;
            var target = cam.targetTexture;
            cam.cullingMask = mask | (1 << 5);
            cam.targetTexture = rt;

            var canvases = new List<(Canvas canvas, RenderMode mode, Camera cam, float plane)>();
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvases.Add((canvas, canvas.renderMode, canvas.worldCamera, canvas.planeDistance));
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + 0.05f;
            }
            RefreshLayout();
            cam.Render();

            foreach (var entry in canvases)
            {
                entry.canvas.renderMode = entry.mode;
                entry.canvas.worldCamera = entry.cam;
                entry.canvas.planeDistance = entry.plane;
            }
            cam.targetTexture = target;
            cam.cullingMask = mask;
            RefreshLayout();

            RenderTexture.active = rt;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());

            Object.DestroyImmediate(texture);
            if (temp != null) Object.DestroyImmediate(temp);
            RenderTexture.ReleaseTemporary(rt);
            return path;
        }
    }
}
#endif
