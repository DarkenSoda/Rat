using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// Settings popup: Music and Sound Effects (on/off and volume, saved in AudioPrefs), Language (English only until
    /// localization exists), Back / close, and Quit (hidden on web). Escape or the gamepad's back button closes it.
    /// </summary>
    [RequireComponent(typeof(UIPopup))]
    public class SettingsPanel : MonoBehaviour
    {
        public SegmentedToggle musicToggle;
        public Slider musicSlider;
        public SegmentedToggle sfxToggle;
        public Slider sfxSlider;
        public TMP_Dropdown language;
        public Button backButton;
        public Button closeButton;
        public Button quitButton;

        public event Action Closed;

        UIPopup _popup;
        bool _wired;

        public bool IsOpen => _popup != null && _popup.IsOpen;

        void Awake()
        {
            _popup = GetComponent<UIPopup>();
            Wire();
        }

        void Wire()
        {
            if (_wired) return;
            _wired = true;
            musicToggle.Changed += on => AudioPrefs.MusicOn = on;
            sfxToggle.Changed += on => AudioPrefs.SfxOn = on;
            musicSlider.onValueChanged.AddListener(v => AudioPrefs.MusicVolume = v);
            sfxSlider.onValueChanged.AddListener(v => AudioPrefs.SfxVolume = v);
            backButton.onClick.AddListener(Close);
            closeButton.onClick.AddListener(Close);
            quitButton.onClick.AddListener(SceneFlow.Quit);
            quitButton.gameObject.SetActive(SceneFlow.CanQuit);
        }

        public void Open()
        {
            if (_popup == null) _popup = GetComponent<UIPopup>();
            Wire();
            musicToggle.SetWithoutNotify(AudioPrefs.MusicOn);
            sfxToggle.SetWithoutNotify(AudioPrefs.SfxOn);
            musicSlider.SetValueWithoutNotify(AudioPrefs.MusicVolume);
            sfxSlider.SetValueWithoutNotify(AudioPrefs.SfxVolume);
            language.SetValueWithoutNotify(0);
            _popup.Open();
        }

        public void Close()
        {
            if (!IsOpen) return;
            AudioPrefs.Flush();
            _popup.Close(() => Closed?.Invoke());
        }

        void Update()
        {
            if (!IsOpen || language.IsExpanded) return;
            bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                        || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (back)
            {
                AudioManager.PlayUi(u => u.back);
                Close();
            }
        }
    }
}
