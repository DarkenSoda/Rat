using System;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The player's audio settings (Settings screen: Music and Sound Effects, each on/off plus a volume), kept in
    /// PlayerPrefs. These are preferences, not run progress, so they are the only thing the game saves.
    /// </summary>
    public static class AudioPrefs
    {
        const string MusicOnKey = "rat.audio.musicOn";
        const string MusicVolumeKey = "rat.audio.musicVolume";
        const string SfxOnKey = "rat.audio.sfxOn";
        const string SfxVolumeKey = "rat.audio.sfxVolume";

        public static event Action Changed;

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt(MusicOnKey, 1) == 1;
            set { PlayerPrefs.SetInt(MusicOnKey, value ? 1 : 0); Save(); }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f);
            set { PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value)); Save(); }
        }

        public static bool SfxOn
        {
            get => PlayerPrefs.GetInt(SfxOnKey, 1) == 1;
            set { PlayerPrefs.SetInt(SfxOnKey, value ? 1 : 0); Save(); }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxVolumeKey, 0.85f);
            set { PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value)); Save(); }
        }

        /// <summary>Slider position to amplitude. Squaring follows loudness perception better than a straight line.</summary>
        public static float Gain(bool on, float slider) => on ? slider * slider : 0f;

        public static float MusicGain => Gain(MusicOn, MusicVolume);
        public static float SfxGain => Gain(SfxOn, SfxVolume);

        /// <summary>Writes to disk. Called when the settings close; Unity also writes on quit. Dragging a slider does not hit the disk.</summary>
        public static void Flush() => PlayerPrefs.Save();

        static void Save() => Changed?.Invoke();
    }
}
