using EscapeFromDungeon.Controls;
using NUnit.Framework;
using UnityEngine;

namespace EscapeFromDungeon.Tests
{
    public class LookScalingTests
    {
        private const float DefaultSensitivity = 100f;

        [Test]
        public void Pointer_DoesNotDependOnDeltaTime()
        {
            var raw = new Vector2(30f, -12f);

            Vector2 at60 = LookScaling.ToDegrees(raw, isPointer: true, DefaultSensitivity, 1f / 60f);
            Vector2 at144 = LookScaling.ToDegrees(raw, isPointer: true, DefaultSensitivity, 1f / 144f);

            Assert.That(at144, Is.EqualTo(at60));
        }

        [Test]
        public void Pointer_DefaultSensitivity_MatchesV1At60Fps()
        {
            // v1: GetAxis("Mouse X") = pixels * 0.1, then * sensitivity * deltaTime
            float pixels = 60f;
            float v1Degrees = pixels * 0.1f * DefaultSensitivity * (1f / 60f);

            Vector2 degrees = LookScaling.ToDegrees(new Vector2(pixels, 0f), isPointer: true, DefaultSensitivity, 1f / 60f);

            Assert.That(degrees.x, Is.EqualTo(v1Degrees).Within(1e-4f));
        }

        [Test]
        public void Stick_ScalesWithDeltaTime()
        {
            var fullTilt = new Vector2(1f, 0f);

            Vector2 oneSecond = LookScaling.ToDegrees(fullTilt, isPointer: false, DefaultSensitivity, 1f);
            Vector2 halfSecond = LookScaling.ToDegrees(fullTilt, isPointer: false, DefaultSensitivity, 0.5f);

            Assert.That(oneSecond.x, Is.EqualTo(180f).Within(1e-3f));
            Assert.That(halfSecond.x, Is.EqualTo(90f).Within(1e-3f));
        }

        [Test]
        public void ZeroInput_GivesZeroRotation()
        {
            Assert.That(LookScaling.ToDegrees(Vector2.zero, true, DefaultSensitivity, 0.016f), Is.EqualTo(Vector2.zero));
            Assert.That(LookScaling.ToDegrees(Vector2.zero, false, DefaultSensitivity, 0.016f), Is.EqualTo(Vector2.zero));
        }
    }
}
