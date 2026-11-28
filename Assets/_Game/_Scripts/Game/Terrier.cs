using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The rat's home. Walking in while carrying cheese delivers it automatically.
    /// Being inside always counts as hidden (see <see cref="RatExposure"/>).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Terrier : MonoBehaviour
    {
        RatGrip _rat;
        BoxCollider _zone;

        public bool Contains(Vector3 worldPoint) => _zone.bounds.Contains(worldPoint);

        void Awake()
        {
            _zone = GetComponent<BoxCollider>();
            _zone.isTrigger = true;
        }

        void Update()
        {
            if (_rat == null)
            {
                _rat = FindFirstObjectByType<RatGrip>();
                if (_rat == null) return;
            }

            if (!(_rat.Held is Cheese)) return;
            if (!Contains(_rat.transform.position + Vector3.up * (0.5f * RatSize.Of(_rat.transform)))) return;

            var cheese = (Cheese)_rat.TakeHeld();
            cheese.Deliver();
            if (GameRun.Instance != null) GameRun.Instance.RegisterDelivery();
        }

        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.8f);
            Gizmos.DrawWireCube(box.bounds.center, box.bounds.size);
        }
    }
}
