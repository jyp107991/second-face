using SecondFace.Core.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// A few words over somebody's head as the player goes by (the content's barks): one person at a time, for as long as it
    /// takes to read, over the head wherever they walk, and gone when they leave the picture. It takes no touch.
    /// </summary>
    public sealed class BarkLabel
    {
        private readonly UIService _ui;
        private readonly VisualElement _area;
        private readonly Label _label;
        private Transform _head;
        private float _left;

        public VisualElement Root => _label;
        /// <summary>The words over a head now (null: nobody is speaking).</summary>
        public string Showing { get; private set; }

        public BarkLabel(UIService ui, VisualElement area)
        {
            _ui = ui; _area = area;
            _label = new Label { name = "hud-bark", pickingMode = PickingMode.Ignore };
            _label.AddToClassList("sf-hud__bark");
            _label.style.display = DisplayStyle.None;
            area.Add(_label);
        }

        public void Say(Transform head, string line)
        {
            _head = head; Showing = line; _label.text = line;
            _left = (float)Reading.Seconds(line);
        }

        /// <summary>A frame of it. <paramref name="view"/>: the walk is in view.</summary>
        public void Tick(float seconds, Camera camera, bool view)
        {
            if (Showing != null && (_head == null || (_left -= seconds) <= 0f || !view)) { Showing = null; _head = null; }
            var on = Showing != null && camera != null;
            if (on)
            {
                var at = camera.WorldToScreenPoint(_head.position + Vector3.up * 0.32f);
                on = at.z > 0f && at.x > 0f && at.x < Screen.width && at.y > 0f && at.y < Screen.height;
                if (on)
                {
                    // (the label's foot stands on the point: UI Toolkit's translate in percent is of its own size)
                    var p = _area.WorldToLocal(_ui.ToPanel(at));
                    _label.style.left = p.x; _label.style.top = p.y;
                }
            }
            _label.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
