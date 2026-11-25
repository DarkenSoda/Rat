using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Hidden check and exposure. Rays go from the rat's body points toward the ceiling light; enough blocked points
    /// means hidden (A-3). Exposure is continuous time in the light while the kitchen lights are on (A-2): hiding
    /// resets it to zero, and reaching the limit loses the run. Inside the terrier always counts as hidden.
    /// </summary>
    public class RatExposure : MonoBehaviour
    {
        [Header("Body points: height above the feet (feet, chest, head)")]
        public float[] bodyPoints = { 0.1f, 0.5f, 0.9f };
        [Tooltip("Hidden when at least this many points are blocked")]
        public int blockedNeeded = 2;

        [Header("Exposure")]
        [Tooltip("Continuous seconds in the light before the rat is noticed")]
        public float exposureLimit = 2f;

        [Header("Rays")]
        public float rayLength = 80f;
        [Tooltip("What can shield the rat. Walls and the invisible barrier are on Ignore Raycast, so they never do")]
        public LayerMask shieldLayers = Physics.DefaultRaycastLayers;

        /// <summary>In a shadow of the ceiling light, or inside the terrier. Known all the time, matters only during a visit.</summary>
        public bool Hidden { get; private set; }
        public bool InTerrier { get; private set; }
        public int BlockedCount { get; private set; }
        public float Exposure { get; private set; }
        public float ExposureFraction => Mathf.Clamp01(Exposure / Mathf.Max(0.01f, exposureLimit));

        /// <summary>True while the kitchen lights are on, so hiding matters.</summary>
        public bool Counting { get; private set; }

        Terrier _terrier;
        readonly RaycastHit[] _hits = new RaycastHit[16];

        void Start() => _terrier = FindFirstObjectByType<Terrier>();

        void Update()
        {
            UpdateHidden();

            var run = GameRun.Instance;
            if (run != null && !run.IsPlaying) return; // the count freezes once the run has ended

            Counting = Homeowner.Instance != null && Homeowner.Instance.LightsOn;
            if (!Counting || Hidden)
            {
                Exposure = 0f;
                return;
            }

            Exposure += Time.deltaTime;
            if (Exposure >= exposureLimit && run != null) run.ReportCaught();
        }

        void UpdateHidden()
        {
            InTerrier = _terrier != null && _terrier.Contains(transform.position + Vector3.up * 0.5f);

            BlockedCount = 0;
            if (KitchenLight.Instance != null)
            {
                Vector3 toLight = KitchenLight.Instance.DirectionToLight;
                foreach (float height in bodyPoints)
                    if (IsBlocked(transform.position + Vector3.up * height, toLight)) BlockedCount++;
            }

            Hidden = InTerrier || BlockedCount >= blockedNeeded;
        }

        bool IsBlocked(Vector3 point, Vector3 toLight)
        {
            int count = Physics.RaycastNonAlloc(point, toLight, _hits, rayLength, shieldLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // The rat never shields itself. A carried object has its colliders off, so it does not either.
                if (_hits[i].collider.transform.IsChildOf(transform)) continue;
                return true;
            }
            return false;
        }

        void OnDrawGizmosSelected()
        {
            if (KitchenLight.Instance == null) return;
            foreach (float height in bodyPoints)
            {
                Vector3 p = transform.position + Vector3.up * height;
                Gizmos.color = IsBlocked(p, KitchenLight.Instance.DirectionToLight) ? Color.green : Color.red;
                Gizmos.DrawRay(p, KitchenLight.Instance.DirectionToLight * 10f);
            }
        }
    }
}
