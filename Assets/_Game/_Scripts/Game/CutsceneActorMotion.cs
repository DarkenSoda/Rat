using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// On a cutscene actor: collects the Animator's root motion instead of applying it, so <see cref="IntroCutscene"/> can
    /// walk the actor along its path at the clip's own pace (feet do not slide). A humanoid Animator only works out root
    /// motion while it has a script with OnAnimatorMove (or applies it itself).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CutsceneActorMotion : MonoBehaviour
    {
        Animator _animator;
        Vector3 _delta;

        void Awake() => _animator = GetComponent<Animator>();

        void OnAnimatorMove() => _delta += _animator.deltaPosition;

        /// <summary>The shared walk clip's footstep event (RatController answers it in gameplay); silent here.</summary>
        void OnFootstep(AnimationEvent evt) { }

        /// <summary>The root movement since the last call (world units).</summary>
        public Vector3 Take()
        {
            var d = _delta;
            _delta = Vector3.zero;
            return d;
        }
    }
}
