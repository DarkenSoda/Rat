using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Base for designer-marked climb areas. The zone is a trigger box on the empty side of a face, turned to face it.
    /// transform.forward points INTO the face (the direction the rat looks while climbing); the box's local x runs along
    /// the face, y up it and z into it. The face may look any way around the vertical (a chair leg at an angle, one side
    /// of a round table's rim); it must stand upright. Only marked zones can be climbed.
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

        /// <summary>Level direction into the face.</summary>
        public Vector3 Forward
        {
            get
            {
                Vector3 f = transform.forward;
                f.y = 0f;
                return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            }
        }

        /// <summary>Level direction along the face, to the right when looking into it.</summary>
        public Vector3 Right => Vector3.Cross(Vector3.up, Forward);

        /// <summary>
        /// True when the face looks roughly along the camera's view (toward or away from it), so A/D move sideways along it.
        /// Faces seen side-on are climbed up and down only. [O-3]
        /// </summary>
        public bool FacesView => Mathf.Abs(Vector3.Dot(Forward, RatView.Forward)) > 0.7f;

        /// <summary>Centre of the zone box in world space.</summary>
        public Vector3 Center => transform.TransformPoint(Zone.center);

        /// <summary>Size of the zone box in world units: x along the face, y up, z into the face.</summary>
        public Vector3 Size
        {
            get
            {
                Vector3 s = transform.lossyScale;
                return new Vector3(Mathf.Abs(Zone.size.x * s.x), Mathf.Abs(Zone.size.y * s.y), Mathf.Abs(Zone.size.z * s.z));
            }
        }

        /// <summary>Axis-aligned bounds (for broad checks and gizmos only).</summary>
        public Bounds WorldBounds => Zone.bounds;

        /// <summary>The face's position along <see cref="Forward"/> (a point p is on the face when Dot(p, Forward) equals it).</summary>
        public float FacePlaneCoordinate => Vector3.Dot(Center, Forward) + Size.z * 0.5f;

        /// <summary>Half-width of the zone along the face.</summary>
        public float HalfWidth => Size.x * 0.5f;

        /// <summary>The zone's middle along <see cref="Right"/>.</summary>
        public float CenterAlongFace => Vector3.Dot(Center, Right);

        public float TopY => Center.y + Size.y * 0.5f;
        public float BottomY => Center.y - Size.y * 0.5f;

        /// <summary>Position along the face (along <see cref="Right"/>) of a world point.</summary>
        public float Lateral(Vector3 p) => Vector3.Dot(p, Right);

        /// <summary>Signed distance from a point to the face, positive on the open side.</summary>
        public float Gap(Vector3 p) => FacePlaneCoordinate - Vector3.Dot(p, Forward);

        /// <summary>The world point at this position along the face, this height, this far out from the face.</summary>
        public Vector3 PointAt(float lateral, float y, float outFromFace)
        {
            Vector3 p = Right * lateral + Forward * (FacePlaneCoordinate - outFromFace);
            p.y = y;
            return p;
        }

        protected virtual Color GizmoColor => Color.cyan;

        void OnDrawGizmos()
        {
            if (Zone == null) return;
            Gizmos.color = GizmoColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Zone.center, Zone.size);
            Gizmos.matrix = Matrix4x4.identity;
            Vector3 face = PointAt(CenterAlongFace, Center.y, 0f);
            Gizmos.DrawLine(face - Forward * Size.z, face + Forward * Size.z);
        }
    }
}
