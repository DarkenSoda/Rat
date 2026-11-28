using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The music a scene wants. Scenes that name the same track (Title and Main Menu) keep it playing through the
    /// transition; a different track crossfades in. The music duck is reset when a scene starts.
    /// </summary>
    public class SceneMusic : MonoBehaviour
    {
        public AudioClip track;
        public float fadeTime = 2f;

        void Start()
        {
            var audio = AudioManager.Instance;
            if (audio == null) return;
            audio.Duck(1f, 0.3f);
            audio.PlayMusic(track, fadeTime);
        }
    }
}
