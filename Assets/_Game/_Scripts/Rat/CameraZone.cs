using System.Collections.Generic;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A hand-placed area where the camera takes a different angle, for spots the normal view shows badly (the rat hole
    /// in the side wall, seen edge-on from the normal view). While the rat is inside the box the camera swings around the
    /// rat by <see cref="turn"/>, rises and pulls back as set, and may look past the usual wall limits. The controls turn
    /// with the camera (W is always away from it). <see cref="RatCameraRig"/> blends in and out; avoiding obstacles still works on top of the zone's angle.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CameraZone : MonoBehaviour
    {
        public static readonly List<CameraZone> All = new();

        [Tooltip("Degrees the camera swings around the rat. Negative swings it to the left of the normal view")]
        [Range(-90f, 90f)] public float turn = -45f;
        [Tooltip("Camera height multiplier")]
        [Min(0.1f)] public float rise = 2f;
        [Tooltip("Camera distance multiplier")]
        [Min(0.3f)] public float distance = 1.2f;
        [Tooltip("The camera may look past the usual limits at the kitchen's ends (needed near a side wall)")]
        public bool ignoreWallLimits = true;
        [Tooltip("When zones overlap, the highest wins")]
        public int priority;

        BoxCollider _box;

        void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool Contains(Vector3 p)
        {
            if (_box == null) _box = GetComponent<BoxCollider>();
            Vector3 local = transform.InverseTransformPoint(p) - _box.center;
            Vector3 half = _box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        /// <summary>The zone the point is in (highest priority), or null.</summary>
        public static CameraZone At(Vector3 p)
        {
            CameraZone best = null;
            foreach (var z in All)
                if (z.isActiveAndEnabled && z.Contains(p) && (best == null || z.priority > best.priority)) best = z;
            return best;
        }

        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.6f, 0.4f, 1f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
