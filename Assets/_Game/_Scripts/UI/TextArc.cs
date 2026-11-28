using TMPro;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Bends a TextMeshPro line along a gentle arc, like the hand-lettered messages on the win and game over panels.
    /// Positive curvature lifts the middle; each letter is also tilted to follow the curve.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public class TextArc : MonoBehaviour
    {
        [Tooltip("How far the middle rises above the ends, in the text's local units")]
        public float curvature = 22f;

        TMP_Text _text;
        bool _dirty = true;
        bool _applying;

        void OnEnable()
        {
            _text = GetComponent<TMP_Text>();
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            _dirty = true;
        }

        void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            if (_text != null) _text.ForceMeshUpdate();
        }

        void OnValidate() => _dirty = true;

        void OnTextChanged(Object changed)
        {
            if (changed == _text && !_applying) _dirty = true;
        }

        void LateUpdate()
        {
            if (!_dirty || _text == null) return;
            _dirty = false;
            _applying = true;
            _text.ForceMeshUpdate();
            _applying = false;
            var info = _text.textInfo;
            if (info.characterCount == 0) return;

            Rect bounds = _text.textBounds.size.x > 0f ? new Rect(_text.textBounds.min, _text.textBounds.size) : _text.rectTransform.rect;
            float half = Mathf.Max(1f, bounds.width * 0.5f);
            float centerX = bounds.center.x;

            for (int i = 0; i < info.characterCount; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                var verts = info.meshInfo[c.materialReferenceIndex].vertices;
                Vector3 mid = (verts[c.vertexIndex] + verts[c.vertexIndex + 2]) * 0.5f;
                float x = (mid.x - centerX) / half;           // -1 .. 1 across the line
                float lift = curvature * (1f - x * x);        // parabola: ends stay, middle rises
                float slope = -2f * curvature * x / half;     // derivative, for the letter tilt
                var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan(slope) * Mathf.Rad2Deg);
                for (int v = 0; v < 4; v++)
                {
                    Vector3 p = verts[c.vertexIndex + v] - mid;
                    verts[c.vertexIndex + v] = mid + rotation * p + new Vector3(0f, lift, 0f);
                }
            }
            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }
    }
}
