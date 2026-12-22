using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// A photograph just taken (the content's <c>photo</c>; <see cref="SecondFace.Game.Play.Photograph"/>): the flash, then
    /// the print laid a little crooked over the scene, in the part of the screen a conversation leaves free, and gone again
    /// after a few seconds; or an old one laid down with no flash (<see cref="SecondFace.Game.Play.OldPrint"/>) and left there
    /// while it is read. It takes no touches and holds nothing up: the conversation goes on beside it.
    /// </summary>
    public sealed class PrintCard : UIScreen
    {
        /// <summary>The flash's fading, the print's coming in and going, and how long it lies there (s).</summary>
        public const float Flash = 0.55f, Fade = 0.45f, Stay = 5f;

        private readonly RenderTexture _picture;
        private readonly bool _taken;
        private VisualElement _flash, _print;
        private float _t;

        /// <summary>The picture is the card's own (it is released as the card goes). <paramref name="taken"/>: taken this moment
        /// (the flash, and it goes by itself); else it lies there until it is taken away.</summary>
        public PrintCard(RenderTexture picture, bool taken = true) { _picture = picture; _taken = taken; if (!taken) _t = Flash; }

        public override bool Opaque => false;
        public override bool PassesTouches => true;

        /// <summary>The print's element (tests read where it lies).</summary>
        public VisualElement Print => _print;

        protected internal override VisualElement Build()
        {
            var root = new VisualElement { pickingMode = PickingMode.Ignore };
            root.AddToClassList("sf-print");
            _print = new VisualElement { pickingMode = PickingMode.Ignore };
            _print.AddToClassList("sf-print__paper");
            var image = new Image { image = _picture, scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            image.AddToClassList("sf-print__picture");
            image.style.backgroundColor = Color.black;
            _print.Add(image);
            // (the picture as wide as the paper leaves it, and its own shape)
            image.RegisterCallback<GeometryChangedEvent>(e => { if (e.newRect.width > 0f && _picture != null) image.style.height = e.newRect.width * _picture.height / _picture.width; });
            _print.style.opacity = 0f;
            root.Add(_print);
            _flash = new VisualElement { pickingMode = PickingMode.Ignore };
            _flash.AddToClassList("sf-print__flash");
            _flash.style.opacity = _taken ? 1f : 0f;
            root.Add(_flash);
            return root;
        }

        /// <summary>Moves the card on (seconds of real time); false once it has gone and is to be taken away.</summary>
        public bool Tick(float seconds)
        {
            _t += seconds;
            var f = Mathf.Clamp01(1f - _t / Flash);
            _flash.style.opacity = f * f;
            var coming = Mathf.Clamp01((_t - Flash * 0.5f) / Fade);
            var going = _taken ? Mathf.Clamp01((_t - Flash - Fade - Stay) / Fade) : 0f;
            _print.style.opacity = Mathf.Min(coming, 1f - going);
            _print.style.translate = new Translate(0f, 24f * (1f - Mathf.SmoothStep(0f, 1f, coming)));
            return going < 1f;
        }

        protected internal override void Hidden()
        {
            if (_picture == null) return;
            _picture.Release();
            Object.Destroy(_picture);
        }
    }
}
