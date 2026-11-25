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

        public Vector2 Move { get; private set; }

        /// <summary>
        /// Read straight from the action every time. Send Messages only reports a Button when it is pressed,
        /// never when it is released, so a message-driven flag would stay true forever.
        /// </summary>
        public bool GripHeld
        {
            get
            {
                // Looked up lazily: PlayerInput may swap in its own copy of the actions when it is enabled.
                if (_grip == null && _playerInput != null && _playerInput.actions != null)
                    _grip = _playerInput.actions.FindAction("Grip");
                return _grip != null && _grip.IsPressed();
            }
        }

        float _jumpPressedAt = -10f;
        PlayerInput _playerInput;
        InputAction _grip;

        void Awake()
        {
            _playerInput = GetComponent<PlayerInput>();
            if (_playerInput == null) Debug.LogError("RatInput: needs a PlayerInput", this);
        }

        public void OnMove(InputValue value) => Move = value.Get<Vector2>();

        public void OnJump(InputValue value)
        {
            if (value.isPressed) _jumpPressedAt = Time.time;
        }

        /// <summary>True once per Space press (within the buffer time).</summary>
        public bool ConsumeJump()
        {
            if (Time.time - _jumpPressedAt > jumpBufferTime) return false;
            _jumpPressedAt = -10f;
            return true;
        }

        public bool JumpPressedRecently => Time.time - _jumpPressedAt <= jumpBufferTime;
    }
}
