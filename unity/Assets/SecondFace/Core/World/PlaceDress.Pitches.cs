using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>Worked ground. Things in life lie where a job is done: a bench under a cloth with its tools, the thing being mended
    /// before it and the offcuts beside; seats round a fire; tubs under the washing. Each such group is laid out here once, its
    /// parts at their places on one axis, and is set down whole or not at all: first round what the place gathers round, facing it,
    /// so that the groups frame the open ground; then with their backs to walls; then beside the ways. The ground between them is
    /// left bare, the ground under them is packed.</summary>
    public sealed partial class PlaceDress
    {
        /// <summary>A group's parts as "kind|or another@x,z,turn": metres from its middle, its front to −z. A mark (m_…) lies under
        /// the rest; a canopy stands over them on its poles. No row of them in the open is longer than a
        /// person cares to walk round: side by side they are joined into one wall, so what does not go under the cloth stands off by a person's width.</summary>
        private static readonly Dictionary<string, string> Layouts = new()
        {
            ["repair"] = "workbench@-0.1,1.4 locker|shelf@1.25,0.5,90 drum@-1.3,0.65 genset|wheelset|handcart@-0.55,-0.75,14 tools@1.5,-0.95,-8 tyres@-1.8,-1.05 planks@2.5,1.0,90 stool@0.3,0.65 canopy@-0.1,0.95 m_oil@-0.4,-0.6",
            ["salvage"] = "workbench@-0.6,1.35 scrap@2.35,1.1 drums@-1.9,0.4,90 tyres@2.75,-0.25 tools@0.2,-0.4,8 genset@-1.0,-0.75,-12 jerrycans@-2.2,-0.7,90 crate@1.3,-0.7,90 canopy@-0.6,0.95 m_oil@-0.4,-0.6 m_oil@1.4,0.8",
            ["bench_city"] = "workbench@-0.9,1.3 monitors@1.1,1.2 cartons@-0.4,-0.5 crate_open@-1.9,0.1,90 crate_open@-1.9,-0.7,90 stool@-0.8,0.6 cable@1.0,0.2 bottle_crate@1.35,0.3 canopy@-0.8,0.9 m_oil@-0.2,0",
            ["cook"] = "cook@-1.3,1.05 crate@0.75,1.3 sacks@-2.4,0.9,90 jars@1.85,1.25 table@0.3,-0.55 bench@0.3,-1.25,180 bench@0.3,0.15 bucket@-1.4,-0.1 stool@-1.0,-0.75,90 canopy@-0.4,1.1 m_soot@-1.2,0.5 m_stain@0.3,-0.7",
            ["eat"] = "table@0,0.1 bench@0,-0.65,180 bench@0,0.8 planters@-1.75,0.1,90 crate@1.7,0.3,90 bottle_crate@1.7,-0.7 stool@-1.15,-0.6,60 parasol@-0.2,1.9 m_drift@0,0",
            ["wash"] = "washing@0.1,1.5 washing@-0.1,0.95 bench@-0.7,-0.2 bucket@0.75,-0.25 drum@-2.1,0.6 jars@1.5,0.2 crate_open@-1.95,-0.35 m_puddle@0.3,-0.3 m_splash@-0.5,-0.7",
            ["sleep"] = "lean_to@-1.0,1.3 bedroll@-1.4,-0.35,80 bedroll@-0.4,-0.3,95 brazier@1.2,-0.45 bench|crate@1.3,0.55 stool@2.0,-0.55,-90 bags@1.6,1.5 jerrycans@-2.7,0.9,90 bottles@0.6,-1.1 m_soot@1.2,-0.45",
            ["tents"] = "tent@-1.6,1.1,12 tent@1.9,0.9,-24 brazier@0.1,-0.9 bench@0.1,-1.8,180 stool@-0.9,-0.85,90 crate@1.4,-1.0,-80 jerrycans@-2.9,-0.2 bags@0.2,1.6 m_soot@0.1,-0.9",
            ["sell"] = "stall@0,0.2 crate_open@-1.8,-0.1,90 crate_open@-1.8,-0.75,90 sacks@1.95,0,90 cartons@-0.5,1.8 crate@1.2,1.8 stool@0,1.15 m_stain@0,-1 m_drift@0,-1.2",
            ["sell_pair"] = "stall@-1.55,0.1 stall@1.55,0.1 crate_open@-3.25,-0.4,90 crate_open@3.25,-0.4,90 cartons@-1.9,1.75 crate@1.9,1.75 racks@0,1.8 stool@-1.4,1.0 stool@1.4,1.0 m_splash@0.4,-1.2 m_stain@-1.4,-1",
            ["cloth"] = "racks@-1.15,1.2 racks@0.8,1.25 mat@-0.3,-0.3 crate_open@1.4,-0.1,90 crate_open@-1.8,-0.2,90 stool@-0.2,0.6 cartons@2.3,1.0,90 canopy@-0.2,1.0 m_stain@0,-0.9",
            ["wares"] = "mat@-0.6,0 mat@1.6,0.1,4 jars@-0.6,1.1 crate_open@0.6,1.1 crate_open@1.4,1.1 stool@2.3,1.1 sacks@-2.2,0.3,90 canopy@0.4,0.7 m_drift@0,-1",
            ["noodles"] = "noodle@0,1.0 table@-1.35,-0.9 table@1.35,-1.0 stool@-1.35,-1.65 stool@-1.35,-0.2 stool@1.35,-1.75 stool@1.35,-0.25 bottle_crate@1.7,1.0 bottle_crate@1.7,1.5 bags@-2.0,1.2 bulbs@0,-0.55 m_splash@0,0 m_puddle@0.6,0.2",
            ["store"] = "pallet_load@-1.75,1.1 pallet_load@-0.6,1.15 drums|pallet_load@1.45,1.1 crate@-1.6,-0.1 handcart@0.95,-0.5,80 jerrycans@2.4,0.6,90 tarp@-2.95,0.8,90 m_track@0.5,-0.9,90",
            ["garden"] = "bed_garden@-1.4,0,90 bed_garden@0,0,90 bed_garden@1.4,0,90 planters@-1.0,1.8 bucket@0.6,1.75 tools@2.7,0.7,90 crate_open@1.6,1.8 m_tread@-0.7,-1.5 m_tread@1.2,-1.6",
            ["wood"] = "logs@-1.5,1.2 planks@-1.5,-0.35 chopping@1.2,0.6 handcart@1.1,-1.35,8 tools@2.9,0,90 m_leaves@1,0.2 m_track@0,-1.3,90",
            ["fish"] = "fish_rack@-1.3,1.3 fish_rack@1.3,1.3 table@-0.7,0 bucket@0.4,0 crab_pots@2.8,0.3,90 nets@-2.4,-0.4,90 crate_open@1.3,-0.2 m_splash@0,-0.1 m_puddle@0.5,-0.5",
            ["boatyard"] = "boat@0,0.9 tools@-0.7,-0.5 planks@2.6,0.6,90 drum@-2.4,1.0 nets@-2.5,-0.4,90 bucket@0.7,-0.4 m_puddle@0,0 m_drift@0.4,0.6",
            ["rail"] = "wheelset@-1.15,1.2 wheelset@1.1,1.2 rails@-0.1,0 sleepers@3.1,0.7 drum@-2.35,1.1 tools@1.1,-0.95 m_oil@0,0.7",
            ["ore"] = "ore@-1.6,1.2 ore@1.4,1.3 mine_tub@-0.3,-0.3,90 pit_props@2.4,-0.3,90 drums@-2.7,-0.4 tools@1.1,-0.7 m_track@0,-1,90",
            ["plant"] = "genset@-0.9,1.2 drums@0.95,1.2 spool@2.35,1.0 pipes@-0.2,0.1 jerrycans@-2.3,1.1,90 cone@1.9,-0.5 crate@-1.2,-0.8 m_oil@-0.8,0.5 m_stripes@0.4,-0.7",
            ["guard"] = "sandbags@-1.1,-0.3 sandbags@1.0,-0.3 crate@0.2,0.6 brazier@-1.2,0.9 bench@-0.9,1.7 stakes@3.0,0,90 jerrycans@1.4,1.1 lean_to@0.6,2.3 m_soot@-1.2,0.8",
            ["barrier"] = "jersey@-2.0,0.4 jersey@0.05,0.4 jersey@2.1,0.45,-5 barrier@-0.6,-0.6 cone@1.4,-0.6 bags@-2.4,1.2 bags@-0.9,1.25 m_stripes@0,-0.8",
            ["sort"] = "bags@-1.7,1.3 bags@0,1.35 scrap@1.9,1.1 drum@-2.8,0.7 crate_open@-1.4,0.1 crate_open@-0.6,0.1 crate_open@0.3,0.1 stool@-0.6,0.65 trolley@1.6,-0.5,20 canopy@-0.6,0.9 m_stain@0,-0.5 m_splash@-1.6,1",
            ["lounge"] = "lounge@0,0.2 trough@-2.75,0.2,90 trough@2.6,0.2,90 trough@0,2.1 lamp_fine@-2.4,-1.4 parasol@1.9,-1.2",
            ["pergola"] = "pergola@0,0.4 trough@-2.4,0.3,90 trough@2.4,0.3,90 lamp_fine@2.4,-1.3 stool@-0.8,-0.5 stool@0.7,-0.6 m_leaves@0.4,0.6",
            ["parterre"] = "trough@-1.65,1.35 trough@0,1.35 trough@1.65,1.35 trough@-2.65,0.35,90 trough@2.65,0.35,90 trough@-1.65,-0.95 trough@1.65,-0.95 lamp_fine@0,0.2 m_leaves@0.6,0.2",
            ["cafe"] = "parasol@-1.45,0.75 parasol@1.45,0.6 trough@0,2.35 trough@-3.0,0.6,90 trough@3.0,0.6,90 lamp_fine@0,1.55 trough@0,-0.9",
            ["grove"] = "basin@0,0.7 trough@-2.5,-0.7,90 trough@2.5,-0.7,90 lamp_fine@2.3,1.7 trough@-2.5,1.1,90 m_leaves@0.4,-0.4",
            // (at a road's end, for whoever comes in on it: water sold out of drums)
            ["water"] = "drums@-1.2,1.15 drum@0.15,1.25 jerrycans@1.15,1.15 jerrycans@1.7,0.55,90 bucket@-0.2,0.25 bench@-0.9,-0.55,180 handcart@1.5,-0.75,78 stool@0.55,0.55 crate@-2.35,0.55,90 canopy@-0.4,1.65 m_puddle@0.1,0.3 m_splash@0.8,-0.2",
            // (small ones, for a room or a corner)
            ["cards"] = "crate@0,0.05 stool@-0.95,0,90 stool@0.95,0.1,-90 stool@0,-0.75 bottle_crate@1.15,0.9 bottles@-0.8,0.85 m_stain@0,0",
            ["corner"] = "mat@0,0.1 stool@-0.6,0.95 jars@0.6,1.05 crate_open@1.45,0.2,90 bucket@-1.35,0.1 m_stain@0,-0.4",
            ["mending"] = "table@0,0.55 stool@0,-0.15 tools@1.2,-0.05,80 crate_open@-1.2,0.45,90 cable@0.2,-0.7 m_oil@0,0",
            // (what is left of work, by what a ruin was: the thing that says it first, the rest as it was dropped)
            ["was_fill"] = "forecourt@0,0.4 drums@-3.3,0.3 tyres@-3.0,-0.9,30 jerrycans@3.0,-0.6,70 bricks@1.7,-1.2 weeds@-0.2,-1.3 m_oil@-0.6,-0.8 m_cracks@0.6,0",
            ["was_farm"] = "tractor@0,0.5 bed_garden@-2.9,0.3,84 stakes@0.4,2.3,4 sacks@2.6,1.5,40 bucket@1.9,-1.1 weeds@-1.2,-1.2 weeds@0.9,-1.0 m_moss@0,0 m_track@0,-0.4,90",
            ["was_barn"] = "tractor@0.2,0.4,8 drum@-2.5,1.2 crate_open@-2.6,0.2,70 sacks@0,2.0,10 tools@-0.7,-1.3,20 rubble@2.9,1.3 weeds@1.6,-1.2 m_leaves@0,0 m_oil@-0.6,0.4",
            ["was_clinic"] = "cot@-1.3,0.6,90 cot@0,0.75,82 cot@1.4,0.4,64 locker@-2.6,1.0,86 trolley@0.4,-1.0,28 crate_open@-2.4,-0.6,30 bottles@-0.7,-0.8 litter@1.9,-0.9 m_stain@0,0",
            ["was_pumps"] = "pump_set@0,0.7 pipes@-0.3,-0.8,7 spool@-2.6,0.6 drum@2.4,1.1 bucket@1.7,-0.7 rubble@-2.4,-0.8 bricks@1.0,-1.5 m_puddle@1.1,0 m_oil@-0.6,-0.1",
            ["was_school"] = "school_desks@0,0.2 locker@-2.9,0.8,80 furniture@2.9,0.6,70 bricks@-2.4,-0.9 litter@0.9,-1.7 weeds@-0.6,-1.9 m_drift@0,-0.4",
            ["was_depot"] = "pallet_load@-1.3,1.1,6 pallet@0.3,1.2,-13 crate_open@1.6,1.1,22 crate_open@1.7,0.3,-34 trolley@-0.1,-0.4,36 cartons@-2.5,-0.2,78 drum@2.7,0.7 rubble@-1.4,-1.0 m_track@0,-0.6,90 m_drift@0.6,0.4",
            ["was_post"] = "sandbags@-1.3,-0.3,8 sandbags@1.0,-0.5,-11 jersey@-0.4,1.6,5 barrier@1.9,1.0,34 locker@-2.6,1.0,72 crate_open@0.1,0.5,20 drum@0.9,0.5 bottles@-0.9,0.6 m_stripes@0,-1.2 m_soot@0.6,0.4",
            ["was_motel"] = "sign_down@0.2,1.3,-5 mattress@-1.7,-0.6,72 mattress@-0.4,-0.7,98 furniture@1.4,-0.7,18 aircon@2.7,0,20 bags@-2.9,0.6 bottles@0.6,-1.6 m_stain@-1,-0.7 m_cracks@0.8,0.4",
            ["was_relay"] = "dish@-0.2,1.0,22 dish@1.2,0.9,-40 solar@-1.9,0.8,-14 genset@2.7,0.5,74 cable@0.2,-0.4,6 spool@-2.3,-0.7 crate_open@1.4,-0.6,30 m_soot@0.2,0.4 m_drift@0,0",
            ["was_solar"] = "solar@-1.9,1.0,4 solar@0.1,1.1,-5 solar@2.1,0.9,12 solar@-1.6,-0.4,-8 genset@0.6,-0.5,20 cable@1.6,-0.9,14 bricks@2.6,-0.2 m_soot@0,0.3 m_drift@0.6,-0.3",
            ["was_cold"] = "locker@-1.4,1.2,4 aircon@0.3,1.2,-10 aircon@1.4,1.1,30 crate_open@-1.2,0,16 bottle_crate@0,0.1,-20 pallet@1.6,-0.4,31 cartons@-2.7,0.4,80 drum@2.7,0.8 m_puddle@0.3,0.2 m_stain@-0.8,-0.4",
            ["was_halt"] = "rails@-0.2,-0.5,3 sleepers@2.9,0.2,8 wheelset@-1.9,0.9,16 bench@0.1,1.1,4 bench@1.6,1.9,-22 trolley@-2.7,-0.6,40 bricks@0.9,0.5 weeds@-0.8,0.4 m_oil@-1.4,0.3 m_gravel@0,-0.4",
            ["was_boats"] = "boat@0,0.8,9 nets@-2.6,0.1,80 crab_pots@2.5,0.2,68 planks@0.3,-0.8,14 drum@-2.5,1.5 bucket@1.4,-0.5 weeds@1.8,1.6 m_drift@0,0.4 m_puddle@-0.7,-0.4",
            ["was_saw"] = "saw_bench@0,0.7,4 logs@-3.0,0.5,82 planks@2.7,0.2,80 chopping@0.6,2.7 tools@-1.0,-1.1,20 drum@2.8,1.9 weeds@1.2,-1.1 m_leaves@-0.6,-0.6 m_drift@0.6,0",
            ["was_wind"] = "mine_tub@-1.1,0.9,17 mine_tub@0.6,1.0,-28 ore@2.4,0.9,10 spool@-2.6,0.2 rails@-0.2,-0.6,5 pit_props@2.6,-0.9,14 drum@-2.5,1.5 m_track@0,-0.2,90 m_gravel@1.4,0.4",
            ["was_block"] = "furniture@-1.0,1.0,12 mattress@0.9,0.9,74 aircon@-2.5,0.7,16 trolley@2.4,0.3,32 crate_open@-0.6,-0.4,24 bags@2.2,1.5 bottles@0.7,-0.6 rubble@-2.3,-0.9 m_stain@0.4,0.2 m_cracks@-0.8,0",
            ["was_camp"] = "lean_to@-0.3,1.2,5 bedroll@-1.2,-0.3,78 crate@1.4,0.7,64 jerrycans@-2.3,0.8,80 tyre@0.9,-0.6 stool@1.8,-0.3,-60 bottles@0,-1.0 litter@-0.8,-1.5 m_soot@0.3,-0.4",
            ["was_load"] = "pallet_load@-1.1,1.0,14 drums@0.8,1.1 drum@2.1,0.3 sacks@-2.4,-0.1,70 crate_open@0.6,-0.4,-24 crate@-0.7,-0.6,40 tarp@2.6,1.6,20 tyre@1.8,-0.9 m_drift@0,0.2 m_track@0,-0.8,84",
            ["green"] = "trough@-1.1,0.5 trough@1.1,0.5 trough@-2.4,-0.4,90 trough@2.4,-0.4,90 lamp_fine@0,1.0 bench@0,-0.3 m_leaves@0,0",
        };

        private readonly struct Part
        {
            public readonly string Kind; public readonly float X, Z, Yaw;
            public Part(string kind, float x, float z, float yaw) { Kind = kind; X = x; Z = z; Yaw = yaw; }
        }
        private static readonly Dictionary<string, Part[]> Parts = Layouts.ToDictionary(kv => kv.Key, kv => kv.Value.Split(' ').Select(w =>
        {
            var at = w.Split('@'); var n = at[1].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new Part(at[0], n[0], n[1], n.Length > 2 ? n[2] : 0);
        }).ToArray());
        /// <summary>The kinds of worked ground there are (for the tests).</summary>
        public static IEnumerable<string> LayoutNames => Layouts.Keys;
        public static IEnumerable<(string Kind, float X, float Z, float Yaw)> PartsOf(string name) => Parts[name].Select(p => (p.Kind, p.X, p.Z, p.Yaw));

        /// <summary>The groups put down: which, where, turned how.</summary>
        public readonly List<(string Name, float X, float Z, float Yaw)> Groups = new();
        private readonly List<(float X, float Z)> _hearts = new();

        /// <summary>Lays a group out, where at least three quarters of it find their places.</summary>
        private bool Pitch(string name, float x, float z, float yaw, Theme theme)
        {
            // (the group's own things may be alike)
            _group = _once.Count; try { return Laid(name, x, z, yaw, theme); } finally { _group = -1; }
        }
        private int _group = -1;
        private bool Laid(string name, float x, float z, float yaw, Theme theme)
        {
            var broken = name.StartsWith("was_", StringComparison.Ordinal); var parts = Parts[name]; var kinds = parts.Select(p => One(p.Kind)).ToArray(); var looks = parts.Select(_ => _r.Int(0, Looks - 1)).ToArray(); int all = 0, fit = 0;
            bool At(int k, float dx, float dz, bool dry)
            {
                var p = parts[k]; float px = x + Px(yaw, p.X + dx, p.Z + dz), pz = z + Pz(yaw, p.X + dx, p.Z + dz);
                return Put(kinds[k], looks[k], px, pz, yaw + p.Yaw, theme.Colours, Close, dry: dry, roof: kinds[k] is "canopy" or "bulbs");
            }
            _own.Clear();
            for (var k = 0; k < parts.Length; k++) { if (kinds[k].StartsWith("m_", StringComparison.Ordinal) || broken && kinds[k] is "weeds" or "litter" or "bottles" or "bricks") continue; all++; if (At(k, 0, 0, true)) fit++; else if (k == 0) return false; }
            if (fit < all * 0.75f) return false;
            for (var k = 0; k < parts.Length; k++)
            {
                if (kinds[k].StartsWith("m_", StringComparison.Ordinal)) { Put(kinds[k], looks[k], x + Px(yaw, parts[k].X, parts[k].Z), z + Pz(yaw, parts[k].X, parts[k].Z), yaw + parts[k].Yaw + R(-12, 12), theme.Colours, 0, over: true); continue; }
                // (a hand's breadth out of true, no more; what does not fit there, a step on)
                foreach (var (dx, dz) in new[] { (R(-0.06f, 0.06f), R(-0.06f, 0.06f)), (0f, 0f), (0.2f, 0f), (-0.2f, 0f), (0f, -0.25f), (0.4f, 0f), (-0.4f, 0f), (0f, 0.25f) }) if (At(k, dx, dz, false)) break;
            }
            Groups.Add((name, x, z, yaw)); _middles.Add((x, z)); var here = _walk.At(x, z); if (here >= 0) _grouped.Add(_roomAt[here]);
            Turned(x, z, yaw, -2.3f, -1.7f, 2.3f, 1.7f, k => { _pack[k] = true; return true; });
            // (what falls about where people work, at its edges)
            if (theme.Smalls > 3) for (var n = _r.Int(1, 3); n > 0; n--) { var s = _r.Chance(0.5) ? 1 : -1; Put(One("litter|bottles|litter"), _r.Int(0, Looks - 1), x + Px(yaw, s * R(1.6f, 2.8f), R(-1.6f, 1f)), z + Pz(yaw, s * R(1.6f, 2.8f), R(-1.6f, 1f)), R(0, 360), theme.Colours, 0); }
            return true;
        }
        private readonly bool[] _pack;
        /// <summary>The rooms that have a group (−1: the open ground).</summary>
        private readonly HashSet<int> _grouped = new();

        /// <summary>Whether jobs are done here in groups: the open ground of a place that is lived in, and its halls.</summary>
        private bool Worked(int k) => At(k).Pitches.Length > 0 && (_roomAt[k] < 0 || _open || _plan.Rooms[_roomAt[k]].Tiles * PlacePlan.Tile * PlacePlan.Tile >= 60f);

        /// <summary>How far from what they look in at the groups stand: round where people come in nearer than round a heart.</summary>
        private static readonly float[] InRing = { 6f, 6.6f, 7.2f, 8f }, OutRing = { 7.4f, 8.4f, 6.6f, 9.4f };

        /// <summary>The groups of a place that is lived in.</summary>
        private void Pitches()
        {
            if (_was != null) { Former(); return; }
            bool Near(float x, float z, float least) => Groups.Any(g => (g.X - x) * (g.X - x) + (g.Z - z) * (g.Z - z) < least * least);
            bool Any(int k, float x, float z, float yaw, int first = -1)
            {
                var theme = At(k); if (theme.Pitches.Length == 0) return false;
                // (round a heart in the theme's order: people eat, trade and sit in the middle of a place)
                if (first >= 0) for (var n = 0; n < theme.Pitches.Length; n++) { var name = theme.Pitches[(first + n) % theme.Pitches.Length]; if (!Groups.Any(g => g.Name == name && (g.X - x) * (g.X - x) + (g.Z - z) * (g.Z - z) < 400f) && Pitch(name, x, z, yaw, theme)) return true; }
                if (first >= 0) return false;
                // (the place's deck: none twice before each has come, nor beside its like)
                for (var n = 0; n < Math.Min(6, theme.Pitches.Length); n++)
                {
                    var name = Deal(theme, theme.Pitches, 3);
                    if (!Groups.Any(g => g.Name == name && (g.X - x) * (g.X - x) + (g.Z - z) * (g.Z - z) < 400f) && Pitch(name, x, z, yaw, theme)) return true;
                    _decks[(theme.Id, 3)].Insert(0, name);
                }
                return false;
            }
            // round the hearts, looking in at them: the open ground has an edge
            // (and where people come in, three of them: somebody sells, mends or watches by the road's end)
            var rings = _hearts.Select(h => (h.X, h.Z, Most: 5)).ToList();
            foreach (var m in _plan.Markers.Where(m => m.Kind == "spawn").OrderBy(m => m.Id == "start" ? 0 : 1)) if (!rings.Any(h => (h.X - m.X) * (h.X - m.X) + (h.Z - m.Z) * (h.Z - m.Z) < 81f)) rings.Add((m.X, m.Z, 3));
            foreach (var (hx, hz, most) in rings)
            {
                var from = R(0, 360); var had = 0;
                // (and one of them a few steps from where they stand: at a road's end somebody sells water, or keeps watch)
                var inward = _hearts.Count == 0 ? 0 : (float)(Math.Atan2(_hearts[0].X - hx, _hearts[0].Z - hz) * 180 / Math.PI);
                if (most < 5 && Themes[_theme].Gate is { } gate) for (var n = 0; n < 60 && had == 0; n++)
                {
                    // (before them as they come in, on one side of the way or the other)
                    float r = 3.9f + n / 12 * 0.5f, a = inward + (n % 2 == 0 ? 1 : -1) * (28 + n % 12 / 2 * 25), x = hx + r * (float)Math.Sin(a * Math.PI / 180), z = hz + r * (float)Math.Cos(a * Math.PI / 180); var k = _walk.At(x, z);
                    if (k >= 0 && _walk.ZoneAt(k) != 0 && _roomAt[k] < 0 && !Near(x, z, 5.6f) && !Groups.Any(g => g.Name == gate && (g.X - x) * (g.X - x) + (g.Z - z) * (g.Z - z) < 400f) && Pitch(gate, x, z, (float)Math.Round(a / 15) * 15, Themes[_theme])) had = 1;
                }
                for (var n = 0; n < 36 && had < most; n++)
                {
                    var a = from + n * 137.5f;   // (evenly about, in no order)
                    foreach (var r in most < 5 ? InRing : OutRing)
                    {
                        float x = hx + r * (float)Math.Sin(a * Math.PI / 180), z = hz + r * (float)Math.Cos(a * Math.PI / 180); var k = _walk.At(x, z); if (k < 0 || _walk.ZoneAt(k) == 0 || !Worked(k)) continue;
                        if (Near(x, z, 5.6f)) continue;
                        if (Any(k, x, z, (float)Math.Round(a / 15) * 15, had)) { had++; break; }
                    }
                }
            }
            // (a heart that no group fits round, in a room or a corner, has a small one beside it)
            foreach (var (hx, hz, _) in rings)
            {
                if (Near(hx, hz, 9.6f)) continue; var set = false; var from = R(0, 360);
                for (var n = 0; n < 90 && !set; n++)
                {
                    float r = 2.6f + n * 0.075f, a = from + n * 137.5f, x = hx + r * (float)Math.Sin(a * Math.PI / 180), z = hz + r * (float)Math.Cos(a * Math.PI / 180); var k = _walk.At(x, z); if (k < 0 || _walk.ZoneAt(k) == 0 || At(k).Pitches.Length == 0 || Near(x, z, 5.6f)) continue;
                    foreach (var name in Smaller) foreach (var turn in new[] { 0, 90, 180, 270 }) if (!set && !Groups.Any(g => g.Name == name && (g.X - x) * (g.X - x) + (g.Z - z) * (g.Z - z) < 400f)) set = Pitch(name, x, z, (float)Math.Round(a / 90) * 90 + turn, At(k));
                }
            }
            // with their backs to the walls of streets and yards
            foreach (var run in Faces())
            {
                var length = run.Len * G; if (length < 4.6f) continue; var yaw = (float)(Math.Atan2(-run.Nx, -run.Nz) * 180 / Math.PI);
                for (var t = R(2.4f, 4f); t < length - 2.2f; t += 1.5f)
                {
                    var (x, z) = _walk.Middle((run.J + run.Dj * (int)(t / G)) * _n + run.I + run.Di * (int)(t / G)); x += run.Nx * 2.1f; z += run.Nz * 2.1f;
                    var k = _walk.At(x, z); if (k < 0 || _walk.ZoneAt(k) == 0 || !Worked(k) || Near(x, z, 6.4f) || !Settled(k, At(k)) || !_r.Chance(At(k).Fill)) continue;
                    if (Any(k, x, z, yaw)) t += 5.5f;
                }
            }
            // and beside the ways, where people have settled
            var spots = new List<int>(); for (var j = 2; j < _m; j += 3) for (var i = 2; i < _n; i += 3) { var k = j * _n + i; if (_walk.ZoneAt(k) != 0 && _toWay[k] > 2.4f && _toWay[k] < 4.2f && Worked(k)) spots.Add(k); }
            for (var k = spots.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (spots[k], spots[o]) = (spots[o], spots[k]); }
            foreach (var k in spots)
            {
                var theme = At(k); var (x, z) = _walk.Middle(k); if (theme.Pitches.Length == 0 || !Settled(k, theme) || Near(x, z, theme.Apart * 1.6f) || _hearts.Any(h => (h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z) < 40f)) continue;
                Any(k, x, z, Facing(k));
            }
            // the ground they stand on is trodden hard
            var off = Away(k => _pack[k]); for (var k = 0; k < off.Length; k++) _tread[k] = Math.Min(_tread[k], 0.55f + off[k] * 1.3f);
        }

        private static readonly string[] Smaller = { "cards", "mending", "corner" };

        /// <summary>What a place was, where nobody lives in it now: a group for each (the ruins beside the roads by their plan).</summary>
        private static readonly Dictionary<string, string[]> Formerly = new()
        {
            ["saltpan"] = L("was_load", "was_camp"), ["signalhill"] = L("was_relay", "was_camp"), ["windpumps"] = L("was_pumps", "was_camp"), ["an_glass"] = L("was_camp"), ["an_kelso"] = L("was_post", "was_depot"), ["an_pemberton"] = L("was_solar", "was_camp"), ["an_saddleback"] = L("was_camp"),
            ["cistern4"] = L("was_clinic", "was_pumps"), ["an_hall"] = L("was_depot"), ["md_vault"] = L("was_relay"),
        };
        private static string[] Was(MapDef map) => map is Quest.RuinMapDef r ? new[] { "was_" + r.Plan } : Formerly.TryGetValue(map.Id, out var w) ? w : null;
        private readonly string[] _was;
        /// <summary>What it was, for the tests.</summary>
        public IReadOnlyList<string> Trades => _was ?? Array.Empty<string>();

        /// <summary>What is left of a ruin's work: one group of it, broken, where whoever comes in sees it; a place of the story has
        /// two, about its heart. The first that fits, from the middle out.</summary>
        private void Former()
        {
            var spawn = _plan.Markers.Where(m => m.Kind == "spawn").OrderBy(m => m.Id == "start" ? 0 : 1).FirstOrDefault(); if (spawn == null) return;
            var about = new List<(float X, float Z)>(); var site = _was.Length == 1 && _hearts.Count == 0 || !Landmarks.ContainsKey(_map) && _hearts.Count == 0; if (!site) about.AddRange(_hearts.Take(1)); about.Add((spawn.X, spawn.Z));
            var life = _plan.Markers.Where(m => m.Kind is "npc" or "talk" or "container").ToList(); float mx = life.Count > 0 ? life.Average(m => m.X) : 0, mz = life.Count > 0 ? life.Average(m => m.Z) : 0;
            for (var n = 0; n < _was.Length; n++)
            {
                var (hx, hz) = about[Landmarks.ContainsKey(_map) && _map != "windpumps" ? 0 : (n + (_was.Length == 1 ? about.Count - 1 : 0)) % about.Count]; var done = false; var inner = hx == spawn.X && hz == spawn.Z;   // (where people come in: before them, towards the middle)
                float ix = mx - hx, iz = mz - hz, il = Math.Max(1f, (float)Math.Sqrt(ix * ix + iz * iz)); ix /= il; iz /= il;
                var spots = new List<(float D, int K)>(); for (var k = 0; k < _toWay.Length; k++) if ((k % _n + k / _n) % 2 == 0 && _walk.ZoneAt(k) != 0 && !_nothing[k] && _toWay[k] > 1.2f) { var (a, b) = _walk.Middle(k); var d = (float)Math.Sqrt((a - hx) * (a - hx) + (b - hz) * (b - hz)); if (d is > 4f and < 26f && !Groups.Any(g => (g.X - a) * (g.X - a) + (g.Z - b) * (g.Z - b) < 60f)) spots.Add((Math.Abs(d - (inner ? 5.4f : 7f)) + 1.6f * (float)Hash.Hash2(k % _n / 6, k / _n / 6, _seed) + (inner ? 3f * (1f - ((a - hx) * ix + (b - hz) * iz) / d) : 0), k)); }
                foreach (var (_, k) in spots.OrderBy(q => q.D).ThenBy(q => q.K))
                {
                    var (x, z) = _walk.Middle(k); var to = (float)(Math.Atan2(x - hx, z - hz) * 180 / Math.PI);
                    foreach (var turn in new[] { 0f, 30f, -30f, 65f, -65f, 100f, -100f, 180f }) if (Pitch(_was[n], x, z, to + turn, At(k))) { done = true; break; }
                    if (done) break;
                }
            }
            var off = Away(k => _pack[k]); for (var k = 0; k < off.Length; k++) _tread[k] = Math.Min(_tread[k], 0.7f + off[k] * 1.5f);
        }

        /// <summary>What stands out in the open by itself, more than a stride from any other thing and from every wall. A place has
        /// few: things in life lie where something is done with them. (Not what grows or blows about, nor a post.)</summary>
        public List<DressKit.Thing> Lone(float gap = 0.6f)
        {
            bool Counts(DressKit.Thing t) => !t.Kind.StartsWith("m_", StringComparison.Ordinal) && !t.Kind.StartsWith("window", StringComparison.Ordinal) && !t.Kind.StartsWith("span_", StringComparison.Ordinal) && !t.Kind.StartsWith("hung_", StringComparison.Ordinal);
            bool Loner(DressKit.Thing t) => Counts(t) && t.Kind is not ("weeds" or "weeds_line" or "shrub" or "litter" or "gravel" or "bottles" or "bricks" or "bulbs" or "awning" or "post" or "kerb" or "kerb_worn" or "edge_broken" or "lantern" or "glow" or "beacon" or "shaft" or "partition" or "curtain" or "trough") && !t.Kind.Contains("lamp") && !t.Kind.Contains("pole") && !t.Kind.Contains("sign") && !DressKit.Hearts.Contains(t.Kind);
            var stands = Away(k => _walk.What(k) >= PlaceReach.Low); var all = Things.Where(Counts).ToList(); var lone = new List<DressKit.Thing>();
            float Half(DressKit.Thing t) { var f = FitOf(t.Kind, t.Seed); return (f.X1 - f.X0 + f.Z1 - f.Z0) / 4; }
            foreach (var t in all.Where(Loner))
            {
                var k = _walk.At(t.X, t.Z); if (k < 0 || _roomAt[k] >= 0 && !_open || stands[k] < Half(t) + gap) continue;
                if (!all.Any(o => (o.X != t.X || o.Z != t.Z) && Math.Sqrt((o.X - t.X) * (o.X - t.X) + (o.Z - t.Z) * (o.Z - t.Z)) < Half(t) + Half(o) + gap)) lone.Add(t);
            }
            return lone;
        }

        /// <summary>Along the open edge of a quay or a boardwalk, against its rail: what is tied, dried, stacked or sat on there.</summary>
        private void Quays()
        {
            var theme = Themes[_theme]; if (theme.Quay.Length == 0) return; var had = new Dictionary<(int, int), int>();
            foreach (var run in Faces(true))
            {
                var length = run.Len * G; if (length < 2f) continue; var yaw = (float)(Math.Atan2(-run.Nx, -run.Nz) * 180 / Math.PI);
                // (a quay has a kerb of stone along its edge: what stands there stands behind it, not on it)
                (float X, float Z) Within(float t)
                {
                    int i = run.I + run.Di * (int)(t / G), j = run.J + run.Dj * (int)(t / G);
                    for (var s = 0; s < 4 && i + run.Nx >= 0 && i + run.Nx < _n && j + run.Nz >= 0 && j + run.Nz < _m && _walk.What(j * _n + i) == PlaceReach.Low; s++) { i += run.Nx; j += run.Nz; }
                    return _walk.Middle(j * _n + i);
                }
                for (var t = R(0.4f, 2f); t < length - 0.6f;)
                {
                    _own.Clear(); var put = 0;
                    // (a lamp wherever the last one's light has ended)
                    var (lx, lz) = Within(t);
                    if (theme.Lamp != null && !_lamps.Concat(_plan.Lamps.Select(l => (l.X, l.Z))).Any(l => (l.X - lx) * (l.X - lx) + (l.Z - lz) * (l.Z - lz) < theme.LampEvery * theme.LampEvery * 0.7f) && Put(theme.Lamp, _r.Int(0, Looks - 1), lx + run.Nx * 0.2f, lz + run.Nz * 0.2f, yaw, theme.Colours, 0, atWall: true, edge: true)) t += 0.6f;
                    foreach (var word in Deal(theme, theme.Quay, 4).Split(' '))
                    {
                        var kind = One(word); var look = _r.Int(0, Looks - 1); var f = FitOf(kind, look); var w = f.X1 - f.X0; if (t + w > length) break;
                        var (x, z) = Within(t + w / 2); if (had.GetValueOrDefault(CellOf(x, z)) >= 8) { t += 1f; continue; } var back = f.Z1 - G / 2 + 0.1f;
                        if (Put(kind, look, x + run.Nx * back, z + run.Nz * back, yaw + R(-3, 3), theme.Colours, 0, atWall: true, edge: true)) { put++; had[CellOf(x, z)] = had.GetValueOrDefault(CellOf(x, z)) + 1; t += w + R(0.1f, 0.3f); } else t += 0.3f;
                    }
                    t += put > 0 ? theme.Id is "slum" or "market" or "docks" or "rich" ? R(0.5f, 1.9f) : R(1.2f, 3.6f) : 0.6f;
                }
            }
        }
    }
}
