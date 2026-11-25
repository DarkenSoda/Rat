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

        MeshRenderer _renderer;
        Material _material;
        Vector3 _restPosition;
        Vector3 _fullScale;
        float _x, _xVelocity;
        bool _shown;

        void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _material = _renderer.material;
            _restPosition = transform.position;
            _fullScale = transform.localScale;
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

            float wantedX = VisibleX(rat.position.x);
            if (!_shown)
            {
                _x = wantedX;
                _xVelocity = 0f;
                _shown = true;
            }
            _x = Mathf.SmoothDamp(_x, wantedX, ref _xVelocity, followSmoothTime);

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

            // Scale from the floor up, so the feet stay put.
            transform.localScale = new Vector3(_fullScale.x * scale, _fullScale.y * scale, _fullScale.z);
            transform.position = new Vector3(_x + slide, _restPosition.y * scale + bob, _restPosition.z);

            Color c = _material.GetColor(BaseColor);
            c.a = alpha * maxAlpha;
            _material.SetColor(BaseColor, c);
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
