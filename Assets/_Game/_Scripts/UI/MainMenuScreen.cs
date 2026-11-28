using LitMotion;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// Main menu: Play, Options (the Settings popup) and Quit (hidden on web). It arrives with a small forward settle
    /// that continues the Title's dive, then the logo drops in and the buttons pop in one after another.
    /// Play always shows the tutorial before the run (SceneFlow.PlayIntroOnNextRun).
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        public RectTransform content;
        public RectTransform logo;
        public Button playButton;
        public Button optionsButton;
        public Button quitButton;
        public SettingsPanel settings;

        CompositeMotionHandle _intro = new();

        void Start()
        {
            playButton.onClick.AddListener(Play);
            optionsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(SceneFlow.Quit);
            quitButton.gameObject.SetActive(SceneFlow.CanQuit);
            settings.Closed += () => UIButtonFeel.Select(optionsButton);
            PlayIntro();
            UIButtonFeel.Select(playButton);
        }

        void OnDestroy() => _intro.Cancel();

        void PlayIntro()
        {
            _intro.Add(LMotion.Create(1.06f, 1f, 0.9f).WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(s => content.localScale = new Vector3(s, s, 1f)));

            Vector2 logoHome = logo.anchoredPosition;
            var logoGroup = Group(logo);
            logoGroup.alpha = 0f;
            _intro.Add(LMotion.Create(0f, 1f, 0.6f).WithDelay(0.15f).WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(t =>
                {
                    logo.anchoredPosition = logoHome + new Vector2(0f, 70f * (1f - t));
                    logoGroup.alpha = Mathf.Clamp01(t * 1.6f);
                }));

            var buttons = new[] { playButton, optionsButton, quitButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                var rect = (RectTransform)buttons[i].transform.parent; // the pop wrapper, so hover scaling stays separate
                var group = Group(rect);
                group.alpha = 0f;
                rect.localScale = Vector3.one * 0.7f;
                _intro.Add(LMotion.Create(0f, 1f, 0.45f).WithDelay(0.35f + i * 0.09f).WithEase(Ease.OutBack)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(t =>
                    {
                        float s = Mathf.LerpUnclamped(0.7f, 1f, t);
                        rect.localScale = new Vector3(s, s, 1f);
                        group.alpha = Mathf.Clamp01(t * 1.5f);
                    }));
            }
        }

        static CanvasGroup Group(Component c) =>
            c.TryGetComponent(out CanvasGroup g) ? g : c.gameObject.AddComponent<CanvasGroup>();

        void Play()
        {
            SceneFlow.PlayIntroOnNextRun = true;
            var transition = SceneTransition.Instance;
            if (transition != null) transition.Load(SceneFlow.Game);
            else SceneManager.LoadScene(SceneFlow.Game);
        }

        void OpenSettings() => settings.Open();
    }
}
