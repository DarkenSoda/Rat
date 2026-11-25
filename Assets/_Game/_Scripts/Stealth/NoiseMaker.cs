using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Goes on every physics object that can make noise: loose props, stepping blocks and heavy objects. Never on cheese.
    /// Reports how hard it hits things; <see cref="NoiseSystem"/> decides whether that is loud.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class NoiseMaker : MonoBehaviour
    {
        // Overlapping objects are pushed apart by physics. Keep that gentle so it never counts as an impact.
        const float MaxDepenetrationSpeed = 2f;

        void Awake()
        {
            GetComponent<Rigidbody>().maxDepenetrationVelocity = MaxDepenetrationSpeed;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (NoiseSystem.Instance == null) return;

            Collider other = collision.collider;
            if (other.GetComponentInParent<RatController>() != null) return; // the rat is never noise (A-7)
            var carryable = other.GetComponentInParent<Carryable>();
            if (carryable != null && carryable.IsSilent) return; // cheese is always silent

            // Only the speed into the surface counts: sliding along a counter is not an impact.
            float speed = 0f;
            for (int i = 0; i < collision.contactCount; i++)
            {
                float into = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(i).normal));
                if (into > speed) speed = into;
            }

            NoiseSystem.Instance.Report(this, speed);
        }
    }
}
