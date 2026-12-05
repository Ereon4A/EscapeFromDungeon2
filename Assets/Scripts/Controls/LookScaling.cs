using UnityEngine;

namespace EscapeFromDungeon.Controls
{
    /// <summary>
    /// Converts raw Look input into camera rotation in degrees for one frame.
    /// A mouse reports a per-frame delta in pixels, a stick reports a -1..1 rate,
    /// so only the stick is scaled by delta time.
    /// </summary>
    public static class LookScaling
    {
        // Mouse: with the default sensitivity of 100 this matches the v1 feel at 60 FPS
        // (v1 used Input Manager axis sensitivity 0.1 * deltaTime).
        public const float MouseDegreesPerPixel = 0.1f / 60f;

        // Stick: with the default sensitivity of 100 a full tilt turns 180 degrees per second.
        public const float StickDegreesPerSecond = 1.8f;

        public static Vector2 ToDegrees(Vector2 rawLook, bool isPointer, float sensitivity, float deltaTime)
        {
            return isPointer
                ? rawLook * (sensitivity * MouseDegreesPerPixel)
                : rawLook * (sensitivity * StickDegreesPerSecond * deltaTime);
        }
    }
}
