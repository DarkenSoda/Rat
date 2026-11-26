using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A light object: the rat picks it up with grip, carries it (one at a time), and puts it down by releasing grip.
    /// Used for cheese, clutter to clear, and stepping blocks.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Carryable : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public bool IsHeld { get; private set; }

        /// <summary>Distance from the object's pivot down to its lowest point while carried upright.</summary>
        public float BottomOffset { get; private set; }

        /// <summary>The object's shape in its own space (scale included): centre offset and half size.</summary>
        public Vector3 LocalCenter { get; private set; }
        public Vector3 HalfSize { get; private set; } = Vector3.one * 0.25f;

        /// <summary>Cheese never makes noise. Other props decide by impact speed (see <see cref="NoiseMaker"/>).</summary>
        public virtual bool IsSilent => false;

        Collider[] _colliders;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();

            var filter = GetComponentInChildren<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                Bounds b = filter.sharedMesh.bounds;
                Vector3 s = filter.transform.lossyScale;
                LocalCenter = Vector3.Scale(b.center, s);
                HalfSize = Vector3.Scale(b.extents, s);
            }
        }

        public void BeginCarry(float yaw)
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();

            Bounds b = default;
            bool any = false;
            foreach (var c in _colliders)
            {
                if (c.isTrigger) continue;
                if (!any) { b = c.bounds; any = true; }
                else b.Encapsulate(c.bounds);
            }
            BottomOffset = any ? transform.position.y - b.min.y : 0.25f;

            IsHeld = true;
            Body.isKinematic = true;
            SetCollidersEnabled(false);
        }

        public void EndCarry()
        {
            IsHeld = false;
            SetCollidersEnabled(true);
            Body.isKinematic = false;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }

        void SetCollidersEnabled(bool enabled)
        {
            foreach (var c in _colliders) c.enabled = enabled;
        }
    }
}
