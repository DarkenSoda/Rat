using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A light object: the rat picks it up with grip, carries it (one at a time), and puts it down by releasing grip.
    /// Used for cheese, clutter to clear, and stepping blocks.
    /// </summary>
    // Clicking the prop in the Scene view selects this physics parent, not the art inside it: dragging the art alone
    // would leave the collider behind.
    [SelectionBase]
    [RequireComponent(typeof(Rigidbody))]
    public class Carryable : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public bool IsHeld { get; private set; }

        /// <summary>Distance from the object's pivot down to its lowest point while carried upright.</summary>
        public float BottomOffset { get; private set; }

        /// <summary>
        /// The object's shape in its own frame (scale included): centre offset from the pivot and half size. Measured from
        /// its colliders when the scene starts, so a mesh on a child, or one far from its pivot, is still handled.
        /// </summary>
        public Vector3 LocalCenter { get; private set; }
        public Vector3 HalfSize { get; private set; } = Vector3.one * 0.25f;

        /// <summary>Cheese never makes noise. Other props decide by impact speed (see <see cref="NoiseMaker"/>).</summary>
        public virtual bool IsSilent => false;

        Collider[] _colliders;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
            // Small, thin things (a plate, a teacup) need a firmer solve, or a bump or a drop can push them into the counter.
            // (Swept collisions are not used: with the art's overlapping props they fling things across the room.)
            Body.solverIterations = Mathf.Max(Body.solverIterations, 12);
            Body.solverVelocityIterations = Mathf.Max(Body.solverVelocityIterations, 4);

            bool any = false;
            Bounds b = default;
            foreach (var c in _colliders)
            {
                if (c.isTrigger) continue;
                if (!any) { b = c.bounds; any = true; }
                else b.Encapsulate(c.bounds);
            }
            if (!any)
            {
                foreach (var r in GetComponentsInChildren<Renderer>())
                {
                    if (!any) { b = r.bounds; any = true; }
                    else b.Encapsulate(r.bounds);
                }
            }
            if (any)
            {
                // World bounds measured upright; turned into the object's own frame.
                Quaternion inverse = Quaternion.Inverse(transform.rotation);
                LocalCenter = inverse * (b.center - transform.position);
                Vector3 e = inverse * b.extents;
                HalfSize = new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z));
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

        /// <summary>Lets a carryable that was waiting where the art placed it (held still) move freely.</summary>
        public void MakeLoose()
        {
            if (!Body.isKinematic) return;
            Body.isKinematic = false;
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
