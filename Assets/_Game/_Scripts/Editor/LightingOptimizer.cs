#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Performance pass for the Gameplay scene that leaves the look as it is. Does not bake anything.
    ///  - Shadows off on the near-invisible fill "Night_Light/Point Light" (a point shadow is 6 renders).
    ///  - Shadowed spot and point lights request Low (256) shadows. The 2048 additional-light atlas could not hold
    ///    24 High (1024) shadow maps, so URP was already drawing them at 1/4 size (256). Low keeps that exact softness
    ///    and now fits without URP shrinking anything.
    ///  - Environment marked Occluder/Occludee Static for occlusion culling. Anything that moves (Rigidbody,
    ///    Animator, HeavyObject, Carryable, Cheese, the intro) is skipped.
    ///  - GPU Resident Drawer on in the PC URP asset, BatchRendererGroup variants kept, static batching off
    ///    (the drawer requires it off).
    ///  - Directional shadows: 20 m and 2 cascades (the kitchen is about 11 x 11 m), instead of 50 m and 4.
    /// Supports Undo for the scene; the scene is marked dirty but not saved.
    /// </summary>
    public static class LightingOptimizer
    {
        const string PipelineAssetPath = "Assets/_Game/Settings/PC_RPAsset.asset";
        const string NoShadowLight = "Night_Light/Point Light";

        // Big solid pieces: they hide what is behind them, and can be hidden.
        static readonly string[] OccluderRoots = { "Walls", "Floor", "celling", "Enveronment_test2", "Mouse's House" };
        static readonly string[] OccluderRootPrefixes = { "Fridge", "Stove_legs", "microwave" };
        // Smaller pieces: they can be hidden, but do not hide anything.
        static readonly string[] OccludeeRoots = { "Plants", "Climb_Planks" };
        static readonly string[] OccludeeRootPrefixes = { "fence13", "polySurface333" };

        static readonly HashSet<string> MoverScripts = new() { "HeavyObject", "Carryable", "Cheese", "CutsceneActorMotion" };

        [MenuItem("Rat/Optimize/Apply Lighting Step 1")]
        public static void Run()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Gameplay")
            {
                Debug.LogError("[LightingOptimizer] Open the Gameplay scene first.");
                return;
            }

            Undo.SetCurrentGroupName("Optimize Lighting (Step 1)");
            int group = Undo.GetCurrentGroup();
            var report = new StringBuilder("[LightingOptimizer] Step 1 applied:\n");

            // 1. Shadows off on the near-invisible fill point light.
            var fill = GameObject.Find(NoShadowLight);
            if (fill != null && fill.TryGetComponent(out Light fillLight))
            {
                Undo.RecordObject(fillLight, "Point light shadows off");
                fillLight.shadows = LightShadows.None;
                report.AppendLine($"  - Shadows off: {NoShadowLight} (intensity {fillLight.intensity})");
            }
            else report.AppendLine($"  - NOT FOUND: {NoShadowLight}");

            // 5. Low shadow tier on every shadowed spot and point light (the size URP was already drawing them at).
            int tiered = 0;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.gameObject.scene != scene || (light.type != LightType.Spot && light.type != LightType.Point) || light.shadows == LightShadows.None) continue;
                var data = light.GetComponent("UniversalAdditionalLightData");
                if (data == null) continue;
                var so = new SerializedObject(data);
                var tier = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
                if (tier == null) continue;
                tier.intValue = 0; // 0 Low, 1 Medium, 2 High
                if (so.ApplyModifiedProperties()) tiered++;
            }
            report.AppendLine($"  - Shadow resolution set to Low on {tiered} spot/point lights");

            // 3. Static flags for occlusion culling.
            int occluders = 0, occludees = 0, skipped = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                StaticEditorFlags add;
                if (Matches(root.name, OccluderRoots, OccluderRootPrefixes)) add = StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                else if (Matches(root.name, OccludeeRoots, OccludeeRootPrefixes)) add = StaticEditorFlags.OccludeeStatic;
                else continue;

                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    var go = t.gameObject;
                    if (MovesAtRuntime(t)) { skipped++; continue; }
                    var flags = GameObjectUtility.GetStaticEditorFlags(go);
                    if ((flags & add) == add) continue;
                    Undo.RecordObject(go, "Static flags");
                    GameObjectUtility.SetStaticEditorFlags(go, flags | add);
                    if ((add & StaticEditorFlags.OccluderStatic) != 0) occluders++; else occludees++;
                }
            }
            report.AppendLine($"  - Static: {occluders} objects Occluder+Occludee, {occludees} Occludee only, {skipped} moving objects skipped");

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);

            // 4 + 6. Pipeline asset: GPU Resident Drawer, directional shadow distance and cascades.
            var pipeline = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PipelineAssetPath);
            if (pipeline != null)
            {
                var so = new SerializedObject(pipeline);
                so.FindProperty("m_GPUResidentDrawerMode").intValue = 1; // Instanced Drawing
                so.FindProperty("m_ShadowDistance").floatValue = 20f;
                so.FindProperty("m_ShadowCascadeCount").intValue = 2;
                so.FindProperty("m_Cascade2Split").floatValue = 0.25f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
                AssetDatabase.SaveAssetIfDirty(pipeline);
                report.AppendLine("  - PC_RPAsset: GPU Resident Drawer = Instanced Drawing, shadow distance 20, 2 cascades (split 25%)");
            }
            else report.AppendLine($"  - NOT FOUND: {PipelineAssetPath}");

            var graphics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            var brg = graphics != null ? new SerializedObject(graphics) : null;
            var brgMode = brg?.FindProperty("m_BrgStripping");
            if (brgMode != null)
            {
                brgMode.intValue = (int)BatchRendererGroupStrippingMode.KeepAll;
                brg.ApplyModifiedPropertiesWithoutUndo();
                report.AppendLine($"  - Graphics: BatchRendererGroup Variants = {EditorGraphicsSettings.batchRendererGroupShaderStrippingMode}");
            }
            else report.AppendLine("  - NOT FOUND: GraphicsSettings m_BrgStripping (set BatchRendererGroup Variants to Keep All by hand)");

            foreach (var target in new[] { BuildTarget.StandaloneWindows64, EditorUserBuildSettings.activeBuildTarget }.Distinct())
                PlayerSettings.SetStaticBatchingForPlatform(target, false);
            report.AppendLine("  - Player: Static Batching off (required by the GPU Resident Drawer)");

            AssetDatabase.SaveAssets();
            report.AppendLine("Save the scene (Ctrl+S), then bake occlusion: Window > Rendering > Occlusion Culling > Bake.");
            Debug.Log(report.ToString());
        }

        /// <summary>
        /// Saves the Gameplay scene and bakes occlusion culling at rat scale. Unity's defaults (5 m occluder, 0.25 m hole)
        /// suit human-sized scenes: here only walls would occlude, and things seen through gaps under furniture could pop.
        /// </summary>
        [MenuItem("Rat/Optimize/Save and Bake Occlusion Culling")]
        public static void SaveAndBakeOcclusion()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Gameplay")
            {
                Debug.LogError("[LightingOptimizer] Open the Gameplay scene first.");
                return;
            }
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("[LightingOptimizer] Saving the scene failed; occlusion not baked.");
                return;
            }

            StaticOcclusionCulling.smallestOccluder = 0.5f; // a cabinet door, a fridge side
            StaticOcclusionCulling.smallestHole = 0.05f;    // the rat sees through gaps between chair legs and plates
            StaticOcclusionCulling.backfaceThreshold = 100f;

            var watch = System.Diagnostics.Stopwatch.StartNew();
            bool ok = StaticOcclusionCulling.Compute();
            // The bake attaches its data and settings to the scene, so save again to keep the link.
            if (ok) EditorSceneManager.SaveScene(scene);
            Debug.Log(ok
                ? $"[LightingOptimizer] Occlusion culling baked in {watch.Elapsed.TotalSeconds:0.0}s (occluder 0.5 m, hole 0.05 m); scene saved."
                : "[LightingOptimizer] Scene saved, but the occlusion bake failed or was cancelled.");
        }

        static bool Matches(string name, string[] exact, string[] prefixes) =>
            exact.Contains(name) || prefixes.Any(name.StartsWith);

        /// <summary>True when the object or a parent can move at runtime.</summary>
        static bool MovesAtRuntime(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                if (t.GetComponent<Rigidbody>() || t.GetComponent<Animator>() || t.GetComponent<Animation>() || t.GetComponent<Joint>())
                    return true;
                foreach (var mb in t.GetComponents<MonoBehaviour>())
                    if (mb != null && MoverScripts.Contains(mb.GetType().Name)) return true;
            }
            return false;
        }
    }
}
#endif
