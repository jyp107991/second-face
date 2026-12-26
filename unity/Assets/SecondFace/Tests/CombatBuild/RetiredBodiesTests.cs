using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.EditorTools;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>The app's size (P13): with the build's swap nothing the game holds leads to a body it no longer shows.</summary>
    public class RetiredBodiesTests
    {
        [Test]
        public void TheAppNamesNoRetiredBody()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldAssets>(RetiredBodies.Asset);
            Assert.That(RetiredBodies.Missing(world), Is.Null);
            var app = Object.Instantiate(world);
            try
            {
                RetiredBodies.Swap(app);
                var held = new HashSet<string>();
                var p = new SerializedObject(app).GetIterator();
                while (p.Next(true))
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null)
                    {
                        var path = AssetDatabase.GetAssetPath(p.objectReferenceValue);
                        if (path.StartsWith("Assets/")) held.Add(path);
                    }
                Assert.That(held.Count, Is.GreaterThan(5));
                var old = held.ToDictionary(h => h, h => AssetDatabase.GetDependencies(h, true).Where(d => d.StartsWith("Assets/SecondFace/People/Player/") || d.StartsWith("Assets/SecondFace/People/Bakeoff/")).ToArray())
                    .Where(e => e.Value.Length > 0).Select(e => $"{e.Key} leads to {string.Join(", ", e.Value.Take(3))} ({e.Value.Length})").ToArray();
                Assert.That(old, Is.Empty, string.Join("\n", old));
            }
            finally { Object.DestroyImmediate(app); }
        }
    }
}
