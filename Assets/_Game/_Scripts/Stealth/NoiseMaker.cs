using UnityEngine;

namespace RatGame
{
    /// <summary>What a prop sounds like when it hits something (GAME_DESIGN section 15: glass, metal, ceramic, wood).</summary>
    public enum ImpactMaterial { Soft, Glass, Ceramic, Metal, Wood }

    /// <summary>
    /// Goes on every physics object that can make noise: loose props, stepping blocks and heavy objects. Never on cheese.
    /// Reports how hard it hits things; <see cref="NoiseSystem"/> decides whether that is loud.
    /// </summary>
    // Clicking the prop in the Scene view selects this physics parent, not the art inside it: dragging the art alone
    // would leave the collider behind.
    [SelectionBase]
    [RequireComponent(typeof(Rigidbody))]
    public class NoiseMaker : MonoBehaviour
    {
        // Overlapping objects are pushed apart by physics. Keep that gentle so it never counts as an impact.
        const float MaxDepenetrationSpeed = 0.75f;

        [Tooltip("Which impact sounds this object makes. Sound only: noise is decided by speed alone")]
        public ImpactMaterial material = ImpactMaterial.Soft;

        /// <summary>Best guess from the object's name, used by the scene builder (Prop_Jar = glass, Prop_Fork = metal...).</summary>
        public static ImpactMaterial GuessMaterial(string objectName)
        {
            string n = objectName.ToLowerInvariant();
            if (n.Contains("jar") || n.Contains("glass") || n.Contains("bottle")) return ImpactMaterial.Glass;
            if (n.Contains("plate") || n.Contains("cup") || n.Contains("mug") || n.Contains("bowl")) return ImpactMaterial.Ceramic;
            if (n.Contains("fork") || n.Contains("spoon") || n.Contains("knife") || n.Contains("pot") || n.Contains("can") || n.Contains("pan"))
                return ImpactMaterial.Metal;
            if (n.Contains("crate") || n.Contains("block") || n.Contains("box") || n.Contains("wood")) return ImpactMaterial.Wood;
            return ImpactMaterial.Soft;
        }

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
