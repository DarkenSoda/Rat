using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A designed panel is built at the size of its mockup (the "artboard", e.g. 2684 x 2791 for Settings), with every
    /// piece at its mockup position. This scales the whole artboard uniformly to fit its parent, so proportions and
    /// spacing match the design on every resolution and aspect ratio (docs/UI_IMPLEMENTATION.md, "Layout").
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class ArtboardFit : MonoBehaviour
    {
        [Tooltip("Largest share of the parent's height the artboard may take")]
        [Range(0.1f, 1f)] public float maxHeight = 0.92f;
        [Tooltip("Largest share of the parent's width the artboard may take")]
        [Range(0.1f, 1f)] public float maxWidth = 0.92f;
        [Tooltip("Never scale above this, so small artboards are not blown up")]
        public float maxScale = 1f;
        [Tooltip("Cover the parent instead of fitting inside it (full-screen art: crops the edges, never leaves gaps)")]
        public bool envelope;

        RectTransform _rect;
        Vector2 _lastParent;

        void OnEnable()
        {
            _rect = (RectTransform)transform;
            _lastParent = Vector2.zero;
            Fit();
        }

        void LateUpdate()
        {
            if (_rect.parent is RectTransform parent && parent.rect.size != _lastParent) Fit();
        }

        public void Fit()
        {
            if (_rect == null) _rect = (RectTransform)transform;
            if (_rect.parent is not RectTransform parent) return;
            _lastParent = parent.rect.size;
            Vector2 board = _rect.rect.size;
            if (board.x <= 0f || board.y <= 0f) return;
            float sx = parent.rect.width * maxWidth / board.x, sy = parent.rect.height * maxHeight / board.y;
            float scale = Mathf.Min(envelope ? Mathf.Max(sx, sy) : Mathf.Min(sx, sy), maxScale);
            _rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
