using System.Collections;
using LitMotion;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The three stars of the win screen: earned stars pop onto the empty ones one after another, each with a chime that
    /// rises in pitch. Unearned stars stay empty. Game Over shows only the empty row.
    /// </summary>
    public class StarRow : MonoBehaviour
    {
        [Tooltip("Gold stars, left to right; each sits exactly over its empty star")]
        public RectTransform[] stars;
        public float firstDelay = 0.45f;
        public float step = 0.28f;

        CompositeMotionHandle _motions = new();

        void OnDisable() => _motions.Cancel();

        public void Show(int earned)
        {
            _motions.Cancel();
            StopAllCoroutines();
            foreach (var s in stars) s.gameObject.SetActive(false);
            if (isActiveAndEnabled) StartCoroutine(Pop(Mathf.Clamp(earned, 0, stars.Length)));
        }

        IEnumerator Pop(int earned)
        {
            yield return new WaitForSecondsRealtime(firstDelay);
            for (int i = 0; i < earned; i++)
            {
                var star = stars[i];
                star.gameObject.SetActive(true);
                star.localScale = Vector3.zero;
                star.localEulerAngles = new Vector3(0f, 0f, -25f);
                _motions.Add(LMotion.Create(0f, 1f, 0.42f).WithEase(Ease.OutBack)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .Bind(star, (t, s) =>
                    {
                        s.localScale = new Vector3(t, t, 1f);
                        s.localEulerAngles = new Vector3(0f, 0f, -25f * (1f - t));
                    }));
                int index = i;
                AudioManager.PlayUi(u => u.stars != null && u.stars.Length > 0 ? u.stars[Mathf.Min(index, u.stars.Length - 1)] : null);
                yield return new WaitForSecondsRealtime(step);
            }
        }
    }
}
