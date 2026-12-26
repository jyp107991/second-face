using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Combat;
using SecondFace.Core.Stats;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The implants under the player's hand and played out (COMBAT.md C8; the rules are Core's, BattleChrome): the Bionics button opens
    /// their panel; one used on oneself goes at once (its row has said its AP, its Drift and the risk); one that needs somebody or somewhere
    /// waits for a tap that shows its whole card there, and a second that does it. From the radial over a foe it goes at once too,
    /// unless it risks an episode: then the card is shown first. And the marks at the screen's edge for threats out of view (B12).
    /// </summary>
    public sealed partial class Combat
    {
        private string _verb;
        private BattleUnit _verbOn;
        private DashPlan _dash;
        private Vector3 _dashAt;
        private BionicFx _bionicFx;
        private readonly List<Vector3> _heatPts = new();
        private static readonly List<BionicCard> NoCards = new();

        /// <summary>The implant waiting for its target or its place (a verb's id; null: none), whom it is shown over, and the bolt previewed.</summary>
        public string BionicArmed => _verb;
        public BattleUnit BionicTarget => _verbOn;
        public DashPlan DashPreview => _dash;
        /// <summary>What the last implant used did (tests read it).</summary>
        public BionicResult LastBionic { get; private set; }

        private BionicFx Glow => _bionicFx ??= new BionicFx(transform);

        // ---- choosing ----------------------------------------------------------------------------------------------------

        /// <summary>A row of the Bionics panel (or its button in a test).</summary>
        public void OnBionic(string id)
        {
            if (!Mine() || Bionics.Of(id) is not { } v || !_battle.PlanBionic(_acting, id).Ok) return;
            DisarmEnd();
            _hud?.OpenBionics(false);
            ClearPreview();
            ExitThrow();
            ExitVerb();
            if (v.Kind == "self") { StartCoroutine(Run(BionicUnit(_acting, id, null))); return; }
            Arm(id);
        }

        private void Arm(string id)
        {
            var v = Bionics.Of(id);
            _verb = id; _verbOn = null;
            if (v.Kind == "ground")
            {
                _overlay?.HideReach(); _reachDrawn = false;
                if (BodyOf(_acting) is { } b && b != null) _overlay?.ShowArea(b.position, (float)v.Range, 0f, "shock", null, true, b.position.y);
            }
            Say(Strings.Get(v.Kind == "ground" ? "combat.bionic.tap_ground" : "combat.bionic.tap_foe", BionicView.Name(v, Strings.Get)));
            Refresh();
        }

        private void ExitVerb()
        {
            if (_verb == null) return;
            _verb = null; _verbOn = null; _dash = null;
            _overlay?.HideArea();
            ClearPreview();
        }

        /// <summary>An implant put away unused (a tap elsewhere, the button again, the pad's east).</summary>
        private void PutAway()
        {
            if (_verb == null) return;
            ExitVerb();
            Say(Strings.Get("combat.bionic.cancel"));
            Refresh();
        }

        /// <summary>The implant waiting shown over someone: what it would do to them, what it costs, the risk; a second tap on them uses it.</summary>
        public bool AimBionic(BattleUnit t)
        {
            if (!PlayersTurn || _verb == null || t == null) return false;
            if (_verb == "dash") return BodyOf(t) is { } tb && tb != null && AimDash(tb.position);
            var plan = _battle.PlanBionic(_acting, _verb, t);
            if (_verbOn == t && plan.Ok)
            {
                var id = _verb;
                ExitVerb();
                StartCoroutine(Run(BionicUnit(_acting, id, t)));
                return true;
            }
            _verbOn = t;
            _cardLines.Clear();
            _cardLines.AddRange(BionicView.Lines(plan, Strings.Get));
            _cardLines.Add(plan.Ok ? Strings.Get("combat.bionic.again") : ShotCard.WhyText(plan.Reason, Strings.Get));
            var body = BodyOf(t);
            if (body != null) _hud?.ShowPoint(body.position + Vector3.up * 0.9f, $"{t.C.Name} · {BionicView.Headline(plan, Strings.Get)}", _cardLines, plan.Ok);
            _spend = plan.Ap;
            Refresh();
            return true;
        }

        /// <summary>A bolt shown on the ground: its way, whom it passes near enough to fire, the cover at its end, the price and the risk; a
        /// second tap there goes.</summary>
        public bool AimDash(Vector3 p)
        {
            if (!PlayersTurn || _verb != "dash") return false;
            double px = WorldOrigin.WorldX(p.x), pz = WorldOrigin.WorldZ(p.z);
            if (_dash != null && _dash.Ok && Flat(_dashAt, p) < CommitWithin)
            {
                var to = _dashAt;
                ExitVerb();
                StartCoroutine(Run(DashUnit(_acting, to)));
                return true;
            }
            var plan = _battle.PlanDash(_acting, px, pz);
            _dash = plan; _dashAt = p;
            var threats = _battle.ThreatsAt(_acting, px, pz);
            var walk = _battle.PlanMove(_acting, px, pz);
            // (the marks over everyone as if they stood there, as a walk's preview does)
            _preview = new WalkPreview { X = px, Z = pz, End = p, Plan = walk, Threats = threats, Card = MoveCard.From(walk, threats, Strings.Get) };
            _corners.Clear();
            foreach (var (x, z) in plan.Path) _corners.Add(WorldOrigin.ToUnity(x, p.y, z));
            _shots.Clear();
            foreach (var (_, x, z) in plan.Reactions) _shots.Add(WorldOrigin.ToUnity(x, p.y, z));
            var range = Bionics.Of("dash").Range;
            _overlay?.ShowPath(_corners, range, range, _shots, null, p.y);
            var card = BionicView.Dash(plan, _preview.Card, Strings.Get);
            _cardLines.Clear();
            _cardLines.AddRange(card.Lines);
            _cardLines.Add(plan.Ok ? Strings.Get("combat.move.tap_again") : ShotCard.WhyText(plan.Reason, Strings.Get));
            _hud?.ShowPoint(p, card.Headline, _cardLines, plan.Ok);
            _spend = plan.Use.Ap;
            Refresh();
            return true;
        }

        /// <summary>A verb of the implants chosen on the radial over a foe: at once, or its card first where it risks an episode.</summary>
        private void ChosenBionic(BattleUnit me, BattleUnit target, string id)
        {
            var plan = _battle.PlanBionic(me, id, target);
            if (!plan.Ok) return;
            if (plan.Episode <= 0) { StartCoroutine(Run(BionicUnit(me, id, target))); return; }
            Arm(id);
            AimBionic(target);
        }

        // ---- shown --------------------------------------------------------------------------------------------------------

        /// <summary>The Bionics button and panel, the Drift on the plate.</summary>
        private void RefreshBionics(BattleUnit cur, bool mine)
        {
            _hud.Bionics(mine ? BionicView.Cards(_battle, cur, Strings.Get) : NoCards, mine && !_busy);
            _hud.Lit("bionics", mine && _verb != null);
            if (!mine || !Bionics.Any(cur.C.Sheet)) { _hud.Drift(null, 0); return; }
            var drift = cur.C.Sheet.Drift ?? 0;
            var risk = Episodes.Chance(cur.C);
            _hud.Drift(risk > 0 ? Strings.Get("combat.drift.risk", Core.Num.RoundInt(drift), BionicView.Percent(risk)) : Strings.Get("combat.drift", Core.Num.RoundInt(drift)), drift);
        }

        /// <summary>An episode that came with the turn, said before the turn is played.</summary>
        private void TellEpisode(BattleUnit u)
        {
            foreach (var k in Episodes.Kinds)
                if (Status.Has(u.C, k)) { _hud?.Banner(EpisodeText(k), 2.4f); if (BodyOf(u) is { } b && b != null) StartCoroutine(Glow.Flare(b, BionicFx.Fault, 0.6f, true)); return; }
        }

        private static string EpisodeText(string kind) => Strings.Get("combat.episode." + kind, Episodes.ShakesAim);

        /// <summary>The bodies seen by their heat alone, ringed on the ground where they stand.</summary>
        private void ShowHeat()
        {
            _heatPts.Clear();
            foreach (var u in _battle.SeenThrough()) if (BodyOf(u) is { } b && b != null) _heatPts.Add(b.position);
            _overlay.ShowHeat(_heatPts);
        }

        // ---- played out -----------------------------------------------------------------------------------------------------

        /// <summary>An implant used, the player's or theirs: turned to whoever it is for, the use, what it looks like, what it did.</summary>
        private IEnumerator BionicUnit(BattleUnit u, string id, BattleUnit t)
        {
            BionicResult r = null;
            if (id == "break")
            {
                yield return AttackUnit(u, t, null, false, () => (r = _battle.UseBionic(u, id, t)).Hit);
                LastBionic = r;
                if (r != null && r.Done) yield return After(u, r);
                yield break;
            }
            var theirs = Theirs(u);
            yield return Arrive(u);
            var v = ViewOf(u); var body = v?.Body; var d = t != null ? BodyOf(t) : null;
            if (!_battle.PlanBionic(u, id, t).Ok) yield break;
            if (body != null && d != null)
            {
                _camera?.Frame(body.position, d.position, theirs);
                v.FaceNext(_battle.Face(u, t.PX, t.PZ, aims: id == "read"));
                yield return v.OnAim(d.position);
            }
            var pic = Floats.Picture(_battle);
            r = _battle.UseBionic(u, id, t);
            LastBionic = r;
            if (r.Done && body != null)
            {
                var eyes = body.position + Vector3.up * 1.6f;
                switch (id)
                {
                    case "overclock": yield return Glow.Flare(body, BionicFx.Drive, _pace.Seconds(0.45f, theirs), false); break;
                    case "scan": yield return Glow.Ring(body.position, (float)r.Plan.Def.Range, BionicFx.Heat, _pace.Seconds(0.8f, theirs)); break;
                    case "read" when d != null: yield return Glow.Between(eyes, d.position + Vector3.up * 1.2f, BionicFx.Signal, _pace.Seconds(0.45f, theirs), false); break;
                    case "link" when d != null: yield return Glow.Between(eyes, d.position + Vector3.up * 1.3f, BionicFx.Signal, _pace.Seconds(0.7f, theirs), true); break;
                }
                if (id == "link" && !r.Took) FloatOver(t, Strings.Get("combat.float.shut_out"), "miss");
                if (id == "scan" && !theirs)
                    Say(r.Found.Count > 0 ? Strings.Get("combat.bionic.found", string.Join(", ", r.Found.Select(f => f.C.Name))) : Strings.Get("combat.bionic.found_none"));
            }
            ShowChanges(pic, null);
            ShowWatches();
            if (r.Done) yield return After(u, r);
            yield return Beat(0.3f, theirs);
            _camera?.Release();
        }

        /// <summary>A bolt: the run is a walk like any other (the shots near enough to it included), paid for by the implant.</summary>
        private IEnumerator DashUnit(BattleUnit u, Vector3 to)
        {
            yield return Arrive(u);
            var plan = _battle.BeginDash(u, WorldOrigin.WorldX(to.x), WorldOrigin.WorldZ(to.z));
            if (plan == null) yield break;
            if (BodyOf(u) is { } b && b != null) StartCoroutine(Glow.Flare(b, BionicFx.Drive, 0.5f, false));
            yield return MoveUnit(u, to);
            _undo = null;
            var pic = Floats.Picture(_battle);
            var r = _battle.EndDash(u);
            LastBionic = r;
            ShowChanges(pic, null);
            if (r.Done) yield return After(u, r);
        }

        /// <summary>The episode a use brought on, if it did: seen on the body, and in words for one of ours.</summary>
        private IEnumerator After(BattleUnit u, BionicResult r)
        {
            if (r.Episode == null) yield break;
            if (!Theirs(u)) _hud?.Banner(EpisodeText(r.Episode), 2.4f);
            if (BodyOf(u) is { } b && b != null) yield return Glow.Flare(b, BionicFx.Fault, _pace.Seconds(0.6f, Theirs(u)), true);
        }

        // ---- the edge of the view (B12) ------------------------------------------------------------------------------------

        private readonly List<(int Id, double X, double Y)> _offView = new();
        private readonly List<(double X, double Y, double W, double H)> _blocked = new();
        private readonly List<EdgeMarks.Placed> _placed = new();

        /// <summary>The marks at the edge now (tests read them).</summary>
        public IReadOnlyList<EdgeMarks.Placed> EdgeMarksShown => _placed;

        /// <summary>Every frame, after the bars: whoever has a reason for a mark and is out of the view has one at its edge, toward them.</summary>
        private void MarkEdges()
        {
            _offView.Clear();
            if (_battle.Active)
                for (var i = 0; i < _fighterCount; i++)
                {
                    var f = _fighters[i];
                    if (f.Edge == null || f.Down || f.Over == Vector3.zero || ToPanel(f.Over) != null) continue;
                    var v = _cam.WorldToViewportPoint(f.Over);
                    // (behind the camera its picture is turned about)
                    if (v.z <= 0f) { v.x = 1f - v.x; v.y = 1f - v.y; }
                    _offView.Add((i, v.x * _panelArea.x, (1f - v.y) * _panelArea.y));
                }
            if (_offView.Count == 0) _placed.Clear();
            else
            {
                var s = UIService.Instance.Insets;
                _hud.Blocked(_blocked);
                EdgeMarks.Place(_offView, _panelArea.x, _panelArea.y, (s.x, s.y, s.z, s.w), _blocked, _placed);
            }
            _hud.Edges(_placed, _fighters);
        }
    }
}
