using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// A circle that shows the rat through whatever hides it (a table, a chair, a cabinet). A second camera copies
    /// the main one but leaves out the objects that block the rat (found with rays from the camera to the rat), whole,
    /// so nothing in the circle is sliced; they still cast their shadows, so the light around the rat stays the same. That picture is shown in a circle around the rat only
    /// while the main camera has no clear line to it, fading in and out. It is placed right after Cinemachine has moved
    /// the camera, so it never trails the rat, and only appears or goes after the view has stayed blocked or clear for a
    /// moment, so it never flickers. The art's materials are not changed. Goes on the main camera.
    /// </summary>
    [DefaultExecutionOrder(10000)] // after Cinemachine has placed the main camera this frame
    [RequireComponent(typeof(Camera))]
    public class RatReveal : MonoBehaviour
    {
        public Transform rat;
        [Tooltip("Used for the visibility test; without it the reveal does its own")]
        public RatCameraRig rig;
        [Tooltip("A filled circle sprite, for the opening and its rim")]
        public Sprite circle;

        [Header("Look")]
        [Tooltip("Circle diameter in rat heights on screen")]
        public float diameterInRatHeights = 3.2f;
        [Tooltip("Smallest circle diameter, as a share of the screen height")]
        [Range(0f, 0.5f)] public float minDiameter = 0.14f;
        [Tooltip("Rim width, as a share of the circle diameter. 0 for no rim")]
        [Range(0f, 0.2f)] public float rimWidth = 0f;
        [Tooltip("Rim colour; fully transparent by default")]
        public Color rimColor = new Color(1f, 1f, 1f, 0f);
        public float fadeSpeed = 4f;
        [Tooltip("Seconds the rat must stay hidden before the circle appears")]
        public float showDelay = 0.25f;
        [Tooltip("Seconds the rat must stay in view before the circle goes")]
        public float hideDelay = 0.4f;
        [Tooltip("Render the see-through picture at this share of the screen resolution")]
        [Range(0.25f, 1f)] public float resolution = 0.5f;
        [Tooltip("An object is left out only where it blocks the view at least this many rat heights in front of the rat's " +
                 "centre, so what the rat stands on or leans against stays")]
        [FormerlySerializedAs("cutInFront")] public float blockerInFront = 0.8f;
        [Tooltip("Seconds a blocker stays left out after the rays last hit it, so the circle does not flicker")]
        public float blockerHold = 0.3f;

        /// <summary>0 hidden, 1 fully shown.</summary>
        public float Shown { get; private set; }

        Camera _main, _reveal;
        RenderTexture _texture;
        RectTransform _rim;
        RawImage _picture;
        CanvasGroup _group;
        Canvas _canvas;
        bool _wanted;
        float _changeFor;
        int _placedFrame = -1;
        readonly RaycastHit[] _hits = new RaycastHit[16];
        readonly Dictionary<Renderer, float> _blockers = new Dictionary<Renderer, float>(); // renderer -> time last hit
        readonly List<Renderer> _expired = new List<Renderer>();
        readonly List<(Renderer renderer, ShadowCastingMode mode)> _hidden = new List<(Renderer, ShadowCastingMode)>();
        readonly List<Renderer> _found = new List<Renderer>();
        const int CircleRays = 8; // per ring; two rings cover the circle

        void Awake()
        {
            _main = GetComponent<Camera>();
            BuildCamera();
            BuildUI();
        }

        void OnEnable()
        {
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            ShowBlockers();
            _blockers.Clear();
        }

        /// <summary>For the reveal camera only: the blockers draw nothing but their shadows.</summary>
        void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam != _reveal) return;
            ShowBlockers();
            foreach (var r in _blockers.Keys)
            {
                if (r == null || !r.enabled) continue;
                _hidden.Add((r, r.shadowCastingMode));
                if (r.shadowCastingMode == ShadowCastingMode.Off) r.forceRenderingOff = true;
                else r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == _reveal) ShowBlockers();
        }

        void ShowBlockers()
        {
            foreach (var (r, mode) in _hidden)
            {
                if (r == null) continue;
                r.shadowCastingMode = mode;
                r.forceRenderingOff = false;
            }
            _hidden.Clear();
        }

        void OnCameraUpdated(CinemachineBrain brain)
        {
            if (brain != null && brain.OutputCamera == _main) Place();
        }

        void OnDestroy()
        {
            if (_texture != null) _texture.Release();
            if (_reveal != null) Destroy(_reveal.gameObject);
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        void BuildCamera()
        {
            var go = new GameObject("RatRevealCamera");
            go.transform.SetParent(transform, false);
            _reveal = go.AddComponent<Camera>();
            _reveal.CopyFrom(_main);
            _reveal.cullingMask = _main.cullingMask & ~(1 << LayerMask.NameToLayer("UI"));
            _reveal.depth = _main.depth - 1;
            _reveal.enabled = false;
            var data = _reveal.GetUniversalAdditionalCameraData();
            var mainData = _main.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = mainData.renderPostProcessing;
            data.antialiasing = mainData.antialiasing;
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("RatRevealUI");
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -10; // under the gameplay UI
            _group = canvasGo.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var rimImage = NewImage("Rim", canvasGo.transform, rimColor);
            rimImage.enabled = rimWidth > 0f && rimColor.a > 0f;
            _rim = rimImage.rectTransform;
            var opening = NewImage("Opening", _rim, Color.white);
            opening.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var openingRect = opening.rectTransform;
            openingRect.anchorMin = Vector2.zero;
            openingRect.anchorMax = Vector2.one;
            float inset = rimWidth / (1f + 2f * rimWidth);
            openingRect.anchorMin = new Vector2(inset, inset);
            openingRect.anchorMax = new Vector2(1f - inset, 1f - inset);
            openingRect.offsetMin = openingRect.offsetMax = Vector2.zero;

            var pictureGo = new GameObject("Picture", typeof(RectTransform));
            pictureGo.transform.SetParent(opening.transform, false);
            _picture = pictureGo.AddComponent<RawImage>();
            _picture.raycastTarget = false;
            var pr = _picture.rectTransform;
            pr.anchorMin = Vector2.zero;
            pr.anchorMax = Vector2.one;
            pr.offsetMin = pr.offsetMax = Vector2.zero;
        }

        Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = circle;
            image.color = color;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            return image;
        }

        /// <summary>Fallback when no Cinemachine brain drives the camera.</summary>
        void LateUpdate()
        {
            if (_placedFrame != Time.frameCount) Place();
        }

        void Place()
        {
            if (rat == null || _main == null || _placedFrame == Time.frameCount) return;
            _placedFrame = Time.frameCount;

            float size = RatSize.Of(rat);
            Vector3 centre = rat.position + Vector3.up * (0.5f * size);
            Vector3 toRat = centre - _main.transform.position;
            float depth = Vector3.Dot(toRat, _main.transform.forward);
            Vector3 screen = _main.WorldToScreenPoint(centre);

            bool hidden = depth > 0f && screen.z > 0f && !SeesRat(size);
            // Only change after the view has stayed changed for a moment.
            if (hidden != _wanted)
            {
                _changeFor += Time.deltaTime;
                if (_changeFor >= (hidden ? showDelay : hideDelay)) { _wanted = hidden; _changeFor = 0f; }
            }
            else _changeFor = 0f;
            Shown = Mathf.MoveTowards(Shown, _wanted ? 1f : 0f, fadeSpeed * Time.deltaTime);
            _group.alpha = Shown;
            _reveal.enabled = Shown > 0f;
            if (Shown <= 0f) return;

            EnsureTexture();
            _reveal.transform.SetPositionAndRotation(_main.transform.position, _main.transform.rotation);
            _reveal.fieldOfView = _main.fieldOfView;
            _reveal.farClipPlane = _main.farClipPlane;
            _reveal.nearClipPlane = _main.nearClipPlane;

            // Circle sized to the rat on screen, centred on it.
            float ratPixels = Mathf.Abs(_main.WorldToScreenPoint(centre + _main.transform.up * size).y - screen.y);
            float diameter = Mathf.Max(minDiameter * Screen.height, ratPixels * diameterInRatHeights);
            float scale = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            float outer = diameter * (1f + 2f * rimWidth);
            _rim.sizeDelta = Vector2.one * (outer / scale);
            _rim.anchoredPosition = new Vector2(screen.x, screen.y) / scale;

            float worldPerPixel = 2f * depth * Mathf.Tan(0.5f * _main.fieldOfView * Mathf.Deg2Rad) / Screen.height;
            FindBlockers(centre, size, depth, 0.5f * diameter * worldPerPixel);

            float inner = diameter;
            _picture.uvRect = new Rect((screen.x - inner * 0.5f) / Screen.width, (screen.y - inner * 0.5f) / Screen.height,
                                       inner / Screen.width, inner / Screen.height);
        }

        /// <summary>
        /// Rays from the camera to points over the rat (centre, head, feet and sides) and across the rest of the circle, at
        /// the rat's distance: every object they hit well in front of the rat is a blocker, so nothing in the circle is
        /// covered. Across the circle, floors and tops (facing up) are kept: the rat stands on them. Blockers stay a
        /// moment after the last hit.
        /// </summary>
        void FindBlockers(Vector3 centre, float size, float depth, float radius)
        {
            Vector3 from = _main.transform.position;
            Vector3 camRight = _main.transform.right, camUp = _main.transform.up;
            Vector3 right = camRight * (0.35f * size), up = Vector3.up * (0.4f * size);
            float now = Time.time;
            for (int p = 0; p < 7 + 2 * CircleRays; p++)
            {
                bool onRat = p < 7;
                Vector3 to;
                if (onRat) to = centre + p switch { 1 => up, 2 => -up, 3 => right, 4 => -right, 5 => up + right, 6 => up - right, _ => Vector3.zero };
                else
                {
                    int k = p - 7;
                    float angle = (k % CircleRays + (k < CircleRays ? 0f : 0.5f)) * (2f * Mathf.PI / CircleRays);
                    float r = radius * (k < CircleRays ? 0.92f : 0.55f);
                    to = centre + (camRight * Mathf.Cos(angle) + camUp * Mathf.Sin(angle)) * r;
                }
                Vector3 d = to - from;
                float length = d.magnitude;
                if (length < 1e-4f) continue;
                d /= length;
                float reach = Mathf.Max(0f, length - blockerInFront * size * length / Mathf.Max(depth, 1e-4f));
                int count = Physics.RaycastNonAlloc(from, d, _hits, reach, ~(1 << 2), QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var col = _hits[i].collider;
                    if (col.transform.IsChildOf(rat)) continue;
                    if (!onRat && _hits[i].normal.y > 0.7f) continue;
                    col.GetComponentsInChildren(_found);
                    if (_found.Count == 0)
                    {
                        var own = col.GetComponentInParent<Renderer>();
                        if (own != null) _found.Add(own);
                    }
                    foreach (var r in _found)
                        if (!r.transform.IsChildOf(rat)) _blockers[r] = now;
                }
            }

            _expired.Clear();
            foreach (var pair in _blockers)
                if (pair.Key == null || now - pair.Value > blockerHold) _expired.Add(pair.Key);
            foreach (var r in _expired) _blockers.Remove(r);
        }

        bool SeesRat(float size)
        {
            if (rig != null) return rig.Sees(_main.transform.position);
            return Clear(rat.position + Vector3.up * (0.5f * size)) || Clear(rat.position + Vector3.up * (0.9f * size));
        }

        bool Clear(Vector3 to)
        {
            Vector3 from = _main.transform.position;
            Vector3 d = to - from;
            float length = d.magnitude;
            int count = Physics.RaycastNonAlloc(from, d / Mathf.Max(length, 1e-4f), _hits, length, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!_hits[i].collider.transform.IsChildOf(rat)) return false;
            return true;
        }

        void EnsureTexture()
        {
            int w = Mathf.Max(64, Mathf.RoundToInt(Screen.width * resolution));
            int h = Mathf.Max(64, Mathf.RoundToInt(Screen.height * resolution));
            if (_texture != null && _texture.width == w && _texture.height == h) return;
            if (_texture != null) _texture.Release();
            _texture = new RenderTexture(w, h, 24) { name = "RatReveal" };
            _reveal.targetTexture = _texture;
            _picture.texture = _texture;
        }
    }
}
