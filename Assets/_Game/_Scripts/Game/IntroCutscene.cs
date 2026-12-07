using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Serialization;

namespace RatGame
{
    /// <summary>
    /// The intro cutscene, played before the tutorial on a run started from the main menu (GameRun's Intro state;
    /// Retry skips it). Inside the terrier the rat sits at the table with its four children; one after another they ask for
    /// cheese (a chat cloud with a cheese picture). The rat stands up and walks out through the opening, looking left
    /// and right. While it looks around the camera pulls back over the whole kitchen (where the cheese is), then comes back
    /// to the rat, and the tutorial follows. No input skips it.
    ///
    /// The rat in the cutscene is an actor: a copy of the rat model with its own Animator. The player's rat waits, hidden,
    /// at its start spot by the opening, where the actor ends up, and the two swap at the end. Built by
    /// Rat / Intro Cutscene / Build In Scene.
    /// </summary>
    [DefaultExecutionOrder(-100)] // before GameRun reads SceneFlow.PlayIntroOnNextRun
    public class IntroCutscene : MonoBehaviour
    {
        static readonly int SitIdle = Animator.StringToHash("SitIdle");
        static readonly int StandUp = Animator.StringToHash("StandUp");
        static readonly int Walk = Animator.StringToHash("Walk");
        static readonly int LookAround = Animator.StringToHash("LookAround");
        static readonly int[] Asks = { Animator.StringToHash("AskQuestion"), Animator.StringToHash("AskClap") };

        [Header("Cast")]
        [Tooltip("The rat at the table: a copy of the rat model, hidden once the player's rat takes over")]
        public Animator parent;
        public Animator[] children;
        [Tooltip("One chat cloud per child, same order")]
        public ChatCloud[] clouds;
        [Tooltip("The player's rat, hidden during the cutscene. Its position is where the actor walks to")]
        public Transform playerRat;

        [Header("Path")]
        [Tooltip("Beside the rat's chair: it steps here while standing up")]
        public Transform standSpot;
        [Tooltip("The rat's chair: slides back from the table as the rat stands up")]
        public Transform parentChair;
        [Tooltip("The family table (the chair slides away from its centre)")]
        public Transform table;
        [Tooltip("How far the chair slides back (world units)")]
        public float chairPushBack = 0.05f;
        [Tooltip("Where the rat walks after standing up, in order. The player's rat's position is added as the last point")]
        public Transform[] walkPath;
        [Tooltip("Heading for the point with this index, the camera cuts to the peek shot (outside the opening)")]
        [FormerlySerializedAs("sneakFrom")]
        public int peekShotFrom = 1;
        [Tooltip("Playback speed of the stand-up clip (1 = as downloaded, about 4.8 s)")]
        [Min(0.1f)] public float standUpSpeed = 2f;
        [Tooltip("Walk pace as a multiple of the player rat's own walking speed (1 = the same); the walk animation keeps step")]
        [Min(0.1f)] public float walkSpeed = 1f;
        public float turnSpeed = 360f;
        [Tooltip("Within this distance a point counts as reached")]
        public float reachDistance = 0.03f;

        [Header("Shots (Cinemachine cameras, off until used)")]
        public CinemachineCamera familyShot;
        public CinemachineCamera exitShot;
        public CinemachineCamera peekShot;
        public CinemachineCamera kitchenShot;

        [Header("Timing (seconds)")]
        public float openingHold = 1.2f;
        [Tooltip("Between one child's ask and the next")]
        public float askInterval = 0.8f;
        [Tooltip("All four clouds up before the rat stands")]
        public float cloudsHold = 1.6f;
        [Tooltip("Pause at the opening before looking around")]
        public float peekPause = 0.3f;
        [Tooltip("Into the look-around when the camera starts pulling back")]
        public float overviewDelay = 0.6f;
        public float overviewBlend = 2.5f;
        public float overviewHold = 2.5f;
        public float returnBlend = 2f;
        public float shotBlend = 1f;

        [Header("Testing")]
        [Tooltip("Editor only: play the intro (cutscene, then tutorial) when Play is pressed in this scene, not only from the main menu")]
        public bool playWhenStartedInEditor;

        public bool IsPlaying { get; private set; }

        CinemachineBrain _brain;
        CinemachineBlendDefinition _savedBlend;
        Renderer[] _ratRenderers;
        RatReveal _reveal;
        Action _onDone;
        Coroutine _run;
        bool _finished;
        float _walkY;
        CutsceneActorMotion _motion;
        float _walkPace;

        void Awake()
        {
#if UNITY_EDITOR
            if (playWhenStartedInEditor) SceneFlow.PlayIntroOnNextRun = true;
#endif
            ShowShot(null);
            if (parent != null) parent.gameObject.SetActive(false);
        }

        /// <summary>Plays the cutscene, then calls <paramref name="onDone"/> once the camera is back on the rat.</summary>
        public void Play(Action onDone)
        {
            if (IsPlaying) return;
            _onDone = onDone;
            _finished = false;
            IsPlaying = true;
            _run = StartCoroutine(Run());
        }

        /// <summary>Jumps to the end: the camera returns to the rat and the cutscene finishes.</summary>
        public void Skip()
        {
            if (!IsPlaying || _finished) return;
            if (_run != null) StopCoroutine(_run);
            _run = null;
            if (_brain != null) _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.6f);
            Finish();
        }

        IEnumerator Run()
        {
            Begin();

            // The scene fades in on the family at the table.
            while (SceneTransition.Instance != null && SceneTransition.Instance.IsBusy) yield return null;
            yield return new WaitForSeconds(openingHold);

            // One after another the children ask for cheese.
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null) children[i].CrossFadeInFixedTime(Asks[i % Asks.Length], 0.2f);
                if (i < clouds.Length && clouds[i] != null) clouds[i].Show();
                yield return new WaitForSeconds(askInterval);
            }
            yield return new WaitForSeconds(cloudsHold);
            foreach (var cloud in clouds) if (cloud != null) cloud.Hide();

            // The rat gets up and heads for the opening.
            ShowShot(exitShot, shotBlend);
            parent.speed = standUpSpeed;
            parent.CrossFadeInFixedTime(StandUp, 0.25f);
            yield return StepOffChair();

            Vector3 end = playerRat.position;
            int count = walkPath.Length + 1;
            SetWalkPace();
            parent.CrossFadeInFixedTime(Walk, 0.3f);
            for (int i = 0; i < count; i++)
            {
                bool last = i == count - 1;
                if (i == peekShotFrom) ShowShot(peekShot, shotBlend);
                Vector3 target = last ? end : walkPath[i].position;
                yield return MoveTo(target, last);
            }

            // At the opening: a look left and right while the camera shows the kitchen, then back to the rat.
            parent.transform.SetPositionAndRotation(end, playerRat.rotation);
            parent.speed = 1f;
            parent.CrossFadeInFixedTime(LookAround, 0.3f);
            yield return new WaitForSeconds(peekPause + overviewDelay);
            ShowShot(kitchenShot, overviewBlend);
            yield return new WaitForSeconds(overviewBlend + overviewHold);

            if (_brain != null) _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, returnBlend);
            ShowShot(null);
            yield return new WaitForSeconds(returnBlend);
            Finish();
        }

        /// <summary>
        /// While the stand-up clip plays, the rat moves from its seat down to the floor beside the chair, eased, so it
        /// steps off the chair rather than standing up inside it.
        /// </summary>
        IEnumerator StepOffChair()
        {
            var t = parent.transform;
            Vector3 from = t.position;
            Vector3 to = standSpot != null ? standSpot.position : from;
            to.y = _walkY;
            float length = ClipLength("StandUp", 3f) / Mathf.Max(0.1f, parent.speed);

            // The chair slides straight back from the table during the first part of the stand-up.
            Vector3 chairFrom = parentChair != null ? parentChair.position : Vector3.zero, chairTo = chairFrom;
            if (parentChair != null && table != null)
            {
                Vector3 back = parentChair.position - table.position;
                back.y = 0f;
                if (back.sqrMagnitude > 1e-6f) chairTo = chairFrom + back.normalized * chairPushBack;
            }

            for (float k = 0f; k < 1f; k += Time.deltaTime / (length * 0.9f))
            {
                t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k));
                if (parentChair != null) parentChair.position = Vector3.Lerp(chairFrom, chairTo, Mathf.SmoothStep(0f, 1f, k * 2.5f));
                yield return null;
            }
            t.position = to;
            if (parentChair != null) parentChair.position = chairTo;
            _motion.Take();
        }

        /// <summary>
        /// The walk clip is the player rat's own in-place walk: move at the player's walking speed (times
        /// <see cref="walkSpeed"/>) and play the clip at the rate RatController uses, so the feet stay planted.
        /// </summary>
        void SetWalkPace()
        {
            var rat = playerRat != null ? playerRat.GetComponentInParent<RatController>() : null;
            if (rat == null)
            {
                _walkPace = 0f;
                parent.speed = walkSpeed;
                return;
            }
            _walkPace = rat.MoveSpeed * walkSpeed;
            parent.speed = _walkPace / Mathf.Max(0.0001f, rat.walkClipSpeed * rat.transform.lossyScale.y);
        }

        /// <summary>Seconds the named clip lasts at normal speed.</summary>
        float ClipLength(string clipName, float fallback)
        {
            if (parent.runtimeAnimatorController != null)
                foreach (var clip in parent.runtimeAnimatorController.animationClips)
                    if (clip != null && clip.name == clipName) return clip.length;
            return fallback;
        }

        /// <summary>Walks the actor to <paramref name="target"/> on the floor, turning toward it, at the clip's own pace.</summary>
        IEnumerator MoveTo(Vector3 target, bool last)
        {
            var t = parent.transform;
            target.y = _walkY;
            _motion.Take();
            while (true)
            {
                Vector3 to = target - t.position;
                to.y = 0f;
                if (to.magnitude <= reachDistance) break;

                var look = Quaternion.LookRotation(to.normalized, Vector3.up);
                t.rotation = Quaternion.RotateTowards(t.rotation, look, turnSpeed * Time.deltaTime);

                // The player's pace, or for a clip that travels, its root motion (only the forward part, to stay on the path).
                float step = _walkPace > 0f ? _walkPace * Time.deltaTime : Mathf.Max(0f, Vector3.Dot(_motion.Take(), t.forward));
                Vector3 p = Vector3.MoveTowards(t.position, target, step);
                p.y = _walkY;
                t.position = p;
                yield return null;
            }
            if (last)
            {
                // Settle exactly on the player's spot and facing.
                Quaternion from = t.rotation;
                Vector3 start = t.position;
                for (float k = 0f; k < 1f; k += Time.deltaTime / 0.25f)
                {
                    t.SetPositionAndRotation(Vector3.Lerp(start, playerRat.position, k), Quaternion.Slerp(from, playerRat.rotation, k));
                    yield return null;
                }
            }
        }


        void Begin()
        {
            _brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
            if (_brain != null) _savedBlend = _brain.DefaultBlend;

            // The player's rat waits hidden at the opening.
            _ratRenderers = playerRat.GetComponentsInChildren<Renderer>(false);
            foreach (var r in _ratRenderers) r.enabled = false;
            _reveal = FindFirstObjectByType<RatReveal>();
            if (_reveal != null) _reveal.enabled = false;

            // The actor walks on the floor: the path points are placed on it (the terrier and kitchen floors are one level).
            // Not the player's rat's height: on the first frame its controller has not settled it onto the floor yet.
            _walkY = standSpot != null ? standSpot.position.y
                : walkPath != null && walkPath.Length > 0 && walkPath[0] != null ? walkPath[0].position.y
                : playerRat.position.y;

            parent.gameObject.SetActive(true);
            parent.applyRootMotion = true; // worked out every frame, collected by CutsceneActorMotion, applied here
            _motion = parent.GetComponent<CutsceneActorMotion>();
            if (_motion == null) _motion = parent.gameObject.AddComponent<CutsceneActorMotion>();
            parent.Play(SitIdle, 0, 0f);
            foreach (var child in children) if (child != null) child.Play(SitIdle, 0, UnityEngine.Random.value);
            foreach (var cloud in clouds) if (cloud != null) cloud.Hide(true);

            // Cut straight to the family: the scene is still fading in.
            if (_brain != null) _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            ShowShot(familyShot);
        }

        void Finish()
        {
            if (_finished) return;
            _finished = true;
            ShowShot(null);
            SetFamilyAtRest();
            if (_ratRenderers != null) foreach (var r in _ratRenderers) if (r != null) r.enabled = true;
            if (_reveal != null) _reveal.enabled = true;
            if (_brain != null) StartCoroutine(RestoreBlendAfter(_brain.DefaultBlend.Time));
            IsPlaying = false;
            var done = _onDone;
            _onDone = null;
            done?.Invoke();
        }

        IEnumerator RestoreBlendAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (_brain != null) _brain.DefaultBlend = _savedBlend;
        }

        /// <summary>After the cutscene: the children wait at the table, the actor is gone.</summary>
        void SetFamilyAtRest()
        {
            if (parent != null)
            {
                parent.speed = 1f;
                parent.gameObject.SetActive(false);
            }
            foreach (var child in children) if (child != null) child.CrossFadeInFixedTime(SitIdle, 0.3f);
            if (clouds != null) foreach (var cloud in clouds) if (cloud != null) cloud.Hide();
        }

        void ShowShot(CinemachineCamera shot, float blend = -1f)
        {
            if (blend >= 0f && _brain != null)
                _brain.DefaultBlend = new CinemachineBlendDefinition(
                    blend > 0f ? CinemachineBlendDefinition.Styles.EaseInOut : CinemachineBlendDefinition.Styles.Cut, blend);
            foreach (var cam in new[] { familyShot, exitShot, peekShot, kitchenShot })
                if (cam != null) cam.gameObject.SetActive(cam == shot);
        }
    }
}
