using SecondFace.Core.State;
using SecondFace.Core.World;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The fallen searched, in the game (what they have: Core <see cref="Fallen"/>). When a fight is won, one button by its result opens
    /// one page with what everybody within reach of it left; it stays until it is used, the player walks off or another fight begins, and
    /// leaving it loses nothing: a tap on a body, or on what lies where one was, opens the same things. And what they had goes in time, as
    /// the bodies do.
    /// </summary>
    public sealed class FallenSearch : MonoBehaviour
    {
        /// <summary>How often what has gone is looked for (s).</summary>
        private const float Tick = 2f;

        public Walkabout Walkabout;

        private Button _button;
        private Vector3 _at;       // (world metres)
        private bool _wanted;
        private float _next;
        private double _minutes = double.NaN;

        /// <summary>The button a fight's end shows (null when there is none).</summary>
        public Button Button => _button != null && _button.parent != null ? _button : null;

        /// <summary>What a page, a body or a bundle is called; null for what is not somebody's who fell or gave up.</summary>
        public static string Title(FallenState f) => f == null ? null
            : string.IsNullOrEmpty(f.Name) ? Strings.Get("fallen.all") : Strings.Get(f.Laid ? "fallen.left" : "fallen.had", f.Name);

        /// <summary>A fight is won: the button, when anybody within reach has anything.</summary>
        public void Offer()
        {
            Withdraw();
            var ui = UIService.Instance;
            if (ui == null || ui.Hud == null || Walkabout == null || Walkabout.Walker == null) return;
            _at = WorldOrigin.ToWorld(Walkabout.Walker.transform.position);
            if (Fallen.Near(Walkabout.Game, _at.x, _at.y, _at.z).Count == 0) return;
            _button = new Button(() => _wanted = true) { name = "search-fallen" };
            _button.AddToClassList("sf-fallen");
            _button.Add(Icons.Make("search", 40f));
            var label = new Label(Strings.Get("fallen.search")) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("sf-fallen__label");
            _button.Add(label);
            ui.Hud.Add(_button);
        }

        /// <summary>The button goes (used, walked away from, another fight, another game). What they had stays.</summary>
        public void Withdraw()
        {
            if (_button != null) _button.RemoveFromHierarchy();
            _button = null; _wanted = false;
            _minutes = double.NaN;
        }

        private void OnDestroy() => Withdraw();

        private void Update()
        {
            if (Walkabout == null || Walkabout.Game == null || Walkabout.Walker == null) { Withdraw(); return; }
            var g = Walkabout.Game; var me = WorldOrigin.ToWorld(Walkabout.Walker.transform.position);
            var clear = UIService.Instance is { Top: null }; var free = clear && !Walkabout.Busy;
            // (a page that opens as the fight ends is not written over)
            if (_button != null) _button.style.display = clear ? DisplayStyle.Flex : DisplayStyle.None;
            // (tapped while the result still stands, it opens as the fight lets go)
            if (_wanted && free) { Withdraw(); Walkabout.OpenFallen(Fallen.Near(g, _at.x, _at.y, _at.z)); return; }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Tick;
            if (_button != null && !_wanted && (Far(me, _at.x, _at.z, Fallen.Reach) || Fallen.Near(g, _at.x, _at.y, _at.z).Count == 0)) Withdraw();
            if (!free) return;   // (nothing goes from under an open page)
            // what a place clears by its next morning: not before the player's eyes, unless the night went by at once
            var jumped = !double.IsNaN(_minutes) && g.Minutes - _minutes > Townsfolk.Jump;
            _minutes = g.Minutes;
            var dead = Walkabout.Dead;
            if (Fallen.Tidy(g, f => !jumped && (!f.Laid && dead != null && dead.Lies(f.Who) || !Far(me, f.X, f.Z, (float)Core.Npc.Deaths.Far))) == 0) return;
            if (dead != null) dead.Marks();
            if (Walkabout.Piles != null) Walkabout.Piles.Sync(g);
        }

        private static bool Far(Vector3 me, float x, float z, float by) => (x - me.x) * (x - me.x) + (z - me.z) * (z - me.z) > by * by;
    }
}
