using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// The tutorial shown before a run started from the main menu (GameRun's Intro state): find the cheese, beat the time,
    /// stay hidden. It opens once the scene has faded in; "Got it!" closes it and hands control to the player.
    /// The run time in the text comes from GameRun, so it always matches the real timer.
    /// </summary>
    [RequireComponent(typeof(UIPopup))]
    public class TutorialPanel : MonoBehaviour
    {
        public Button gotItButton;
        [Tooltip("\"Collect the cheese before the {minutes} minutes run out!\"")]
        public TMP_Text timeText;
        [Tooltip("Clock readout drawn over the illustration")]
        public TMP_Text clockText;

        GameRun _run;
        bool _wired;

        UIPopup Popup => GetComponent<UIPopup>();

        /// <param name="host">An active object to run the wait on (this panel is inactive until it opens).</param>
        public void Show(GameRun run, MonoBehaviour host)
        {
            _run = run;
            if (!_wired)
            {
                _wired = true;
                gotItButton.onClick.AddListener(GotIt);
            }
            int minutes = Mathf.RoundToInt(run.runTime / 60f);
            if (timeText != null) timeText.text = $"Collect the cheese before\nthe {minutes} minutes run out!";
            if (clockText != null)
            {
                int seconds = Mathf.CeilToInt(run.runTime);
                clockText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
            host.StartCoroutine(OpenWhenRevealed());
        }

        IEnumerator OpenWhenRevealed()
        {
            while (SceneTransition.Instance != null && SceneTransition.Instance.IsBusy) yield return null;
            yield return new WaitForSecondsRealtime(0.15f);
            Popup.Open();
        }

        void GotIt()
        {
            if (!Popup.IsOpen) return; // one press only
            Popup.Close(() => _run.BeginPlay());
        }
    }
}
