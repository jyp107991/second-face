using System.Collections;
using NUnit.Framework;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>What a finger means, seen from the game's camera height: a thing's own sides are the thing, a wall before it is not,
    /// and a person is a finger wide however small they look.</summary>
    public class TapTests
    {
        private GameObject _root;
        private Camera _cam;
        private RenderTexture _rt;

        [SetUp]
        public void Raise()
        {
            _root = new GameObject("taps");
            _rt = new RenderTexture(1600, 720, 24);
            _cam = new GameObject("camera").AddComponent<Camera>();
            _cam.transform.SetParent(_root.transform);
            _cam.targetTexture = _rt; _cam.fieldOfView = 30f;
            _cam.transform.position = new Vector3(5000f, 20f, -16f); _cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.SetParent(_root.transform);
            ground.transform.position = new Vector3(5000f, -0.5f, 0f); ground.transform.localScale = new Vector3(200f, 1f, 200f);
        }

        [TearDown]
        public void Clear() { Object.DestroyImmediate(_root); _rt.Release(); Object.DestroyImmediate(_rt); }

        private GameObject Box(Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(_root.transform);
            go.transform.position = new Vector3(5000f, 0f, 0f) + at + Vector3.up * (size.y / 2f); go.transform.localScale = size;
            return go;
        }

        private Interactable Mark(string id, Vector3 at, float radius, float height)
        {
            var go = new GameObject(id);
            go.transform.SetParent(_root.transform);
            go.transform.position = new Vector3(5000f, 0f, 0f) + at;
            return Interactable.Add(go, id, id, radius, height, "open");
        }

        private Vector2 On(Vector3 at) => _cam.WorldToScreenPoint(new Vector3(5000f, 0f, 0f) + at);

        [UnityTest]
        public IEnumerator AFingerFindsWhatItIsOn()
        {
            var locker = Mark("locker", Vector3.zero, 0.5f, 1.2f);
            var body = Box(Vector3.zero, new Vector3(1.2f, 2f, 1.2f));
            var hidden = Mark("hidden", new Vector3(8f, 0f, 0f), 0.5f, 1.2f);
            Box(new Vector3(8f, 0f, -2f), new Vector3(6f, 5f, 0.3f));
            var person = Mark("person", new Vector3(-8f, 0f, 0f), 0.4f, 1.85f);
            Physics.SyncTransforms();
            yield return null;
            Assert.That(Interactable.Under(_cam, On(Vector3.up * 0.9f)), Is.Null, "its own sides stand before it");
            locker.Stands(body.transform);
            Assert.That(Interactable.Under(_cam, On(Vector3.up * 0.9f)), Is.SameAs(locker), "now they are it");
            Assert.That(Interactable.Under(_cam, On(Vector3.up * 1.95f)), Is.SameAs(locker), "its top too");
            Assert.That(Interactable.Near(_cam, On(new Vector3(8f, 0.6f, 0f))), Is.Null, "a wall before it is a wall");
            Assert.That(hidden, Is.Not.Null);
            var edge = On(new Vector3(-7.6f, 0.9f, 0f));
            Assert.That(Interactable.Under(_cam, edge + Vector2.right * 15f), Is.Null);
            Assert.That(Interactable.Near(_cam, edge + Vector2.right * 15f), Is.SameAs(person), "within half a finger of them");
            Assert.That(Interactable.Near(_cam, edge + Vector2.right * 60f), Is.Null, "and the ground beside them is the ground");
        }
    }
}
