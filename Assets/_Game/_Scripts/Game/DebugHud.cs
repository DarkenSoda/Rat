using UnityEngine;
using UnityEngine.InputSystem;

namespace RatGame
{
    /// <summary>
    /// Tuning readout for playtests: visit phase, hidden points, exposure and the last impact. F1 shows or hides it.
    /// Editor and development builds only, so it never reaches players.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        public bool show;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        GUIStyle _style;
        RatExposure _rat;

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) show = !show;
        }

        void OnGUI()
        {
            if (!show) return;
            if (_rat == null) _rat = FindFirstObjectByType<RatExposure>();
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };

            var owner = Homeowner.Instance;
            var noise = NoiseSystem.Instance;
            string text = "";
            if (owner != null) text += $"Homeowner: {owner.Phase} {owner.PhaseProgress:P0}\n";
            if (_rat != null)
                text += $"Rat: {(_rat.InTerrier ? "in terrier" : _rat.Hidden ? "hidden" : "EXPOSED")} " +
                        (_rat.UsingLamps
                            ? $"(light {_rat.LightShare:0%} of {_rat.OpenLevel:0.00}, hidden below {_rat.hiddenShare:0%} or {_rat.darkLevel:0.00}; {_rat.LampsUsed} lamps, {_rat.BlockedCount}/{_rat.RaysCast} blocked)  exposure"
                            : $"({_rat.BlockedCount}/{_rat.RaysCast} blocked)  exposure") +
                        $" {_rat.Exposure:0.00}/{_rat.exposureLimit:0.0} s\n";
            if (noise != null)
                text += $"Last impact: {noise.LastImpactName} {noise.LastImpactSpeed:0.0} u/s (loud from {noise.loudImpactSpeed:0.0})";

            GUI.Label(new Rect(16, Screen.height - 90, 700, 80), text, _style);
        }
#endif
    }
}
