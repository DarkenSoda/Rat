using System;
using System.Collections;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace RatGame
{
    /// <summary>
    /// Every scene change goes through here, so they all look the same: input is blocked, the next scene starts loading
    /// at once, the screen fades to a warm near-black (or a screen plays its own outro, like the Title's rat-hole dive),
    /// the new scene is switched in while the screen is black, then it fades back in. A request made while one is running
    /// is ignored, so double clicks cannot stack loads. Lives on RatSystems, which survives scene loads.
    /// Times are unscaled, so a paused game still transitions.
    /// </summary>
    public class SceneTransition : MonoBehaviour
    {
        public static SceneTransition Instance { get; private set; }

        [Tooltip("Full-screen fade; also blocks pointer input while a transition runs")]
        public CanvasGroup fade;
        public float fadeOutTime = 0.45f;
        public float fadeInTime = 0.6f;
        [Tooltip("Fade-in when the game starts")]
        public float bootFadeInTime = 0.8f;

        public bool IsBusy { get; private set; }

        /// <summary>A transition started: (target scene). Audio uses it for the whoosh and the music change.</summary>
        public event Action<string> Started;
        /// <summary>The new scene is active and the screen is about to fade in.</summary>
        public event Action Revealing;
        /// <summary>The fade-in finished and input is back.</summary>
        public event Action Finished;

        MotionHandle _fade;

        void Awake()
        {
            Instance = this;
            fade.alpha = 1f;
            fade.blocksRaycasts = true;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        IEnumerator Start()
        {
            // The first scene was loaded by Unity, not by Load: reveal it the same way.
            IsBusy = true;
            yield return null;
            Revealing?.Invoke();
            yield return FadeTo(0f, bootFadeInTime, Ease.OutSine);
            EndTransition();
        }

        /// <summary>Change scene. Returns false if a transition is already running.</summary>
        /// <param name="outro">Optional animation that replaces the default fade-out. It must end on a black screen,
        /// or the default fade finishes the job.</param>
        public bool Load(string scene, Func<IEnumerator> outro = null)
        {
            if (IsBusy) return false;
            StartCoroutine(Run(scene, outro));
            return true;
        }

        public bool Reload() => Load(SceneManager.GetActiveScene().name);

        /// <summary>Fade to black without changing scene (for outros that want the overlay mid-animation).</summary>
        public IEnumerator FadeOut(float time, Ease ease = Ease.InOutSine) => FadeTo(1f, time, ease);

        IEnumerator Run(string scene, Func<IEnumerator> outro)
        {
            IsBusy = true;
            fade.blocksRaycasts = true;
            SetSceneInput(false);
            Started?.Invoke(scene);

            var load = SceneManager.LoadSceneAsync(scene);
            load.allowSceneActivation = false;

            if (outro != null) yield return outro();
            if (fade.alpha < 1f) yield return FadeTo(1f, outro != null ? 0.15f : fadeOutTime, Ease.InOutSine);

            while (load.progress < 0.9f) yield return null;
            load.allowSceneActivation = true;
            while (!load.isDone) yield return null;

            yield return null; // let the new scene's Start run before it shows
            Revealing?.Invoke();
            yield return FadeTo(0f, fadeInTime, Ease.OutSine);
            EndTransition();
        }

        void EndTransition()
        {
            fade.blocksRaycasts = false;
            IsBusy = false;
            Finished?.Invoke();
        }

        IEnumerator FadeTo(float target, float time, Ease ease)
        {
            _fade.TryCancel();
            if (time <= 0f || Mathf.Approximately(fade.alpha, target))
            {
                fade.alpha = target;
                yield break;
            }
            _fade = LMotion.Create(fade.alpha, target, time)
                .WithEase(ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAlpha(fade);
            yield return _fade.ToYieldInstruction();
        }

        /// <summary>Keyboard and gamepad submit would still reach buttons under the fade: switch the scene's UI input off.</summary>
        static void SetSceneInput(bool on)
        {
            if (EventSystem.current != null) EventSystem.current.enabled = on;
        }
    }
}
