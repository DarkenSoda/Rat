using System.Collections;
using LitMotion;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// Title screen and the dive into the rat hole (docs/UI_IMPLEMENTATION.md, "Title to Main Menu").
    /// Pressing Start is the only input. The Main Menu starts loading at once; meanwhile one continuous motion plays:
    /// Start and the logo get out of the way, the arch zooms toward the hole with an accelerating ease while the hole drifts
    /// to the exact centre, and the screen fades to black while the zoom is still speeding up. The menu then fades in
    /// with a small settle, so the forward movement carries on. Further presses are ignored.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        public Button startButton;
        [Tooltip("Start button, its shadow and the sparkle")]
        public CanvasGroup startGroup;
        public RectTransform startGroupRect;
        public RectTransform sparkle;
        public CanvasGroup logoGroup;
        public RectTransform logo;
        [Tooltip("Arch and mouse: everything that zooms. Full-screen, pivot in the middle")]
        public RectTransform zoomRoot;
        [Tooltip("The 1920 x 1080 board holding the arch (scaled to cover the screen); holeCenter is in its pixels")]
        public RectTransform archBoard;

        [Header("Dive")]
        [Tooltip("Centre of the hole's opening relative to the board centre, in arch pixels (y up)")]
        public Vector2 holeCenter = new(-30f, -60f);
        public float zoomScale = 2.8f;
        public float zoomDelay = 0.1f;
        public float zoomTime = 2.0f;
        [Tooltip("When the fade to black starts, after the press")]
        public float fadeStart = 1.45f;
        public float fadeTime = 0.55f;

        bool _started;
        CompositeMotionHandle _idle = new();
        CompositeMotionHandle _dive = new();

        void Start()
        {
            startButton.onClick.AddListener(Begin);
            UIButtonFeel.Select(startButton);
            PlayIdle();
        }

        void OnDestroy()
        {
            _idle.Cancel();
            _dive.Cancel();
        }

        /// <summary>A slow breathing on Start, a wiggle on the sparkle and a gentle bob on the logo: alive, not busy.</summary>
        void PlayIdle()
        {
            Vector3 sparkleAngles = sparkle.localEulerAngles;
            _idle.Add(LMotion.Create(-4f, 4f, 0.9f).WithEase(Ease.InOutSine).WithLoops(-1, LoopType.Yoyo)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(a => sparkle.localEulerAngles = sparkleAngles + new Vector3(0f, 0f, a)));
            _idle.Add(LMotion.Create(1f, 1.025f, 1.3f).WithEase(Ease.InOutSine).WithLoops(-1, LoopType.Yoyo)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(s => startGroupRect.localScale = new Vector3(s, s, 1f)));
            Vector2 logoHome = logo.anchoredPosition;
            _idle.Add(LMotion.Create(0f, 8f, 1.8f).WithEase(Ease.InOutSine).WithLoops(-1, LoopType.Yoyo)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(y => logo.anchoredPosition = logoHome + new Vector2(0f, y)));
        }

        void Begin()
        {
            if (_started) return;
            var transition = SceneTransition.Instance;
            if (transition == null)
            {
                _started = true;
                SceneManager.LoadScene(SceneFlow.MainMenu);
                return;
            }
            // Refused while the game's opening fade is still running: the press is simply ignored and Start stays live.
            _started = transition.Load(SceneFlow.MainMenu, Dive);
        }

        IEnumerator Dive()
        {
            _idle.Cancel();
            AudioManager.PlayUi(u => u.dive);

            // Start and the logo clear the way (0 - 0.45 s).
            float startScale = startGroupRect.localScale.x;
            _dive.Add(LMotion.Create(0f, 1f, 0.38f).WithEase(Ease.InBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(t =>
                {
                    float s = Mathf.LerpUnclamped(startScale, 0.55f, t);
                    startGroupRect.localScale = new Vector3(s, s, 1f);
                    startGroup.alpha = 1f - Mathf.Clamp01(t);
                }));
            Vector2 logoFrom = logo.anchoredPosition;
            _dive.Add(LMotion.Create(0f, 1f, 0.45f).WithEase(Ease.InCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(t =>
                {
                    logo.anchoredPosition = logoFrom + new Vector2(0f, 90f * t);
                    float s = 1f + 0.12f * t;
                    logo.localScale = new Vector3(s, s, 1f);
                    logoGroup.alpha = 1f - t;
                }));

            Vector2 hole = holeCenter * (archBoard != null ? archBoard.localScale.x : 1f);

            // The arch zooms into the hole. Scale accelerates (t^2.4: moving from the first frame, then gathering speed);
            // the offset that brings the hole to the centre follows a softer curve, so the view "turns" toward the hole
            // early and then pushes straight in. The frame leaves the screen as the fade reaches black.
            _dive.Add(LMotion.Create(0f, 1f, zoomTime).WithDelay(zoomDelay).WithEase(Ease.Linear)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(t =>
                {
                    float push = Mathf.Pow(t, 2.4f);
                    float aim = EaseUtility.Evaluate(t, Ease.InOutSine);
                    float s = Mathf.Lerp(1f, zoomScale, push);
                    zoomRoot.localScale = new Vector3(s, s, 1f);
                    zoomRoot.anchoredPosition = -hole * s * aim;
                }));

            yield return new WaitForSecondsRealtime(fadeStart);
            yield return SceneTransition.Instance.FadeOut(fadeTime, Ease.InSine);
        }
    }
}
