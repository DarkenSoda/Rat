using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A heavy object. Bumping it does nothing. Hold grip to grab it, then push or pull along the axis the rat faces.
    /// Landing hard after a fall is noise (see <see cref="NoiseMaker"/>).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HeavyObject : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public bool IsGripped { get; set; }

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.constraints = RigidbodyConstraints.FreezeRotation;
        }
    }
}
