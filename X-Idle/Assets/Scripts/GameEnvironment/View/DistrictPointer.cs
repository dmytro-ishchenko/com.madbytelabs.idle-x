using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace GameEnvironment.View
{
    public static class DistrictPointer
    {
        public static bool TryRead(out ButtonControl button, out Vector2 position)
        {
            button = null;
            position = default;
            var screen = Touchscreen.current;
            var finger = screen?.primaryTouch;
            if (finger != null && (finger.press.isPressed || finger.press.wasReleasedThisFrame))
            {
                if (finger.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    return false;
                }

                var contacts = 0;
                foreach (var contact in screen.touches)
                {
                    if (contact.press.isPressed && ++contacts > 1)
                    {
                        return false;
                    }
                }

                button = finger.press;
                position = finger.position.ReadValue();
                return true;
            }

            var mouse = Mouse.current;
            if (mouse == null || (!mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame))
            {
                return false;
            }

            button = mouse.leftButton;
            position = mouse.position.ReadValue();
            return true;
        }
    }
}
