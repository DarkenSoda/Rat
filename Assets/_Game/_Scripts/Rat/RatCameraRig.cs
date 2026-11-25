using Unity.Cinemachine;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Sits on the camera follow target. Cinemachine does the damped following; this script
    ///  - places the target at the rat (clamped so the kitchen edges stay in frame),
    ///  - eases the camera in when the rat goes deeper (W) and out when it comes closer (S).
    /// The player never controls the camera.
    /// </summary>
    public class RatCameraRig : MonoBehaviour
    {
        public Transform rat;
        public CinemachineFollow follow;

        [Header("Target")]
        public float targetHeight = 1.5f;
        public float minX = -20f;
        public float maxX = 28f;
        public float minY = 5f;

        [Header("Depth zoom (camera distance from the target)")]
        public float depthNear = 0f;
        public float depthFar = 9f;
        [Tooltip("Camera offset Z when the rat is at the front (closer): more kitchen visible")]
        public float distanceFront = -22f;
        [Tooltip("Camera offset Z when the rat is deepest: eases in")]
        public float distanceBack = -18f;
        public float zoomSmoothTime = 0.8f;

        float _distance;
        float _distanceVelocity;

        void Start()
        {
            _distance = distanceFront;
            if (rat != null) Snap();
        }

        void LateUpdate()
        {
            if (rat == null) return;

            Vector3 p = rat.position;
            transform.position = new Vector3(Mathf.Clamp(p.x, minX, maxX), Mathf.Max(minY, p.y + targetHeight), p.z);

            if (follow == null) return;
            float t = Mathf.InverseLerp(depthNear, depthFar, p.z);
            float wanted = Mathf.Lerp(distanceFront, distanceBack, t);
            _distance = Mathf.SmoothDamp(_distance, wanted, ref _distanceVelocity, zoomSmoothTime);

            Vector3 offset = follow.FollowOffset;
            offset.z = _distance;
            follow.FollowOffset = offset;
        }

        void Snap()
        {
            Vector3 p = rat.position;
            transform.position = new Vector3(Mathf.Clamp(p.x, minX, maxX), Mathf.Max(minY, p.y + targetHeight), p.z);
        }
    }
}
