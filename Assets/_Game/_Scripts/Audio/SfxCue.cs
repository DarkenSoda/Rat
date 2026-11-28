using UnityEngine;

namespace RatGame
{
    /// <summary>Which settings slider a sound follows. Everything except music is "Sound Effects" in the settings.</summary>
    public enum AudioBus { Sfx, Ui, Ambience }

    /// <summary>
    /// One sound event: a set of interchangeable clips plus how to play them. Gameplay code asks AudioManager to play a
    /// cue, never a clip, so a sound can be swapped or retuned in its asset without touching code.
    /// Cooldown and voice limit stop the same event from stacking up when it is triggered many times at once.
    /// </summary>
    [CreateAssetMenu(menuName = "Rat/Audio/Sfx Cue", fileName = "Cue_")]
    public class SfxCue : ScriptableObject
    {
        public AudioClip[] clips;
        public AudioBus bus = AudioBus.Sfx;

        [Header("Level")]
        [Range(0f, 1f)] public float volume = 0.8f;
        [Range(0f, 0.5f)] public float volumeJitter = 0.05f;
        [Range(0.25f, 2f)] public float pitch = 1f;
        [Range(0f, 0.5f)] public float pitchJitter = 0.04f;

        [Header("Space")]
        [Tooltip("0 = plain 2D (UI, music stingers), 1 = fully positional in the kitchen")]
        [Range(0f, 1f)] public float spatialBlend;
        public float minDistance = 3f;
        public float maxDistance = 30f;

        [Header("Repeats")]
        [Tooltip("Seconds before this cue may play again; earlier requests are dropped")]
        public float cooldown = 0.05f;
        [Tooltip("At most this many copies at once; the oldest is cut for a new one")]
        [Range(1, 16)] public int maxVoices = 3;
        public bool loop;
        [Tooltip("Alternate between the first and second half of the clips (left foot, right foot), random within each half")]
        public bool alternate;

        public bool IsEmpty => clips == null || clips.Length == 0;
    }
}
