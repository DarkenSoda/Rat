using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A grabbable lip. The rat hangs below it, moves along it with A/D, and pulls up onto the platform with W.
    /// The zone is a trigger box just outside the lip; its inner face sits exactly on the lip.
    /// </summary>
    public class ClimbEdge : ClimbZone
    {
        [Tooltip("Height of the platform top this edge belongs to")]
        public float lipY = 1f;

        [Tooltip("How far past the lip the rat lands when it pulls up")]
        public float pullUpDepth = 0.6f;

        [Tooltip("A/D shuffle along the edge. Only meaningful on edges that look along the depth axis. [O-3]")]
        public bool allowShuffle = true;

        protected override Color GizmoColor => new Color(1f, 0.6f, 0.1f, 1f);
    }
}
