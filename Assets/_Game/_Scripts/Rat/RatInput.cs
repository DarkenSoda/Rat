using UnityEngine;
using UnityEngine.InputSystem;

namespace RatGame
{
    /// <summary>
    /// Receives PlayerInput messages (Behavior = Send Messages).
    /// Actions: Move (WASD), Jump (Space), Grip (hold left mouse). No toggle, no run key.
    /// </summary>
    public class RatInput : MonoBehaviour
    {
        [Tooltip("How long a Space press stays valid, so a jump pressed slightly early still happens")]
        public float jumpBufferTime = 0.12f;

        public Vector2 Move => Locked ? Vector2.zero : _simulating ? _simMove : _move;

        bool _simulating, _simGrip;
        Vector2 _simMove;

        /// <summary>
        /// Scripted input in place of the player's, for automated play tests driven from the Editor (the Input System
        /// drops simulated device input while the Game view is unfocused). Never used in normal play.
        /// </summary>
        public void Simulate(Vector2 move, bool grip, bool jump = false)
        {
            _simulating = true;
            _simMove = move;
            _simGrip = grip;
            if (jump) _jumpPressedAt = Time.time;
        }

        public void StopSimulating() => _simulating = false;

        /// <summary>True during the intro and once the run has ended. The rat then ignores the player but keeps holding what it held.</summary>
        public bool Locked { get; private set; }

        /// <summary>
        /// Read straight from the action every time. Send Messages only reports a Button when it is pressed,
        /// never when it is released, so a message-driven flag would stay true forever.
        /// </summary>
        public bool GripHeld
        {
            get
            {
                if (Locked) return _gripWhenLocked;
                if (_simulating) return _simGrip;

                // Looked up lazily: PlayerInput may swap in its own copy of the actions when it is enabled.
                if (_grip == null && _playerInput != null && _playerInput.actions != null)
                    _grip = _playerInput.actions.FindAction("Grip");
                return _grip != null && _grip.IsPressed();
            }
        }

        Vector2 _move;
        bool _gripWhenLocked;
        float _jumpPressedAt = -10f;
        PlayerInput _playerInput;
        InputAction _grip;

        void Awake()
        {
            _playerInput = GetComponent<PlayerInput>();
            if (_playerInput == null) Debug.LogError("RatInput: needs a PlayerInput", this);
        }

        /// <summary>Take control away: during the intro, and for good at a win or loss (a restart reloads the scene).</summary>
        public void Lock()
        {
            _gripWhenLocked = GripHeld;
            Locked = true;
        }

        /// <summary>Hand control over (end of the intro). A jump pressed during the intro is dropped.</summary>
        public void Unlock()
        {
            Locked = false;
            _jumpPressedAt = -10f;
        }

        public void OnMove(InputValue value) => _move = value.Get<Vector2>();

        public void OnJump(InputValue value)
        {
            if (value.isPressed) _jumpPressedAt = Time.time;
        }

        /// <summary>True once per Space press (within the buffer time).</summary>
        public bool ConsumeJump()
        {
            if (Locked || Time.time - _jumpPressedAt > jumpBufferTime) return false;
            _jumpPressedAt = -10f;
            return true;
        }

        public bool JumpPressedRecently => !Locked && Time.time - _jumpPressedAt <= jumpBufferTime;
    }
}
