using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// The shared feel of every button (docs/UI_IMPLEMENTATION.md, "Button states"): it grows a little when hovered or
    /// selected with keyboard/gamepad, squashes when pressed and springs back, and fades to half when disabled. An optional
    /// highlight sprite (the cream art of the main menu) shows in the same states.
    /// Selection only shows while the player uses keyboard or gamepad, so a mouse player sees every button at rest as
    /// designed even though one is selected for navigation. Plays the hover and click sounds from AudioManager's UiSounds.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        public enum Sound { Click, Back, Confirm, None }

        [Tooltip("What grows and squashes; this object if empty")]
        public RectTransform target;
        public float hoverScale = 1.05f;
        public float pressScale = 0.93f;
        public float disabledAlpha = 0.5f;
        public Sound clickSound = Sound.Click;
        [Tooltip("Optional: image whose sprite swaps to the highlight while hovered, pressed or keyboard-selected")]
        public Image swapImage;
        public Sprite highlightSprite;

        /// <summary>True after a keyboard/gamepad press, false after the mouse moves. Selection is only shown when true.</summary>
        public static bool NavigationMode { get; private set; }
        static int _modeFrame = -1;

        /// <summary>Set while code moves the selection, so programmatic selection makes no hover sound.</summary>
        public static bool SilentSelect;

        Selectable _selectable;
        CanvasGroup _group;
        MotionHandle _scale;
        bool _hover, _pressed, _selected, _interactable = true, _shownMode;
        Vector3 _baseScale;
        Sprite _normalSprite;

        void Awake()
        {
            _selectable = GetComponent<Selectable>();
            if (target == null) target = (RectTransform)transform;
            _baseScale = target.localScale;
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            if (_selectable is Button button) button.onClick.AddListener(PlayClick);
            if (swapImage != null) _normalSprite = swapImage.sprite;
            _interactable = !_selectable.interactable;
            Update();
        }

        void OnDisable()
        {
            _scale.TryCancel();
            _hover = _pressed = _selected = false;
            if (target != null) target.localScale = _baseScale;
        }

        void Update()
        {
            UpdateNavigationMode();
            // The disabled look follows the button's own flag only: a popup that is briefly non-interactable while it
            // animates must not flash its buttons half-transparent.
            bool interactable = _selectable.interactable;
            if (interactable == _interactable && _shownMode == NavigationMode) return;
            _interactable = interactable;
            _shownMode = NavigationMode;
            _group.alpha = interactable ? 1f : disabledAlpha;
            Refresh();
        }

        static void UpdateNavigationMode()
        {
            if (_modeFrame == Time.frameCount) return;
            _modeFrame = Time.frameCount;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame))
                NavigationMode = false;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame
                                     || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame
                                     || keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                NavigationMode = true;
            var pad = Gamepad.current;
            if (pad != null && (pad.dpad.ReadValue().sqrMagnitude > 0.25f || pad.leftStick.ReadValue().sqrMagnitude > 0.25f
                                || pad.buttonSouth.wasPressedThisFrame))
                NavigationMode = true;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            _hover = true;
            if (_selectable.IsInteractable()) AudioManager.PlayUi(u => u.hover);
            Refresh();
        }

        public void OnPointerExit(PointerEventData e) { _hover = false; _pressed = false; Refresh(); }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) { _pressed = true; Refresh(); } }
        public void OnPointerUp(PointerEventData e) { _pressed = false; Refresh(); }

        public void OnSelect(BaseEventData e)
        {
            _selected = true;
            // Pointer hover already played the sound; keyboard/gamepad moves play it here.
            if (_selectable.IsInteractable() && !SilentSelect && !(e is PointerEventData) && !_hover) AudioManager.PlayUi(u => u.hover);
            Refresh();
        }

        public void OnDeselect(BaseEventData e) { _selected = false; Refresh(); }

        /// <summary>Keyboard/gamepad submit: a quick squash so the press reads like a click.</summary>
        public void OnSubmit(BaseEventData e)
        {
            if (!_selectable.IsInteractable()) return;
            _scale.TryCancel();
            float rest = (_hover || (_selected && NavigationMode)) ? hoverScale : 1f;
            _scale = LMotion.Create(pressScale, rest, 0.22f)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(this, (s, feel) => feel.target.localScale = feel._baseScale * s);
        }

        void PlayClick()
        {
            if (clickSound == Sound.Click) AudioManager.PlayUi(u => u.click);
            else if (clickSound == Sound.Back) AudioManager.PlayUi(u => u.back);
            else if (clickSound == Sound.Confirm) AudioManager.PlayUi(u => u.confirm);
        }

        void Refresh()
        {
            if (target == null) return;
            bool lit = _selectable.IsInteractable() && (_pressed || _hover || (_selected && NavigationMode));
            if (swapImage != null && highlightSprite != null) swapImage.sprite = lit ? highlightSprite : _normalSprite;
            float goal = !_interactable ? 1f : _pressed ? pressScale : lit ? hoverScale : 1f;
            float from = target.localScale.x / Mathf.Max(0.0001f, _baseScale.x);
            _scale.TryCancel();
            if (!isActiveAndEnabled) { target.localScale = _baseScale * goal; return; }
            _scale = LMotion.Create(from, goal, _pressed ? 0.08f : 0.16f)
                .WithEase(_pressed ? Ease.OutQuad : Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(this, (s, feel) => feel.target.localScale = feel._baseScale * s);
        }

        /// <summary>Selects a button for keyboard/gamepad without the hover sound.</summary>
        public static void Select(Selectable selectable)
        {
            if (selectable == null || EventSystem.current == null) return;
            SilentSelect = true;
            EventSystem.current.SetSelectedGameObject(selectable.gameObject);
            SilentSelect = false;
        }
    }
}
