using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// The Win and Game Over panels: level line, message, stars (win only: earned by time left, GameRun.StarsEarned),
    /// Home (main menu) and Retry (a fresh run without the tutorial).
    /// </summary>
    [RequireComponent(typeof(UIPopup))]
    public class EndPanel : MonoBehaviour
    {
        public TMP_Text levelText;
        public StarRow stars;
        public Button homeButton;
        public Button retryButton;

        bool _chosen;
        GameRun _run;

        public void Show(GameRun run, int earnedStars)
        {
            _chosen = false;
            if (_run == null)
            {
                homeButton.onClick.AddListener(() => Choose(() => _run.ReturnToMenu()));
                retryButton.onClick.AddListener(() => Choose(() => _run.Restart()));
            }
            _run = run;
            if (levelText != null) levelText.text = "Level 1";
            GetComponent<UIPopup>().Open();
            if (stars != null) stars.Show(earnedStars);
        }

        /// <summary>One choice only: a second click while the transition starts is ignored.</summary>
        void Choose(System.Action action)
        {
            if (_chosen) return;
            _chosen = true;
            action();
        }
    }
}
