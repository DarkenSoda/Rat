using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Hidden check and exposure. Exposure is continuous time in the light while the kitchen lights are on (A-2): hiding
    /// resets it to zero, and reaching the limit loses the run. Inside the terrier always counts as hidden.
    ///
    /// With <see cref="StealthLighting"/> in the scene, the lamps that reach the rat most strongly (cone, distance and
    /// intensity) are sampled, and each adds its strength times the share of body points it can see. The rat is hidden
    /// when cover takes away most of that light: the light left over, as a share of what would reach it with nothing in
    /// the way, is below <see cref="hiddenShare"/> (one lamp with 2 of 3 points blocked, as A-3). Brightness alone never
    /// hides it, so a dim but open spot is not a hiding place; only where the lamps hardly reach at all
    /// (below <see cref="darkLevel"/>) does it count as hidden by darkness.
    /// Without StealthLighting, the old single ceiling light is used: rays toward <see cref="KitchenLight"/>, hidden
    /// when enough body points are blocked (A-3).
    /// </summary>
    public class RatExposure : MonoBehaviour
    {
        [Header("Body points: height above the feet in rat heights (feet, chest, head)")]
        public float[] bodyPoints = { 0.1f, 0.5f, 0.9f };

        [Header("Stealth lamps (StealthLighting scenes)")]
        [Tooltip("How many of the strongest lamps reaching the rat are checked for cover")]
        [Min(1)] public int lampsSampled = 3;
        [Tooltip("Hidden while the light reaching the rat is below this share of the light it would get with no cover. " +
                 "0.34 means one lamp with 2 of 3 body points blocked hides it. Watch LightShare in the debug HUD")]
        [Range(0.05f, 1f)] public float hiddenShare = 0.34f;
        [Tooltip("Hidden by darkness where the lamps together reach the rat with less than this (no cover needed). " +
                 "Keep it far below the open floor's level (about 0.15 to 0.6) or open floor counts as hidden")]
        [Min(0f)] public float darkLevel = 0.03f;

        [Header("Single ceiling light (KitchenLight scenes)")]
        [Tooltip("Hidden when at least this many points are blocked")]
        public int blockedNeeded = 2;

        [Header("Exposure")]
        [Tooltip("Continuous seconds in the light before the rat is noticed")]
        public float exposureLimit = 2f;

        [Header("Rays")]
        public float rayLength = 80f;
        [Tooltip("What can shield the rat. Walls and the invisible barrier are on Ignore Raycast, so they never do")]
        public LayerMask shieldLayers = Physics.DefaultRaycastLayers;

        /// <summary>In shadow, or inside the terrier. Known all the time, matters only during a visit.</summary>
        public bool Hidden { get; private set; }
        public bool InTerrier { get; private set; }
        /// <summary>Blocked rays this frame, out of <see cref="RaysCast"/>.</summary>
        public int BlockedCount { get; private set; }
        public int RaysCast { get; private set; }
        public float Exposure { get; private set; }
        public float ExposureFraction => Mathf.Clamp01(Exposure / Mathf.Max(0.01f, exposureLimit));

        /// <summary>True when the light level from stealth lamps decides hiding (a StealthLighting is in the scene).</summary>
        public bool UsingLamps { get; private set; }
        /// <summary>Light reaching the rat from the sampled lamps after cover. 0 in full shadow.</summary>
        public float LightLevel { get; private set; }
        /// <summary>Light the sampled lamps would give with no cover.</summary>
        public float OpenLevel { get; private set; }
        /// <summary><see cref="LightLevel"/> as a share of <see cref="OpenLevel"/>: 1 in the open, 0 fully covered.</summary>
        public float LightShare => OpenLevel > 0f ? LightLevel / OpenLevel : 0f;
        /// <summary>How many lamps were sampled this frame (at most <see cref="lampsSampled"/>).</summary>
        public int LampsUsed { get; private set; }

        /// <summary>True while the kitchen lights are on, so hiding matters.</summary>
        public bool Counting { get; private set; }

        Terrier _terrier;
        readonly RaycastHit[] _hits = new RaycastHit[16];

        /// <summary>A body point in world space (heights are in rat heights, see <see cref="RatSize"/>).</summary>
        Vector3 BodyPoint(float height) => transform.position + Vector3.up * (height * RatSize.Of(transform));
        StealthLight[] _sampled = new StealthLight[3];
        float[] _sampledReach = new float[3];

        void Start() => _terrier = FindFirstObjectByType<Terrier>();

        void Update()
        {
            UpdateHidden();

            var run = GameRun.Instance;
            if (run != null && !run.IsPlaying) return; // the count freezes once the run has ended

            Counting = Homeowner.Instance != null && Homeowner.Instance.LightsOn;
            if (!Counting || Hidden)
            {
                Exposure = 0f;
                return;
            }

            Exposure += Time.deltaTime;
            if (Exposure >= exposureLimit && run != null) run.ReportCaught();
        }

        void UpdateHidden()
        {
            InTerrier = _terrier != null && _terrier.Contains(BodyPoint(0.5f));

            var lighting = StealthLighting.Instance;
            UsingLamps = lighting != null;
            bool shaded = UsingLamps ? UpdateFromLamps(lighting) : UpdateFromKitchenLight();
            Hidden = InTerrier || shaded;
        }

        // ---- stealth lamps ----------------------------------------------------------------------------------

        bool UpdateFromLamps(StealthLighting lighting)
        {
            PickStrongestLamps(lighting);

            BlockedCount = 0;
            RaysCast = 0;
            float level = 0f, open = 0f;
            for (int i = 0; i < LampsUsed; i++)
            {
                int blocked = 0;
                foreach (float height in bodyPoints)
                    if (_sampled[i].IsBlocked(BodyPoint(height), shieldLayers, transform, _hits)) blocked++;

                BlockedCount += blocked;
                RaysCast += bodyPoints.Length;
                float seen = bodyPoints.Length == 0 ? 1f : 1f - (float)blocked / bodyPoints.Length;
                level += _sampledReach[i] * seen;
                open += _sampledReach[i];
            }

            LightLevel = level;
            OpenLevel = open;
            if (open < darkLevel) return true; // the lamps hardly reach here
            return level < hiddenShare * open;
        }

        /// <summary>Keeps the <see cref="lampsSampled"/> lamps that reach the rat's chest most strongly, strongest first.</summary>
        void PickStrongestLamps(StealthLighting lighting)
        {
            if (_sampled.Length != lampsSampled)
            {
                _sampled = new StealthLight[lampsSampled];
                _sampledReach = new float[lampsSampled];
            }

            Vector3 chest = BodyPoint(bodyPoints.Length > 0 ? bodyPoints[bodyPoints.Length / 2] : 0.5f);
            LampsUsed = 0;
            foreach (var lamp in lighting.lights)
            {
                if (lamp == null) continue;
                float reach = lamp.Reach(chest);
                if (reach <= 0f) continue;

                // Insertion into the short sorted list.
                int slot = LampsUsed;
                while (slot > 0 && _sampledReach[slot - 1] < reach) slot--;
                if (slot >= lampsSampled) continue;
                int last = Mathf.Min(LampsUsed, lampsSampled - 1);
                for (int j = last; j > slot; j--)
                {
                    _sampled[j] = _sampled[j - 1];
                    _sampledReach[j] = _sampledReach[j - 1];
                }
                _sampled[slot] = lamp;
                _sampledReach[slot] = reach;
                if (LampsUsed < lampsSampled) LampsUsed++;
            }
        }

        // ---- single ceiling light ---------------------------------------------------------------------------

        bool UpdateFromKitchenLight()
        {
            LightLevel = 0f;
            OpenLevel = 0f;
            LampsUsed = 0;
            BlockedCount = 0;
            RaysCast = 0;
            if (KitchenLight.Instance == null) return false;

            Vector3 toLight = KitchenLight.Instance.DirectionToLight;
            foreach (float height in bodyPoints)
            {
                RaysCast++;
                if (IsBlockedToward(BodyPoint(height), toLight)) BlockedCount++;
            }
            return BlockedCount >= blockedNeeded;
        }

        bool IsBlockedToward(Vector3 point, Vector3 toLight)
        {
            int count = Physics.RaycastNonAlloc(point, toLight, _hits, rayLength, shieldLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // The rat never shields itself. A carried object has its colliders off, so it does not either.
                if (_hits[i].collider.transform.IsChildOf(transform)) continue;
                return true;
            }
            return false;
        }

        // ---- gizmos -----------------------------------------------------------------------------------------

        void OnDrawGizmosSelected()
        {
            if (Application.isPlaying && UsingLamps)
            {
                for (int i = 0; i < LampsUsed; i++)
                    foreach (float height in bodyPoints)
                    {
                        Vector3 p = BodyPoint(height);
                        Gizmos.color = _sampled[i].IsBlocked(p, shieldLayers, transform, _hits) ? Color.green : Color.red;
                        Gizmos.DrawLine(p, _sampled[i].transform.position);
                    }
                return;
            }

            if (KitchenLight.Instance == null) return;
            foreach (float height in bodyPoints)
            {
                Vector3 p = BodyPoint(height);
                Gizmos.color = IsBlockedToward(p, KitchenLight.Instance.DirectionToLight) ? Color.green : Color.red;
                Gizmos.DrawRay(p, KitchenLight.Instance.DirectionToLight * 10f);
            }
        }
    }
}
