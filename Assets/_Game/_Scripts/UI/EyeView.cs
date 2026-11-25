using UnityEngine;
using UnityEngine.UI;

namespace RatGame
{
    /// <summary>
    /// The HUD eye. Shown only while the kitchen lights are on. Closed when hidden; opens and fills with continuous
    /// exposure, and empties at once when the rat is hidden again.
    /// </summary>
    public class EyeView : MonoBehaviour
    {
        public RatExposure rat;
        public GameObject visuals;
        [Tooltip("White of the eye and the fill. Its height opens and closes")]
        public RectTransform lids;
        public Image fill;
        public GameObject pupil;

        [Header("Opening (fraction of full height)")]
        [Range(0f, 1f)] public float closedHeight = 0.08f;
        [Range(0f, 1f)] public float openHeight = 0.5f;
        public float lidSpeed = 8f;

        float _open;

        void Update()
        {
            bool visible = rat != null && rat.Counting;
            if (visuals.activeSelf != visible)
            {
                visuals.SetActive(visible);
                _open = 0f;
            }
            if (!visible) return;

            float wanted = rat.Hidden ? 0f : Mathf.Lerp(openHeight, 1f, rat.ExposureFraction);
            _open = Mathf.MoveTowards(_open, wanted, lidSpeed * Time.deltaTime);
            lids.localScale = new Vector3(1f, Mathf.Lerp(closedHeight, 1f, _open), 1f);
            fill.fillAmount = rat.ExposureFraction;
            pupil.SetActive(!rat.Hidden);
        }
    }
}
