using System;
using System.Linq;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class SceneSetupTests
    {
        [Test]
        public void SortingLayers_ExistInProject_BackToFront()
        {
            string[] defined = SortingLayer.layers.Select(layer => layer.name).ToArray();
            int[] positions = SortingLayers.BackToFront.Select(name => Array.IndexOf(defined, name)).ToArray();
            CollectionAssert.DoesNotContain(positions, -1);
            CollectionAssert.IsOrdered(positions);
        }

        [Test]
        public void RoundManager_InvokesUnityEvent_WhenRoundEnds()
        {
            var go = new GameObject("RoundManager");
            try
            {
                var round = go.AddComponent<RoundManager>();
                int calls = 0;
                round.OnRoundEnded.AddListener(() => calls++);
                typeof(RoundManager).GetMethod("EndRound", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(round, null);
                Assert.AreEqual(1, calls);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
