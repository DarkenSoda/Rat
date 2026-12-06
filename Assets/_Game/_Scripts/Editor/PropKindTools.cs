using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Sets what a placed prop is, from the Hierarchy selection, without rebuilding the level:
    ///  - Heavy: grabbed and pushed / pulled (<see cref="HeavyObject"/>), like the big pots and pans.
    ///  - Carryable: picked up and carried (<see cref="Carryable"/>), like cups and small lids.
    /// Select the prop (its physics parent or the art inside it) and use Rat/Props. Art that has no physics yet (a lid
    /// placed after the level was built) gets it the way <see cref="GameplaySceneBuilder"/> gives it to every prop:
    /// an upright parent at its centre with a collider baked from the mesh, a Rigidbody and a <see cref="NoiseMaker"/>.
    /// </summary>
    public static class PropKindTools
    {
        /// <summary>Same as the builder: more than RatController.pushMaxMass, so bumping never moves it.</summary>
        const float HeavyMass = 8f;

        [MenuItem("Rat/Props/Make Selected Heavy (push and pull)")]
        static void MakeHeavy() => Apply(heavy: true);

        [MenuItem("Rat/Props/Make Selected Carryable (pick up)")]
        static void MakeCarryable() => Apply(heavy: false);

        [MenuItem("Rat/Props/Make Selected Heavy (push and pull)", true)]
        [MenuItem("Rat/Props/Make Selected Carryable (pick up)", true)]
        static bool CanApply() => !Application.isPlaying && Selection.gameObjects.Length > 0;

        public static void Apply(bool heavy)
        {
            foreach (var selected in Selection.gameObjects)
            {
                var body = Body(selected);
                if (body == null) { Debug.LogWarning($"{selected.name}: no mesh to make a prop from", selected); continue; }

                var go = body.gameObject;
                // Art moved after the level was built leaves its collider behind: the rat could not reach what it sees.
                if (PropColliderFix.Fix(body)) Debug.Log($"{go.name}: collider moved back onto its art", go);
                Undo.RegisterFullObjectHierarchyUndo(go, heavy ? "Make prop heavy" : "Make prop carryable");
                if (heavy)
                {
                    Remove<Carryable>(go);
                    if (go.GetComponent<HeavyObject>() == null) Undo.AddComponent<HeavyObject>(go);
                    body.mass = HeavyMass;
                    body.isKinematic = false; // heavy objects rest on their surface and are moved by physics
                }
                else
                {
                    Remove<HeavyObject>(go);
                    if (go.GetComponent<Carryable>() == null) Undo.AddComponent<Carryable>(go);
                    Vector3 size = GameplaySceneBuilder.RendererBounds(go).size;
                    body.mass = Mathf.Clamp(size.x * size.y * size.z * 600f, 0.05f, 0.4f);
                    body.isKinematic = true; // waits where the art put it (leaning, stacked) until picked up
                }
                body.constraints = RigidbodyConstraints.None;
                EditorUtility.SetDirty(go);
                EditorSceneManager.MarkSceneDirty(go.scene);
                Debug.Log($"{go.name}: now {(heavy ? "heavy (push and pull)" : "carryable")}, mass {body.mass:0.##}", go);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>The prop's physics parent, made the way the builder makes one if the art has none yet.</summary>
        static Rigidbody Body(GameObject selected)
        {
            var body = selected.GetComponentInParent<Rigidbody>();
            if (body != null) return body;
            if (selected.GetComponentInChildren<MeshFilter>() == null) return null;

            var go = GameplaySceneBuilder.Wrap(selected);
            Undo.RegisterCreatedObjectUndo(go, "Make prop");
            foreach (var mc in selected.GetComponentsInChildren<MeshCollider>()) mc.convex = true;
            GameplaySceneBuilder.BakePropCollider(go);
            body = go.AddComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete; // as the builder: impacts must register as noise
            var noise = go.AddComponent<NoiseMaker>();
            noise.material = NoiseMaker.GuessMaterial(selected.name);
            Selection.activeGameObject = go;
            return body;
        }

        static void Remove<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (c != null) Undo.DestroyObjectImmediate(c);
        }
    }
}
