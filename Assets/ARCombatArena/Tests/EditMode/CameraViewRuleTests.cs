using ARCombatArena.AR;
using NUnit.Framework;
using UnityEngine;

namespace ARCombatArena.Tests
{
    public sealed class CameraViewRuleTests
    {
        // A screen held upright in front of a player who faces north, in the sensor's world: X east, Y north, Z up.
        private static readonly Quaternion Upright = Quaternion.AngleAxis(90f, Vector3.right);
        private static Quaternion Turned(float right) => Quaternion.AngleAxis(-right, Vector3.forward) * Upright;

        private static void Points(Quaternion attitude, float yaw, float pitch, float roll)
        {
            Assert.Less(Quaternion.Angle(Quaternion.Euler(pitch, yaw, roll), PhoneAim.ToUnity(attitude)), 0.1f, $"yaw {yaw}, pitch {pitch}, roll {roll}");
        }

        [Test] public void TurningThePhone_TurnsTheView_TheSameWay()
        {
            Points(Upright, 0, 0, 0);
            Points(Turned(90f), 90, 0, 0);
            Points(Turned(-35f), -35, 0, 0);
            Points(Turned(180f), 180, 0, 0);
            Points(Upright * Quaternion.AngleAxis(30f, Vector3.right), 0, -30, 0); // Tilted back: looks up.
            Points(Turned(50f) * Quaternion.AngleAxis(-40f, Vector3.right), 50, 40, 0); // Looks down at the floor.
            Points(Upright * Quaternion.AngleAxis(15f, Vector3.forward), 0, 0, 15);
        }

        [Test] public void AScreenCountedFromTheWrongSide_IsTurnedUpright()
        {
            for (int quarter = 0; quarter < 4; quarter++)
            {
                var reading = Turned(20f) * Quaternion.AngleAxis(quarter * 90f, Vector3.forward);
                Points(reading * PhoneAim.Grip(reading), 20, 0, 0);
            }
            var tilted = Upright * Quaternion.AngleAxis(25f, Vector3.forward);
            Assert.Less(Quaternion.Angle(Quaternion.identity, PhoneAim.Grip(tilted)), 0.1f, "A crooked grip is not a wrong side");
            Assert.Less(Quaternion.Angle(Quaternion.identity, PhoneAim.Grip(Quaternion.identity)), 0.1f, "A phone lying flat tells nothing");
        }

        [Test] public void ThePicture_FillsEveryScreen_WithoutStretching()
        {
            foreach (var screen in new[] { new Vector2(2796, 1290), new Vector2(1340, 800), new Vector2(1280, 720), new Vector2(1024, 768) })
                foreach (var picture in new[] { new Vector2(1280, 720), new Vector2(640, 480) })
                    foreach (int angle in new[] { 0, 90, 180, 270 })
                    {
                        var size = CameraView.Cover(screen, picture, angle);
                        Assert.AreEqual(picture.x / picture.y, size.x / size.y, 0.001f, "Stretched");
                        var seen = angle % 180 == 90 ? new Vector2(size.y, size.x) : size;
                        Assert.GreaterOrEqual(seen.x, screen.x - 0.01f);
                        Assert.GreaterOrEqual(seen.y, screen.y - 0.01f);
                        Assert.IsTrue(Mathf.Abs(seen.x - screen.x) < 0.01f || Mathf.Abs(seen.y - screen.y) < 0.01f, "Larger than needed");
                    }
        }
    }
}
