using System.Collections;
using NUnit.Framework;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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

        /// <summary>The input goes to the game though no window has the eye (a test run's has none).</summary>
        private static System.Action Heard()
        {
            var s = InputSystem.settings; var (was, back) = (s.editorInputBehaviorInPlayMode, s.backgroundBehavior);
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            return () => { s.editorInputBehaviorInPlayMode = was; s.backgroundBehavior = back; };
        }

        private static void Touch(Touchscreen on, int id, Vector2 at, UnityEngine.InputSystem.TouchPhase phase) =>
            InputSystem.QueueStateEvent(on, new TouchState { touchId = id, position = at, phase = phase });

        /// <summary>A finger that comes and goes between two frames taps (the emulated phone at 3 frames a second lost every one; a phone that
        /// hitches loses some), the first on a screen just found too; one that slides is no tap; one from before is not told now.</summary>
        [UnityTest]
        public IEnumerator ATapShorterThanAFrameIsATap()
        {
            var restore = Heard();
            var screen = InputSystem.AddDevice<Touchscreen>();
            var rig = new GameObject("rig"); rig.SetActive(false); rig.transform.SetParent(_root.transform);
            try
            {
                Mark("person", Vector3.zero, 0.4f, 1.85f);
                Physics.SyncTransforms();
                yield return null;
                var at = On(Vector3.up * 0.9f);
                Touch(screen, 4, at, UnityEngine.InputSystem.TouchPhase.Began); Touch(screen, 4, at, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null; yield return null;
                var taps = _root.AddComponent<TouchInput>();
                taps.Camera = _cam; taps.Rig = rig.AddComponent<OrbitRig>();
                var told = 0; taps.Tapped += (it, _) => { Assert.That(it.Id, Is.EqualTo("person")); told++; };
                yield return null;
                Assert.That(told, Is.EqualTo(0), "a touch of before is not a tap of now");
                Touch(screen, 5, at, UnityEngine.InputSystem.TouchPhase.Began); Touch(screen, 5, at, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null; yield return null;
                Assert.That(told, Is.EqualTo(1), "began and ended in one frame");
                Touch(screen, 6, at, UnityEngine.InputSystem.TouchPhase.Began); Touch(screen, 6, at + Vector2.right * 90f, UnityEngine.InputSystem.TouchPhase.Moved);
                Touch(screen, 6, at + Vector2.right * 90f, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null; yield return null;
                Assert.That(told, Is.EqualTo(1), "a slide is no tap");
                yield return new WaitForSecondsRealtime(0.4f);
                Touch(screen, 7, at, UnityEngine.InputSystem.TouchPhase.Began);
                yield return null; yield return null;
                Assert.That(told, Is.EqualTo(1), "still down");
                Touch(screen, 7, at, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null; yield return null;
                Assert.That(told, Is.EqualTo(2), "and one that lasts over frames is told once");
            }
            finally { InputSystem.RemoveDevice(screen); restore(); }
        }

        /// <summary>Android finds its keyboard with the first key it sends, and sends Back down and up at once: that first one counts.</summary>
        [UnityTest]
        public IEnumerator TheFirstBackOfAKeyboardJustFoundIsHeard()
        {
            var restore = Heard();
            var ui = UiTests.Offscreen(1600, 720, out var rt);
            Keyboard keys = null;
            try
            {
                yield return null;
                var back = 0; ui.BackUnhandled += () => back++;
                keys = InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape)); InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null; yield return null;
                Assert.That(back, Is.EqualTo(1), "the first");
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape)); InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null; yield return null;
                Assert.That(back, Is.EqualTo(2), "and the next");
            }
            finally { if (keys != null) InputSystem.RemoveDevice(keys); restore(); Object.DestroyImmediate(ui.gameObject); rt.Release(); Object.DestroyImmediate(rt); }
        }
    }
}
