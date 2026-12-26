using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// What lies between two of the closing pages' pictures (<see cref="ClosingPages"/>): the last picture as it stood, held
    /// over the world while the next is made behind it, and the dark it goes down into and the next comes up from. It is
    /// open under the page from the first picture to the last, so the HUD stays away and no touch reaches the world.
    /// </summary>
    public sealed class StillScreen : UIScreen
    {
        private VisualElement _last, _dark;
        private RenderTexture _held;
        private float _drift;

        public override bool Opaque => false;
        public override bool HidesHud => true;

        /// <summary>The last picture is held over the world.</summary>
        public bool Holding => _held != null;

        /// <summary>How dark it is over the picture (0 clear, 1 black).</summary>
        public float Dark
        {
            get => _darkness;
            set { _darkness = Mathf.Clamp01(value); if (_dark != null) _dark.style.opacity = _darkness; }
        }
        private float _darkness;

        protected internal override VisualElement Build()
        {
            var root = new VisualElement();
            root.AddToClassList("sf-still");
            _last = Sheet("sf-still__last");
            _dark = Sheet("sf-still__dark");
            root.Add(_last);
            root.Add(_dark);
            _last.style.display = DisplayStyle.None;
            _dark.style.opacity = _darkness;
            return root;
        }

        private static VisualElement Sheet(string cls)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(cls);
            e.style.position = Position.Absolute;
            e.style.left = 0; e.style.top = 0; e.style.right = 0; e.style.bottom = 0;
            e.style.backgroundColor = Color.black;   // (under the picture too: nothing of the next is seen through it)
            return e;
        }

        /// <summary>Holds what the camera sees now over the world (what is held already stays: the next was not ready).</summary>
        public void Hold(Camera camera)
        {
            if (camera == null || _held != null || _last == null) return;
            var aspect = camera.pixelHeight > 0 ? (float)camera.pixelWidth / camera.pixelHeight : 16f / 9f;
            var w = Mathf.Clamp(camera.pixelWidth, 320, 1600);
            _held = CameraPicture.Take(camera, w, Mathf.RoundToInt(w / aspect));
            if (_held == null) return;
            _last.style.backgroundImage = Background.FromRenderTexture(_held);
            _last.style.display = DisplayStyle.Flex;
            _drift = 0f;
            Drift(0f);
        }

        /// <summary>The held picture goes on coming nearer, barely, so a longer wait is not a stopped screen.</summary>
        public void Drift(float seconds)
        {
            if (_held == null) return;
            _drift += seconds;
            var s = 1f + 0.03f * (1f - Mathf.Exp(-_drift / 12f));
            _last.style.scale = new Scale(new Vector3(s, s, 1f));
        }

        /// <summary>Lets the held picture go (the world behind is the next one).</summary>
        public void Let()
        {
            if (_last != null) { _last.style.display = DisplayStyle.None; _last.style.backgroundImage = new StyleBackground(StyleKeyword.None); }
            if (_held != null) { _held.Release(); Object.Destroy(_held); }
            _held = null;
        }

        protected internal override void Hidden() => Let();

        /// <summary>The pages are turned by their own answers.</summary>
        protected internal override bool Back() => false;
    }
}
