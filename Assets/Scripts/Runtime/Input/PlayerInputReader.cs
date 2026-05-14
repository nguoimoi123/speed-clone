using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpeedClone.Input
{
    public class PlayerInputReader : MonoBehaviour
    {
        public float Steering { get; private set; }
        public float Throttle { get; private set; }
        public bool BrakeHeld { get; private set; }
        public bool DriftHeld { get; private set; }
        public bool NitroHeld { get; private set; }
        public bool RespawnPressed { get; private set; }

        private void Update()
        {
            RespawnPressed = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                Steering = ReadSteeringFromKeyboard();
                Throttle = Keyboard.current.wKey.isPressed ? 1f : 0f;
                BrakeHeld = Keyboard.current.sKey.isPressed;
                DriftHeld = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
                NitroHeld = Keyboard.current.spaceKey.isPressed;
                RespawnPressed = Keyboard.current.rKey.wasPressedThisFrame;
                return;
            }
#endif

            Steering = UnityEngine.Input.GetAxisRaw("Horizontal");
            Throttle = Mathf.Clamp01(UnityEngine.Input.GetAxisRaw("Vertical"));
            BrakeHeld = UnityEngine.Input.GetKey(KeyCode.S);
            DriftHeld = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
            NitroHeld = UnityEngine.Input.GetKey(KeyCode.Space);
            RespawnPressed = UnityEngine.Input.GetKeyDown(KeyCode.R);
        }

#if ENABLE_INPUT_SYSTEM
        private static float ReadSteeringFromKeyboard()
        {
            float left = Keyboard.current.aKey.isPressed ? -1f : 0f;
            float right = Keyboard.current.dKey.isPressed ? 1f : 0f;
            return left + right;
        }
#endif
    }
}
