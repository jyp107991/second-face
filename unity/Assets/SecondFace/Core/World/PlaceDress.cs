using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What lies about in a place, planned (docs/DESIGN_UNITY.md §3: places are lived in, or were): the things of
    /// <see cref="DressKit"/>, put down by rules from what the map already knows. In this order:
    ///
    /// 1. The ways are found first and stay bare: from the arrival the shortest walks to every door, person, spot, thing and
    ///    way out, kept off the walls; 1.6 m wide for anything that is walked round. Doors, people and ways out keep their room.
    /// 2. Along every wall, in and out of doors, scenes of three to five things standing together, with bare wall between: what
    ///    the place trades in, stores, mends, sleeps on (<see cref="Theme"/>; a room by what stands in it).
    /// 3. In the open, off the ways, islands of things that belong together: a stall and its stock, a fire and its seats, a
    ///    fallen roof. At least 1.2 m of floor is left round each, so nothing closes a way.
    /// 4. Small things and weeds gather where things already are, and by walls; stains, tracks and marks lie under them.
    /// 5. A lamp wherever a lit place's way would be dark.
    ///
    /// Deterministic by the map and its seed. Pure: the builder stores the list, the game makes the meshes, the tests walk the
    /// place with it in and count it.
    /// </summary>
    public sealed class PlaceDress
    {
        /// <summary>The cells dressing is merged by (m): a draw or two each.</summary>
        public const float Cell = 24f;
        /// <summary>The most triangles in a cell; the things put first are the ones that stay.</summary>
        public const int CellTriangles = 26000;
        /// <summary>Half the width a way keeps of what is walked round, and of anything at all but what lies flat.</summary>
        public const float WayHalf = 0.8f, CoreHalf = 0.35f;
        /// <summary>The floor left round what stands free, and before what stands at a wall.</summary>
        public const float Around = 1.2f;
        /// <summary>The turns a thing's look has.</summary>
        public const int Looks = 48;

        public readonly List<DressKit.Thing> Things = new();
        /// <summary>What of it is walked round.</summary>
        public readonly List<DressKit.Solid> Solids = new();
        public int Triangles { get; private set; }
        /// <summary>The ways, by the walk's grid (the tests look at them).</summary>
        public bool[] Ways { get; private set; }

        // --- themes ------------------------------------------------------------------------------------------------------

        /// <summary>What a place, or a room, leaves about. Scenes are written as things side by side ("crate sacks bucket"), each
        /// word one of several where a bar divides them ("drum|drums").</summary>
        public sealed class Theme
        {
            public string Id;
            public int Colours;
            public string[] Wall = Array.Empty<string>(), Island = Array.Empty<string>(), Small = Array.Empty<string>(), Marks = Array.Empty<string>();
            /// <summary>The share of a wall that has something at it; how far apart islands stand (m); small things, marks and
            /// weeds per 100 m² (weeds are thickest along walls).</summary>
            public float Fill = 0.6f, Apart = 5.6f, Smalls = 9f, Marked = 5f, Green = 6f;
            /// <summary>Lamps on the ways of a lit place: which, and how far apart (m).</summary>
            public string Lamp; public float LampEvery = 10f;
        }

        private static string[] L(params string[] s) => s;

        private static readonly Dictionary<string, Theme> Themes = new Theme[]
        {
            new() { Id = "town", Colours = 0, Fill = 0.68f, Apart = 5.6f, Smalls = 10, Marked = 5, Green = 9, Lamp = "pole_lamp",
                Wall = L("crate sacks jars", "shelf crate_open bucket", "bench planters", "planks_lean planks bucket", "sheets_lean tyres|drum bucket", "drums jerrycans", "lean_to", "washing_wall jars|bucket", "cartons bottle_crate", "tarp crate_open", "handcart sacks", "genset cable jerrycans", "logs chopping", "planters bench jars", "pipe_wall bucket", "crate drum bottle_crate", "aircon cartons", "door_lean planks", "table stool stool crate_open"),
                Island = L("stall crate sacks", "table bench bench", "handcart pallet_load", "washing", "brazier bench stool crate", "pallet_load pallet tyres", "bed_garden bed_garden", "spool stool stool", "parasol", "bulbs mat table", "tarp drum crate", "bed_garden planters bucket", "tools crate handcart"),
                Small = L("litter", "bucket", "bottles", "tyre", "jars", "timbers", "bricks", "gravel", "hose"), Marks = L("m_drift", "m_track", "m_stain", "m_drift", "m_oil", "m_track") },
            new() { Id = "camp", Colours = 1, Fill = 0.66f, Apart = 5.2f, Smalls = 12, Marked = 6, Green = 6, Lamp = "brazier", LampEvery = 13,
                Wall = L("sheets_lean scrap", "tyres drum bottles", "drums jerrycans jerrycans", "sandbags stakes", "bags cartons", "lean_to", "crate sacks bottle_crate", "scrap car_door", "tarp tyres", "planks_lean timbers", "mattress bedroll", "genset cable drum"),
                Island = L("brazier bedroll bedroll crate", "tarp drums", "scrap car_door tyres", "stakes stakes", "table bench bottle_crate", "pallet_load jerrycans", "sandbags sandbags crate", "spool stool bottles", "genset drums tools", "rubble timbers"),
                Small = L("litter", "bottles", "tyre", "car_door", "timbers", "bags", "gravel", "bottles"), Marks = L("m_soot", "m_oil", "m_track", "m_drift", "m_stain", "m_track") },
            new() { Id = "farm", Colours = 0, Fill = 0.6f, Apart = 5.6f, Smalls = 7, Marked = 6, Green = 16, Lamp = "pole_lamp", LampEvery = 13,
                Wall = L("planters bed_garden", "sacks crate_open bucket", "tools sacks", "logs chopping", "handcart jars", "crate crate_open", "hose bucket planters", "lean_to", "planks_lean stakes|planks", "washing_wall", "drums hose", "bench planters"),
                Island = L("bed_garden bed_garden bed_garden", "handcart sacks crate_open", "washing", "bed_garden hose bucket", "pallet_load crate_open", "chopping logs", "table bench jars", "bed_garden bed_garden planters", "tarp sacks", "tools bucket crate"),
                Small = L("bucket", "crate_open", "weeds", "timbers", "jars", "hose", "litter"), Marks = L("m_drift", "m_track", "m_moss", "m_leaves", "m_tread") },
            new() { Id = "mine", Colours = 1, Fill = 0.62f, Apart = 5.6f, Smalls = 10, Marked = 6, Green = 2, Lamp = "pole_lamp", LampEvery = 11,
                Wall = L("pit_props timbers", "drums jerrycans", "crate tools", "mine_tub ore", "planks_lean planks", "genset cable", "locker bucket", "sacks bucket", "rails", "pipe_wall bucket", "bench crate", "ore"),
                Island = L("ore ore", "mine_tub mine_tub", "pit_props pit_props", "pallet_load drums", "spool cable", "tools crate brazier", "sleepers rails", "table bench"),
                Small = L("gravel", "timbers", "bucket", "gravel", "litter", "bottles", "tools"), Marks = L("m_track", "m_oil", "m_drift", "m_puddle", "m_stain") },
            new() { Id = "rail", Colours = 1, Fill = 0.62f, Apart = 5.6f, Smalls = 9, Marked = 6, Green = 11, Lamp = "pole_lamp",
                Wall = L("crate cartons sacks", "bench a_sign|jars", "sleepers rails", "drums jerrycans", "pallet_load", "tools genset", "lean_to", "handcart sacks", "planks_lean timbers", "locker bucket", "tarp crate", "cartons bottle_crate"),
                Island = L("wheelset wheelset", "sleepers sleepers", "pallet_load crate sacks", "rails sleepers", "bench bench", "handcart cartons crate", "tarp drums", "brazier stool stool crate", "stall crate", "spool drums"),
                Small = L("litter", "gravel", "timbers", "bucket", "bottles", "tyre"), Marks = L("m_oil", "m_drift", "m_track", "m_oil", "m_stain") },
            new() { Id = "shore", Colours = 2, Fill = 0.68f, Apart = 5.2f, Smalls = 10, Marked = 6, Green = 6, Lamp = "pole_lamp",
                Wall = L("nets crab_pots", "crab_pots drum bucket", "nets jars", "planks_lean planks", "drums hose", "washing_wall bucket", "crate sacks", "crate_open crate_open bucket", "bench nets", "lean_to", "tarp crab_pots", "cartons jerrycans"),
                Island = L("boat tools", "fish_rack bucket", "nets crab_pots", "washing", "fish_rack crate_open", "pallet_load nets", "brazier stool bench", "stall crate_open", "boat nets", "spool hose"),
                Small = L("bucket", "timbers", "hose", "litter", "crate_open", "bottles", "nets"), Marks = L("m_puddle", "m_stain", "m_splash", "m_puddle", "m_moss", "m_tread") },
            new() { Id = "timber", Colours = 3, Fill = 0.66f, Apart = 5.6f, Smalls = 9, Marked = 7, Green = 16, Lamp = "pole_lamp",
                Wall = L("logs chopping", "planks planks", "tools crate", "planks_lean timbers", "sacks bucket crate", "lean_to", "drums hose", "handcart planks", "bench jars", "washing_wall", "tarp planks", "vines logs"),
                Island = L("logs logs", "planks planks", "chopping logs", "handcart logs", "table bench bench", "pallet_load tools", "brazier stool stool logs", "tarp logs", "spool drums", "bed_garden bed_garden"),
                Small = L("timbers", "bucket", "timbers", "litter", "gravel", "weeds"), Marks = L("m_track", "m_puddle", "m_leaves", "m_moss", "m_track", "m_drift") },
            new() { Id = "works", Colours = 4, Fill = 0.62f, Apart = 6.0f, Smalls = 8, Marked = 7, Green = 5, Lamp = "tube_lamp",
                Wall = L("pipe_wall cable", "genset drums cable", "locker tools", "pallet_load crate", "shelf crate bucket", "pipes spool", "drums jerrycans", "cone cartons", "aircon pipe_wall", "planks_lean pipes", "desk cartons", "tarp crate"),
                Island = L("pallet_load pallet_load", "spool pipes", "drums pallet", "jersey cone cone", "tools genset", "table stool stool", "tarp crate", "barrier cone", "pallet_load handcart"),
                Small = L("cone", "litter", "bucket", "bottles", "hose", "tyre"), Marks = L("m_stripes", "m_oil", "m_number", "m_stain", "m_arrow", "m_puddle") },
            new() { Id = "shelter", Colours = 4, Fill = 0.62f, Apart = 5.6f, Smalls = 6, Marked = 5, Green = 0, Lamp = "tube_lamp",
                Wall = L("pipe_wall cable", "crate cartons", "shelf jerrycans", "locker bucket", "planters planters", "bench cartons", "washing_wall bucket", "drums cable", "aircon crate", "mattress crate", "desk cartons"),
                Island = L("table bench bench", "pallet_load crate", "planters planters bench", "table stool stool", "crate cartons crate", "washing"),
                Small = L("bucket", "cartons", "litter", "bottles", "stool"), Marks = L("m_stripes", "m_number", "m_stain", "m_arrow", "m_puddle") },
            new() { Id = "clean", Colours = 6, Fill = 0.42f, Apart = 6.5f, Smalls = 1.5f, Marked = 2, Green = 0, Lamp = "tube_lamp", LampEvery = 14,
                Wall = L("planters planters", "bench planters", "locker locker", "desk cartons", "shelf", "aircon", "monitors", "crate cartons"),
                Island = L("planters bench", "table stool stool", "desk monitors", "planters planters", "bed_garden bench"),
                Small = L("planters", "stool", "cartons"), Marks = L("m_number", "m_arrow", "m_stripes") },
            new() { Id = "rich", Colours = 6, Fill = 0.46f, Apart = 6.5f, Smalls = 1.5f, Marked = 2, Green = 1, Lamp = "tube_lamp", LampEvery = 12,
                Wall = L("planters planters", "bench planters", "a_sign planters", "planters aircon", "neon_stand planters", "bed_garden"),
                Island = L("parasol", "bed_garden bench", "planters planters bench", "parasol planters", "bulbs table stool stool", "bed_garden bed_garden"),
                Small = L("planters", "stool"), Marks = L("m_number", "m_leaves", "m_arrow") },
            new() { Id = "market", Colours = 5, Fill = 0.78f, Apart = 4.5f, Smalls = 14, Marked = 7, Green = 2, Lamp = "tube_lamp", LampEvery = 9,
                Wall = L("noodle", "racks cartons", "neon_stand bottle_crate", "cartons cartons bags", "stall", "shelf crate_open", "aircon cable", "bags cartons", "crate sacks jars", "a_sign crate_open crate_open", "racks mat", "bottle_crate bottle_crate stool", "lean_to", "pipe_wall bags"),
                Island = L("stall crate_open sacks", "stall stall", "noodle bottle_crate", "racks racks mat", "parasol parasol", "bulbs mat table stool", "stall racks", "handcart cartons", "pallet_load cartons", "mat crate_open jars", "table stool stool bottle_crate"),
                Small = L("litter", "litter", "cartons", "bottles", "bags", "stool", "crate_open"), Marks = L("m_splash", "m_stain", "m_puddle", "m_stripes", "m_oil", "m_splash") },
            new() { Id = "street", Colours = 5, Fill = 0.68f, Apart = 5.3f, Smalls = 11, Marked = 7, Green = 3, Lamp = "tube_lamp", LampEvery = 10,
                Wall = L("bags cartons", "neon_stand planters", "bench a_sign", "aircon cable bottle_crate", "racks a_sign", "noodle", "cartons bottle_crate", "pipe_wall bags", "trolley bags", "drum cartons", "stall", "planters bench", "jerrycans crate cable"),
                Island = L("noodle bottle_crate", "parasol", "jersey jersey cone", "stall crate", "table stool stool", "barrier cone cone", "handcart cartons", "bulbs table stool", "planters bench planters", "pallet_load crate"),
                Small = L("litter", "litter", "bottles", "cone", "cartons", "bags", "trolley"), Marks = L("m_stripes", "m_arrow", "m_puddle", "m_oil", "m_splash", "m_number", "m_stain") },
            new() { Id = "slum", Colours = 5, Fill = 0.78f, Apart = 4.6f, Smalls = 15, Marked = 8, Green = 3, Lamp = "tube_lamp", LampEvery = 9,
                Wall = L("mattress crate jars", "washing_wall bucket", "lean_to", "bags bags cartons", "jerrycans bucket drum", "pipe_wall cable", "sheets_lean tyres", "bedding", "shelf cartons", "tarp bags", "noodle", "aircon cable", "drums planks", "door_lean mattress", "racks mat"),
                Island = L("brazier bedroll stool", "washing", "tarp tarp", "table stool bottle_crate", "pallet_load jerrycans", "stall crate_open", "mat jars bucket", "handcart bags", "noodle", "bulbs mat stool", "drums tyres"),
                Small = L("litter", "litter", "bottles", "bags", "bucket", "cartons", "tyre"), Marks = L("m_puddle", "m_splash", "m_stain", "m_soot", "m_puddle", "m_oil") },
            new() { Id = "docks", Colours = 5, Fill = 0.68f, Apart = 5.6f, Smalls = 10, Marked = 8, Green = 3, Lamp = "tube_lamp",
                Wall = L("pallet_load crate", "drums jerrycans", "crate crate cartons", "nets drum", "spool pipes", "bags cartons", "pipe_wall cable", "tarp crate", "genset drums", "hose bucket", "locker crate", "crab_pots nets"),
                Island = L("pallet_load pallet_load crate", "tarp drums", "jersey cone", "spool spool", "handcart crate", "pipes pallet", "barrier cone cone", "noodle", "crate crate sacks", "genset drums"),
                Small = L("litter", "cone", "bucket", "bottles", "hose", "tyre"), Marks = L("m_stripes", "m_oil", "m_puddle", "m_number", "m_arrow", "m_track") },
            new() { Id = "ruin", Colours = 7, Fill = 0.66f, Apart = 4.8f, Smalls = 13, Marked = 8, Green = 26,
                Wall = L("rubble weeds_line", "timbers bricks", "door_lean rubble", "sheets_lean scrap", "weeds_line shrub", "slab bricks", "furniture weeds_line", "roof_down", "rubble rubble shrub", "vines", "planks_lean timbers", "drum tyres weeds_line"),
                Island = L("rubble_big slab timbers", "roof_down bricks", "slab rubble shrub", "scrap car_door", "furniture timbers", "rubble_big shrub", "pole_down", "shrub shrub weeds", "tyres scrap", "rubble timbers weeds"),
                Small = L("weeds", "bricks", "timbers", "weeds", "litter", "gravel", "tyre", "car_door", "shrub"), Marks = L("m_drift", "m_cracks", "m_gravel", "m_moss", "m_drift", "m_soot") },
            new() { Id = "ruin_city", Colours = 7, Fill = 0.7f, Apart = 4.8f, Smalls = 14, Marked = 8, Green = 20,
                Wall = L("rubble weeds_line", "slab bricks", "sheets_lean scrap", "roof_down", "screen_down rubble", "door_lean bricks", "aircon rubble", "furniture litter", "weeds_line shrub", "trolley bags", "locker rubble", "pipe_wall weeds_line", "vines"),
                Island = L("rubble_big slab", "slab slab rubble", "jersey rubble cone", "pole_down", "trolley scrap", "screen_down rubble", "shrub shrub", "furniture rubble", "scrap car_door tyres", "roof_down timbers"),
                Small = L("litter", "weeds", "bricks", "gravel", "tyre", "cone", "weeds", "car_door"), Marks = L("m_cracks", "m_drift", "m_gravel", "m_cracks", "m_moss", "m_soot", "m_arrow") },
            new() { Id = "burned", Colours = 7, Fill = 0.6f, Apart = 5.2f, Smalls = 12, Marked = 11, Green = 4,
                Wall = L("rubble timbers", "door_lean rubble", "sheets_lean scrap", "roof_down", "furniture timbers", "locker rubble", "slab bricks", "drums scrap", "shelf timbers"),
                Island = L("rubble_big timbers", "roof_down bricks", "scrap tyres", "slab rubble", "furniture timbers", "pole_down", "rubble timbers"),
                Small = L("timbers", "bricks", "gravel", "litter", "timbers", "car_door"), Marks = L("m_soot", "m_soot", "m_drift", "m_cracks", "m_soot", "m_gravel") },
            // rooms people live and work in, by what stands in them
            new() { Id = "home", Colours = 0, Fill = 0.7f, Apart = 2.9f, Smalls = 12, Marked = 3, Green = 0,
                Wall = L("mattress crate", "shelf jars", "crate sacks", "jars bucket", "table stool", "washing_wall bucket", "cartons bottles", "bench jars", "sacks bottle_crate"),
                Island = L("mat", "table stool stool", "mat jars", "bedding"), Small = L("bottles", "bucket", "stool", "jars", "litter"), Marks = L("m_stain", "m_drift") },
            new() { Id = "shop", Colours = 0, Fill = 0.78f, Apart = 3.1f, Smalls = 10, Marked = 3, Green = 0,
                Wall = L("shelf shelf", "crate sacks", "racks crate_open", "jars crate_open", "shelf cartons", "bottle_crate bottle_crate", "sacks sacks", "drum jerrycans"),
                Island = L("crate_open crate_open", "mat crate_open", "table bottle_crate", "racks"), Small = L("crate_open", "cartons", "bucket", "litter", "bottles"), Marks = L("m_stain", "m_drift") },
            new() { Id = "store", Colours = 1, Fill = 0.8f, Apart = 3.1f, Smalls = 9, Marked = 4, Green = 0,
                Wall = L("shelf crate", "pallet_load", "drums jerrycans", "crate crate sacks", "cartons cartons", "tyres planks_lean", "sheets_lean spool", "tools crate", "sacks sacks"),
                Island = L("pallet_load crate", "crate cartons", "pallet sacks", "tarp drums"), Small = L("cartons", "bucket", "timbers", "litter", "bottles"), Marks = L("m_stain", "m_oil", "m_drift") },
            new() { Id = "ruined_room", Colours = 7, Fill = 0.72f, Apart = 3.1f, Smalls = 18, Marked = 8, Green = 12,
                Wall = L("furniture rubble", "shelf timbers", "door_lean bricks", "rubble weeds_line", "mattress litter", "locker bricks", "timbers sheets_lean", "vines rubble"),
                Island = L("roof_down", "rubble timbers", "furniture bricks", "rubble_big", "timbers furniture"), Small = L("bricks", "litter", "timbers", "weeds", "bottles", "gravel"), Marks = L("m_drift", "m_cracks", "m_gravel", "m_moss", "m_stain") },
        }.ToDictionary(t => t.Id, t => t);

        /// <summary>What a map is, for its dressing.</summary>
        public static string ThemeOf(string map, CityKit.Style city, RegionKit.Look look, bool ruin)
        {
            if (ruin) return look?.Climate switch { "city" => "ruin_city", "ash" => "burned", _ => map == "overpass" ? "ruin_city" : "ruin" };
            if (city != null)
                return city.Id switch { "market" => "market", "stacks" or "sink" => "slum", "crown" or "spire" or "halcyon" => "rich", "docks" => "docks", _ => "street" };
            switch (map)
            {
                case "shale": case "tollhouse": case "drywells": case "ninebridge": return "town";
                case "c9_mouth": case "sump": case "signalhill": return "ruin";
                case "orchard": return "farm";
                case "rustdogs": case "wheel": case "openfield": case "ds_wade": case "tm_trail": case "nw_bank": return "camp";
                case "cistern9": case "hs_six": return "shelter";
                case "cistern4": case "md_vault": case "an_hall": return "ruined_room";
                case "hc_clinic": case "hc_board": return "clean";
                case "hc_works": case "nw_dam": case "nw_gallery": case "ds_rigs": case "ds_rig_leg": case "ds_terminal": return "works";
                case "md_stacks_9": case "md_stacks_roof": return "slum";
                case "md_spire_top": return "rich";
                case "overpass": case "an_kelso": return "ruin_city";
                case "windpumps": case "saltpan": case "an_glass": return "ruin";
                case "an_pemberton": case "an_saddleback": return "burned";
                case "tm_pit": case "tm_level": return "mine";
                case "ds_stilts": return "shore";
                case "nw_sawtown": case "nw_landing": return "timber";
                case "hs_skirts": return "town";
            }
            return look?.Id switch { "line" => "rail", "shore" or "hulk" or "rigs" => "shore", "wet" or "timber" => "timber", "mine" or "teeth" or "skirts" => "mine", "ash" => "burned", "clean" or "archive" => "clean", _ => "ruin" };
        }

        private static readonly HashSet<string> Ruined = new() { "ruin", "ruin_city", "burned", "ruined_room" };

        /// <summary>A room's own theme in a place's: by its beds, its counter, its tables, or a store; the rich and the clean and a
        /// works keep the place's.</summary>
        private static string RoomTheme(string place, PlacePlan plan, int room)
        {
            if (Ruined.Contains(place)) return "ruined_room";
            if (place is "rich" or "clean" or "works" or "shelter" or "mine") return place;
            var kinds = plan.Items.Where(i => i.Room == room).Select(i => i.Kind).ToList();
            if (kinds.Any(k => k is "bed" or "cot" or "blanket")) return "home";
            if (kinds.Any(k => k is "counter")) return "shop";
            if (kinds.Count(k => k is "table" or "chair") >= 2) return "home";
            return "store";
        }

        // --- a thing's room ----------------------------------------------------------------------------------------------

        /// <summary>The room a thing takes, unturned: its box below a head's height, its height, its triangles, what of it is
        /// walked round.</summary>
        public sealed class Fit
        {
            public float X0 = 9, Z0 = 9, X1 = -9, Z1 = -9, Height;
            public int Triangles;
            public DressKit.Solid[] Walked;
            public bool Flat;
            public float Lamps;
        }

        private static readonly Dictionary<(string, int), Fit> Fits = new();

        public static Fit FitOf(string kind, int look)
        {
            lock (Fits)
            {
                if (Fits.TryGetValue((kind, look), out var f)) return f;
                var m = new DressKit.Made();
                DressKit.Make(new DressKit.Thing { Kind = kind, Scale = 1, Seed = look }, m);
                f = new Fit { Triangles = m.Triangles, Walked = m.Solids.Where(s => s.Walk).ToArray(), Lamps = m.Pools.Count };
                foreach (var v in m.V.Concat(m.CutV))
                {
                    f.Height = Math.Max(f.Height, v.Y);
                    if (v.Y > 1.75f) continue;
                    f.X0 = Math.Min(f.X0, v.X); f.X1 = Math.Max(f.X1, v.X); f.Z0 = Math.Min(f.Z0, v.Z); f.Z1 = Math.Max(f.Z1, v.Z);
                }
                f.Flat = f.Height < 0.12f;
                if (f.X1 < f.X0) { f.X0 = f.Z0 = -0.5f; f.X1 = f.Z1 = 0.5f; }   // (a mark on the ground)
                return Fits[(kind, look)] = f;
            }
        }

        // --- planning ----------------------------------------------------------------------------------------------------

        private const float G = PlaceReach.Cell;
        private readonly PlacePlan _plan;
        private readonly PlaceReach _walk;
        private readonly CityKit.City _city;
        private readonly RegionKit.Region _country;
        private readonly bool _outside;
        private readonly string _theme;
        private readonly Rng _r;
        private readonly int _n, _m, _seed;
        /// <summary>Nothing walked round; nothing but what lies flat; nothing at all.</summary>
        private readonly bool[] _noSolid, _noThing, _nothing;
        /// <summary>1 taken by a thing, 2 by one that is walked round.</summary>
        private readonly byte[] _used;
        /// <summary>Under a yard's own scene (<see cref="PlaceYards"/>): it is walked round too.</summary>
        private readonly bool[] _yard;
        private readonly int[] _roomAt;
        private readonly Dictionary<(int, int), int> _tris = new();
        private readonly List<(float X, float Z)> _lamps = new();

        /// <summary>A place's map with its dressing planned: the walk it is built with is worked out here.</summary>
        public static PlaceDress For(MapDef map, string region = null, bool ruin = false, WorldLayout layout = null)
        {
            var walk = PlaceWorks.Walk(map, out var plan, out var city, out var country, region, layout);
            return new PlaceDress(map, plan, walk, city, country, ruin);
        }

        /// <summary>Over a walk already worked out (<see cref="PlaceWorks.Walk"/>, without dressing).</summary>
        public PlaceDress(MapDef map, PlacePlan plan, PlaceReach walk, CityKit.City city, RegionKit.Region country, bool ruin)
        {
            _plan = plan; _walk = walk; _city = city; _country = country;
            var cell = PlaceCells.For(map.Id);
            _outside = cell == null || cell.Kind == PlaceCells.Kind.District || cell.Kind == PlaceCells.Kind.Roof;
            _theme = ThemeOf(map.Id, city?.Style, country?.Look, ruin);
            _seed = PlaceWorks.Seed(map) * 31 + 7;
            _r = new Rng(unchecked((uint)_seed * 2654435761u));
            _n = walk.Columns; _m = walk.Rows;
            _noSolid = new bool[_n * _m]; _noThing = new bool[_n * _m]; _nothing = new bool[_n * _m]; _used = new byte[_n * _m]; _yard = new bool[_n * _m]; _roomAt = new int[_n * _m]; Ways = new bool[_n * _m];
            for (var k = 0; k < _roomAt.Length; k++)
            {
                var (x, z) = walk.Middle(k); var tile = plan.TileAt(x, z);
                _roomAt[k] = tile < 0 ? -1 : plan.RoomAt[tile];
                // (off the map's edge, over water, on the narrow walks over it, on a railway: nothing lies)
                if (tile < 0 || plan.Water[tile] > 0 || plan.Void[tile] || (country != null && (country.Wet[tile] || country.Deck[tile] && Narrow(tile))) || (city != null && (city.Wet[tile] || city.Bridge[tile]))) _nothing[k] = true;
            }
            foreach (var p in city?.Props ?? new List<CityKit.Prop>()) if (p.Y < 0.6f) Disc(p.X, p.Z, 0.7f, k => _nothing[k] = true);
            foreach (var t in country?.Tracks ?? new List<RegionKit.Track>())
                Box((t.Ax + t.Bx) / 2, (t.Az + t.Bz) / 2, Math.Abs(t.Bx - t.Ax) / 2 + 1.7f, Math.Abs(t.Bz - t.Az) / 2 + 1.7f, k => _nothing[k] = true);
            // (the yards' own scenes and a hall's porch stand already)
            foreach (var y in PlaceWorks.Yards(map, plan, city, country, ruin)) Disc(y.X, y.Z, y.Radius + 0.1f, k => _nothing[k] = _yard[k] = true);
            foreach (var f in PlaceWorks.Fronts(map, plan, country, ruin)) if (f.Porch) Box(f.X + f.OutX * 1.2f, f.Z + f.OutZ * 1.2f, 1.25f + 0.85f * Math.Abs(f.OutZ), 1.25f + 0.85f * Math.Abs(f.OutX), k => _nothing[k] = true);
            Keep();
            FindWays();
            Windows();   // (first, so what stands about them keeps to what is left of the cell's triangles)
            Walls();
            Islands(1f, Around);
            Lamps();
            Islands(0.62f, 0.95f);
            Mend();
            Edges();
            Loose();
        }

        private Theme At(int k) => Themes[_roomAt[k] >= 0 ? _rooms.TryGetValue(_roomAt[k], out var t) ? t : _rooms[_roomAt[k]] = RoomTheme(_theme, _plan, _roomAt[k]) : _theme];
        private readonly Dictionary<int, string> _rooms = new();

        /// <summary>A deck two tiles wide or less.</summary>
        private bool Narrow(int tile)
        {
            int i = tile % _plan.Columns, j = tile / _plan.Columns;
            bool Deck(int a, int b) => a >= 0 && b >= 0 && a < _plan.Columns && b < _plan.Rows && (!_country.Wet[b * _plan.Columns + a] || _country.Deck[b * _plan.Columns + a]);
            int Run(int di, int dj) { var n = 1; for (var s = 1; s < 4 && Deck(i + di * s, j + dj * s); s++) n++; for (var s = 1; s < 4 && Deck(i - di * s, j - dj * s); s++) n++; return n; }
            return Math.Min(Run(1, 0), Run(0, 1)) <= 2;
        }

        private float Floor(int k)
        {
            var tread = _walk.Tread(k);
            if (_city == null && _roomAt[k] >= 0) return Math.Max(tread, _plan.Rooms[_roomAt[k]].Floor == "wood" ? 0.3f : 0.15f);
            return Math.Max(tread, 0.04f);
        }

        /// <summary>How trodden the ground is there: 1 on a way, 0 two metres off.</summary>
        public float Worn(float x, float z) { var k = _walk.At(x, z); return k < 0 ? 0 : Math.Clamp(1.25f - _toWay[k] / 1.6f, 0f, 1f); }

        // --- kept with a place ---------------------------------------------------------------------------------------------

        /// <summary>A thing in 10 bytes: its kind, its look, its colours and room for more, its turn, its place in centimetres.</summary>
        public const int ThingBytes = 10;

        public static byte[] Pack(IReadOnlyList<DressKit.Thing> things)
        {
            var at = new Dictionary<string, int>(); for (var k = 0; k < DressKit.Kinds.Length; k++) at[DressKit.Kinds[k]] = k;
            var b = new byte[things.Count * ThingBytes];
            for (var k = 0; k < things.Count; k++)
            {
                var t = things[k]; var o = k * ThingBytes;
                b[o] = (byte)at[t.Kind]; b[o + 1] = (byte)t.Seed; b[o + 2] = (byte)t.Colours; b[o + 3] = (byte)((int)Math.Round(t.Yaw / 360 * 256) & 255);
                void S(int i, float v) { var n = (short)Math.Clamp((int)Math.Round(v * 100), short.MinValue, short.MaxValue); b[o + i] = (byte)n; b[o + i + 1] = (byte)(n >> 8); }
                S(4, t.X); S(6, t.Y); S(8, t.Z);
            }
            return b;
        }

        public static DressKit.Thing Unpack(byte[] b, int k)
        {
            var o = k * ThingBytes; float S(int i) => (short)(b[o + i] | b[o + i + 1] << 8) / 100f;
            return new DressKit.Thing { Kind = DressKit.Kinds[b[o]], Seed = b[o + 1], Colours = b[o + 2], Yaw = b[o + 3] * 360f / 256f, X = S(4), Y = S(6), Z = S(8), Scale = 1 };
        }

        /// <summary>A box of a thing in 11 bytes: its place in centimetres, its size in eighths of a decimetre (to 3.2 m; a longer one
        /// is cut), its turn, whether it is walked round.</summary>
        public const int SolidBytes = 11;

        public static byte[] Pack(IReadOnlyList<DressKit.Solid> solids)
        {
            var b = new byte[solids.Count * SolidBytes];
            for (var k = 0; k < solids.Count; k++)
            {
                var t = solids[k]; var o = k * SolidBytes;
                void S(int i, float v) { var n = (short)Math.Clamp((int)Math.Round(v * 100), short.MinValue, short.MaxValue); b[o + i] = (byte)n; b[o + i + 1] = (byte)(n >> 8); }
                byte Eighth(float v) => (byte)Math.Clamp((int)Math.Round(v * 80), 1, 255);
                S(0, t.X); S(2, t.Y); S(4, t.Z); b[o + 6] = Eighth(t.Sx); b[o + 7] = Eighth(t.Sy); b[o + 8] = Eighth(t.Sz); b[o + 9] = (byte)((int)Math.Round(t.Yaw / 360 * 256) & 255); b[o + 10] = (byte)(t.Walk ? 1 : 0);
            }
            return b;
        }

        public static DressKit.Solid UnpackSolid(byte[] b, int k)
        {
            var o = k * SolidBytes; float S(int i) => (short)(b[o + i] | b[o + i + 1] << 8) / 100f;
            return new DressKit.Solid { X = S(0), Y = S(2), Z = S(4), Sx = b[o + 6] / 80f, Sy = b[o + 7] / 80f, Sz = b[o + 8] / 80f, Yaw = b[o + 9] * 360f / 256f, Walk = b[o + 10] != 0 };
        }

        /// <summary>Every box of what was put down, those that only cast a shadow too.</summary>
        public List<DressKit.Solid> Boxes()
        {
            var m = new DressKit.Made(); foreach (var t in Things) DressKit.Make(t, m); return m.Solids;
        }

        // --- the grid ----------------------------------------------------------------------------------------------------

        private void Box(float x, float z, float hx, float hz, Action<int> on, float yaw = 0) => Turned(x, z, yaw, -hx, -hz, hx, hz, k => { on(k); return true; });

        private void Disc(float x, float z, float r, Action<int> on) => Turned(x, z, 0, -r, -r, r, r, k => { var (a, b) = _walk.Middle(k); if ((a - x) * (a - x) + (b - z) * (b - z) <= r * r) on(k); return true; });

        /// <summary>Every quarter metre under a turned box, while <paramref name="each"/> says so.</summary>
        private bool Turned(float cx, float cz, float yaw, float x0, float z0, float x1, float z1, Func<int, bool> each)
        {
            float c = (float)Math.Cos(yaw * Math.PI / 180), s = (float)Math.Sin(yaw * Math.PI / 180);
            if (x1 - x0 < G) { var mid = (x0 + x1) / 2; x0 = mid - G / 2; x1 = mid + G / 2; }
            if (z1 - z0 < G) { var mid = (z0 + z1) / 2; z0 = mid - G / 2; z1 = mid + G / 2; }
            float mx = cx + (x0 + x1) / 2 * c + (z0 + z1) / 2 * s, mz = cz - (x0 + x1) / 2 * s + (z0 + z1) / 2 * c;
            float hx = (x1 - x0) / 2, hz = (z1 - z0) / 2, rx = Math.Abs(hx * c) + Math.Abs(hz * s), rz = Math.Abs(hx * s) + Math.Abs(hz * c);
            var (ox, oz) = _walk.Middle(0);
            int i0 = (int)Math.Ceiling((mx - rx - ox) / G - 1e-3f), i1 = (int)Math.Floor((mx + rx - ox) / G + 1e-3f), j0 = (int)Math.Ceiling((mz - rz - oz) / G - 1e-3f), j1 = (int)Math.Floor((mz + rz - oz) / G + 1e-3f);
            for (var j = j0; j <= j1; j++)
                for (var i = i0; i <= i1; i++)
                {
                    float dx = ox + i * G - mx, dz = oz + j * G - mz, lx = dx * c - dz * s, lz = dx * s + dz * c;
                    if (Math.Abs(lx) > hx + 1e-3f || Math.Abs(lz) > hz + 1e-3f) continue;
                    if (i < 0 || j < 0 || i >= _n || j >= _m) return false;
                    if (!each(j * _n + i)) return false;
                }
            return true;
        }

        /// <summary>Metres to the nearest marked quarter metre (up to 12).</summary>
        private float[] Away(Func<int, bool> marked)
        {
            var d = new float[_n * _m];
            for (var k = 0; k < d.Length; k++) d[k] = marked(k) ? 0 : 12f;
            const float A = G, B = G * 1.4142f;
            for (var j = 0; j < _m; j++)
                for (var i = 0; i < _n; i++)
                {
                    var k = j * _n + i;
                    if (i > 0) d[k] = Math.Min(d[k], d[k - 1] + A);
                    if (j > 0) { d[k] = Math.Min(d[k], d[k - _n] + A); if (i > 0) d[k] = Math.Min(d[k], d[k - _n - 1] + B); if (i < _n - 1) d[k] = Math.Min(d[k], d[k - _n + 1] + B); }
                }
            for (var j = _m - 1; j >= 0; j--)
                for (var i = _n - 1; i >= 0; i--)
                {
                    var k = j * _n + i;
                    if (i < _n - 1) d[k] = Math.Min(d[k], d[k + 1] + A);
                    if (j < _m - 1) { d[k] = Math.Min(d[k], d[k + _n] + A); if (i < _n - 1) d[k] = Math.Min(d[k], d[k + _n + 1] + B); if (i > 0) d[k] = Math.Min(d[k], d[k + _n - 1] + B); }
                }
            return d;
        }

        // --- what stays bare ---------------------------------------------------------------------------------------------

        private readonly List<(float X, float Z)> _ends = new();

        private void Keep()
        {
            foreach (var w in _plan.Walls)
            {
                float dx = w.Bx - w.Ax, dz = w.Bz - w.Az, l = Math.Max(1e-4f, (float)Math.Sqrt(dx * dx + dz * dz)); dx /= l; dz /= l;
                foreach (var o in w.Openings)
                {
                    if (o.Kind == PlacePlan.OpeningKind.Window) continue;
                    float x = w.Ax + dx * o.At, z = w.Az + dz * o.At, half = o.Width / 2;
                    var yaw = (float)(Math.Atan2(-dz, dx) * 180 / Math.PI);
                    Box(x, z, half + 0.5f, 1.5f, k => _noSolid[k] = true, yaw);
                    Box(x, z, half + 0.15f, 1.3f, k => _noThing[k] = true, yaw);
                    _ends.Add((x + dz * 0.9f, z - dx * 0.9f)); _ends.Add((x - dz * 0.9f, z + dx * 0.9f));
                }
            }
            foreach (var f in _plan.Fences)
            {
                float l = Math.Max(1e-4f, f.Length), dx = (f.Bx - f.Ax) / l, dz = (f.Bz - f.Az) / l;
                foreach (var g in f.Gates) Box(f.Ax + dx * g.At, f.Az + dz * g.At, g.Width / 2 + 0.5f, 1.7f, k => _noSolid[k] = _noThing[k] = true, (float)(Math.Atan2(-dz, dx) * 180 / Math.PI));
            }
            foreach (var m in _plan.Markers)
            {
                _ends.Add((m.X, m.Z));
                if (m.Kind == "exit") { Box(m.X, m.Z, m.W / 2 + 1f, m.D / 2 + 1f, k => _noSolid[k] = _noThing[k] = true); continue; }
                if (m.Kind == "trigger") continue;
                var spawn = m.Kind == "spawn";
                Disc(m.X, m.Z, spawn ? 1.9f : 1.3f, k => _noSolid[k] = true);
                Disc(m.X, m.Z, spawn ? 1.2f : 0.8f, k => _noThing[k] = true);
            }
        }

        /// <summary>The ways: from the arrival to the ways out, then to every end in turn from the nearest way there already is, kept
        /// off the walls. They join as trodden paths do, and leave the ground between them whole.</summary>
        private void FindWays()
        {
            var off = Away(k => _walk.What(k) >= PlaceReach.Thing || _yard[k]);
            var walked = Ways; var cost = new float[_n * _m]; var from = new int[_n * _m]; var heap = new Heap();
            int Near(float x, float z, float within)
            {
                int best = -1; var d = within * within;
                Turned(x, z, 0, -within, -within, within, within, k => { if (_walk.ZoneAt(k) != 0) { var (a, b) = _walk.Middle(k); var q = (a - x) * (a - x) + (b - z) * (b - z); if (q < d) { d = q; best = k; } } return true; });
                return best;
            }
            // from an end outwards, to the first way met
            bool Join(int start)
            {
                if (walked[start]) return true;
                Array.Fill(cost, float.MaxValue); heap.Clear(); cost[start] = 0; from[start] = -1; heap.Add(0, start);
                while (heap.Count > 0)
                {
                    var (c, k) = heap.Take(); if (c > cost[k]) continue;
                    if (walked[k]) { for (var q = k; q >= 0; q = from[q]) walked[q] = true; return true; }
                    int i = k % _n, j = k / _n;
                    for (var dj = -1; dj <= 1; dj++)
                        for (var di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int a = i + di, b = j + dj; if (a < 0 || b < 0 || a >= _n || b >= _m) continue;
                            var q = b * _n + a; if (_walk.ZoneAt(q) == 0) continue;
                            var step = c + (di != 0 && dj != 0 ? 1.4142f : 1f) * (1f + 1.6f * Math.Max(0, 1.4f - off[q]));
                            if (step >= cost[q] - 1e-4f) continue;
                            cost[q] = step; from[q] = k; heap.Add(step, q);
                        }
                }
                return false;
            }
            // (each stretch of walk has its own arrival: a cell's rooms, two banks; an end no way comes to starts one)
            var spawns = _plan.Markers.Where(m => m.Kind == "spawn").OrderBy(m => m.Id == "start" ? 0 : 1).ToList();
            float ox = spawns.Count > 0 ? spawns[0].X : 0, oz = spawns.Count > 0 ? spawns[0].Z : 0;
            foreach (var m in spawns.Concat(_plan.Markers.Where(m => m.Kind == "exit"))) { var k = Near(m.X, m.Z, 2.2f); if (k >= 0 && !Join(k)) walked[k] = true; }
            foreach (var (x, z) in _ends.OrderByDescending(e => (e.X - ox) * (e.X - ox) + (e.Z - oz) * (e.Z - oz))) { var k = Near(x, z, 2.2f); if (k >= 0 && !Join(k)) walked[k] = true; }
            var to = Away(k => walked[k]);
            for (var k = 0; k < to.Length; k++) { if (to[k] <= WayHalf) _noSolid[k] = true; if (to[k] <= CoreHalf) _noThing[k] = true; }
            _toWay = to;
        }

        private sealed class Heap
        {
            private readonly List<(float C, int K)> _a = new();
            public int Count => _a.Count;
            public void Clear() => _a.Clear();
            public void Add(float c, int k)
            {
                _a.Add((c, k)); var i = _a.Count - 1;
                while (i > 0) { var p = (i - 1) / 2; if (_a[p].C <= _a[i].C) break; (_a[p], _a[i]) = (_a[i], _a[p]); i = p; }
            }
            public (float C, int K) Take()
            {
                var top = _a[0]; var last = _a.Count - 1; _a[0] = _a[last]; _a.RemoveAt(last);
                for (var i = 0; ;)
                {
                    int l = 2 * i + 1, r = l + 1, m = i;
                    if (l < last && _a[l].C < _a[m].C) m = l; if (r < last && _a[r].C < _a[m].C) m = r;
                    if (m == i) return top;
                    (_a[m], _a[i]) = (_a[i], _a[m]); i = m;
                }
            }
        }
        private float[] _toWay;

        // --- putting a thing down ----------------------------------------------------------------------------------------

        /// <summary>The cell a point is in: the one the budget is kept for, and the game makes a mesh of.</summary>
        public static (int X, int Z) CellOf(float x, float z) => ((int)Math.Floor(x / Cell), (int)Math.Floor(z / Cell));

        /// <summary>Puts a thing down where it stands clear, else says no.</summary>
        private bool Put(string kind, int look, float x, float z, float yaw, int colours, float around, bool atWall = false, bool over = false)
        {
            var f = FitOf(kind, look);
            var cell = CellOf(x, z);
            _tris.TryGetValue(cell, out var used);
            if (used + f.Triangles > CellTriangles) return false;
            var mid = _walk.At(x, z); if (mid < 0) return false;
            var room = _roomAt[mid]; var floor = Floor(mid); var blocks = f.Walked.Length > 0;
            // its own ground: bare, of one level, in one room
            if (!Turned(x, z, yaw, f.X0, f.Z0 , f.X1, f.Z1 - (atWall ? 0.12f : 0), k =>
                !_nothing[k] && _walk.What(k) <= (f.Flat ? PlaceReach.Low : PlaceReach.Floor) && _walk.What(k) != PlaceReach.Drop && (f.Flat || !_noThing[k]) && (over || _used[k] == 0) && _roomAt[k] == room && Math.Abs(Floor(k) - floor) < 0.06f)) return false;
            if (blocks)
            {
                foreach (var s in f.Walked)
                    if (!Turned(x + Px(yaw, s.X, s.Z), z + Pz(yaw, s.X, s.Z), yaw + s.Yaw, -s.Sx / 2, -s.Sz / 2, s.Sx / 2, s.Sz / 2, k => !_noSolid[k])) return false;
                // the floor before it, or round it: never a gap a person cannot pass
                float g = Around;
                var free = atWall ? Turned(x, z, yaw, f.X0 + 0.1f, f.Z0 - g, f.X1 - 0.1f, f.Z0, k => _walk.What(k) < PlaceReach.Thing && _used[k] < 2)
                    : Turned(x, z, yaw, f.X0 - around, f.Z0 - around, f.X1 + around, f.Z1 + around, k => _walk.What(k) < PlaceReach.Thing && (_used[k] < 2 || _own.Contains(k)));
                if (!free) return false;
            }
            Things.Add(new DressKit.Thing { Kind = kind, Seed = look, X = x, Y = floor, Z = z, Yaw = yaw, Scale = 1, Colours = colours });
            _tris[cell] = used + f.Triangles; Triangles += f.Triangles;
            if (!f.Flat || !over) Turned(x, z, yaw, f.X0, f.Z0, f.X1, f.Z1, k => { if (_used[k] == 0) _used[k] = 1; return true; });
            Walked(Things[Things.Count - 1], f);
            if (f.Lamps > 0) _lamps.Add((x, z));
            return true;
        }
        /// <summary>What the scene being put down already stands on (its things may touch).</summary>
        private readonly HashSet<int> _own = new();

        private static float Px(float yaw, float x, float z) => (float)(x * Math.Cos(yaw * Math.PI / 180) + z * Math.Sin(yaw * Math.PI / 180));
        private static float Pz(float yaw, float x, float z) => (float)(-x * Math.Sin(yaw * Math.PI / 180) + z * Math.Cos(yaw * Math.PI / 180));

        private float R(float a, float b) => (float)_r.Range(a, b);
        private string One(string word) { var of = word.Split('|'); return of[_r.Int(0, of.Length - 1)]; }

        /// <summary>A deck of scenes dealt out before any comes twice.</summary>
        private string Deal(Theme t, bool wall)
        {
            var key = (t.Id, wall);
            if (!_decks.TryGetValue(key, out var deck) || deck.Count == 0)
            {
                deck = (wall ? t.Wall : t.Island).ToList();
                for (var k = deck.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (deck[k], deck[o]) = (deck[o], deck[k]); }
                _decks[key] = deck;
            }
            var s = deck[deck.Count - 1]; deck.RemoveAt(deck.Count - 1);
            return s;
        }
        private readonly Dictionary<(string, bool), List<string>> _decks = new();

        // --- along the walls ---------------------------------------------------------------------------------------------

        private void Walls()
        {
            // the faces: runs of bare floor with a wall right behind them, on each of the four sides
            var runs = new List<(int I, int J, int Di, int Dj, int Len, int Nx, int Nz)>();
            foreach (var (nx, nz) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
            {
                bool Face(int i, int j)
                {
                    int bi = i - nx, bj = j - nz;
                    if (i < 0 || j < 0 || i >= _n || j >= _m || bi < 0 || bj < 0 || bi >= _n || bj >= _m) return false;
                    int k = j * _n + i, b = bj * _n + bi;
                    return _walk.What(b) == PlaceReach.Wall && _walk.What(k) < PlaceReach.Thing && !_nothing[k];
                }
                var alongX = nz != 0;
                for (var a = 0; a < (alongX ? _m : _n); a++)
                    for (var b = 0; b < (alongX ? _n : _m);)
                    {
                        int i = alongX ? b : a, j = alongX ? a : b;
                        if (!Face(i, j)) { b++; continue; }
                        var len = 1;
                        while (b + len < (alongX ? _n : _m) && Face(alongX ? b + len : a, alongX ? a : b + len)) len++;
                        if (len * G >= 0.9f) runs.Add((i, j, alongX ? 1 : 0, alongX ? 0 : 1, len, nx, nz));
                        b += len;
                    }
            }
            // (a shuffled order, so the limit of a cell is no side's alone)
            for (var k = runs.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (runs[k], runs[o]) = (runs[o], runs[k]); }
            foreach (var run in runs)
            {
                var length = run.Len * G; var yaw = (float)(Math.Atan2(-run.Nx, -run.Nz) * 180 / Math.PI);
                // the run's own x at this turn: which way along it a thing's +x points
                float ax = Px(yaw, 1, 0), az = Pz(yaw, 1, 0); var forward = ax * run.Di + az * run.Dj > 0;
                var (sx, sz) = _walk.Middle(run.J * _n + run.I);
                // the wall's face, and the end the count starts from
                sx -= run.Nx * G / 2; sz -= run.Nz * G / 2;
                if (forward) { sx -= run.Di * G / 2; sz -= run.Dj * G / 2; } else { sx += run.Di * (length - G / 2); sz += run.Dj * (length - G / 2); }
                var t = R(0.05f, 0.9f);
                while (t < length - 0.4f)
                {
                    var at = _walk.At(sx + ax * t + run.Nx * 0.3f, sz + az * t + run.Nz * 0.3f); if (at < 0) break;
                    var theme = At(at);
                    if (!_r.Chance(theme.Fill)) { t += R(1.0f, 2.8f); continue; }
                    _own.Clear(); var put = 0;
                    foreach (var word in Deal(theme, true).Split(' '))
                    {
                        var kind = One(word); var look = _r.Int(0, Looks - 1); var f = FitOf(kind, look); var w = f.X1 - f.X0;
                        for (var tries = 0; tries < 3; tries++)
                        {
                            if (t + w > length + 0.05f) break;
                            var back = f.Z1 + 0.03f + (f.Height < 1f ? R(0, 0.12f) : 0);
                            float x = sx + ax * (t - f.X0) + run.Nx * back, z = sz + az * (t - f.X0) + run.Nz * back;
                            if (Put(kind, look, x, z, yaw + (f.Height < 1f && w < 1.2f ? R(-7, 7) : R(-1.5f, 1.5f)), theme.Colours, 0, atWall: true)) { t += w + R(0.04f, 0.22f); put++; break; }
                            t += 0.4f;
                        }
                    }
                    if (put > 0) Foot(sx + ax * (t - 0.8f) + run.Nx * R(0.6f, 1f), sz + az * (t - 0.8f) + run.Nz * R(0.6f, 1f), theme);
                    t += R(0.3f, 1f) + (1 - theme.Fill) * R(0, 2.2f);
                }
            }
        }

        /// <summary>What gathers at the foot of a scene.</summary>
        private void Foot(float x, float z, Theme theme)
        {
            if (theme.Smalls < 3) return;
            if (_r.Chance(0.5)) Put(theme.Marks[_r.Int(0, theme.Marks.Length - 1)], _r.Int(0, Looks - 1), x, z, R(0, 360), theme.Colours, 0, over: true);
            if (_r.Chance(0.35)) Put(One(theme.Green > 8 ? "weeds|litter" : "litter|bottles"), _r.Int(0, Looks - 1), x + R(-0.6f, 0.6f), z + R(-0.4f, 0.4f), R(0, 360), theme.Colours, 0);
        }

        // --- in the open -------------------------------------------------------------------------------------------------

        /// <summary>Things standing together off the ways: first the large ones where there is most room, then, nearer together,
        /// what fits between (<paramref name="apart"/> times a theme's distance, <paramref name="around"/> m of floor round each).</summary>
        private void Islands(float apart, float around)
        {
            var clear = Away(k => _walk.What(k) >= PlaceReach.Low || _nothing[k] || _noThing[k] || _used[k] == 2);
            var spots = new List<int>();
            for (var j = 2; j < _m; j += 2) for (var i = 2; i < _n; i += 2) { var k = j * _n + i; if (clear[k] >= around && _walk.ZoneAt(k) != 0) spots.Add(k); }
            for (var k = spots.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (spots[k], spots[o]) = (spots[o], spots[k]); }
            foreach (var spot in spots)
            {
                var (x, z) = _walk.Middle(spot); var theme = At(spot); var least = theme.Apart * apart;
                if (theme.Island.Length == 0 || _middles.Any(m => (m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z) < least * least)) continue;
                // it faces the nearest way (a stall's front, a bench), or lies as it fell
                var ruined = Ruined.Contains(theme.Id); var yaw = ruined ? R(0, 360) : Facing(spot) + R(-14, 14);
                _own.Clear();
                var words = Deal(theme, false).Split(' ').ToList(); float reach = 0; var put = 0; var turn = R(0, 360);
                // (and what gathers round such things)
                if (theme.Smalls > 3) for (var n = _r.Int(1, 3); n > 0; n--) words.Add(theme.Small[_r.Int(0, theme.Small.Length - 1)]);
                for (var n = 0; n < words.Count; n++)
                {
                    var kind = One(words[n]); var look = _r.Int(0, Looks - 1); var f = FitOf(kind, look);
                    var own = Math.Max(f.X1 - f.X0, f.Z1 - f.Z0) / 2;
                    if (put == 0)
                    {
                        if (!Put(kind, look, x, z, yaw, theme.Colours, around)) { if (n < 2) continue; break; }
                        put++; reach = own; continue;
                    }
                    // the others round it, their fronts to it or along it, as near as they fit
                    for (var tries = 0; tries < 10; tries++)
                    {
                        var a = turn + tries * 37f + n * 120f; var d = reach + own * R(0.55f, 1f) + 0.1f + tries * 0.06f;
                        if (Put(kind, look, x + Px(a, 0, d), z + Pz(a, 0, d), ruined ? R(0, 360) : kind is "bench" or "stool" or "bedroll" ? a : yaw + (_r.Chance(0.5) ? 0 : 90) + R(-12, 12), theme.Colours, around)) { put++; break; }
                    }
                }
                if (put == 0) continue;
                _middles.Add((x, z));
                for (var n = _r.Int(1, 3); n > 0; n--) Foot(x + R(-1.6f, 1.6f), z + R(-1.6f, 1.6f), theme);
            }
        }
        private readonly List<(float X, float Z)> _middles = new();

        /// <summary>Where one surface of the ground meets another: neither ends in a ruled line. What the wind moves lies over it, and
        /// weeds stand in the joint.</summary>
        private void Edges()
        {
            var theme = Themes[_theme]; if (theme.Smalls < 3) return;
            void Edge(int t, int o, float x, float z, bool alongX)
            {
                if (_plan.RoomAt[t] >= 0 || _plan.RoomAt[o] >= 0 || _plan.Ground[t] == null || _plan.Ground[o] == null || _plan.Ground[t] == _plan.Ground[o]) return;
                if (_r.Chance(0.72)) Put("m_drift", _r.Int(0, Looks - 1), x + R(-0.5f, 0.5f), z + R(-0.5f, 0.5f), (alongX ? 0 : 90) + R(-16, 16), theme.Colours, 0, over: true);
                if (theme.Green > 2 && _r.Chance(0.34)) Put(_r.Chance(0.6) ? "weeds" : "weeds_line", _r.Int(0, Looks - 1), x + R(-0.4f, 0.4f), z + R(-0.4f, 0.4f), (alongX ? 0 : 90) + R(-20, 20), theme.Colours, 0);
                if (_r.Chance(0.2)) Put("m_gravel", _r.Int(0, Looks - 1), x + R(-0.6f, 0.6f), z + R(-0.6f, 0.6f), R(0, 360), theme.Colours, 0, over: true);
            }
            for (var j = 0; j < _plan.Rows; j++)
                for (var i = 0; i < _plan.Columns; i++)
                {
                    var t = j * _plan.Columns + i; var (x, z) = _plan.Centre(i, j);
                    if (i + 1 < _plan.Columns) { var (x1, z1) = _plan.Centre(i + 1, j); Edge(t, t + 1, (x + x1) / 2, (z + z1) / 2, false); }
                    if (j + 1 < _plan.Rows) { var (x1, z1) = _plan.Centre(i, j + 1); Edge(t, t + _plan.Columns, (x + x1) / 2, (z + z1) / 2, true); }
                }
        }

        /// <summary>The proof that nothing is closed off: the place is walked again round what was put down, and whatever stands at
        /// the edge of a floor that can no longer be come to is taken away, until all of it can.</summary>
        private void Mend()
        {
            for (var round = 0; round < 6; round++)
            {
                var off = Away(k => _walk.What(k) >= PlaceReach.Thing || _yard[k] || _used[k] == 2);
                var seen = new bool[_n * _m]; var queue = new Queue<int>();
                bool Free(int k) => _walk.ZoneAt(k) != 0 && off[k] > PlaceReach.Radius;
                // (from a way in each stretch of floor)
                var zones = new HashSet<int>();
                for (var k = 0; k < seen.Length; k++) if (Ways[k] && Free(k) && zones.Add(_walk.ZoneAt(k))) { seen[k] = true; queue.Enqueue(k); }
                while (queue.Count > 0)
                {
                    var k = queue.Dequeue(); int i = k % _n;
                    foreach (var q in new[] { i > 0 ? k - 1 : -1, i < _n - 1 ? k + 1 : -1, k - _n, k + _n }) if (q >= 0 && q < seen.Length && !seen[q] && Free(q)) { seen[q] = true; queue.Enqueue(q); }
                }
                var shut = new bool[_n * _m]; var any = false;
                for (var k = 0; k < seen.Length; k++)
                {
                    if (seen[k] || shut[k] || !Free(k) || !zones.Contains(_walk.ZoneAt(k))) continue;
                    var pocket = new List<int> { k }; shut[k] = true;
                    for (var at = 0; at < pocket.Count; at++) { var c = pocket[at]; int i = c % _n; foreach (var q in new[] { i > 0 ? c - 1 : -1, i < _n - 1 ? c + 1 : -1, c - _n, c + _n }) if (q >= 0 && q < seen.Length && !shut[q] && !seen[q] && Free(q)) { shut[q] = true; pocket.Add(q); } }
                    if (pocket.Count * G * G < 1.5f) foreach (var c in pocket) shut[c] = false; else any = true;
                }
                if (!any) return;
                var by = Away(k => shut[k]);
                for (var t = Things.Count - 1; t >= 0; t--)
                {
                    var thing = Things[t]; var f = FitOf(thing.Kind, thing.Seed); if (f.Walked.Length == 0) continue;
                    var near = false;
                    foreach (var s in f.Walked) Turned(thing.X + Px(thing.Yaw, s.X, s.Z), thing.Z + Pz(thing.Yaw, s.X, s.Z), thing.Yaw + s.Yaw, -s.Sx / 2, -s.Sz / 2, s.Sx / 2, s.Sz / 2, k => { near |= by[k] < 0.6f; return !near; });
                    if (!near) continue;
                    Things.RemoveAt(t); Triangles -= f.Triangles; _tris[CellOf(thing.X, thing.Z)] -= f.Triangles;
                }
                // what is left, anew
                Solids.Clear(); Array.Clear(_used, 0, _used.Length);
                foreach (var thing in Things)
                {
                    var f = FitOf(thing.Kind, thing.Seed); var id = thing;
                    if (!f.Flat) Turned(id.X, id.Z, id.Yaw, f.X0, f.Z0, f.X1, f.Z1, k => { if (_used[k] == 0) _used[k] = 1; return true; });
                    Walked(id, f);
                }
            }
        }

        /// <summary>Marks what of a thing is walked round.</summary>
        private void Walked(in DressKit.Thing t, Fit f)
        {
            foreach (var s in f.Walked)
            {
                var w = s; w.X = t.X + Px(t.Yaw, s.X, s.Z); w.Z = t.Z + Pz(t.Yaw, s.X, s.Z); w.Y = t.Y + s.Y; w.Yaw = t.Yaw + s.Yaw; Solids.Add(w);
                Turned(w.X, w.Z, w.Yaw, -s.Sx / 2, -s.Sz / 2, s.Sx / 2, s.Sz / 2, k => { _used[k] = 2; _own.Add(k); return true; });
            }
        }

        /// <summary>The turn that has a thing's front to the nearest way.</summary>
        private float Facing(int k)
        {
            // down the slope of the distance to a way
            float dx = _toWay[Math.Min(_toWay.Length - 1, k + 1)] - _toWay[Math.Max(0, k - 1)], dz = _toWay[Math.Min(_toWay.Length - 1, k + _n)] - _toWay[Math.Max(0, k - _n)];
            var yaw = Math.Atan2(dx, dz) * 180 / Math.PI;   // (+z away from it)
            return (float)(Math.Round(yaw / 45) * 45);
        }

        // --- small things, weeds, marks ------------------------------------------------------------------------------------

        private void Loose()
        {
            var wall = Away(k => _walk.What(k) == PlaceReach.Wall); var things = Away(k => _used[k] == 2);
            var free = new List<int>();
            for (var k = 0; k < _used.Length; k++) if (!_nothing[k] && _walk.What(k) <= PlaceReach.Low && _roomAt[k] >= -1 && _plan.TileAt(_walk.Middle(k).X, _walk.Middle(k).Z) >= 0) free.Add(k);
            if (free.Count == 0) return;
            float Patch(float x, float z, float s, int salt) => Smooth(x / s, z / s, _seed + salt);
            // so many tries for each square metre, taken where the place's own litter would be: never evenly
            var area = free.Count * G * G;
            for (var n = (int)(area * 0.55f); n > 0; n--)
            {
                var k = free[_r.Int(0, free.Count - 1)]; var (x, z) = _walk.Middle(k); x += R(-0.12f, 0.12f); z += R(-0.12f, 0.12f); var theme = At(k);
                var by = Math.Max(1f - Math.Min(1f, wall[k] / 2.2f), 0.9f - Math.Min(0.9f, things[k] / 1.8f)) + 0.12f; var patch = Patch(x, z, 5.5f, 11); patch = patch * patch * 2.6f;
                // (0.55 tries a square metre: a hundred square metres get what the theme says)
                if (_r.Chance(theme.Smalls / 55f * by * patch * 4f)) Put(theme.Small[_r.Int(0, theme.Small.Length - 1)], _r.Int(0, Looks - 1), x, z, R(0, 360), theme.Colours, Around);
            }
            for (var n = (int)(area * 0.8f); n > 0; n--)
            {
                var k = free[_r.Int(0, free.Count - 1)]; var theme = At(k); if (theme.Green <= 0) continue;
                var (x, z) = _walk.Middle(k); x += R(-0.12f, 0.12f); z += R(-0.12f, 0.12f);
                var by = 1.5f * Math.Max(0, 1f - wall[k] / 1.1f) + 0.5f * Math.Max(0, 1f - things[k] / 1.2f) + 0.22f; var patch = Patch(x, z, 4f, 23); patch = patch * patch * 2.6f;
                var worn = Math.Min(1f, _toWay[k] / 1.4f);
                if (_r.Chance(theme.Green / 80f * by * patch * worn * 3.4f)) Put(theme.Green > 14 && _r.Chance(0.16) ? "shrub" : "weeds", _r.Int(0, Looks - 1), x, z, R(0, 360), theme.Colours, 0);
            }
            var signs = new List<(string Kind, float X, float Z)>();
            for (var n = (int)(area * 0.3f); n > 0; n--)
            {
                var k = free[_r.Int(0, free.Count - 1)]; var theme = At(k); if (theme.Marks.Length == 0) continue;
                var patch = Patch(_walk.Middle(k).X, _walk.Middle(k).Z, 7f, 37);
                if (!_r.Chance(theme.Marked / 30f * patch * 3f)) continue;
                var kind = theme.Marks[_r.Int(0, theme.Marks.Length - 1)]; var (x, z) = _walk.Middle(k);
                // (painted signs are for somebody: an arrow is on a way and along it, a number by a wall, and none beside another;
                // painted lines lie square to the walls, ruts along the way)
                var painted = kind is "m_stripes" or "m_number" or "m_arrow";
                if (painted && signs.Any(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) < (s.Kind == kind ? 324f : 49f))) continue;
                if (kind is "m_arrow" && _toWay[k] > 0.5f || kind is "m_number" && wall[k] > 2.6f) continue;
                var yaw = kind is "m_stripes" or "m_number" ? _r.Int(0, 3) * 90 : kind is "m_arrow" or "m_track" or "m_tread" ? Facing(k) + 90 : R(0, 360);
                if (kind is "m_track" or "m_tread" && _toWay[k] > 2.2f) continue;
                if (kind is "m_drift" && wall[k] > 2.5f && _r.Chance(0.6)) continue;
                if (Put(kind, _r.Int(0, Looks - 1), x, z, yaw, theme.Colours, 0, over: true) && painted) signs.Add((kind, x, z));
            }
        }

        private static float Smooth(float x, float z, int seed)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(z); float u = x - i, v = z - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            float H(int a, int b) => (float)Hash.Hash2(a, b, seed);
            return (H(i, j) * (1 - u) + H(i + 1, j) * u) * (1 - v) + (H(i, j + 1) * (1 - u) + H(i + 1, j + 1) * u) * v;
        }

        // --- light -------------------------------------------------------------------------------------------------------

        private void Windows()
        {
            // the windows of people who are in: a curtain with the light behind it (the city's are its kit's)
            if (_city == null && Themes[_theme].Lamp != null)
                foreach (var w in _plan.Walls)
                    foreach (var o in w.Openings)
                    {
                        if (o.Kind != PlacePlan.OpeningKind.Window || !w.Exterior || w.Room < 0 || PlacePlan.WindowOf(w.Kind).Width <= 0 || !_r.Chance(0.7)) continue;
                        float x = w.Ax + (w.Bx - w.Ax) * o.At / w.Length, z = w.Az + (w.Bz - w.Az) * o.At / w.Length;
                        var kind = "window_" + w.Kind; var look = _r.Int(0, Looks - 1); var t = FitOf(kind, look).Triangles;
                        Things.Add(new DressKit.Thing { Kind = kind, Seed = look, X = x, Y = _plan.Rooms[w.Room].Floor == "wood" ? 0.3f : 0.15f, Z = z, Yaw = (float)(Math.Atan2(-w.OutX, -w.OutZ) * 180 / Math.PI), Scale = 1, Colours = Themes[_theme].Colours });
                        Triangles += t; _tris.TryGetValue(CellOf(x, z), out var used); _tris[CellOf(x, z)] = used + t;
                    }
        }

        /// <summary>The city's signs, screens and tubes light the street before them (they only shone themselves): the largest
        /// first, none beside another or under a lamp.</summary>
        private void Neon()
        {
            if (_city == null) return;
            foreach (var p in _city.Pieces.Where(p => p.Key == "light" && p.Cell >= 0 && p.A > 0.2f && (p.Pattern is CityKit.Pattern.Sign or CityKit.Pattern.Screen or CityKit.Pattern.Tube) && p.Y - p.SY / 2 < 7f)
                         .OrderByDescending(p => p.SX * p.SY + p.SZ * p.SY).ThenBy(p => p.X).ThenBy(p => p.Z))
            {
                float nx = (float)Math.Sin(p.Yaw * Math.PI / 180), nz = (float)Math.Cos(p.Yaw * Math.PI / 180);
                foreach (var side in new[] { 1.1f, -1.1f })
                {
                    float x = p.X + nx * side, z = p.Z + nz * side; var k = _walk.At(x, z);
                    if (k < 0 || _walk.What(k) >= PlaceReach.Wall) continue;
                    if (!_lamps.Any(l => (l.X - x) * (l.X - x) + (l.Z - z) * (l.Z - z) < 30f))
                    {
                        Things.Add(new DressKit.Thing { Kind = "glow", Seed = DressKit.GlowOf(p.Tint, Math.Max(p.SX, p.SZ) * p.SY), X = x, Y = Floor(k), Z = z, Scale = 1, Colours = Themes[_theme].Colours });
                        _lamps.Add((x, z));
                    }
                    break;
                }
            }
        }

        private void Lamps()
        {
            foreach (var l in _plan.Lamps) _lamps.Add((l.X, l.Z));
            Neon();
            // along the ways, from what is trodden most: beside them, where the next lamp is too far off
            var beside = new List<int>();
            for (var k = 0; k < _toWay.Length; k++) if (_toWay[k] > WayHalf && _toWay[k] < WayHalf + 0.75f && _walk.What(k) <= PlaceReach.Floor && !_nothing[k] && _used[k] == 0) beside.Add(k);
            for (var k = beside.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (beside[k], beside[o]) = (beside[o], beside[k]); }
            _own.Clear();
            foreach (var k in beside)
            {
                var theme = Themes[_theme]; if (theme.Lamp == null) return;
                var (x, z) = _walk.Middle(k); var room = _roomAt[k] >= 0; var every = room ? theme.LampEvery * 0.7f : theme.LampEvery;
                if (_lamps.Any(l => (l.X - x) * (l.X - x) + (l.Z - z) * (l.Z - z) < every * every)) continue;
                Put(room ? "lantern" : theme.Lamp, _r.Int(0, Looks - 1), x, z, Facing(k), theme.Colours, Around);
            }
        }
    }
}
