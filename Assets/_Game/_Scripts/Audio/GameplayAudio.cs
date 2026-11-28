using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Run-level sounds, driven by GameRun (GAME_DESIGN section 15): a chime and a nibble for each delivered cheese,
    /// clock ticks over the last seconds, the caught sting or the morning cue when a run is lost, the win jingle, and
    /// the game over stinger when that panel appears.
    /// </summary>
    public class GameplayAudio : MonoBehaviour
    {
        [Header("Run")]
        public SfxCue cheeseDelivered;
        public SfxCue nibble;
        public SfxCue tick;
        public SfxCue tock;
        [Tooltip("Ticks play over the last this many seconds")]
        public float tickFrom = 30f;
        public SfxCue caught;
        public SfxCue morning;
        [Tooltip("Played softly under the morning cue")]
        public SfxCue morningBirds;
        public SfxCue win;
        public SfxCue lose;

        GameRun _run;
        int _delivered;
        int _lastTick = -1;

        void Start()
        {
            _run = GameRun.Instance;
            if (_run == null) return;
            _run.StateChanged += OnState;
            _delivered = _run.Delivered;
        }

        void OnDestroy()
        {
            if (_run != null) _run.StateChanged -= OnState;
        }

        void Update()
        {
            if (_run == null) return;
            var audio = AudioManager.Instance;
            if (audio == null) return;

            if (_run.Delivered > _delivered)
            {
                audio.Play(cheeseDelivered);
                audio.Play(nibble, 0.8f);
            }
            _delivered = _run.Delivered;

            if (_run.IsPlaying && _run.TimeLeft <= tickFrom)
            {
                int second = Mathf.CeilToInt(_run.TimeLeft);
                if (second != _lastTick && second > 0)
                {
                    _lastTick = second;
                    // Tick-tock, a little louder in the final ten seconds.
                    audio.Play(second % 2 == 0 ? tick : tock, second <= 10 ? 1f : 0.7f);
                }
            }
        }

        void OnState(RunState state)
        {
            var audio = AudioManager.Instance;
            if (audio == null) return;
            switch (state)
            {
                case RunState.LoseSequence:
                    audio.Duck(0.15f, 0.4f);
                    if (_run.End == RunEnd.Morning) { audio.Play(morning); audio.Play(morningBirds); }
                    else audio.Play(caught);
                    break;
                case RunState.GameOver:
                    audio.Play(lose);
                    break;
                case RunState.Won:
                    audio.Duck(0.3f, 0.3f);
                    audio.Play(win);
                    break;
            }
        }
    }
}
