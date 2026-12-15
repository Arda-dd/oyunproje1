using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    public class DarknessOverlayTests
    {
        [Test]
        public void ShadeAlpha_ClearInsideLitRadius()
        {
            Assert.AreEqual(0f, DarknessOverlay.ShadeAlpha(0.5f, 1.3f, 2.4f), 1e-6f);
        }

        [Test]
        public void ShadeAlpha_FullBeyondFadeRadius()
        {
            Assert.AreEqual(1f, DarknessOverlay.ShadeAlpha(5f, 1.3f, 2.4f), 1e-6f);
        }

        [Test]
        public void ShadeAlpha_GrowsBetweenRadii()
        {
            float near = DarknessOverlay.ShadeAlpha(1.6f, 1.3f, 2.4f);
            float far = DarknessOverlay.ShadeAlpha(2.1f, 1.3f, 2.4f);
            Assert.Greater(near, 0f);
            Assert.Less(far, 1f);
            Assert.Less(near, far);
        }
    }
}
