using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Impact sounds for every NoiseMaker (GAME_DESIGN section 15). Listens to NoiseSystem.Impact, so it hears exactly
    /// the impacts the noise rules see. The material picks the sound set; the speed picks light, medium or heavy.
    /// An impact loud enough to wake the homeowner adds a crack / shatter layer on glass and ceramic, so a loud mistake
    /// sounds loud. Props never break; the layer is sound only.
    /// </summary>
    public class ImpactAudio : MonoBehaviour
    {
        [System.Serializable]
        public class MaterialCues
        {
            public ImpactMaterial material;
            public SfxCue light;
            public SfxCue medium;
            public SfxCue heavy;
            [Tooltip("Extra layer on loud impacts (glass, ceramic)")]
            public SfxCue breakLayer;
        }

        public MaterialCues[] materials;
        [Tooltip("Slower impacts make no sound at all (props settling, gentle put-downs)")]
        public float minSpeed = 0.7f;
        [Tooltip("At or above this speed the medium set plays; the heavy set plays from the loud-noise speed")]
        public float mediumSpeed = 2.2f;

        NoiseSystem _noise;

        void Start()
        {
            _noise = NoiseSystem.Instance;
            if (_noise != null) _noise.Impact += OnImpact;
        }

        void OnDestroy()
        {
            if (_noise != null) _noise.Impact -= OnImpact;
        }

        void OnImpact(NoiseMaker source, float speed)
        {
            var audio = AudioManager.Instance;
            if (audio == null || speed < minSpeed) return;
            var set = Find(source.material);
            if (set == null) return;

            bool loud = speed >= _noise.loudImpactSpeed;
            SfxCue cue = loud ? set.heavy : speed >= mediumSpeed ? set.medium : set.light;
            // Within a weight, louder hits play a little louder.
            float low = loud ? _noise.loudImpactSpeed : speed >= mediumSpeed ? mediumSpeed : minSpeed;
            float level = Mathf.Lerp(0.75f, 1f, Mathf.InverseLerp(low, low * 1.8f, speed));
            Vector3 at = source.transform.position;
            audio.PlayAt(cue, at, level);
            if (loud && set.breakLayer != null) audio.PlayAt(set.breakLayer, at);
        }

        MaterialCues Find(ImpactMaterial material)
        {
            foreach (var m in materials)
                if (m.material == material) return m;
            return materials.Length > 0 ? materials[0] : null;
        }
    }
}
