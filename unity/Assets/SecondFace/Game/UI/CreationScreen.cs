using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>What character creation works with: the rules' state, the two bodies, the idle, the dice, and what
    /// happens when the player begins.</summary>
    public sealed class CreationModel
    {
        public Creation Creation = Creation.Start();
        public GameObject BodyF, BodyM;
        /// <summary>The Rocketbox people (the player is one of them when given).</summary>
        public SecondFace.Game.People.RocketboxCatalog Rocketbox;
        public RuntimeAnimatorController Idle;
        public Rng Rng = new();
        /// <summary>The player as made and the origin they came from (null when made from scratch).</summary>
        public Action<PlayerCharacter, string> Done;
    }

    /// <summary>
    /// Character creation (P5.3i, DESIGN §4, DESIGN_UNITY §6 "the sculptor is a full screen with the live face"): the
    /// player's body stands on the left under the studio light (framed on the face while the face is made; a drag turns
    /// them), the pages on the right: who (an origin or someone of your own, a name, pronouns), the face (the sculptor's
    /// sliders by feature, another face, an even one), the look (the skin's tone, undertone and freckles, the hair's
    /// colour, the eyes', a scar, a tattoo), the body (body type, height, the clothes' dyes), the attributes
    /// (the standard spread or the rolled start: roll, keep, recall, then move points), skills and traits (three tags, up
    /// to two traits), and begin (what is still missing, then begin). The rules are Core <see cref="Creation"/>.
    /// </summary>
    public sealed class CreationScreen : UIScreen
    {
        public static readonly string[] Pages = { "who", "face", "look", "body", "attributes", "skills", "begin" };

        private readonly CreationModel _m;
        private readonly Dictionary<string, Button> _tabs = new();
        private ScrollView _scroll;
        private VisualElement _page;
        private Image _figureImage;
        private Label _caption;
        private IVisualElementScheduledItem _breath;
        private string _faceGroup = Sculpt.Groups[0];
        private bool _dragging;
        private float _dragX;

        public string Page { get; private set; } = "who";
        public Figure Figure { get; private set; }
        public Creation Creation => _m.Creation;
        public VisualElement Content => _page;
        public Button Tab(string page) => _tabs.TryGetValue(page, out var b) ? b : null;
        public Image FigureImage => _figureImage;

        public CreationScreen(CreationModel model) { _m = model; }

        protected internal override VisualElement Build()
        {
            var root = new VisualElement();
            root.AddToClassList("sf-creation");
            var safe = new VisualElement();
            safe.AddToClassList(UIService.SafeClass);
            root.Add(safe);
            var body = new VisualElement();
            body.AddToClassList("sf-creation__body");
            safe.Add(body);

            var stage = new VisualElement { name = "stage" };
            stage.AddToClassList("sf-creation__stage");
            _figureImage = new Image { name = "figure", scaleMode = ScaleMode.ScaleAndCrop };
            _figureImage.AddToClassList("sf-pack__figure");
            stage.Add(_figureImage);
            _caption = new Label { name = "caption", pickingMode = PickingMode.Ignore };
            _caption.AddToClassList("sf-creation__caption");
            stage.Add(_caption);
            stage.RegisterCallback<PointerDownEvent>(e => { _dragging = true; _dragX = e.position.x; });
            stage.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!_dragging || Figure == null) return;
                Figure.Yaw += (e.position.x - _dragX) * 0.6f;
                _dragX = e.position.x;
                DrawFigure();
            });
            stage.RegisterCallback<PointerUpEvent>(_ => _dragging = false);
            stage.RegisterCallback<PointerLeaveEvent>(_ => _dragging = false);
            body.Add(stage);

            var paper = new VisualElement();
            paper.AddToClassList("sf-creation__paper");
            var tabs = new VisualElement();
            tabs.AddToClassList("sf-creation__tabs");
            foreach (var p in Pages)
            {
                var page = p;
                var tab = new Button(() => Show(page)) { name = "tab-" + p };
                tab.AddToClassList("sf-creation__tab");
                Strings.Bind(tab, "create." + p);
                tabs.Add(tab);
                _tabs[p] = tab;
            }
            paper.Add(tabs);
            _scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped,
            };
            _scroll.AddToClassList("sf-creation__scroll");
            _page = new VisualElement { name = "page" };
            _scroll.Add(_page);
            paper.Add(_scroll);
            body.Add(paper);
            return root;
        }

        protected internal override void Shown()
        {
            MakeFigure();
            Show(Page);
        }

        protected internal override void Hidden()
        {
            _breath?.Pause();
            _breath = null;
            Figure?.Dispose();
            Figure = null;
        }

        /// <summary>The figure after the people may have changed (each origin brings one): someone of it, where the one shown is not. (Choosing
        /// an origin left the person before it under the new people's name.)</summary>
        private void Follow()
        {
            if (_m.Rocketbox != null && (Creation.Look.Rb == null || !Offered(Creation.Look.Rb))) MakeFigure();
            else Restyle();
        }

        private void MakeFigure()
        {
            Figure?.Dispose();
            // (and on the first figure: a person of another people than the one shown chosen is replaced by the first of it)
            if (_m.Rocketbox != null && (Creation.Look.Rb == null || _m.Rocketbox.Get(Creation.Look.Rb) == null || !Offered(Creation.Look.Rb))) { Creation.Look.Rb = null; PickPerson(0); }
            var prefab = PlayerBody.Base(Creation.Look, _m.BodyF, _m.BodyM, _m.Rocketbox);
            Figure = Figure.Create(prefab, _m.Idle, 720, 800);   // about the stage's own shape: nothing cropped
            if (Figure == null) return;
            _figureImage.image = Figure.Texture;
            Restyle();
            _breath ??= Root.schedule.Execute(() => { if (!_dragging) DrawFigure(); }).Every(120);
        }

        /// <summary>The figure as the look now stands: the face, the height, the clothes and their dyes.</summary>
        private void Restyle()
        {
            if (Figure == null) return;
            var look = Creation.Look;
            Figure.Scale = LookView.Scale(look);
            Figure.Dress(PlayerBody.Own(Figure.Wardrobe, look));
            Wear(look);
            DrawFigure();
            Root.schedule.Execute(DrawFigure).ExecuteLater(1);
        }

        /// <summary>Puts the look on the figure, and a library's person's scar and tattoo into their own skin (<see cref="FaceMarks"/>).</summary>
        private void Wear(PlayerLook look)
        {
            Figure.Look(look);
            if (Rb) AgedFace.Put(Figure.Body, look, 0);
        }

        public void DrawFigure()
        {
            if (Figure == null) return;
            Figure.Draw();
            _figureImage.MarkDirtyRepaint();
        }

        /// <summary>Back goes a page back, and from the first asks before the person being made is let go.</summary>
        protected internal override bool Back()
        {
            var at = Array.IndexOf(Pages, Page);
            if (at > 0) { Show(Pages[at - 1]); return false; }
            if (!_begun && string.IsNullOrWhiteSpace(Creation.Sheet.Name)) return true;
            UI.Open(new ConfirmScreen(Strings.Get("create.leave"), Strings.Get("create.leave_yes"), Strings.Get("create.leave_no"), Close));
            return false;
        }
        private bool _begun;

        /// <summary>Turns to a page.</summary>
        public void Show(string page)
        {
            Page = page;
            if (page != Pages[0]) _begun = true;
            foreach (var kv in _tabs) kv.Value.EnableInClassList("sf-creation__tab--on", kv.Key == page);
            if (Figure != null)
            {
                Figure.Close = page == "face" || page == "look";
                DrawFigure();
            }
            _page.Clear();
            switch (page)
            {
                case "who": Who(); break;
                case "face": Face(); break;
                case "look": LookPage(); break;
                case "body": BodyPage(); break;
                case "attributes": Attributes(); break;
                case "skills": Skills(); break;
                case "begin": Begin(); break;
            }
            _caption.text = string.IsNullOrWhiteSpace(Creation.Sheet.Name) ? "" : Creation.Sheet.Name;
            _scroll.scrollOffset = Vector2.zero;
        }

        private void Refresh() => Show(Page);

        // --- the pieces of a page ------------------------------------------------------------------------------

        private Label Heading(string key, params object[] args)
        {
            var l = new Label(Strings.Get(key, args));
            l.AddToClassList("sf-creation__heading");
            _page.Add(l);
            return l;
        }

        private Label Note(string text)
        {
            var l = new Label(text);
            l.AddToClassList("sf-creation__note");
            _page.Add(l);
            return l;
        }

        private static Button Choice(string text, bool on, Action act, string name = null, string sub = null)
        {
            var b = new Button(act) { name = name };
            b.AddToClassList("sf-creation__choice");
            b.EnableInClassList("sf-creation__choice--on", on);
            var t = new Label(text) { pickingMode = PickingMode.Ignore };
            t.AddToClassList("sf-creation__choice-text");
            b.Add(t);
            if (!string.IsNullOrEmpty(sub))
            {
                var s = new Label(sub) { pickingMode = PickingMode.Ignore };
                s.AddToClassList("sf-creation__choice-sub");
                b.Add(s);
            }
            return b;
        }

        private VisualElement Row(string cls = "sf-creation__row")
        {
            var r = new VisualElement();
            r.AddToClassList(cls);
            _page.Add(r);
            return r;
        }

        private Button Act(VisualElement into, string key, Action act, bool quiet = false, string name = null, params object[] args)
        {
            var b = new Button(act) { name = name ?? key.Replace("create.", "c-") };
            b.AddToClassList("sf-button");
            if (quiet) b.AddToClassList("sf-button--quiet");
            b.AddToClassList("sf-creation__action");
            b.text = Strings.Get(key, args);
            into.Add(b);
            return b;
        }

        private Slider Slider(string label, float min, float max, float value, Action<float> set, string name)
        {
            var row = new VisualElement { name = name };
            row.AddToClassList("sf-creation__slider");
            var l = new Label(label);
            l.AddToClassList("sf-creation__slider-label");
            row.Add(l);
            var s = new Slider(min, max) { value = value };
            s.AddToClassList("sf-creation__slider-bar");
            s.RegisterValueChangedCallback(e => set(e.newValue));
            row.Add(s);
            _page.Add(row);
            return s;
        }

        // --- who ---------------------------------------------------------------------------------------------------

        private void Who()
        {
            Heading("create.origin");
            var grid = Row("sf-creation__cards");
            foreach (var o in Creation.Origins())
            {
                var id = o.Id;
                grid.Add(Choice(o.Name, Creation.Origin == id, () => { Creation.Choose(id); Follow(); Refresh(); }, "origin-" + id, o.Blurb));
            }
            grid.Add(Choice(Strings.Get("create.own"), Creation.Origin == null, () => { Creation.Custom(); Follow(); Refresh(); }, "origin-own", Strings.Get("create.own_note")));

            Named();

            Heading("create.pronouns");
            var row = Row();
            foreach (var p in new[] { "she", "he", "they" })
            {
                var pr = p;
                row.Add(Choice(Strings.Get("create.pronoun." + p), Creation.Pronouns == p, () => { Creation.Pronouns = pr; Refresh(); }, "pronoun-" + p));
            }
        }

        /// <summary>The name, to be typed. A phone's keyboard put away with Back gives up what was typed (it counts as a change of
        /// mind), and most people put it away so: what stood on it is kept.</summary>
        private TextField Named(System.Action changed = null)
        {
            Heading("create.name");
            var field = new TextField { name = "name", value = Creation.Sheet.Name ?? "", maxLength = 28 };
            field.AddToClassList("sf-creation__field");
            field.RegisterValueChangedCallback(e => { Creation.Sheet.Name = e.newValue; _caption.text = e.newValue; changed?.Invoke(); });
            var typed = new TypedWord();
            field.schedule.Execute(() =>
            {
                var board = field.touchScreenKeyboard;
                var kept = typed.Tick(board != null, board != null && board.status == TouchScreenKeyboard.Status.Visible, board?.text);
                if (kept != null && field.value != kept) field.value = kept;
            }).Every(50);
            _page.Add(field);
            return field;
        }

        // --- the face ----------------------------------------------------------------------------------------------

        private bool Rb => _m.Rocketbox != null && Creation.Look.Rb != null;

        /// <summary>The Rocketbox people this player may be (their sex; their people, and those nearest it where it has too few).</summary>
        private List<RbPerson> Choices() =>
            PlayerPeople.Of(Creation.Look.Body == "m", Creation.Look.Heritage).Where(p => _m.Rocketbox != null && _m.Rocketbox.Get(p.Id) != null).ToList();

        /// <summary>Whether a person is one of those offered for the people chosen. (Only the people's own counted: the step to a neighbour's
        /// face went back to the first.)</summary>
        private bool Offered(string rb) => Choices().Any(p => p.Id == rb);

        /// <summary>Steps to the next (or previous) person; 0 keeps the current one if it is still a choice, else the first.
        /// A new person starts from their own photographed face.</summary>
        private void PickPerson(int step)
        {
            var c = Choices();
            if (c.Count == 0) { Creation.Look.Rb = null; return; }
            var i = c.FindIndex(p => p.Id == Creation.Look.Rb);
            var next = c[i < 0 ? 0 : ((i + step) % c.Count + c.Count) % c.Count].Id;
            if (next != Creation.Look.Rb) Creation.Look.Face = new Dictionary<string, float>();
            Creation.Look.Rb = next;
        }

        private void Face()
        {
            // the player's people first (owner, pass 9): a face drawn from their archetypes, the skin, hair and eyes as they
            // come among them; every slider after is the player's own
            Heading("create.heritage");
            var peoples = Row("sf-creation__chips");
            foreach (var (id, _) in Bodies.Clusters)
            {
                var cluster = id;
                var chip = Choice(Strings.Get("create.heritage." + id), Creation.Look.Heritage == id, () =>
                {
                    Creation.Heritage(cluster, _m.Rng);
                    // (a person of the people chosen, the first of them: kept as they were, every face of the player's sex being
                    // a choice, choosing "East Asian" left a North European woman on the stage, 2026-11-16)
                    if (Rb) { Creation.Look.Rb = null; PickPerson(0); MakeFigure(); }
                    Restyle();
                    Refresh();
                }, "heritage-" + id);
                chip.AddToClassList("sf-creation__chip");
                peoples.Add(chip);
            }
            if (Rb)
            {
                // who they are among Knock's world's people (Rocketbox's own, as photographed); the sliders after shape them
                Heading("create.person");
                var who = Row();
                var c = Choices();
                var at = c.FindIndex(p => p.Id == Creation.Look.Rb);
                Act(who, "create.person_prev", () => { PickPerson(-1); MakeFigure(); Refresh(); }, name: "person-prev");
                var index = new Label($"{at + 1} / {c.Count}") { name = "person-index" };
                index.AddToClassList("sf-creation__slider-label"); index.AddToClassList("sf-creation__index");
                who.Add(index);
                Act(who, "create.person_next", () => { PickPerson(1); MakeFigure(); Refresh(); }, name: "person-next");
            }
            var actions = Row();
            Act(actions, "create.another_face", () =>
            {
                // (one of the library's: other proportions on the photographed face, as real people of theirs differ; the library has one or two
                // women of some peoples, V79)
                var p = Rb ? RbPeople.Of(Creation.Look.Rb) : null;
                if (p != null) Creation.Look.Face = RocketboxSculpt.Another(p.Id, p.Male, p.People, p.Age, _m.Rng, Creation.Look.Face);
                else Creation.NewFace(_m.Rng, Creation.Look.Face);
                Restyle();
                Refresh();
            }, name: "another-face");
            Act(actions, Rb ? "create.own_face" : "create.even_face", () => { Creation.Look.Face = new Dictionary<string, float>(); Restyle(); Refresh(); }, quiet: true);
            var groups = Row("sf-creation__chips");
            foreach (var g in Sculpt.Groups)
            {
                var group = g;
                var chip = Choice(Strings.Get("face.group." + g), _faceGroup == g, () => { _faceGroup = group; Refresh(); }, "group-" + g);
                chip.AddToClassList("sf-creation__chip");
                groups.Add(chip);
            }
            foreach (var s in Sculpt.Sliders.Where(x => x.Group == _faceGroup))
            {
                var slider = s;
                var v = Creation.Look.Face.TryGetValue(s.Id, out var x) ? x : 0f;
                var (lo, hi) = Rb && RocketboxSculpt.Knows(Creation.Look.Rb) && RocketboxSculpt.Calibrated(s.Id) ? RocketboxSculpt.Limits(Creation.Look.Rb, s.Id) : (s.Min, 1f);
                Slider(Strings.Get("face." + s.Id), Mathf.Max(s.Min, lo), Mathf.Min(1f, hi), v, nv =>
                {
                    Creation.Look.Face[slider.Id] = nv;
                    var face = Figure != null ? Figure.Face : null;
                    if (face != null) face.Set(slider.Id, nv);
                    DrawFigure();
                }, "slider-" + s.Id);
            }
        }

        // --- the look ----------------------------------------------------------------------------------------------

        private void LookPage()
        {
            var look = Creation.Look;
            void Show() { if (Figure != null) { Wear(look); DrawFigure(); } }
            void Scars()
            {
                // (a mark just chosen is turned to the eye)
                void Turn(string mark) { if (Rb && Figure != null && FaceMarks.Known(mark)) Figure.Yaw = FaceMarks.Turn(mark); }
                Heading("create.scar");
                // (a mark their hair lies over is not to be chosen, and one chosen with another face comes off)
                if (FaceMarks.Under(look.Tattoo, look.Rb)) look.Tattoo = null;
                Marks("scar", Looks.Scars, look.Scar, v => { look.Scar = v; Turn(v); Show(); Refresh(); });
                Heading("create.tattoo");
                Marks("tattoo", Looks.Tattoos.Where(t => !FaceMarks.Under(t, look.Rb)), look.Tattoo, v => { look.Tattoo = v; Turn(v); Show(); Refresh(); });
            }
            if (Rb)
            {
                // a Rocketbox person's skin, hair and eyes are their own, as photographed (the owner's people rule); what life did to
                // that skin is the player's to say
                Heading("create.skin");
                var own = new Label(Strings.Get("create.look_own"));
                own.AddToClassList("sf-creation__note");
                _page.Add(own);
                Scars();
                return;
            }
            Heading("create.skin");
            Slider(Strings.Get("create.tone"), -1f, 1f, look.Skin, v => { look.Skin = v; Show(); }, "slider-tone");
            Slider(Strings.Get("create.undertone"), -1f, 1f, look.Undertone, v => { look.Undertone = v; Show(); }, "slider-undertone");
            Slider(Strings.Get("create.freckles"), 0f, 1f, look.Freckles, v => { look.Freckles = v; Show(); }, "slider-freckles");
            Heading("create.hair");
            var styles = Row("sf-creation__chips");
            var style = look.Hair ?? Looks.OwnHair(look.Body);
            foreach (var h in Looks.Hair)
            {
                var id = h;
                var chip = Choice(Strings.Get("hair." + h), style == h, () => { look.Hair = id; Show(); Refresh(); }, "hair-" + h);
                chip.AddToClassList("sf-creation__chip");
                styles.Add(chip);
            }
            var hair = Row();
            hair.AddToClassList("sf-creation__swatches");
            foreach (var c in Looks.HairColours)
            {
                var colour = c;
                hair.Add(Swatch($"hair-{c:x6}", LookView.Colour(c), look.HairColour == c, () => { look.HairColour = colour; look.HairBase = colour; Show(); Refresh(); }));
            }
            // the brows' style (fine, natural, full for a woman; sparse, natural, heavy for a man) and, for a man, the hairline
            Heading("create.brows");
            var brows = Row("sf-creation__chips");
            for (var b = 0; b < 3; b++)
            {
                var k = b;
                var chip = Choice(Strings.Get($"create.brows.{look.Body}{b}"), look.Brows == b, () => { look.Brows = k; Show(); Refresh(); }, "brows-" + b);
                chip.AddToClassList("sf-creation__chip");
                brows.Add(chip);
            }
            if (look.Body == "m")
                Slider(Strings.Get("create.hairline"), 0f, 1f, look.Bald, v => { look.Bald = v; Show(); }, "slider-hairline");
            Heading("create.eyes");
            var eyes = Row();
            eyes.AddToClassList("sf-creation__swatches");
            foreach (var (id, rgb) in Looks.Eyes)
            {
                var eye = id;
                eyes.Add(Swatch("eyes-" + id, LookView.Colour(rgb), look.Eyes == id, () => { look.Eyes = eye; Show(); Refresh(); }));
            }
            Scars();
            if (look.Body == "m")
            {
                Heading("create.beard");
                Marks("beard", Looks.Beards, look.Beard, v => { look.Beard = v; Show(); Refresh(); });
            }
        }

        private static Button Swatch(string name, Color colour, bool on, Action act)
        {
            var sw = new Button(act) { name = name };
            sw.AddToClassList("sf-creation__swatch");
            sw.EnableInClassList("sf-creation__swatch--on", on);
            sw.style.backgroundColor = colour;
            return sw;
        }

        private void Marks(string kind, IEnumerable<string> ids, string current, Action<string> set)
        {
            var row = Row("sf-creation__chips");
            var none = Choice(Strings.Get("create.none"), current == null, () => set(null), kind + "-none");
            none.AddToClassList("sf-creation__chip");
            row.Add(none);
            foreach (var id in ids)
            {
                var mark = id;
                var chip = Choice(Strings.Get(kind + "." + id), current == id, () => set(mark), kind + "-" + id);
                chip.AddToClassList("sf-creation__chip");
                row.Add(chip);
            }
        }

        // --- the body ----------------------------------------------------------------------------------------------

        /// <summary>The body's shapes the creation offers, top to toe (not age or ancestry: the face and skin are chosen).</summary>
        private static readonly string[] BodyShapes =
            { "body-shoulders", "body-vshape", "body-chest", "body-pecs", "body-bust", "body-firm", "body-lift", "body-spacing", "body-point", "body-fullness",
              "body-arms", "body-waist", "body-belly", "body-tone", "body-hips", "body-seat", "body-thighs", "body-legs" };

        /// <summary>A Rocketbox person's own clothes in the player's dyes: the top, the legs, a second piece.</summary>
        private void RbClothes()
        {
            Heading("create.clothes");
            var now = PlayerBody.Dyes(Creation.Look);
            foreach (var (slot, current) in new[] { ("top", now.Top), ("legs", now.Legs), ("accent", now.Accent) })
            {
                var part = slot;
                var label = new Label(Strings.Get("create.dye.rb_" + part));
                label.AddToClassList("sf-creation__slider-label");
                _page.Add(label);
                var swatches = Row();
                swatches.AddToClassList("sf-creation__swatches");
                foreach (var dye in Looks.Dyes)
                {
                    var colour = dye;
                    swatches.Add(Swatch($"dye-{part}-{colour:x6}", LookView.Colour(colour), current == colour, () => { Creation.Look.Dyes[part] = colour; Restyle(); Refresh(); }));
                }
            }
        }

        private void BodyPage()
        {
            Heading("create.body_type");
            var row = Row();
            foreach (var b in new[] { "f", "m" })
            {
                var body = b;
                row.Add(Choice(Strings.Get("create.body." + b), Creation.Look.Body == b, () =>
                {
                    if (Creation.Look.Body == body) return;
                    Creation.Look.Body = body;
                    Creation.NewFace(_m.Rng, null);   // a face of the body's own sex (a woman's jaw is never a man's)
                    if (_m.Rocketbox != null) { Creation.Look.Rb = null; PickPerson(0); }
                    MakeFigure();
                    Refresh();
                }, "body-" + b));
            }
            Slider(Strings.Get("create.height"), -1f, 1f, Creation.Look.Height, v =>
            {
                Creation.Look.Height = v;
                if (Figure != null) { Figure.Scale = LookView.Scale(Creation.Look); DrawFigure(); }
            }, "slider-height");
            if (Rb) { RbClothes(); return; }
            Slider(Strings.Get("create.build"), -1f, 1f, Creation.Look.Build, v =>
            {
                Creation.Look.Build = v;
                if (Figure != null) { Figure.Look(Creation.Look); DrawFigure(); }
            }, "slider-build");
            Slider(Strings.Get("create.muscle"), -1f, 1f, Creation.Look.Muscle, v =>
            {
                Creation.Look.Muscle = v;
                if (Figure != null) { Figure.Look(Creation.Look); DrawFigure(); }
            }, "slider-muscle");
            // the body's own shapes (P4.13), a woman's bust and its lift on her body only
            foreach (var id in BodyShapes)
            {
                if (Sculpt.WomanOnly(id) && Creation.Look.Body != "f") continue;
                var shape = id;
                Slider(Strings.Get("create.shape." + shape), -1f, 1f, Creation.Look.Shape.TryGetValue(shape, out var at) ? at : 0f, v =>
                {
                    Creation.Look.Shape[shape] = v;
                    if (Figure != null) { Figure.Look(Creation.Look); DrawFigure(); }
                }, "slider-" + shape);
            }
            Heading("create.clothes");
            var wardrobe = Figure != null ? Figure.Wardrobe : null;
            if (wardrobe == null || wardrobe.Set == null) return;
            foreach (var id in wardrobe.Set.Outfit)
            {
                var g = wardrobe.Set.Find(id);
                if (g == null || g.Slot == "feet") continue;
                var slot = g.Slot;
                var label = new Label(Strings.Get("create.dye." + slot));
                label.AddToClassList("sf-creation__slider-label");
                _page.Add(label);
                var swatches = Row();
                swatches.AddToClassList("sf-creation__swatches");
                var current = Creation.Look.Dyes.TryGetValue(slot, out var c) ? c : 0xffffff;
                foreach (var dye in Looks.Dyes)
                {
                    var colour = dye;
                    var sw = new Button(() => { Creation.Look.Dyes[slot] = colour; Restyle(); Refresh(); }) { name = $"dye-{slot}-{colour:x6}" };
                    sw.AddToClassList("sf-creation__swatch");
                    sw.EnableInClassList("sf-creation__swatch--on", current == colour);
                    sw.EnableInClassList("sf-creation__swatch--none", colour == 0xffffff);
                    sw.style.backgroundColor = colour == 0xffffff ? new Color(0.9f, 0.86f, 0.78f) : Dresser.Colour(colour);
                    swatches.Add(sw);
                }
            }
        }

        // --- the attributes ----------------------------------------------------------------------------------------

        private void Attributes()
        {
            var c = Creation;
            Heading(c.Rolled ? "create.rolled" : "create.standard", c.Pool);
            Note(Strings.Get("create.points_left", c.PointsLeft));
            var actions = Row();
            Act(actions, "create.roll", () => { c.Roll(_m.Rng); Refresh(); });
            var keep = Act(actions, "create.keep", () => { c.Keep(); Refresh(); }, quiet: true);
            keep.SetEnabled(c.Rolled);
            var recall = Act(actions, "create.recall", () => { c.Recall(); Refresh(); }, quiet: true, args: c.Kept?.Pool ?? 0);
            recall.SetEnabled(c.Kept != null);
            var standard = Act(actions, "create.standard_start", () => { c.Standard(); Refresh(); }, quiet: true);
            standard.SetEnabled(c.Rolled);
            foreach (var a in Rules.Attributes)
            {
                var attr = a;
                var row = Row("sf-creation__attr");
                row.name = "attr-" + a;
                var names = new VisualElement();
                names.AddToClassList("sf-creation__attr-names");
                var n = new Label(Strings.Get("attr." + a));
                n.AddToClassList("sf-creation__attr-name");
                names.Add(n);
                var d = new Label(Strings.Get("attr." + a + ".desc"));
                d.AddToClassList("sf-creation__attr-desc");
                names.Add(d);
                row.Add(names);
                var less = new Button(() => { if (c.Lower(attr)) Refresh(); }) { text = "−", name = "lower-" + a };
                less.AddToClassList("sf-button");
                less.AddToClassList("sf-button--quiet");
                less.AddToClassList("sf-creation__step");
                less.SetEnabled(c.Sheet.BaseAttrs[a] > Rules.AttrMin);
                row.Add(less);
                var v = new Label(c.Sheet.BaseAttrs[a].ToString()) { name = "value" };
                v.AddToClassList("sf-creation__attr-value");
                row.Add(v);
                var more = new Button(() => { if (c.Raise(attr)) Refresh(); }) { text = "+", name = "raise-" + a };
                more.AddToClassList("sf-button");
                more.AddToClassList("sf-button--quiet");
                more.AddToClassList("sf-creation__step");
                more.SetEnabled(c.PointsLeft > 0 && c.Sheet.BaseAttrs[a] < Rules.AttrCreationMax);
                row.Add(more);
            }
        }

        // --- skills and traits -------------------------------------------------------------------------------------

        private void Skills()
        {
            var c = Creation;
            Heading("create.tags", c.Sheet.Tagged.Count, Rules.TagCount);
            var grid = Row("sf-creation__cards");
            foreach (var k in Rules.Skills)
            {
                var skill = k;
                var b = Choice(Strings.Get("skill." + k), c.Sheet.Tagged.Contains(k), () => { c.Tag(skill); Refresh(); }, "tag-" + k,
                    Sheet.Skill(c.Sheet, k).ToString());
                b.AddToClassList("sf-creation__choice--small");
                grid.Add(b);
            }
            Heading("create.traits", c.Sheet.Traits.Count, Creation.MaxTraits);
            var traits = Row("sf-creation__cards");
            foreach (var t in Registry.Traits.Values)
            {
                var id = t.Id;
                traits.Add(Choice(t.Name, c.Sheet.Traits.Contains(id), () => { c.Trait(id); Refresh(); }, "trait-" + id, t.Desc));
            }
        }

        // --- begin -------------------------------------------------------------------------------------------------

        private void Begin()
        {
            var c = Creation;
            Heading("create.summary");
            var origin = c.Origin != null ? Creation.Origins().FirstOrDefault(o => o.Id == c.Origin)?.Name : Strings.Get("create.own");
            string Who() => string.IsNullOrWhiteSpace(c.Sheet.Name) ? Strings.Get("create.unnamed") : $"{c.Sheet.Name.Trim()} · {origin} · {Strings.Get("create.pronoun." + c.Pronouns)}";
            var who = Note(Who()); who.name = "who";
            Note(string.Join("  ", Rules.Attributes.Select(a => $"{Strings.Get("attr." + a)} {c.Sheet.BaseAttrs[a]}")));
            if (c.Sheet.Tagged.Count > 0) Note(string.Join(", ", c.Sheet.Tagged.Select(k => Strings.Get("skill." + k))));
            if (c.Sheet.Traits.Count > 0) Note(string.Join(", ", c.Sheet.Traits.Select(t => Registry.Traits.TryGetValue(t, out var d) ? d.Name : t)));
            Button begin = null;
            Label unnamed = null;
            foreach (var m in c.Missing())
            {
                var l = Note(Strings.Get("create.missing." + m));
                l.AddToClassList("sf-creation__missing");
                if (m == "name") unnamed = l;
            }
            // (a name still to be given is given here, not looked for on the first page)
            // (what is missing leaves its line empty when it is given: the button stays where the finger expects it)
            if (unnamed != null) Named(() => { begin?.SetEnabled(c.Ready); who.text = Who(); unnamed.style.visibility = c.Missing().Contains("name") ? Visibility.Visible : Visibility.Hidden; });
            var row = Row();
            begin = Act(row, "create.begin", () => Finish(), name: "begin");
            begin.AddToClassList("sf-creation__begin");
            begin.SetEnabled(c.Ready);
        }

        /// <summary>Makes the player and begins (false while something is missing).</summary>
        public bool Finish()
        {
            var pc = Creation.Finish();
            if (pc == null) { Show("begin"); return false; }
            var origin = Creation.Origin;
            Close();
            _m.Done?.Invoke(pc, origin);
            return true;
        }
    }
}
