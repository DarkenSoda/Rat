using System;
using System.Collections;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// A modal panel (Settings, Tutorial, Win, Game Over): the backdrop fades in, the panel pops from slightly small with
    /// an overshoot, then its pieces settle in one after another. Closing reverses it quickly. While open it blocks clicks
    /// behind it and gives keyboard/gamepad focus to its first button.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPopup : MonoBehaviour
    {
        [Tooltip("Optional dim behind the panel; fades with it")]
        public CanvasGroup backdrop;
        [Tooltip("The panel that pops (scaled), usually the artboard's content")]
        public RectTransform panel;
        [Tooltip("Pieces that drop in after the panel, in order (title, rows, buttons)")]
        public RectTransform[] stagger;
        public Selectable firstSelected;
        public float openTime = 0.42f;
        public float closeTime = 0.2f;
        public float staggerStep = 0.06f;
        public bool playSounds = true;

        public bool IsOpen { get; private set; }
        public event Action Opened;
        public event Action Closed;

        CanvasGroup _group;
        CompositeMotionHandle _motions = new();
        Vector2[] _staggerHome;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            if (stagger != null)
            {
                _staggerHome = new Vector2[stagger.Length];
                for (int i = 0; i < stagger.Length; i++) _staggerHome[i] = stagger[i].anchoredPosition;
            }
            if (!IsOpen) HideImmediate();
        }

        void OnDestroy() => _motions.Cancel();

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(OpenRoutine());
        }

        public void Close(Action done = null)
        {
            if (!IsOpen) { done?.Invoke(); return; }
            IsOpen = false;
            StopAllCoroutines();
            StartCoroutine(CloseRoutine(done));
        }

        public void HideImmediate()
        {
            _motions.Cancel();
            if (_group == null) _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            IsOpen = false;
            gameObject.SetActive(false);
        }

        IEnumerator OpenRoutine()
        {
            _motions.Cancel();
            if (playSounds) AudioManager.PlayUi(u => u.popupOpen);
            _group.blocksRaycasts = true;
            _group.interactable = false;

            Tween(_group.alpha, 1f, openTime * 0.6f, Ease.OutSine, a => _group.alpha = a);
            if (backdrop != null) { backdrop.alpha = 0f; Tween(0f, 1f, openTime * 0.8f, Ease.OutSine, a => backdrop.alpha = a); }
            if (panel != null)
            {
                panel.localScale = Vector3.one * 0.82f;
                Tween(0.82f, 1f, openTime, Ease.OutBack, s => panel.localScale = new Vector3(s, s, 1f));
            }
            if (stagger != null)
            {
                for (int i = 0; i < stagger.Length; i++)
                {
                    var piece = stagger[i];
                    var home = _staggerHome[i];
                    if (!piece.TryGetComponent(out CanvasGroup group)) group = piece.gameObject.AddComponent<CanvasGroup>();
                    group.alpha = 0f;
                    piece.anchoredPosition = home + new Vector2(0f, 60f);
                    float delay = openTime * 0.35f + i * staggerStep;
                    _motions.Add(LMotion.Create(0f, 1f, 0.32f).WithDelay(delay).WithEase(Ease.OutCubic)
                        .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                        .Bind(t =>
                        {
                            group.alpha = t;
                            piece.anchoredPosition = home + new Vector2(0f, 60f * (1f - t));
                        }));
                }
            }

            float total = openTime + (stagger != null ? openTime * 0.35f + stagger.Length * staggerStep : 0f);
            yield return new WaitForSecondsRealtime(Mathf.Min(total, openTime));
            _group.interactable = true;
            if (firstSelected != null) UIButtonFeel.Select(firstSelected);
            Opened?.Invoke();
        }

        IEnumerator CloseRoutine(Action done)
        {
            _motions.Cancel();
            if (playSounds) AudioManager.PlayUi(u => u.popupClose);
            _group.interactable = false;
            Tween(_group.alpha, 0f, closeTime, Ease.InSine, a => _group.alpha = a);
            if (panel != null) Tween(panel.localScale.x, 0.9f, closeTime, Ease.InBack, s => panel.localScale = new Vector3(s, s, 1f));
            yield return new WaitForSecondsRealtime(closeTime);
            _group.blocksRaycasts = false;
            gameObject.SetActive(false);
            Closed?.Invoke();
            done?.Invoke();
        }

        void Tween(float from, float to, float time, Ease ease, Action<float> apply)
        {
            _motions.Add(LMotion.Create(from, to, time).WithEase(ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale).Bind(apply));
        }
    }
}
