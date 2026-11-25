using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// HUD (timer, cheese counter, eye) during play, the lose circle, and the end screens.
    /// The main menu does not exist yet, so the end screens only offer Retry / Play Again for now.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [Header("HUD, visible only during play")]
        public GameObject hud;
        public TMP_Text timer;
        public TMP_Text cheese;

        [Header("End")]
        public LoseCircle loseCircle;
        public GameObject gameOverScreen;
        public Button retryButton;
        public GameObject winScreen;
        public Button playAgainButton;

        GameRun _run;
        int _shownSeconds = -1;
        int _shownCheese = -1;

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
            retryButton.onClick.AddListener(_run.Restart);
            playAgainButton.onClick.AddListener(_run.Restart);
            OnStateChanged(_run.State);
        }

        void OnDestroy()
        {
            if (_run != null) _run.StateChanged -= OnStateChanged;
        }

        void Update()
        {
            int seconds = Mathf.CeilToInt(_run.TimeLeft);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                timer.text = $"{seconds / 60}:{seconds % 60:00}";
            }
            if (_run.Delivered != _shownCheese)
            {
                _shownCheese = _run.Delivered;
                cheese.text = $"Cheese {_shownCheese}/{_run.cheeseRequired}";
            }
        }

        void OnStateChanged(RunState state)
        {
            hud.SetActive(state == RunState.Playing);
            gameOverScreen.SetActive(state == RunState.GameOver);
            winScreen.SetActive(state == RunState.Won);

            if (state == RunState.LoseSequence) loseCircle.Play(_run.FinishLoseSequence);
            if (state == RunState.GameOver) Select(retryButton);
            if (state == RunState.Won) Select(playAgainButton);
        }

        static void Select(Button button)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
