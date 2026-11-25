using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// One of the 5 cheese pieces. A silent light object that is delivered at the terrier.
    /// If it leaves the playable area it returns to its start position (A-8).
    /// </summary>
    public class Cheese : Carryable
    {
        [Tooltip("Below this height the cheese is considered lost")]
        public float killY = -10f;

        public override bool IsSilent => true;
        public bool Delivered { get; private set; }

        Vector3 _startPosition;
        Quaternion _startRotation;

        protected override void Awake()
        {
            base.Awake();
            _startPosition = transform.position;
            _startRotation = transform.rotation;
        }

        void Update()
        {
            if (!IsHeld && !Delivered && transform.position.y < killY) ResetToStart();
        }

        public void ResetToStart()
        {
            transform.SetPositionAndRotation(_startPosition, _startRotation);
            if (!Body.isKinematic)
            {
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
        }

        public void Deliver()
        {
            Delivered = true;
            gameObject.SetActive(false);
        }
    }
}
