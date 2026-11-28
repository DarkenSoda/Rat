using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RatGame
{
    /// <summary>Intro: before control is handed over (the tutorial now, the intro camera later). Added last so existing values keep their numbers.</summary>
    public enum RunState { Playing, Won, LoseSequence, GameOver, Intro }
    public enum RunEnd { None, AllCheeseHome, Caught, Morning }

    /// <summary>
    /// Game flow for one run. The only thing that ends a run: the timer, the terrier and exposure report here, the first
    /// report wins and later ones are ignored. The timer starts when control is handed over (A-1): at the scene start, or
    /// after the tutorial when the run was started from the main menu (Intro state). It keeps running during homeowner visits.
    /// Scene changes go through SceneTransition.
    /// </summary>
    public class GameRun : MonoBehaviour
    {
        public static GameRun Instance { get; private set; }

        [Tooltip("Run time in seconds. 7:00 is the confirmed starting value.")]
        public float runTime = 420f;
        public int cheeseRequired = 5;

        [Header("Win stars, by time left")]
        [Tooltip("Seconds left at the last delivery for 3 stars")]
        public float threeStarTimeLeft = 180f;
        [Tooltip("Seconds left at the last delivery for 2 stars; any win earns at least 1")]
        public float twoStarTimeLeft = 90f;

        public float TimeLeft { get; private set; }
        public int Delivered { get; private set; }
        public RunState State { get; private set; } = RunState.Playing;
        public RunEnd End { get; private set; } = RunEnd.None;
        public bool IsPlaying => State == RunState.Playing;

        /// <summary>Stars on the win screen: 3, 2 or 1 by time left at the fifth delivery. No stars without a win.</summary>
        public int StarsEarned => State != RunState.Won ? 0
            : TimeLeft >= threeStarTimeLeft ? 3
            : TimeLeft >= twoStarTimeLeft ? 2 : 1;

        public event Action<RunState> StateChanged;

        void Awake()
        {
            Instance = this;
            TimeLeft = runTime;
            if (SceneFlow.PlayIntroOnNextRun) State = RunState.Intro;
            SceneFlow.PlayIntroOnNextRun = false;
        }

        void Start()
        {
            // Rat input starts locked during the intro; BeginPlay hands it over.
            if (State == RunState.Intro) FindFirstObjectByType<RatInput>()?.Lock();
        }

        /// <summary>The tutorial is done: control and the timer start together (A-1).</summary>
        public void BeginPlay()
        {
            if (State != RunState.Intro) return;
            var input = FindFirstObjectByType<RatInput>();
            if (input != null) input.Unlock();
            SetState(RunState.Playing);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!IsPlaying) return;

            TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
            if (TimeLeft <= 0f) EndRun(RunState.LoseSequence, RunEnd.Morning);
        }

        public void RegisterDelivery()
        {
            if (!IsPlaying) return;

            Delivered++;
            if (Delivered >= cheeseRequired) EndRun(RunState.Won, RunEnd.AllCheeseHome);
        }

        /// <summary>The rat was exposed for too long while the kitchen lights were on.</summary>
        public void ReportCaught()
        {
            if (IsPlaying) EndRun(RunState.LoseSequence, RunEnd.Caught);
        }

        /// <summary>The lose circle has closed and the screen is black.</summary>
        public void FinishLoseSequence()
        {
            if (State == RunState.LoseSequence) SetState(RunState.GameOver);
        }

        /// <summary>Retry: a full restart with a fresh timer and all cheese back in place, no tutorial.</summary>
        public void Restart()
        {
            if (State != RunState.Won && State != RunState.GameOver) return;
            if (SceneTransition.Instance != null) SceneTransition.Instance.Reload();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Home: back to the main menu.</summary>
        public void ReturnToMenu()
        {
            if (State != RunState.Won && State != RunState.GameOver) return;
            if (SceneTransition.Instance != null) SceneTransition.Instance.Load(SceneFlow.MainMenu);
            else SceneManager.LoadScene(SceneFlow.MainMenu);
        }

        void EndRun(RunState state, RunEnd end)
        {
            End = end;
            var input = FindFirstObjectByType<RatInput>();
            if (input != null) input.Lock();
            Debug.Log($"[GameRun] Run ended: {end}");
            SetState(state);
        }

        void SetState(RunState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
