using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The rat's size, in world units, for scaling every distance and speed it uses.
    /// Rat settings are tuned for a rat 1 unit tall (the greybox, RatMechanics). A rat scaled down to fit a real-size
    /// kitchen multiplies them by its height, so it moves, jumps, reaches and climbs exactly the same relative to its body.
    /// Times are never scaled. Values placed in the level (climb zones, lips, pull-up depths) are world values already.
    /// </summary>
    public static class RatSize
    {
        /// <summary>The rat rig is the 1.8-unit-tall Starter Assets armature; at this scale the rat is 1 unit tall.</summary>
        public const float ReferenceScale = 1f / 1.8f;

        /// <summary>Rat height in world units: 1 in RatMechanics, about 0.15 in the real-size kitchen.</summary>
        public static float Of(Transform rat) => rat == null ? 1f : rat.lossyScale.y / ReferenceScale;
    }

    /// <summary>
    /// Which way the camera looks, for the controls: D is <see cref="Right"/>, W is <see cref="Forward"/> (away from the
    /// camera), both level and following the camera's actual facing as it turns (in a <see cref="CameraZone"/>, or swinging
    /// around an obstacle). <see cref="RatCameraRig"/> updates it every frame.
    /// The base direction is the camera's normal facing, snapped to a world axis (the kitchen's walls are axis-aligned);
    /// the rig places the camera from it, so the camera's own turning never feeds back into where it is placed.
    /// Looking along +Z until set.
    /// </summary>
    public static class RatView
    {
        public static Vector3 Forward { get; private set; } = Vector3.forward;
        public static Vector3 Right { get; private set; } = Vector3.right;

        public static Vector3 BaseForward { get; private set; } = Vector3.forward;
        public static Vector3 BaseRight { get; private set; } = Vector3.right;

        /// <summary>Sets the base direction from the camera's normal facing, snapped to the nearest world axis.</summary>
        public static void SetFrom(Transform camera)
        {
            if (camera == null) return;
            Vector3 f = camera.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 0.0001f) return;
            BaseForward = Mathf.Abs(f.x) > Mathf.Abs(f.z) ? new Vector3(Mathf.Sign(f.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(f.z));
            BaseRight = Vector3.Cross(Vector3.up, BaseForward);
            Forward = BaseForward;
            Right = BaseRight;
        }

        /// <summary>The controls follow this level look direction (the camera's current facing).</summary>
        public static void Follow(Vector3 lookDirection)
        {
            lookDirection.y = 0f;
            if (lookDirection.sqrMagnitude < 0.0001f) return;
            Forward = lookDirection.normalized;
            Right = Vector3.Cross(Vector3.up, Forward);
        }

        /// <summary>Input (x = right, y = away) as a world direction on the floor, relative to the camera.</summary>
        public static Vector3 ToWorld(Vector2 input) => Right * input.x + Forward * input.y;

        /// <summary>Lateral position along the base view (left to right).</summary>
        public static float Lateral(Vector3 p) => Vector3.Dot(p, BaseRight);

        /// <summary>Depth position along the base view (toward to away from the camera).</summary>
        public static float Depth(Vector3 p) => Vector3.Dot(p, BaseForward);
    }
}
