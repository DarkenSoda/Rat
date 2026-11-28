using System.Collections.Generic;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Plays every sound in the game (docs/GAMEPLAY_SYSTEMS.md, "Audio"). Lives on RatSystems for the whole session.
    /// Sound effects come from a fixed pool of AudioSources; each SfxCue's cooldown and voice limit are enforced here,
    /// so a burst of identical events never stacks into a wall of noise. Music runs on two sources that crossfade, so
    /// the same track carries on across scenes and a new one blends in. Volumes follow AudioPrefs (the Settings screen).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public UiSounds ui;
        [Range(8, 48)] public int voices = 24;
        [Tooltip("Music level before the player's volume setting")]
        [Range(0f, 1f)] public float musicLevel = 0.55f;
        [Tooltip("Ambience level before the player's volume setting")]
        [Range(0f, 1f)] public float ambienceLevel = 1f;
        [Tooltip("Debug: log every cue that plays or is dropped (cooldown / voice limit)")]
        public bool logPlays;

        class Voice
        {
            public AudioSource source;
            public SfxCue cue;
            public float baseVolume;
            public float startedAt;
            public Transform follow;
        }

        readonly List<Voice> _voices = new();
        readonly Dictionary<SfxCue, float> _lastPlayed = new();
        readonly Dictionary<SfxCue, int> _lastClip = new();

        AudioSource[] _music;
        int _activeMusic;
        float[] _musicFade = { 0f, 0f };
        float[] _musicFadeTarget = { 0f, 0f };
        float _musicFadeSpeed = 1f;
        float _duck = 1f, _duckTarget = 1f, _duckSpeed = 1f;
        float _sfxGain, _musicGain;

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < voices; i++)
            {
                var go = new GameObject($"Voice {i:00}");
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.dopplerLevel = 0f;
                source.rolloffMode = AudioRolloffMode.Linear;
                _voices.Add(new Voice { source = source });
            }

            _music = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"Music {i}");
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.priority = 0;
                _music[i] = source;
            }

            ReadPrefs();
            AudioPrefs.Changed += ReadPrefs;
        }

        void OnDestroy()
        {
            AudioPrefs.Changed -= ReadPrefs;
            if (Instance == this) Instance = null;
        }

        void ReadPrefs()
        {
            _sfxGain = AudioPrefs.SfxGain;
            _musicGain = AudioPrefs.MusicGain;
            foreach (var v in _voices)
                if (v.cue != null && v.source.isPlaying) v.source.volume = v.baseVolume * BusGain(v.cue.bus);
        }

        float BusGain(AudioBus bus) => bus == AudioBus.Ambience ? _sfxGain * ambienceLevel : _sfxGain;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _duck = Mathf.MoveTowards(_duck, _duckTarget, _duckSpeed * dt);
            for (int i = 0; i < 2; i++)
            {
                _musicFade[i] = Mathf.MoveTowards(_musicFade[i], _musicFadeTarget[i], _musicFadeSpeed * dt);
                _music[i].volume = _musicFade[i] * musicLevel * _musicGain * _duck;
                if (_musicFade[i] <= 0f && _musicFadeTarget[i] <= 0f && _music[i].isPlaying) _music[i].Stop();
            }

            foreach (var v in _voices)
            {
                if (v.cue == null) continue;
                if (!v.source.isPlaying) { v.cue = null; v.follow = null; continue; }
                if (v.follow != null) v.source.transform.position = v.follow.position;
            }
        }

        // ---- sound effects ------------------------------------------------------------------------------

        /// <summary>Plays a 2D cue (or a 3D one at the listener). Returns null if the cue was dropped.</summary>
        public AudioSource Play(SfxCue cue, float volumeScale = 1f, float pitchScale = 1f) =>
            Start(cue, null, null, volumeScale, pitchScale);

        /// <summary>Plays a cue at a world position (uses the cue's spatial blend).</summary>
        public AudioSource PlayAt(SfxCue cue, Vector3 position, float volumeScale = 1f, float pitchScale = 1f) =>
            Start(cue, position, null, volumeScale, pitchScale);

        /// <summary>Plays a cue that follows a transform (loops, moving objects).</summary>
        public AudioSource PlayOn(SfxCue cue, Transform follow, float volumeScale = 1f, float pitchScale = 1f) =>
            Start(cue, follow.position, follow, volumeScale, pitchScale);

        /// <summary>Stops a source returned by Play*, if it still plays that cue.</summary>
        public void Stop(AudioSource source, SfxCue cue)
        {
            foreach (var v in _voices)
            {
                if (v.source != source || v.cue != cue) continue;
                v.source.Stop();
                v.cue = null;
                v.follow = null;
            }
        }

        /// <summary>Changes the level of a playing loop (volumeScale as passed to Play*).</summary>
        public void SetVolume(AudioSource source, SfxCue cue, float volumeScale)
        {
            foreach (var v in _voices)
            {
                if (v.source != source || v.cue != cue) continue;
                v.baseVolume = cue.volume * volumeScale;
                v.source.volume = v.baseVolume * BusGain(cue.bus);
            }
        }

        AudioSource Start(SfxCue cue, Vector3? position, Transform follow, float volumeScale, float pitchScale)
        {
            if (cue == null || cue.IsEmpty) return null;

            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(cue, out float last) && now - last < cue.cooldown)
            {
                if (logPlays) Debug.Log($"[Audio] dropped {cue.name} (cooldown)");
                return null;
            }

            // Voice limit for this cue: cut its oldest copy.
            int playing = 0;
            Voice oldestOfCue = null;
            foreach (var v in _voices)
            {
                if (v.cue != cue || !v.source.isPlaying) continue;
                playing++;
                if (oldestOfCue == null || v.startedAt < oldestOfCue.startedAt) oldestOfCue = v;
            }
            Voice voice = playing >= cue.maxVoices ? oldestOfCue : FreeVoice();
            if (voice == null) return null;

            _lastPlayed[cue] = now;
            var source = voice.source;
            source.Stop();
            source.clip = PickClip(cue);
            source.loop = cue.loop;
            source.spatialBlend = position.HasValue ? cue.spatialBlend : 0f;
            source.minDistance = cue.minDistance;
            source.maxDistance = cue.maxDistance;
            source.transform.position = position ?? Vector3.zero;
            source.pitch = Mathf.Max(0.05f, cue.pitch * pitchScale * (1f + Random.Range(-cue.pitchJitter, cue.pitchJitter)));
            voice.baseVolume = Mathf.Clamp01(cue.volume * volumeScale * (1f + Random.Range(-cue.volumeJitter, cue.volumeJitter)));
            source.volume = voice.baseVolume * BusGain(cue.bus);
            voice.cue = cue;
            voice.follow = follow;
            voice.startedAt = now;
            source.Play();
            if (logPlays) Debug.Log($"[Audio] {cue.name} ({source.clip.name}) vol {source.volume:0.00} pitch {source.pitch:0.00}" +
                                    (position.HasValue && cue.spatialBlend > 0f ? $" at {position.Value}" : ""));
            return source;
        }

        Voice FreeVoice()
        {
            Voice oldest = null;
            foreach (var v in _voices)
            {
                if (v.cue == null || !v.source.isPlaying) return v;
                if (v.cue.loop) continue; // never steal a loop
                if (oldest == null || v.startedAt < oldest.startedAt) oldest = v;
            }
            return oldest;
        }

        /// <summary>
        /// Random clip, never the same one twice in a row. An alternating cue takes turns between the first and second
        /// half of its clips, so footsteps go left, right, left instead of landing on the same foot twice.
        /// </summary>
        AudioClip PickClip(SfxCue cue)
        {
            int count = cue.clips.Length;
            if (cue.alternate && count >= 2)
            {
                int half = count / 2;
                bool second = _lastClip.TryGetValue(cue, out int last) && last < half;
                int alternated = second ? half + Random.Range(0, count - half) : Random.Range(0, half);
                _lastClip[cue] = alternated;
                return cue.clips[alternated];
            }
            int index = Random.Range(0, count);
            if (count > 1 && _lastClip.TryGetValue(cue, out int previous) && index == previous)
                index = (index + 1 + Random.Range(0, count - 1)) % count;
            _lastClip[cue] = index;
            return cue.clips[index];
        }

        // ---- UI shortcuts ---------------------------------------------------------------------------------

        public static void PlayUi(System.Func<UiSounds, SfxCue> pick, float pitchScale = 1f)
        {
            if (Instance == null || Instance.ui == null) return;
            Instance.Play(pick(Instance.ui), 1f, pitchScale);
        }

        // ---- music ----------------------------------------------------------------------------------------

        public AudioClip CurrentMusic => _musicFadeTarget[_activeMusic] > 0f ? _music[_activeMusic].clip : null;

        /// <summary>Crossfades to a track. The same track keeps playing where it is.</summary>
        public void PlayMusic(AudioClip clip, float fadeTime = 1.5f)
        {
            if (clip == null) { StopMusic(fadeTime); return; }
            if (_music[_activeMusic].clip == clip && _musicFadeTarget[_activeMusic] > 0f) return;

            _musicFadeTarget[_activeMusic] = 0f;
            _activeMusic = 1 - _activeMusic;
            var source = _music[_activeMusic];
            source.clip = clip;
            source.time = 0f;
            source.Play();
            _musicFade[_activeMusic] = 0f;
            _musicFadeTarget[_activeMusic] = 1f;
            _musicFadeSpeed = 1f / Mathf.Max(0.05f, fadeTime);
        }

        public void StopMusic(float fadeTime = 1f)
        {
            _musicFadeTarget[0] = _musicFadeTarget[1] = 0f;
            _musicFadeSpeed = 1f / Mathf.Max(0.05f, fadeTime);
        }

        /// <summary>Lowers the music (1 = full) so a gameplay cue can be heard, e.g. the homeowner's footsteps.</summary>
        public void Duck(float level, float time = 0.6f)
        {
            _duckTarget = Mathf.Clamp01(level);
            _duckSpeed = Mathf.Abs(_duckTarget - _duck) / Mathf.Max(0.05f, time);
        }
    }
}
