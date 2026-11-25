using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Base for designer-marked climb areas. The zone is a trigger box on the empty side of a face.
    /// transform.forward points INTO the face (the direction the rat looks while climbing).
    /// Faces must be axis-aligned (forward = +X, -X, +Z or -Z).
    /// Only marked zones can be climbed.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public abstract class ClimbZone : MonoBehaviour
    {
        BoxCollider _zone;

        public BoxCollider Zone
        {
            get
            {
                if (_zone == null) _zone = GetComponent<BoxCollider>();
                return _zone;
            }
        }

        /// <summary>Axis-aligned direction into the face.</summary>
        public Vector3 Forward
        {
            get
            {
                Vector3 f = transform.forward;
                f.y = 0f;
                if (Mathf.Abs(f.x) > Mathf.Abs(f.z)) return new Vector3(Mathf.Sign(f.x), 0f, 0f);
                return new Vector3(0f, 0f, Mathf.Sign(f.z));
            }
        }

        /// <summary>True when the face looks along the depth axis (toward or away from the camera), so A/D move sideways along it. [O-3] covers side-facing faces.</summary>
        public bool FacesDepthAxis => Mathf.Abs(Forward.z) > 0.5f;

        public Bounds WorldBounds => Zone.bounds;

        /// <summary>World position of the face plane at the given X (for depth-axis faces) or Z (for side faces).</summary>
        public float FacePlaneCoordinate
        {
            get
            {
                Bounds b = WorldBounds;
                Vector3 f = Forward;
                return FacesDepthAxis ? b.center.z + f.z * b.extents.z : b.center.x + f.x * b.extents.x;
            }
        }

        /// <summary>Half-width of the zone along the sideways axis.</summary>
        public float HalfWidth => FacesDepthAxis ? WorldBounds.extents.x : WorldBounds.extents.z;

        public float CenterAlongFace => FacesDepthAxis ? WorldBounds.center.x : WorldBounds.center.z;

        protected virtual Color GizmoColor => Color.cyan;

        void OnDrawGizmos()
        {
            if (Zone == null) return;
            Gizmos.color = GizmoColor;
            Bounds b = WorldBounds;
            Gizmos.DrawWireCube(b.center, b.size);
            Vector3 face = b.center + Forward * (FacesDepthAxis ? b.extents.z : b.extents.x);
            Gizmos.DrawLine(face - Forward * 0.5f, face + Forward * 0.5f);
        }
    }
}
