using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// Lose sequence picture: a circle closes in on the rat's position on screen while everything outside goes dark,
    /// holds on the rat, then closes to full black. The same for being caught and for morning.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class LoseCircle : MonoBehaviour
    {
        static readonly int CenterId = Shader.PropertyToID("_Center");
        static readonly int RadiusId = Shader.PropertyToID("_Radius");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");

        public Transform rat;
        [Tooltip("Center of the circle above the rat's feet, in rat heights (scaled by RatSize)")]
        public float ratCenterHeight = 0.5f;

        [Header("Timing in seconds")]
        public float closeTime = 1.2f;
        public float holdTime = 2f;
        public float blackTime = 0.4f;

        [Header("Size (fraction of screen height)")]
        public float holdRadius = 0.1f;

        Image _image;
        Material _material;

        static float Aspect => (float)Screen.width / Screen.height;

        void Awake()
        {
            _image = GetComponent<Image>();
            _material = new Material(_image.material);
            _image.material = _material;
            _image.enabled = false;
        }

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        public void Play(Action onBlack)
        {
            StopAllCoroutines();
            StartCoroutine(Run(onBlack));
        }

        IEnumerator Run(Action onBlack)
        {
            // Start far enough out to leave every corner of the screen open.
            Vector2 center = RatOnScreen();
            float wide = Mathf.Max(center.x, 1f - center.x) * Aspect;
            float high = Mathf.Max(center.y, 1f - center.y);
            float start = new Vector2(wide, high).magnitude;

            Apply(start);
            _image.enabled = true;

            yield return Animate(start, holdRadius, closeTime);
            yield return Animate(holdRadius, holdRadius, holdTime);
            yield return Animate(holdRadius, -0.1f, blackTime);
            onBlack?.Invoke();
        }

        IEnumerator Animate(float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                Apply(Mathf.SmoothStep(from, to, t / time));
                yield return null;
            }
            Apply(to);
        }

        void Apply(float radius)
        {
            _material.SetVector(CenterId, RatOnScreen());
            _material.SetFloat(RadiusId, radius);
            _material.SetFloat(AspectId, Aspect);
        }

        Vector2 RatOnScreen()
        {
            var cam = Camera.main;
            if (cam == null || rat == null) return new Vector2(0.5f, 0.5f);
            return cam.WorldToViewportPoint(rat.position + Vector3.up * (ratCenterHeight * RatSize.Of(rat)));
        }
    }
}
