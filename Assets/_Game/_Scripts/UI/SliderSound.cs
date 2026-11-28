using UnityEngine;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// Soft ticks while a slider moves: one tick per tenth of its range, at most every 50 ms, with the pitch rising
    /// with the value, so dragging the cheese handle feels like notches without becoming a buzz.
    /// </summary>
    [RequireComponent(typeof(Slider))]
    public class SliderSound : MonoBehaviour
    {
        [Range(2, 40)] public int steps = 10;
        public float minInterval = 0.05f;

        Slider _slider;
        int _lastStep = -1;
        float _lastTick = -1f;

        void Awake()
        {
            _slider = GetComponent<Slider>();
            _slider.onValueChanged.AddListener(OnChanged);
        }

        void OnEnable() => _lastStep = Step(_slider != null ? _slider.normalizedValue : 0f);

        int Step(float normalized) => Mathf.RoundToInt(normalized * steps);

        void OnChanged(float _)
        {
            int step = Step(_slider.normalizedValue);
            if (step == _lastStep) return;
            _lastStep = step;
            if (Time.unscaledTime - _lastTick < minInterval) return;
            _lastTick = Time.unscaledTime;
            AudioManager.PlayUi(u => u.sliderTick, 0.85f + 0.35f * _slider.normalizedValue);
        }
    }
}
