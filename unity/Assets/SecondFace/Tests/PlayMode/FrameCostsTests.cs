using System.Collections;
using NUnit.Framework;
using SecondFace.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>The reading of where a frame's time goes (<see cref="FrameCosts"/>) finds the engine's own markers and tells the dearest first.</summary>
    public class FrameCostsTests
    {
        [UnityTest]
        public IEnumerator AFramesCostsAreRead()
        {
            var go = new GameObject("costs under test");
            var costs = go.AddComponent<FrameCosts>();
            yield return costs.StartCoroutine(costs.Read());
            Object.Destroy(go);
            Debug.Log(FrameCosts.Last);
            Assert.That(FrameCosts.Last, Does.StartWith("Frame costs"));
            var lines = FrameCosts.Last.Split('\n');
            Assert.That(lines.Length, Is.GreaterThan(5), "markers that ran");
            double Ms(string l) => double.Parse(l.Trim().Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 2; i < lines.Length; i++) Assert.That(Ms(lines[i]), Is.LessThanOrEqualTo(Ms(lines[i - 1]) + 1e-9), "dearest first");
        }
    }
}
