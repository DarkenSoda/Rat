using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The homeowner's silhouette, cast on the front wall at the rat's side-to-side position when a visit starts.
    /// It stands on the floor at the bottom of the wall, is the size of a person next to the rat, and stays where it
    /// appeared for the whole visit (it does not follow the rat). It fades in and grows during the warning, stays while
    /// the lights are on, and slides away while leaving.
    /// A flat picture only: it casts nothing and blocks no rays.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class HomeownerShadow : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Transform rat;

        [Header("Placement on the front wall")]
        [Tooltip("The colliders of the front wall. The silhouette is only ever cast on these")]
        public Collider[] frontWall;
        [Tooltip("Silhouette height as a multiple of the rat's height (a person is about 12 rats tall)")]
        public float humanToRat = 12f;
        [Tooltip("Gap kept in front of the wall face")]
        public float wallGap = 0.01f;
        [Tooltip("The floor is looked for up to this far above the bottom of the wall")]
        public float floorBand = 0.3f;
        [Tooltip("Furniture standing against the wall and tall enough to cover the silhouette (min X, max X). " +
                 "It stands beside these instead of behind them")]
        public Vector2[] tallFurniture = { };

        [Header("Look")]
        [Range(0f, 1f)] public float maxAlpha = 0.7f;
        [Tooltip("Size at the start of the warning, growing to full size as the homeowner approaches")]
        [Range(0.3f, 1f)] public float farScale = 0.7f;
        [Tooltip("Steps per second while walking")]
        public float stepRate = 1.6f;
        public float stepBob = 0.25f;
        [Tooltip("How far it slides along the wall while leaving")]
        public float leaveDistance = 8f;

        MeshRenderer _renderer;
        Material _material;
        float _aspect = 0.56f;
        bool _placed;
        Vector3 _feet;      // on the wall face, at floor level
        float _height;      // full height in world units
        readonly RaycastHit[] _hits = new RaycastHit[16];

        void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _material = _renderer.material;
            _aspect = transform.localScale.x / Mathf.Max(0.01f, transform.localScale.y);
            _renderer.enabled = false;
        }

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        void LateUpdate()
        {
            var owner = Homeowner.Instance;
            bool show = owner != null && owner.Visiting && rat != null;
            if (!show)
            {
                _renderer.enabled = false;
                _placed = false;
                return;
            }

            // Placed once, where the rat is when the visit starts, then left there.
            if (!_placed) _placed = Place();
            _renderer.enabled = _placed;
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

            // Scale from the floor up, so the feet stay on the floor.
            float h = _height * scale;
            transform.localScale = new Vector3(h * _aspect, h, transform.localScale.z);
            transform.position = _feet + Vector3.right * slide + Vector3.up * (h * 0.5f + bob);

            Color c = _material.GetColor(BaseColor);
            c.a = alpha * maxAlpha;
            _material.SetColor(BaseColor, c);
        }

        /// <summary>
        /// Finds the spot on the front wall level with the rat (kept fully on the wall and clear of tall furniture),
        /// the wall face there, and the floor at its bottom.
        /// </summary>
        bool Place()
        {
            if (frontWall == null || frontWall.Length == 0) return false;

            _height = RatSize.Of(rat) * humanToRat;
            float half = _height * _aspect * 0.5f;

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

            // The wall face at that X: the quad's visible side (local -Z) faces into the room.
            Vector3 inward = -transform.forward;
            float midY = bounds.center.y;
            var ray = new Ray(new Vector3(x, midY, bounds.center.z) + inward * (bounds.extents.z + 2f), -inward);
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
            Vector3 face = ray.GetPoint(nearest) + inward * wallGap;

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
