using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RatGame
{
    /// <summary>
    /// The homeowner's shadow, cast on the front wall at the rat's side-to-side position when a visit starts.
    /// It is a decal projected level into the wall, like the shadow of a person standing in the room: it lands on the
    /// wall and on everything in front of it (counter fronts and tops, what stands on them).
    /// Its feet stand on the floor, at the bottom of the wall and of every counter in front of it (projected level, the
    /// feet line stays at floor height at every depth), and it stays where it appeared for the whole visit
    /// (it does not follow the rat). It fades in and grows during the warning, stays while the lights are on, and
    /// slides away while leaving.
    /// A picture only: it casts nothing and blocks no rays, so it never decides whether the rat is hidden.
    /// Needs the Decal renderer feature on the URP renderers (Rat / Stealth / Add Decal Renderer Feature).
    /// </summary>
    [RequireComponent(typeof(DecalProjector))]
    public class HomeownerShadow : MonoBehaviour
    {
        public Transform rat;

        [Header("Placement on the front wall")]
        [Tooltip("The colliders of the front wall. The shadow is only ever centred on these")]
        public Collider[] frontWall;
        [Tooltip("Shadow height on the wall as a multiple of the rat's height (a person is about 12 rats tall; " +
                 "a shadow cast from a light behind them is larger)")]
        public float humanToRat = 16f;
        [Tooltip("Width / height of the silhouette picture")]
        public float aspect = 0.56f;
        [Tooltip("The floor is looked for up to this far above the bottom of the wall")]
        public float floorBand = 0.3f;
        [Tooltip("Furniture standing against the wall and tall enough to cover the shadow (min X, max X). " +
                 "It stands beside these instead of behind them")]
        public Vector2[] tallFurniture = { };

        [Header("Projection")]
        [Tooltip("How far in front of the wall the shadow still lands: deep enough to cover the counters")]
        public float reachInFront = 1.3f;
        [Tooltip("How far behind the wall face the projection goes, so the uneven wall is fully covered")]
        public float reachBehind = 0.3f;
        [Tooltip("Degrees the light comes from above. Keep 0 so the feet stand on the floor in front of the counters " +
                 "too: any tilt lifts the feet by depth x tan(tilt) on everything in front of the wall")]
        [Range(0f, 45f)] public float tiltDown = 0f;
        [Tooltip("The feet line is kept this far above the floor, so the floor itself never gets a smear of the feet")]
        [Min(0f)] public float floorClearance = 0.005f;

        [Header("Look")]
        [Range(0f, 1f)] public float maxAlpha = 0.7f;
        [Tooltip("Size at the start of the warning, growing to full size as the homeowner approaches")]
        [Range(0.3f, 1f)] public float farScale = 0.7f;
        [Tooltip("Steps per second while walking")]
        public float stepRate = 1.6f;
        [Tooltip("How much taller the figure gets at each step's push-off. The feet stay on the floor")]
        public float stepBob = 0.25f;
        [Tooltip("How far it slides along the wall while leaving")]
        public float leaveDistance = 8f;

        DecalProjector _decal;
        Vector3 _intoWall;  // level direction from the room into the wall
        bool _placed;
        Vector3 _feet;      // on the wall face, at floor level
        float _height;      // full height on the wall in world units
        readonly RaycastHit[] _hits = new RaycastHit[16];

        void Awake()
        {
            _decal = GetComponent<DecalProjector>();
            _decal.enabled = false;
            // The object is placed facing into the wall (its +Z), as the decal projects along +Z.
            _intoWall = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (_intoWall == Vector3.zero) _intoWall = Vector3.forward;
        }

        void LateUpdate()
        {
            var owner = Homeowner.Instance;
            bool show = owner != null && owner.Visiting && rat != null;
            if (!show)
            {
                _decal.enabled = false;
                _placed = false;
                return;
            }

            // Placed once, where the rat is when the visit starts, then left there.
            if (!_placed) _placed = Place();
            _decal.enabled = _placed;
            if (!_placed) return;

            float t = owner.PhaseProgress;
            float alpha = 1f, scale = 1f, slide = 0f;
            bool walking = false;
            switch (owner.Phase)
            {
                case VisitPhase.Warning:
                    alpha = Mathf.Clamp01(t * 2f);
                    scale = Mathf.Lerp(farScale, 1f, t);
                    walking = true;
                    break;
                case VisitPhase.Leaving:
                    alpha = 1f - t;
                    scale = Mathf.Lerp(1f, farScale, t);
                    slide = leaveDistance * t;
                    walking = true;
                    break;
            }

            float bob = walking ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * stepRate)) * stepBob : 0f;

            // Scale from the floor up, and bob by growing taller (the head rises, the feet stay planted). The
            // projection axis passes through the middle of the figure on the wall face; tilted down, its box is
            // shortened by cos(tilt) so the figure on the (vertical) wall keeps its full height.
            float h = _height * scale + bob;
            float cos = Mathf.Cos(tiltDown * Mathf.Deg2Rad);
            float depth = reachInFront + reachBehind;
            transform.SetPositionAndRotation(
                _feet + Vector3.right * slide + Vector3.up * (floorClearance + h * 0.5f),
                Quaternion.LookRotation(_intoWall) * Quaternion.Euler(tiltDown, 0f, 0f));
            _decal.size = new Vector3(h * aspect, h * cos, depth);
            _decal.pivot = new Vector3(0f, 0f, (reachBehind - reachInFront) * 0.5f);
            _decal.fadeFactor = alpha * maxAlpha;
        }

        /// <summary>
        /// Finds the spot on the front wall level with the rat (kept fully on the wall and clear of tall furniture),
        /// the wall face there, and the floor at its bottom.
        /// </summary>
        bool Place()
        {
            if (frontWall == null || frontWall.Length == 0) return false;

            _height = RatSize.Of(rat) * humanToRat;
            float half = _height * aspect * 0.5f;

            // The wall's extent along X and its bottom.
            var bounds = new Bounds();
            bool any = false;
            foreach (var w in frontWall)
            {
                if (w == null) continue;
                if (!any) { bounds = w.bounds; any = true; }
                else bounds.Encapsulate(w.bounds);
            }
            if (!any) return false;

            float minX = bounds.min.x + half, maxX = bounds.max.x - half;
            float x = Mathf.Clamp(rat.position.x, minX, maxX);
            foreach (Vector2 f in tallFurniture)
            {
                float left = f.x - half, right = f.y + half;
                if (x <= left || x >= right) continue;
                bool leftFits = left >= minX, rightFits = right <= maxX;
                if (leftFits && (!rightFits || x - left < right - x)) x = left;
                else if (rightFits) x = right;
            }

            // The wall face at that X, seen from the room.
            Vector3 inward = -_intoWall;
            float midY = bounds.center.y;
            var ray = new Ray(new Vector3(x, midY, bounds.center.z) + inward * (bounds.extents.z + 2f), _intoWall);
            float nearest = float.MaxValue;
            Collider wall = null;
            foreach (var w in frontWall)
            {
                if (w != null && w.Raycast(ray, out RaycastHit hit, 10f) && hit.distance < nearest)
                {
                    nearest = hit.distance;
                    wall = w;
                }
            }
            if (wall == null) return false;
            Vector3 face = ray.GetPoint(nearest);

            // Feet at the bottom of the wall: the top of the floor in front of it (not a counter above it), or the
            // wall's own bottom edge when no floor is found.
            float wallBottom = wall.bounds.min.y;
            float feetY = wallBottom;
            Vector3 down = new Vector3(face.x, wallBottom + 1f, face.z) + inward * 0.05f;
            int count = Physics.RaycastNonAlloc(down, Vector3.down, _hits, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                float y = _hits[i].point.y;
                if (_hits[i].collider.attachedRigidbody == null && y < wallBottom + floorBand && y > feetY) feetY = y;
            }

            _feet = new Vector3(face.x, feetY, face.z);
            return true;
        }
    }
}
