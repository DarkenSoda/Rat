using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RatGame
{
    public enum RunState { Playing, Won, LoseSequence, GameOver }
    public enum RunEnd { None, AllCheeseHome, Caught, Morning }

    /// <summary>
    /// Game flow for one run. The only thing that ends a run: the timer, the terrier and exposure report here, the first
    /// report wins and later ones are ignored. The timer starts when control is handed over (the scene start until the
    /// intro exists, A-1) and keeps running during homeowner visits.
    /// </summary>
    public class GameRun : MonoBehaviour
    {
        public static GameRun Instance { get; private set; }

        [Tooltip("Run time in seconds. 7:00 is the confirmed starting value.")]
        public float runTime = 420f;
        public int cheeseRequired = 5;

        public float TimeLeft { get; private set; }
        public int Delivered { get; private set; }
        public RunState State { get; private set; } = RunState.Playing;
        public RunEnd End { get; private set; } = RunEnd.None;
        public bool IsPlaying => State == RunState.Playing;

        public event Action<RunState> StateChanged;

        void Awake()
        {
            Instance = this;
            TimeLeft = runTime;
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

        /// <summary>Retry and Play Again: a full restart with a fresh timer and all cheese back in place.</summary>
        public void Restart()
        {
            if (State == RunState.Won || State == RunState.GameOver)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
