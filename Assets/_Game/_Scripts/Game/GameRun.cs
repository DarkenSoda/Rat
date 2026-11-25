using UnityEngine;

namespace RatGame
{
    public enum RunState { Running, Won, TimeUp }

    /// <summary>
    /// Run timer and cheese count. The timer starts when the scene starts (control is handed over at once until the
    /// intro exists, A-1) and keeps running during homeowner visits. Win and lose screens are not built yet.
    /// </summary>
    public class GameRun : MonoBehaviour
    {
        public static GameRun Instance { get; private set; }

        [Tooltip("Run time in seconds. 7:00 is the confirmed starting value.")]
        public float runTime = 420f;
        public int cheeseRequired = 5;

        public float TimeLeft { get; private set; }
        public int Delivered { get; private set; }
        public RunState State { get; private set; } = RunState.Running;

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
            if (State != RunState.Running) return;

            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                State = RunState.TimeUp;
                Debug.Log("[GameRun] Morning arrived before all cheese was home. Lose sequence is not built yet.");
            }
        }

        public void RegisterDelivery()
        {
            if (State != RunState.Running) return;

            Delivered++;
            if (Delivered >= cheeseRequired)
            {
                State = RunState.Won;
                Debug.Log("[GameRun] All cheese delivered. Win screen is not built yet.");
            }
        }
    }
}
