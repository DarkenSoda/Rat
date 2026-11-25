using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Hold left mouse to grip, release to let go (no toggle).
    /// Priority when several things are in reach: light objects first, then marked edges and surfaces (empty hands only).
    /// Heavy objects: grab from the ground, then push (toward) or pull (away) along the facing axis, slower, no jump [A-5].
    /// </summary>
    [RequireComponent(typeof(RatController), typeof(RatInput), typeof(RatClimb))]
    public class RatGrip : MonoBehaviour
    {
        [Tooltip("Where a carried object floats, in front of the rat's chest. Created automatically when missing.")]
        public Transform holdAnchor;

        [Header("Reach (world units)")]
        public float reachDistance = 0.7f;
        public float reachRadius = 0.7f;
        public float reachHeight = 0.5f;
        [Range(-1f, 1f)] public float minFacingDot = 0.2f;

        [Header("Hold anchor, used when it has to be created")]
        public Vector3 anchorOffset = new Vector3(0f, 0.5f, 0.75f);

        public Carryable Held { get; private set; }
        public HeavyObject HeavyGripped { get; private set; }

        [Tooltip("The heavy object lets go if the gap to the rat grows past this")]
        public float heavyMaxGap = 2.6f;

        RatController _rat;
        RatInput _input;
        RatClimb _climb;
        readonly Collider[] _hits = new Collider[16];

        void Awake()
        {
            _rat = GetComponent<RatController>();
            _input = GetComponent<RatInput>();
            _climb = GetComponent<RatClimb>();

            if (holdAnchor == null)
            {
                var go = new GameObject("HoldAnchor");
                holdAnchor = go.transform;
                holdAnchor.SetParent(transform, false);
                // Offsets are in world units; undo the rat's scale so they stay the same size.
                Vector3 s = transform.lossyScale;
                holdAnchor.localPosition = new Vector3(anchorOffset.x / s.x, anchorOffset.y / s.y, anchorOffset.z / s.z);
            }
        }

        void Update()
        {
            if (!_input.GripHeld)
            {
                _climb.NeedsRelease = false;
                if (Held != null) PutDown();
                if (HeavyGripped != null) ReleaseHeavy();
                return;
            }

            if (HeavyGripped != null)
            {
                Vector3 gap = HeavyGripped.transform.position - transform.position;
                gap.y = 0f;
                if (!_rat.Grounded || gap.magnitude > heavyMaxGap) ReleaseHeavy();
                return;
            }

            if (_rat.ExternalControl || _climb.NeedsRelease || Held != null) return;

            if (!TryPickUp() && !TryGrabHeavy()) _climb.TryStart();
        }

        void FixedUpdate()
        {
            if (HeavyGripped == null) return;
            // The object follows the rat along the axis, so pushing and pulling keep the same gap.
            Vector3 v = _rat.HorizontalVelocity;
            var body = HeavyGripped.Body;
            body.linearVelocity = new Vector3(v.x, body.linearVelocity.y, v.z);
        }

        void LateUpdate()
        {
            if (Held == null) return;
            Held.transform.SetPositionAndRotation(holdAnchor.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }

        bool TryPickUp()
        {
            if (!_rat.Grounded) return false; // in the air grip only catches edges and surfaces

            Vector3 center = transform.position + transform.forward * reachDistance + Vector3.up * reachHeight;
            int count = Physics.OverlapSphereNonAlloc(center, reachRadius, _hits, ~0, QueryTriggerInteraction.Ignore);

            Carryable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var item = _hits[i].GetComponentInParent<Carryable>();
                if (item == null || item.IsHeld) continue;

                Vector3 to = item.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.05f && Vector3.Dot(to.normalized, transform.forward) < minFacingDot) continue;

                float d = to.sqrMagnitude;
                if (d < bestDist) { best = item; bestDist = d; }
            }

            if (best == null) return false;

            best.BeginCarry(transform.eulerAngles.y);
            Held = best;
            return true;
        }

        bool TryGrabHeavy()
        {
            if (!_rat.Grounded) return false;

            Vector3 center = transform.position + transform.forward * reachDistance + Vector3.up * reachHeight;
            int count = Physics.OverlapSphereNonAlloc(center, reachRadius, _hits, ~0, QueryTriggerInteraction.Ignore);

            HeavyObject best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var heavy = _hits[i].GetComponentInParent<HeavyObject>();
                if (heavy == null) continue;

                Vector3 to = heavy.transform.position - transform.position;
                to.y = 0f;
                if (Vector3.Dot(to.normalized, transform.forward) < minFacingDot) continue;
                if (to.sqrMagnitude < bestDist) { best = heavy; bestDist = to.sqrMagnitude; }
            }
            if (best == null) return false;

            // Lock to the nearest of the four axes the rat is facing.
            Vector3 f = transform.forward;
            Vector3 axis = Mathf.Abs(f.x) > Mathf.Abs(f.z) ? new Vector3(Mathf.Sign(f.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(f.z));
            transform.rotation = Quaternion.LookRotation(axis);

            HeavyGripped = best;
            best.IsGripped = true;
            _rat.GripAxis = axis;
            return true;
        }

        void ReleaseHeavy()
        {
            var body = HeavyGripped.Body;
            body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
            HeavyGripped.IsGripped = false;
            HeavyGripped = null;
            _rat.GripAxis = Vector3.zero;
        }

        /// <summary>Let go of the carried object in front of the rat. Silent: it is set down on the surface below.</summary>
        void PutDown()
        {
            var item = Held;
            Held = null;

            Vector3 p = holdAnchor.position;
            if (_rat.Grounded && Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.transform.root != transform.root)
            {
                p.y = hit.point.y + item.BottomOffset + 0.02f;
            }

            item.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            item.EndCarry();
        }

        /// <summary>Hand the carried object over without setting it down (used by the terrier).</summary>
        public Carryable TakeHeld()
        {
            var item = Held;
            Held = null;
            return item;
        }
    }
}
