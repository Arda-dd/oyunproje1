using System.Reflection;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class PauseMenuTests
    {
        [Test]
        public void Pause_StopsTime_AndResume_RestoresIt()
        {
            var go = new GameObject("PauseCanvas");
            var panel = new GameObject("PausePanel");
            try
            {
                var menu = go.AddComponent<PauseMenu>();
                typeof(PauseMenu).GetField("panel", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(menu, panel);

                menu.Pause();
                Assert.IsTrue(menu.IsPaused);
                Assert.AreEqual(0f, Time.timeScale);
                Assert.IsTrue(panel.activeSelf);

                menu.Resume();
                Assert.IsFalse(menu.IsPaused);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.IsFalse(panel.activeSelf);
            }
            finally
            {
                Time.timeScale = 1f;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(panel);
            }
        }
    }
}