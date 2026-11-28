using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The homeowner's silhouette on the back wall, behind wherever the rat is so it is always in view.
    /// It fades in and grows during the warning, stays while the lights are on, and slides away while leaving.
    /// A flat picture only: it casts nothing and blocks no rays.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class HomeownerShadow : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Transform rat;

        [Header("Placement on the wall")]
        [Tooltip("Keeps the whole silhouette on the wall")]
        public float minX = -28f;
        public float maxX = 36f;
        public float followSmoothTime = 0.4f;
        [Tooltip("Silhouette height on the wall. Sized so the head stays in view at the close camera")]
        public float height = 5.4f;
        [Tooltip("The silhouette's feet sit this far below the rat, so it is cast at the rat's level on the wall")]
        public float feetBelowRat = 1.6f;
        [Tooltip("Furniture tall enough to cover the silhouette (min X, max X). It stands beside these instead of behind them")]
        public Vector2[] tallFurniture = { new Vector2(25.5f, 30.5f) };

        [Header("Look")]
        [Range(0f, 1f)] public float maxAlpha = 0.7f;
        [Tooltip("Size at the start of the warning, growing to full size as the homeowner approaches")]
        [Range(0.3f, 1f)] public float farScale = 0.7f;
        [Tooltip("Steps per second while walking")]
        public float stepRate = 1.6f;
        public float stepBob = 0.25f;
        [Tooltip("How far it slides sideways while leaving")]
        public float leaveDistance = 8f;

        [Header("Cast on what is behind the rat")]
        [Tooltip("Shows the silhouette on whatever surface is right behind the rat as the camera sees it (a cabinet front, " +
                 "the wall, the fridge), facing the camera and sized to the view, instead of high on the back wall where a " +
                 "close camera does not see it")]
        public bool onSurfaceBehindRat;
        [Tooltip("How far behind the rat to look for a surface")]
        public float surfaceSearch = 3f;
        [Tooltip("Gap kept in front of that surface")]
        public float surfaceGap = 0.02f;
        [Tooltip("Share of the view's height the silhouette fills")]
        [Range(0.3f, 1.2f)] public float viewFill = 0.92f;
        [Tooltip("Moves the silhouette to the side of the view (share of the view's width; negative is left), so neither " +
                 "the rat nor the timer at the top covers it")]
        [Range(-0.5f, 0.5f)] public float sideOfView = -0.22f;
        [Tooltip("What the silhouette can be cast on. Ignore Raycast (invisible barriers) never")]
        public LayerMask surfaces = Physics.DefaultRaycastLayers & ~(1 << 2);

        MeshRenderer _renderer;
        Material _material;
        Vector3 _restPosition;
        Vector3 _fullScale;
        float _x, _xVelocity, _feetY;
        RatExposure _ratExposure;
        bool _shown;
        Vector3 _surface, _surfaceVelocity;
        readonly RaycastHit[] _hits = new RaycastHit[16];

        void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _material = _renderer.material;
            _restPosition = transform.position;
            float aspect = transform.localScale.x / Mathf.Max(0.01f, transform.localScale.y);
            _fullScale = new Vector3(height * aspect, height, transform.localScale.z);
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
            _renderer.enabled = show;
            if (!show)
            {
                _shown = false;
                return;
            }

            if (_ratExposure == null) _ratExposure = rat.GetComponent<RatExposure>();
            float wantedX = VisibleX(rat.position.x);
            float wantedFeet = Mathf.Max(0f, rat.position.y - feetBelowRat);
            if (!_shown)
            {
                _x = wantedX;
                _feetY = wantedFeet;
                _xVelocity = 0f;
                _shown = true;
            }
            else if (_ratExposure != null && _ratExposure.Hidden)
            {
                // The homeowner does not track a hidden rat: the silhouette holds still until it is exposed again.
                _xVelocity = 0f;
            }
            else
            {
                _x = Mathf.SmoothDamp(_x, wantedX, ref _xVelocity, followSmoothTime);
                _feetY = Mathf.MoveTowards(_feetY, wantedFeet, 6f * Time.deltaTime);
            }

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

            if (onSurfaceBehindRat && Camera.main != null)
            {
                PlaceOnSurfaceBehindRat(Camera.main, scale, slide, bob);
                Color sc = _material.GetColor(BaseColor);
                sc.a = alpha * maxAlpha;
                _material.SetColor(BaseColor, sc);
                return;
            }

            // Scale from the floor up, so the feet stay put.
            transform.localScale = new Vector3(_fullScale.x * scale, _fullScale.y * scale, _fullScale.z);
            transform.position = new Vector3(_x + slide, _feetY + _fullScale.y * 0.5f * scale + bob, _restPosition.z);

            Color c = _material.GetColor(BaseColor);
            c.a = alpha * maxAlpha;
            _material.SetColor(BaseColor, c);
        }

        /// <summary>
        /// On the first surface behind the rat along the camera's line to it, facing the camera, filling most of the view's
        /// height from its bottom up (so the whole figure is in frame). Follows the rat smoothly; holds still while the rat
        /// is hidden, like the wall silhouette.
        /// </summary>
        void PlaceOnSurfaceBehindRat(Camera cam, float scale, float slide, float bob)
        {
            Vector3 camPos = cam.transform.position;
            Vector3 ratCentre = rat.position + Vector3.up * (0.5f * RatSize.Of(rat));
            Vector3 dir = ratCentre - camPos;
            float toRat = dir.magnitude;
            dir /= Mathf.Max(toRat, 1e-4f);

            Vector3 wanted = ratCentre + dir * surfaceSearch;
            int count = Physics.RaycastNonAlloc(ratCentre + dir * 0.05f, dir, _hits, surfaceSearch, surfaces, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var c = _hits[i].collider;
                if (c.transform.IsChildOf(rat) || c.attachedRigidbody != null) continue; // not the rat or loose props
                if (_hits[i].distance < nearest) { nearest = _hits[i].distance; wanted = _hits[i].point - dir * surfaceGap; }
            }

            bool hidden = _ratExposure != null && _ratExposure.Hidden;
            if (!_shown || _surface == Vector3.zero) { _surface = wanted; _surfaceVelocity = Vector3.zero; }
            else if (!hidden) _surface = Vector3.SmoothDamp(_surface, wanted, ref _surfaceVelocity, followSmoothTime);

            // Size it to the view at that depth, standing on the bottom of the frame.
            Vector3 forward = cam.transform.forward;
            float depth = Mathf.Max(0.1f, Vector3.Dot(_surface - camPos, forward));
            float frame = 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float centreY = camPos.y + forward.y / Mathf.Max(0.01f, new Vector2(forward.x, forward.z).magnitude) * new Vector2(_surface.x - camPos.x, _surface.z - camPos.z).magnitude;
            // Standing on the floor under that spot (or the bottom of the view if that is higher), head inside the view.
            float bottom = centreY - frame * 0.5f;
            if (Physics.Raycast(new Vector3(_surface.x, _surface.y + 0.05f, _surface.z), Vector3.down, out RaycastHit floor, 3f, surfaces, QueryTriggerInteraction.Ignore))
                bottom = Mathf.Max(bottom, floor.point.y);
            float top = centreY + frame * 0.5f;
            float h = Mathf.Min(height, (top - bottom) * viewFill) * scale;
            float aspect = _fullScale.x / Mathf.Max(0.01f, _fullScale.y);

            Vector3 flat = new Vector3(forward.x, 0f, forward.z);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            transform.rotation = Quaternion.LookRotation(flat);
            transform.localScale = new Vector3(h * aspect, h, _fullScale.z);
            float side = sideOfView * frame * cam.aspect;
            Vector3 p = _surface + right * (side + slide * (h / Mathf.Max(0.01f, height)));
            transform.position = new Vector3(p.x, bottom + h * 0.5f + bob, p.z);
        }

        float VisibleX(float x)
        {
            float half = _fullScale.x * 0.5f;
            foreach (Vector2 f in tallFurniture)
            {
                float left = f.x - half, right = f.y + half;
                if (x > left && x < right) x = x - left < right - x ? left : right;
            }
            return Mathf.Clamp(x, minX, maxX);
        }
    }
}
