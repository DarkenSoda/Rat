using UnityEngine;

namespace RatGame
{
    /// <summary>The shared interface sounds, so every button and popup sounds the same without wiring each one.</summary>
    [CreateAssetMenu(menuName = "Rat/Audio/UI Sounds", fileName = "UiSounds")]
    public class UiSounds : ScriptableObject
    {
        public SfxCue hover;
        public SfxCue click;
        public SfxCue back;
        [Tooltip("Buttons that start something: Start, Play, Retry, Got it")]
        public SfxCue confirm;
        public SfxCue toggleOn;
        public SfxCue toggleOff;
        public SfxCue sliderTick;
        public SfxCue popupOpen;
        public SfxCue popupClose;
        [Tooltip("Title screen dive into the rat hole")]
        public SfxCue dive;
        [Tooltip("Win screen stars, in order: each star has its own, rising chime")]
        public SfxCue[] stars;
    }
}
