using System;
using LitMotion;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// The ON / OFF switch of the Settings screen: a yellow knob slides over a brown track, and the label under the knob
    /// turns white while the other one dims. Click anywhere on it, or press Submit / Left / Right when it is selected.
    /// </summary>
    public class SegmentedToggle : Selectable, IPointerClickHandler, ISubmitHandler
    {
        public RectTransform knob;
        public Graphic onLabel;
        public Graphic offLabel;
        [Tooltip("Knob x (anchored) when ON / OFF")]
        public float onX;
        public float offX;
        public Color activeLabel = Color.white;
        public Color inactiveLabel = new(0.59f, 0.34f, 0.28f);
        public float slideTime = 0.22f;

        public bool IsOn { get; private set; } = true;
        public event Action<bool> Changed;

        MotionHandle _slide;

        /// <summary>Sets the state without sound or event (loading saved settings).</summary>
        public void SetWithoutNotify(bool on)
        {
            IsOn = on;
            _slide.TryCancel();
            Apply(on ? 0f : 1f);
        }

        public void Toggle() => Set(!IsOn);

        public void Set(bool on)
        {
            if (on == IsOn) return;
            IsOn = on;
            AudioManager.PlayUi(u => on ? u.toggleOn : u.toggleOff);
            _slide.TryCancel();
            float from = Mathf.InverseLerp(onX, offX, knob.anchoredPosition.x);
            _slide = LMotion.Create(from, on ? 0f : 1f, slideTime)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(this, (t, toggle) => toggle.Apply(t));
            Changed?.Invoke(on);
        }

        /// <summary>t: 0 = ON, 1 = OFF (may overshoot while sliding).</summary>
        void Apply(float t)
        {
            if (knob != null) knob.anchoredPosition = new Vector2(Mathf.LerpUnclamped(onX, offX, t), knob.anchoredPosition.y);
            float c = Mathf.Clamp01(t);
            if (onLabel != null) onLabel.color = Color.Lerp(activeLabel, inactiveLabel, c);
            if (offLabel != null) offLabel.color = Color.Lerp(inactiveLabel, activeLabel, c);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && IsInteractable()) Toggle();
        }

        public void OnSubmit(BaseEventData e)
        {
            if (IsInteractable()) Toggle();
        }

        public override void OnMove(AxisEventData e)
        {
            if (IsInteractable() && e.moveDir == MoveDirection.Left) { Set(true); return; }
            if (IsInteractable() && e.moveDir == MoveDirection.Right) { Set(false); return; }
            base.OnMove(e);
        }

        protected override void OnDestroy()
        {
            _slide.TryCancel();
            base.OnDestroy();
        }
    }
}
