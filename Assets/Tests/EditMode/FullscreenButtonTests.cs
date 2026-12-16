using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    public class FullscreenButtonTests
    {
        [Test]
        public void Caption_NamesTheModeTheButtonSwitchesTo()
        {
            Assert.AreEqual("Tam Ekran", FullscreenButton.Caption(false));
            Assert.AreEqual("Pencere Modu", FullscreenButton.Caption(true));
        }
    }
}
