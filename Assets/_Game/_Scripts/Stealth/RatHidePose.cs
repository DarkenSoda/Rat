using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Hiding pose: taken automatically when the rat stands still in shadow during a visit, broken by moving (A-4).
    /// It is only a pose and never blocks input. <see cref="RatAnimation"/> plays the crouch clip; without the rat
    /// Animator the body is squashed instead.
    /// </summary>
    [RequireComponent(typeof(RatController), typeof(RatInput), typeof(RatExposure))]
    public class RatHidePose : MonoBehaviour
    {
        [Tooltip("The skeleton root that is squashed. Found by name (Skeleton) when empty")]
        public Transform body;
        [Range(0.3f, 1f)] public float squash = 0.6f;
        public float poseSpeed = 4.5f;
        public float stillSpeed = 0.1f;

        public bool Hiding { get; private set; }

        RatController _rat;
        RatInput _input;
        RatExposure _exposure;
        RatAnimation _animation;
        Vector3 _bodyScale;
        float _blend;

        void Awake()
        {
            _rat = GetComponent<RatController>();
            _input = GetComponent<RatInput>();
            _exposure = GetComponent<RatExposure>();
            _animation = GetComponent<RatAnimation>();
            if (body == null) body = transform.Find("Skeleton");
            if (body != null) _bodyScale = body.localScale;
        }

        void LateUpdate()
        {
            Hiding = Homeowner.Instance != null && Homeowner.Instance.Visiting
                     && _exposure.Hidden && _rat.Grounded && !_rat.ExternalControl && !_rat.GrippingHeavy
                     && _input.Move.sqrMagnitude < 0.01f
                     && _rat.HorizontalVelocity.magnitude < stillSpeed * _rat.Size;

            if (body == null || (_animation != null && _animation.Ready)) return;
            _blend = Mathf.MoveTowards(_blend, Hiding ? 1f : 0f, poseSpeed * Time.deltaTime);
            body.localScale = Vector3.Scale(_bodyScale, new Vector3(1f, Mathf.Lerp(1f, squash, _blend), 1f));
        }
    }
}
