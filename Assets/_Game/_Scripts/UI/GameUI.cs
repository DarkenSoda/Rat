using LitMotion;
using TMPro;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Gameplay UI (prefab GameplayUI): the HUD (cheese counter and timer pills, exposure eye) during play, the tutorial
    /// before a run started from the menu, the lose circle, and the Win / Game Over panels.
    /// Driven entirely by GameRun.StateChanged plus a per-frame read of the timer and cheese count.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [Header("HUD, visible only during play")]
        public CanvasGroup hud;
        public TMP_Text timer;
        public TMP_Text cheese;
        public RectTransform cheesePill;
        public RectTransform timerPill;
        [Tooltip("Seconds left when the timer starts pulsing red")]
        public float hurryTime = 30f;
        public Color timerColor = new(0.42f, 0.17f, 0.11f);
        public Color hurryColor = new(0.86f, 0.22f, 0.13f);

        [Header("Screens")]
        public TutorialPanel tutorial;
        public LoseCircle loseCircle;
        public EndPanel gameOver;
        public EndPanel win;

        GameRun _run;
        int _shownSeconds = -1;
        int _shownCheese = -1;
        MotionHandle _hudFade, _cheesePunch, _timerPulse;

        void Start()
        {
            _run = GameRun.Instance;
            if (_run == null)
            {
                Debug.LogError("GameUI: there is no GameRun in the scene", this);
                enabled = false;
                return;
            }

            _run.StateChanged += OnStateChanged;
            _shownCheese = _run.Delivered;
            hud.alpha = 0f;
            OnStateChanged(_run.State);
        }

        void OnDestroy()
        {
            if (_run != null) _run.StateChanged -= OnStateChanged;
            _hudFade.TryCancel();
            _cheesePunch.TryCancel();
            _timerPulse.TryCancel();
        }

        void Update()
        {
            int seconds = Mathf.CeilToInt(_run.TimeLeft);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                timer.text = $"{seconds / 60:00}:{seconds % 60:00}";
                bool hurry = _run.IsPlaying && seconds <= hurryTime && seconds > 0;
                timer.color = hurry ? hurryColor : timerColor;
                if (hurry) Punch(ref _timerPulse, timerPill, 0.08f);
            }
            if (_run.Delivered != _shownCheese)
            {
                bool delivered = _run.Delivered > _shownCheese;
                _shownCheese = _run.Delivered;
                if (delivered) Punch(ref _cheesePunch, cheesePill, 0.18f);
            }
            cheese.text = $"{_shownCheese}/{_run.cheeseRequired}";
        }

        void OnStateChanged(RunState state)
        {
            SetHud(state == RunState.Playing);

            switch (state)
            {
                case RunState.Intro:
                    // The intro cutscene first (when the scene has one), then the tutorial hands over control.
                    var cutscene = FindFirstObjectByType<IntroCutscene>();
                    if (cutscene != null && cutscene.isActiveAndEnabled) cutscene.Play(() => tutorial.Show(_run, this));
                    else tutorial.Show(_run, this);
                    break;
                case RunState.LoseSequence:
                    loseCircle.Play(_run.FinishLoseSequence);
                    break;
                case RunState.GameOver:
                    gameOver.Show(_run, 0);
                    break;
                case RunState.Won:
                    win.Show(_run, _run.StarsEarned);
                    break;
            }
        }

        void SetHud(bool visible)
        {
            hud.blocksRaycasts = false;
            _hudFade.TryCancel();
            _hudFade = LMotion.Create(hud.alpha, visible ? 1f : 0f, visible ? 0.4f : 0.15f)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(hud, (a, g) => g.alpha = a);
        }

        static void Punch(ref MotionHandle handle, RectTransform target, float strength)
        {
            if (target == null) return;
            handle.TryCancel();
            target.localScale = Vector3.one;
            handle = LMotion.Punch.Create(1f, strength, 0.35f)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(target, (s, t) => t.localScale = new Vector3(s, s, 1f));
        }
    }
}
