using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class OilAvoidanceTests
    {
        private const float AvoidRadius = 1.0f;
        private const float LookAhead = 1.0f;

        private static Vector2 Steer(Vector2 direction, params Vector2[] oils) =>
            OilAvoidance.Steer(Vector2.zero, direction, new List<Vector2>(oils), AvoidRadius, LookAhead);

        [Test]
        public void NoOil_DirectionUnchanged()
        {
            Vector2 result = Steer(new Vector2(3f, 0f));
            Assert.AreEqual(1f, result.x, 1e-5f);
            Assert.AreEqual(0f, result.y, 1e-5f);
        }

        [Test]
        public void OilOnPath_TurnsSideways()
        {
            Vector2 result = Steer(Vector2.right, new Vector2(1f, 0f));
            Assert.Greater(Mathf.Abs(result.y), 0.5f);
            Assert.AreEqual(1f, result.magnitude, 1e-5f);
        }

        [Test]
        public void OilSlightlyLeftOfPath_TurnsRight()
        {
            Vector2 result = Steer(Vector2.right, new Vector2(1f, 0.4f));
            Assert.Less(result.y, 0f);
        }

        [Test]
        public void OilSlightlyRightOfPath_TurnsLeft()
        {
            Vector2 result = Steer(Vector2.right, new Vector2(1f, -0.4f));
            Assert.Greater(result.y, 0f);
        }

        [Test]
        public void OilBehind_DirectionUnchanged()
        {
            Vector2 result = Steer(Vector2.right, new Vector2(-1f, 0f));
            Assert.AreEqual(1f, result.x, 1e-5f);
            Assert.AreEqual(0f, result.y, 1e-5f);
        }

        [Test]
        public void OilFarToTheSide_DirectionUnchanged()
        {
            Vector2 result = Steer(Vector2.right, new Vector2(1f, 2f));
            Assert.AreEqual(1f, result.x, 1e-5f);
            Assert.AreEqual(0f, result.y, 1e-5f);
        }

        [Test]
        public void OilBeyondDestination_DirectionUnchanged()
        {
            Vector2 result = OilAvoidance.Steer(Vector2.zero, Vector2.right,
                new List<Vector2> { new Vector2(1.5f, 0f) }, AvoidRadius, LookAhead, maxDistance: 1f);
            Assert.AreEqual(1f, result.x, 1e-5f);
            Assert.AreEqual(0f, result.y, 1e-5f);
        }

        [Test]
        public void ZeroDirection_StaysZero()
        {
            Assert.AreEqual(Vector2.zero, Steer(Vector2.zero, new Vector2(1f, 0f)));
        }
    }
}
