using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Moving props carry their physics on a parent made by <see cref="GameplaySceneBuilder"/>, with a collider baked from
    /// where the art child was at build time. Moving the art child afterwards leaves the collider behind, so the rat walks
    /// through what it sees and bumps into nothing. This finds those props, re-centres the parent on the art and bakes the
    /// collider again from where the art is now.
    /// </summary>
    public static class PropColliderFix
    {
        const string ColliderMeshFolder = "Assets/_Game/Art/Generated/PropColliders";

        /// <summary>A collider whose centre is further than this from what is drawn is out of place.</summary>
        const float Tolerance = 0.01f;

        [MenuItem("Rat/Props/Fix Misplaced Prop Colliders")]
        public static void FixMenu()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Fix Misplaced Prop Colliders", "Stop Play mode first.", "OK");
                return;
            }
            var fixedNames = FixAll();
            Debug.Log(fixedNames.Count == 0
                ? "Prop colliders: all match their art"
                : $"Prop colliders re-baked ({fixedNames.Count}): {string.Join(", ", fixedNames)}");
        }

        /// <summary>Re-bakes every out-of-place prop collider in the open scenes. Returns the props it fixed.</summary>
        public static List<string> FixAll()
        {
            var fixedNames = new List<string>();
            foreach (var body in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!IsMisplaced(body, out Bounds art)) continue;
                Undo.RegisterFullObjectHierarchyUndo(body.gameObject, "Fix prop collider");
                Recentre(body.transform, art.center);
                string oldMesh = OldColliderMesh(body);
                var baked = GameplaySceneBuilder.BakePropCollider(body.gameObject);
                // The new mesh takes the old one's file name, so the asset keeps its name and only its contents change.
                if (DeleteIfUnused(oldMesh) && baked != null)
                    AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(baked.sharedMesh), System.IO.Path.GetFileNameWithoutExtension(oldMesh));
                EditorSceneManager.MarkSceneDirty(body.gameObject.scene);
                fixedNames.Add(body.name);
            }
            AssetDatabase.SaveAssets();
            return fixedNames;
        }

        static bool IsMisplaced(Rigidbody body, out Bounds art)
        {
            art = default;
            var col = body.GetComponent<MeshCollider>();
            var renderers = body.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.gameObject != body.gameObject).ToArray();
            if (col == null || col.sharedMesh == null || renderers.Length == 0) return false;
            art = renderers[0].bounds;
            foreach (var r in renderers) art.Encapsulate(r.bounds);
            // The baked mesh's bounds, placed where the body is now (bounds from the cooked shape need physics to run).
            Bounds shape = TransformBounds(body.transform, col.sharedMesh.bounds);
            return (shape.center - art.center).magnitude > Tolerance;
        }

        /// <summary>Puts the physics parent at the art's centre without moving the art.</summary>
        static void Recentre(Transform body, Vector3 centre)
        {
            var children = body.Cast<Transform>().ToList();
            var world = children.Select(c => (c.position, c.rotation)).ToList();
            body.position = centre;
            for (int i = 0; i < children.Count; i++) children[i].SetPositionAndRotation(world[i].position, world[i].rotation);
        }

        static string OldColliderMesh(Rigidbody body)
        {
            var col = body.GetComponent<MeshCollider>();
            string path = col != null && col.sharedMesh != null ? AssetDatabase.GetAssetPath(col.sharedMesh) : null;
            return path != null && path.StartsWith(ColliderMeshFolder) ? path : null;
        }

        /// <summary>Removes a generated collider mesh nothing in the open scenes uses any more.</summary>
        static bool DeleteIfUnused(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool used = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Any(c => c.sharedMesh == mesh);
            return !used && AssetDatabase.DeleteAsset(path);
        }

        static Bounds TransformBounds(Transform t, Bounds local)
        {
            var b = new Bounds(t.TransformPoint(local.center), Vector3.zero);
            Vector3 e = local.extents;
            for (int i = 0; i < 8; i++)
                b.Encapsulate(t.TransformPoint(local.center + Vector3.Scale(e,
                    new Vector3((i & 1) * 2 - 1, ((i >> 1) & 1) * 2 - 1, ((i >> 2) & 1) * 2 - 1))));
            return b;
        }
    }
}
