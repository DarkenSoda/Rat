using LitMotion;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A chat cloud with a picture in it (the children's "cheese, please!" in the intro cutscene). World-space sprites
    /// that always face the camera. The object stays inactive until <see cref="Show"/> pops it in.
    /// </summary>
    public class ChatCloud : MonoBehaviour
    {
        [Tooltip("Scale while shown")]
        public Vector3 shownScale = Vector3.one;
        [Tooltip("Seconds the pop in and out take")]
        public float popTime = 0.35f;
        [Tooltip("Gentle bob while shown, in world units")]
        public float bobHeight = 0.004f;
        public float bobSpeed = 3f;

        Vector3 _basePosition;
        bool _baseKnown;
        MotionHandle _pop;
        float _bobPhase;

        public bool IsShown { get; private set; }

        public void Show()
        {
            if (IsShown) return;
            IsShown = true;
            if (!_baseKnown)
            {
                _baseKnown = true;
                _basePosition = transform.localPosition;
                _bobPhase = Random.value * 10f;
            }
            transform.localScale = Vector3.zero;
            gameObject.SetActive(true);
            _pop.TryCancel();
            _pop = LMotion.Create(0f, 1f, popTime).WithEase(Ease.OutBack)
                .Bind(this, (s, c) => c.transform.localScale = c.shownScale * s);
        }

        public void Hide(bool instant = false)
        {
            IsShown = false;
            _pop.TryCancel();
            if (instant || !gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }
            _pop = LMotion.Create(1f, 0f, popTime * 0.6f).WithEase(Ease.InBack)
                .WithOnComplete(() => { if (this != null && !IsShown) gameObject.SetActive(false); })
                .Bind(this, (s, c) => c.transform.localScale = c.shownScale * s);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
            if (_baseKnown)
                transform.localPosition = _basePosition + Vector3.up * (Mathf.Sin((Time.time + _bobPhase) * bobSpeed) * bobHeight);
        }

        void OnDisable() => _pop.TryCancel();
    }
}
