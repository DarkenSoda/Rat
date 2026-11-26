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

        [Header("Target (close camera, about 10 units from the rat)")]
        public float lookHeight = 0.9f;
        [Tooltip("Camera height above the look point")]
        public float cameraRise = 1.2f;
        [Tooltip("The look point stops this far from the kitchen ends, so a wall fills the edge of the frame")]
        public float lookMinX = -26.5f;
        public float lookMaxX = 34.5f;
        public float lookMinY = 1.2f;

        [Header("Depth zoom (camera distance from the target)")]
        public float depthNear = -0.8f;
        public float depthFar = 9f;
        [Tooltip("Camera distance when the rat is at the front (closer): more kitchen visible")]
        public float frontDistance = 10.5f;
        [Tooltip("Camera distance when the rat is deepest: eases in")]
        public float backDistance = 8.5f;
        public float zoomSmoothTime = 0.8f;

        float _distance;
        float _distanceVelocity;

        void Start()
        {
            _distance = frontDistance;
            if (rat != null) Snap();
        }

        void LateUpdate()
        {
            if (rat == null) return;

            Vector3 p = rat.position;
            transform.position = LookPoint(p);

            if (follow == null) return;
            float t = Mathf.InverseLerp(depthNear, depthFar, p.z);
            float wanted = Mathf.Lerp(frontDistance, backDistance, t);
            _distance = Mathf.SmoothDamp(_distance, wanted, ref _distanceVelocity, zoomSmoothTime);

            follow.FollowOffset = new Vector3(0f, cameraRise, -_distance);
        }

        void Snap()
        {
            transform.position = LookPoint(rat.position);
            if (follow == null) return;
            follow.FollowOffset = new Vector3(0f, cameraRise, -_distance);
            // Start at the close distance instead of gliding in from wherever the camera was placed in the scene.
            var cam = follow.GetComponent<CinemachineCamera>();
            if (cam != null) cam.PreviousStateIsValid = false;
        }

        Vector3 LookPoint(Vector3 p) =>
            new Vector3(Mathf.Clamp(p.x, lookMinX, lookMaxX), Mathf.Max(lookMinY, p.y + lookHeight), p.z);
    }
}
