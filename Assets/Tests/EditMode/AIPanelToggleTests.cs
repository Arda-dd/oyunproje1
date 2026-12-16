using System.Reflection;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class AIPanelToggleTests
    {
        [Test]
        public void Toggle_ShowsAndHidesThePanel()
        {
            var hud = new GameObject("HUD");
            var panel = new GameObject("AIPanel");
            try
            {
                var toggle = hud.AddComponent<AIPanelToggle>();
                typeof(AIPanelToggle).GetField("panel", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(toggle, panel);
                panel.SetActive(false);

                toggle.Toggle();
                Assert.IsTrue(panel.activeSelf);

                toggle.Toggle();
                Assert.IsFalse(panel.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(hud);
                Object.DestroyImmediate(panel);
            }
        }
    }
}
