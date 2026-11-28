using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Hold left mouse to grip, release to let go (no toggle).
    /// Priority when several things are in reach: light objects first, then marked edges and surfaces (empty hands only).
    /// Heavy objects: grab any side from the ground, then push (toward) or pull (away) along that side's line, slower,
    /// no jump. The object keeps its distance to the rat and both stop when the object would hit something.
    /// </summary>
    [RequireComponent(typeof(RatController), typeof(RatInput), typeof(RatClimb))]
    public class RatGrip : MonoBehaviour
    {
        [Tooltip("Where a carried object floats, in front of the rat's chest. Created automatically when missing.")]
        public Transform holdAnchor;

        [Header("Reach (rat heights, scaled by RatSize)")]
        public float reachDistance = 0.7f;
        public float reachRadius = 0.7f;
        public float reachHeight = 0.5f;
        [Range(-1f, 1f)] public float minFacingDot = 0.2f;

        [Header("Hold anchor, used when it has to be created")]
        public Vector3 anchorOffset = new Vector3(0f, 0.5f, 0.75f);

        [Header("Carrying between the hands")]
        [Tooltip("Height of the carried object's centre above the feet")]
        public float carryHeight = 0.5f;
        [Tooltip("Gap between the rat's chest and the near side of the carried object")]
        public float carryReach = 0.14f;

        public Carryable Held { get; private set; }
        public HeavyObject HeavyGripped { get; private set; }

        [Tooltip("The heavy object lets go if the gap to the rat grows past this")]
        public float heavyMaxGap = 2.6f;
        [Tooltip("Space kept free in front of a moving heavy object")]
        public float heavySkin = 0.03f;
        [Tooltip("Falling faster than this lets go: the object was pushed off an edge")]
        public float heavyFallSpeed = 1.5f;
        [Tooltip("Gap between the rat's body and a gripped heavy object; the rat steps in to it after grabbing")]
        public float heavyContactGap = 0.04f;
        [Tooltip("Time to take hold of a heavy object, stepping in to it; it cannot move before")]
        public float heavyGrabTime = 0.47f;

        [Header("Picking up and putting down (the clips show the same progress)")]
        public float pickUpTime = 1.07f;
        public float putDownTime = 1.07f;
        [Tooltip("Share of the pick-up when the hands reach the object. Baked from the clip by Rat / Build Rat Animator")]
        [Range(0f, 1f)] public float pickUpContact = 0.56f;
        [Tooltip("Share of the put-down when the object touches the surface. Baked from the clip by Rat / Build Rat Animator")]
        [Range(0f, 1f)] public float putDownContact = 0.56f;
        [Tooltip("How far the hands reach in front of the rat; it steps in during the reach when the object is further")]
        public float handReach = 0.25f;

        /// <summary>0 to 1 while picking up; 1 otherwise.</summary>
        public float PickUpProgress => Held != null ? Mathf.Clamp01(_pickT) : 1f;
        /// <summary>0 to 1 while putting down; 1 otherwise.</summary>
        public float PutDownProgress => _putItem != null || _putT < 1f ? Mathf.Clamp01(_putT) : 1f;
        /// <summary>0 to 1 while taking hold of a heavy object; 1 otherwise.</summary>
        public float HeavyGrabProgress => HeavyGripped != null ? Mathf.Clamp01(_grabT) : 1f;
        public bool HeavyReady => HeavyGripped != null && _grabT >= 1f;

        RatController _rat;
        RatInput _input;
        RatClimb _climb;
        CharacterController _cc;
        Collider[] _heavyColliders;
        Vector3 _heavyOffset;
        float _stepIn, _stepInDone, _grabT = 1f;
        float _pickT = 1f, _putT = 1f;
        Vector3 _pickFromPosition;
        Quaternion _pickFromRotation;
        float _pickStep, _pickStepDone;
        Carryable _putItem;
        readonly Collider[] _hits = new Collider[16];

        void Awake()
        {
            _rat = GetComponent<RatController>();
            _input = GetComponent<RatInput>();
            _climb = GetComponent<RatClimb>();
            _cc = GetComponent<CharacterController>();

            if (holdAnchor == null)
            {
                var go = new GameObject("HoldAnchor");
                holdAnchor = go.transform;
                holdAnchor.SetParent(transform, false);
                // Offsets are in rat heights; in local space that is the same at any rat scale.
                Vector3 s = transform.lossyScale;
                float size = RatSize.Of(transform);
                holdAnchor.localPosition = new Vector3(anchorOffset.x * size / s.x, anchorOffset.y * size / s.y, anchorOffset.z * size / s.z);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_pickT < 1f)
            {
                _pickT += dt / Mathf.Max(0.05f, pickUpTime);
                StepInToPick();
            }
            if (_putT < 1f) _putT += dt / Mathf.Max(0.05f, putDownTime);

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
                float size = _rat.Size;
                bool falling = HeavyGripped.Body.linearVelocity.y < -heavyFallSpeed * size;
                if (!_rat.Grounded || falling || gap.magnitude > heavyMaxGap * size) { ReleaseHeavy(); return; }
                StepInToHeavy();
                return;
            }

            if (_rat.ExternalControl || _climb.NeedsRelease || Held != null) return;

            FinishPutDown(); // a new grip always starts with empty hands
            if (!TryPickUp() && !TryGrabHeavy()) _climb.TryStart();
        }

        void FixedUpdate()
        {
            if (HeavyGripped == null) return;

            // The object keeps the gap it had when grabbed, so it moves exactly as far as the rat does. The rat walks
            // freely (it ignores the object it holds); HeavyCanMove stops it before the object would hit something.
            var body = HeavyGripped.Body;
            Vector3 target = transform.position + _rat.GripAxis * (_stepIn - _stepInDone) + _heavyOffset;
            Vector3 step = Vector3.Project(target - body.position, _rat.GripAxis);
            Vector3 v = step / Time.fixedDeltaTime;
            v = Vector3.ClampMagnitude(v, _rat.HeavyMoveSpeed * 2f);
            body.linearVelocity = new Vector3(v.x, body.linearVelocity.y, v.z);
        }

        /// <summary>True when the gripped object has room to move by this step (world units, horizontal).</summary>
        public bool HeavyCanMove(Vector3 step)
        {
            if (HeavyGripped == null || step.sqrMagnitude < 1e-8f) return true;
            if (_grabT < 1f) return false; // still taking hold
            float distance = step.magnitude + heavySkin * _rat.Size;
            foreach (var hit in HeavyGripped.Body.SweepTestAll(step.normalized, distance, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue; // the rat itself
                if (hit.normal.y > 0.7f) continue;                          // the floor it slides on
                return false;
            }
            return true;
        }

        void LateUpdate()
        {
            if (TryGetHandledPose(out Carryable item, out Vector3 position, out Quaternion rotation, out _))
                item.transform.SetPositionAndRotation(position, rotation);
            if (_putItem != null && _putT >= putDownContact) FinishPutDown();
        }

        /// <summary>
        /// The object in the rat's hands this frame (being picked up, carried or put down), where it is, and how much
        /// the hands hold it (0 to 1: rising as they reach it, falling after it is set down). The object itself and the
        /// hand IK both use this, so they never drift apart.
        /// </summary>
        public bool TryGetHandledPose(out Carryable item, out Vector3 position, out Quaternion rotation, out float handWeight)
        {
            item = Held != null ? Held : _putItem;
            position = default;
            rotation = Quaternion.identity;
            handWeight = 0f;
            if (item == null) return false;

            GetCarryPose(item, out position, out rotation);
            if (Held != null)
            {
                // Until the hands reach it the object stays put; then it rises with them into the carry pose.
                handWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, pickUpContact, _pickT));
                if (_pickT < 1f)
                {
                    float s = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pickUpContact, 1f, _pickT));
                    position = Vector3.Lerp(_pickFromPosition, position, s);
                    rotation = Quaternion.Slerp(_pickFromRotation, rotation, s);
                }
            }
            else
            {
                // It goes down with the hands and is let go when it touches the surface.
                handWeight = 1f;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, putDownContact, _putT));
                position = Vector3.Lerp(position, PlacePosition(item, position), s);
            }
            return true;
        }

        /// <summary>During the reach the rat steps in until the object is within its hands' reach.</summary>
        void StepInToPick()
        {
            if (_pickStep <= 0f || _cc == null || !_cc.enabled) return;
            float wanted = _pickStep * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, pickUpContact, _pickT));
            if (wanted > _pickStepDone) _cc.Move(transform.forward * (wanted - _pickStepDone));
            _pickStepDone = wanted;
        }

        /// <summary>
        /// Where a carried object sits for the rat's current position: centred between the hands, its near side just
        /// in front of the chest, whatever its size. Hand IK uses the same pose, so hands and object never lag apart.
        /// </summary>
        public void GetCarryPose(Carryable item, out Vector3 position, out Quaternion rotation)
        {
            rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            float size = _rat.Size;
            Vector3 centre = transform.position + Vector3.up * (carryHeight * size) + transform.forward * (carryReach * size + item.HalfSize.z);
            position = centre - rotation * item.LocalCenter;
        }

        bool TryPickUp()
        {
            if (!_rat.Grounded) return false; // in the air grip only catches edges and surfaces

            float size = _rat.Size;
            Vector3 center = transform.position + transform.forward * (reachDistance * size) + Vector3.up * (reachHeight * size);
            int count = Physics.OverlapSphereNonAlloc(center, reachRadius * size, _hits, ~0, QueryTriggerInteraction.Ignore);

            Carryable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var item = _hits[i].GetComponentInParent<Carryable>();
                if (item == null || item.IsHeld) continue;

                Vector3 to = item.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.05f * size * size && Vector3.Dot(to.normalized, transform.forward) < minFacingDot) continue;

                float d = to.sqrMagnitude;
                if (d < bestDist) { best = item; bestDist = d; }
            }

            if (best == null) return false;

            _pickFromPosition = best.transform.position;
            _pickFromRotation = best.transform.rotation;

            // How far the near side of the object is beyond the hands' reach: the rat closes that gap while reaching.
            float toNearSide = float.MaxValue;
            Vector3 chest = transform.position + Vector3.up * (carryHeight * size);
            foreach (var c in best.GetComponentsInChildren<Collider>())
                if (!c.isTrigger) toNearSide = Mathf.Min(toNearSide, Vector3.Dot(c.ClosestPoint(chest) - transform.position, transform.forward));
            float body = _cc != null ? _cc.radius * transform.lossyScale.x : 0.22f * size;
            _pickStep = toNearSide < float.MaxValue ? Mathf.Max(0f, toNearSide - body - handReach * size) : 0f;
            _pickStepDone = 0f;

            best.BeginCarry(transform.eulerAngles.y);
            Held = best;
            _pickT = 0f;
            return true;
        }

        bool TryGrabHeavy()
        {
            if (!_rat.Grounded) return false;

            float size = _rat.Size;
            Vector3 center = transform.position + transform.forward * (reachDistance * size) + Vector3.up * (reachHeight * size);
            int count = Physics.OverlapSphereNonAlloc(center, reachRadius * size, _hits, ~0, QueryTriggerInteraction.Ignore);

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

            // The side the rat stands on decides the line: toward the object pushes, away pulls.
            Vector3 fromObject = transform.position - best.transform.position;
            Vector3 side = Mathf.Abs(fromObject.x) > Mathf.Abs(fromObject.z)
                ? new Vector3(Mathf.Sign(fromObject.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(fromObject.z));
            Vector3 axis = -side;
            transform.rotation = Quaternion.LookRotation(axis);

            HeavyGripped = best;
            best.IsGripped = true;
            _rat.GripAxis = axis;
            _heavyColliders = best.GetComponentsInChildren<Collider>();
            SetIgnoreHeavy(true);

            // The rat may grab from arm's length: it steps in until its body is against the object, hands on the face.
            Vector3 face = best.GetComponentInChildren<Collider>() is Collider box ? box.ClosestPoint(transform.position + Vector3.up * (0.5f * size)) : best.Body.position;
            float toFace = Vector3.Dot(face - transform.position, axis);
            _stepIn = Mathf.Max(0f, toFace - (_cc != null ? _cc.radius * transform.lossyScale.x : 0.22f * size) - heavyContactGap * size);
            _stepInDone = 0f;
            _grabT = 0f;
            _heavyOffset = best.Body.position - (transform.position + axis * _stepIn);
            _heavyOffset.y = 0f;
            return true;
        }

        void ReleaseHeavy()
        {
            var body = HeavyGripped.Body;
            body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
            HeavyGripped.IsGripped = false;
            SetIgnoreHeavy(false);
            HeavyGripped = null;
            _rat.GripAxis = Vector3.zero;
        }

        /// <summary>Taking hold: the rat steps in to the object over the same time the grab clip takes.</summary>
        void StepInToHeavy()
        {
            if (_grabT >= 1f) return;
            _grabT = Mathf.Min(1f, _grabT + Time.deltaTime / Mathf.Max(0.05f, heavyGrabTime));
            float wanted = _stepIn * Mathf.SmoothStep(0f, 1f, _grabT);
            if (_cc != null && _cc.enabled && wanted > _stepInDone) _cc.Move(_rat.GripAxis * (wanted - _stepInDone));
            _stepInDone = wanted;
        }

        /// <summary>The rat walks through the object it holds; the object's own movement keeps them apart.</summary>
        void SetIgnoreHeavy(bool ignore)
        {
            if (_cc == null || _heavyColliders == null) return;
            foreach (var c in _heavyColliders)
                if (c != null && !c.isTrigger) Physics.IgnoreCollision(_cc, c, ignore);
        }

        /// <summary>
        /// Let go of the carried object. On the ground it is set down on the surface in front of the rat, silently,
        /// in time with the put-down clip; in the air it is dropped at once.
        /// </summary>
        void PutDown()
        {
            var item = Held;
            Held = null;
            bool reached = _pickT >= pickUpContact;
            _pickT = 1f;
            FinishPutDown();

            if (!reached) // the hands never got there: it stays where it was
            {
                item.transform.SetPositionAndRotation(_pickFromPosition, _pickFromRotation);
                item.EndCarry();
                return;
            }

            _putT = 0f;
            if (_rat.Grounded)
            {
                _putItem = item;
                return;
            }
            item.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            item.EndCarry();
        }

        /// <summary>Completes a put-down in progress at once (the object lands where it is going).</summary>
        void FinishPutDown()
        {
            if (_putItem == null) return;
            var item = _putItem;
            _putItem = null;
            GetCarryPose(item, out Vector3 from, out Quaternion rotation);
            item.transform.SetPositionAndRotation(PlacePosition(item, from), rotation);
            item.EndCarry();
        }

        /// <summary>Resting position on the surface below a carry position (or the carry position over a drop).</summary>
        Vector3 PlacePosition(Carryable item, Vector3 from)
        {
            Vector3 p = from;
            float size = _rat.Size;
            if (Physics.Raycast(p + Vector3.up * (0.3f * size), Vector3.down, out RaycastHit hit, 4f * size, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.transform.root != transform.root)
            {
                p.y = hit.point.y + item.BottomOffset + 0.02f * size;
            }
            return p;
        }

        /// <summary>Hand the carried object over without setting it down (used by the terrier).</summary>
        public Carryable TakeHeld()
        {
            var item = Held;
            Held = null;
            _pickT = 1f;
            return item;
        }
    }
}
