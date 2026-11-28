using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A climbable face such as a drawer front or a chair leg. The rat climbs up and down with W/S.
    /// The top of the zone is the height of the platform above; W at the top pulls the rat up onto it.
    /// </summary>
    public class ClimbSurface : ClimbZone
    {
        [Tooltip("How far past the face the rat lands when it pulls up (the depth of the platform top)")]
        public float pullUpDepth = 1f;

        [Tooltip("A/D move sideways along the face. Only on faces that look along the camera's view. [O-3]")]
        public bool allowSideways = true;

        [Tooltip("W at the top climbs over onto the platform. Off for a face with nothing to stand on beyond it " +
                 "(the inner side of a chair leg, under the seat): the rat climbs to the top and comes back down")]
        public bool allowPullUp = true;

        protected override Color GizmoColor => new Color(0.2f, 0.9f, 1f, 1f);
    }
}
