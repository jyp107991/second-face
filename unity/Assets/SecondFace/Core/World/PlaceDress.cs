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
    public sealed partial class PlaceDress
    {
        /// <summary>The cells dressing is merged by (m): a draw or two each.</summary>
        public const float Cell = 24f;
        /// <summary>The most triangles in a cell; the things put first are the ones that stay.</summary>
        public const int CellTriangles = 30000;
        /// <summary>Half the width a way keeps of what is walked round, and of anything at all but what lies flat.</summary>
        public const float WayHalf = 0.8f, CoreHalf = 0.35f;
        /// <summary>The most of a place's floor that what is walked round takes, with a person's half width about it.</summary>
        public const float FloorTaken = 0.12f;
        /// <summary>The floor left round what stands free, and before what stands at a wall.</summary>
        public const float Around = 1.2f;
        /// <summary>The same round a scene's things: the ways are kept bare besides.</summary>
        public const float Close = 0.9f;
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
            /// <summary>What people do in the open there, each a scene: the one large thing it is about; the things that go with it,
            /// close round it; the many small ones; what they leave on the ground ("cook; table bench; bucket jars; m_soot").</summary>
            public string[] Scenes = Array.Empty<string>();
            /// <summary>The one large thing the place gathers round, in the open and in a hall (<see cref="Hearts"/>), and how far apart
            /// two of them stand (m).</summary>
            public string[] Heart = Array.Empty<string>(), Hall = Array.Empty<string>(); public float HeartEvery = 26f;
            /// <summary>The jobs done in its open ground (<see cref="Layouts"/>), what is seen first in its middle first, and what stands along its quays.</summary>
            public string[] Pitches = Array.Empty<string>(), Quay = Array.Empty<string>();
            /// <summary>The group nearest where people come in (null: none in particular).</summary>
            public string Gate;
            /// <summary>What parts a big room into corners of its own; what is strung from wall to wall over people's heads, how
            /// far apart (m, 0 none); the share of scenes at outer walls under an awning.</summary>
            public string Bays = "partition|curtain", Over = "span_cable"; public float OverEvery = 0f, Awnings = 0f;
            /// <summary>How far apart what parts a room stands (times three to five metres).</summary>
            public float BayEvery = 1f;
        }

        private static string[] L(params string[] s) => s;

        private static readonly Dictionary<string, Theme> Themes = new Theme[]
        {
            new() { Id = "town", Gate = "water", Pitches = L("sell", "cook", "eat", "repair", "store", "wash", "garden"), Heart = L("water_tower", "basin", "bus"), Hall = L("long_table"), Scenes = L("stall; crate sacks crate_open stool pallet_load; crate_open jars bucket bottles litter; m_track m_drift", "cook; table bench crate sacks bench; bucket jars bottles stool; m_soot m_stain", "workbench; tyres drum crate planks tools; bucket litter jerrycans; m_oil m_stain", "pallet_load; crate sacks drums pallet_load tarp; crate_open bucket hose; m_drift m_track", "bed_garden; bed_garden planters handcart bed_garden; bucket hose jars weeds; m_tread", "washing; table drum bench washing; bucket bucket jars stool; m_puddle m_splash", "table; bench bench parasol planters crate; bottles stool jars litter; m_drift", "handcart; crate sacks crate_open drum; bucket jars litter; m_track"),
                Bays = "partition|curtain|partition", Over = "span_cloth|span_flags|span_cable|span_lamps", OverEvery = 11f, Awnings = 0.3f, Colours = 0, Fill = 0.68f, Apart = 5.6f, Smalls = 10, Marked = 5, Green = 9, Lamp = "pole_lamp",
                Wall = L("crate sacks jars", "shelf crate_open bucket", "bench planters", "planks_lean planks bucket", "sheets_lean tyres|drum bucket", "drums jerrycans", "lean_to", "washing_wall jars|bucket", "cartons bottle_crate", "tarp crate_open", "handcart sacks", "genset cable jerrycans", "logs chopping", "planters bench jars", "pipe_wall bucket", "crate drum bottle_crate", "aircon cartons", "door_lean planks", "table stool stool crate_open"),
                Island = L("stall crate sacks", "table bench bench", "handcart pallet_load", "washing", "brazier bench stool crate", "pallet_load pallet tyres", "bed_garden bed_garden", "spool stool stool", "parasol", "bulbs mat table", "tarp drum crate", "bed_garden planters bucket", "tools crate handcart"),
                Small = L("litter", "bucket", "bottles", "tyre", "jars", "bricks", "gravel", "hose"), Marks = L("m_drift", "m_track", "m_stain", "m_drift", "m_oil", "m_track") },
            new() { Id = "camp", Gate = "guard", Pitches = L("cook", "tents", "salvage", "guard", "sleep", "store"), Heart = L("bus", "hoist", "car_wreck"), Hall = L("long_table", "hoist"), Scenes = L("brazier; bedroll bedroll bench crate tarp; bottles bucket bottles litter; m_soot m_drift", "cook; table bench drums bedroll crate; bucket bottles jars litter; m_soot m_stain", "workbench; scrap tyres drums car_door; tools tyre bucket bottles; m_oil m_oil", "tarp; drums crate jerrycans pallet_load tyres; bottles litter tyre; m_track m_oil", "scrap; car_door tyres drums; tyre litter gravel bottles; m_oil m_drift", "table; bench bottle_crate bench crate; bottles bottles stool litter; m_stain"),
                Bays = "partition|curtain", Over = "span_cable|span_cloth", OverEvery = 14f, Awnings = 0.12f, Colours = 1, Fill = 0.66f, Apart = 5.2f, Smalls = 12, Marked = 6, Green = 6, Lamp = "brazier", LampEvery = 13,
                Wall = L("sheets_lean scrap", "tyres drum bottles", "drums jerrycans jerrycans", "sandbags stakes", "bags cartons", "lean_to", "crate sacks bottle_crate", "scrap car_door", "tarp tyres", "planks_lean", "mattress bedroll", "genset cable drum"),
                Island = L("brazier bedroll bedroll crate", "tarp drums", "scrap car_door tyres", "stakes stakes", "table bench bottle_crate", "pallet_load jerrycans", "sandbags sandbags crate", "spool stool bottles", "genset drums tools", "rubble"),
                Small = L("litter", "bottles", "tyre", "car_door", "bags", "gravel", "bottles"), Marks = L("m_soot", "m_oil", "m_track", "m_drift", "m_stain", "m_track") },
            new() { Id = "farm", Pitches = L("cook", "garden", "store", "wash", "wood"), Heart = L("water_tower", "basin"), Hall = L("long_table"), Scenes = L("bed_garden; bed_garden bed_garden planters bed_garden; bucket hose weeds; m_tread m_moss", "handcart; sacks crate_open crate tools; bucket jars crate_open; m_track", "cook; table bench sacks bench; bucket jars; m_soot", "chopping; logs planks crate; bucket; m_leaves", "washing; table drum bench; bucket bucket jars; m_puddle", "workbench; drum crate planks tools; bucket hose; m_oil", "pallet_load; crate sacks crate_open crate_open; bucket jars weeds; m_track"),
                Bays = "partition|curtain", Over = "span_cloth|span_cable", OverEvery = 14f, Awnings = 0.25f, Colours = 0, Fill = 0.6f, Apart = 5.6f, Smalls = 7, Marked = 6, Green = 16, Lamp = "pole_lamp", LampEvery = 13,
                Wall = L("planters bed_garden", "sacks crate_open bucket", "tools sacks", "logs chopping", "handcart jars", "crate crate_open", "hose bucket planters", "lean_to", "planks_lean stakes|planks", "washing_wall", "drums hose", "bench planters"),
                Island = L("bed_garden bed_garden bed_garden", "handcart sacks crate_open", "washing", "bed_garden hose bucket", "pallet_load crate_open", "chopping logs", "table bench jars", "bed_garden bed_garden planters", "tarp sacks", "tools bucket crate"),
                Small = L("bucket", "crate_open", "weeds", "jars", "hose", "litter"), Marks = L("m_drift", "m_track", "m_moss", "m_leaves", "m_tread") },
            new() { Id = "mine", Pitches = L("cook", "ore", "repair", "store"), Heart = L("hoist", "water_tower"), Hall = L("hoist", "long_table"), Scenes = L("workbench; drum crate pit_props tools; bucket gravel; m_oil", "ore; mine_tub ore pit_props; gravel gravel bucket; m_track", "cook; table bench crate; bucket bottles; m_soot", "pallet_load; drums crate spool; cable bucket; m_oil", "brazier; bench stool crate; bottles litter; m_soot"),
                Bays = "partition|curtain", Over = "span_cable|span_pipe", OverEvery = 9f, Awnings = 0f, Colours = 1, Fill = 0.62f, Apart = 5.6f, Smalls = 10, Marked = 6, Green = 2, Lamp = "pole_lamp", LampEvery = 11,
                Wall = L("pit_props", "drums jerrycans", "crate tools", "mine_tub ore", "planks_lean planks", "genset cable", "locker bucket", "sacks bucket", "rails", "pipe_wall bucket", "bench crate", "ore"),
                Island = L("ore ore", "mine_tub mine_tub", "pit_props pit_props", "pallet_load drums", "spool cable", "tools crate brazier", "sleepers rails", "table bench"),
                Small = L("gravel", "bucket", "gravel", "litter", "bottles", "tools"), Marks = L("m_track", "m_oil", "m_drift", "m_puddle", "m_stain") },
            new() { Id = "rail", Pitches = L("cook", "rail", "sell", "eat", "repair", "store"), Heart = L("water_tower", "hoist", "bus"), Hall = L("hoist", "long_table"), Scenes = L("pallet_load; crate cartons sacks pallet_load; litter bucket; m_track", "workbench; wheelset drums tools rails; bucket gravel; m_oil m_oil", "cook; table bench crate bench; bottles bucket jars litter; m_soot", "stall; crate cartons stool sacks; crate_open bottles litter; m_drift", "sleepers; sleepers rails wheelset; gravel bucket; m_oil", "table; bench bench bottle_crate parasol; bottles litter stool; m_stain"),
                Bays = "partition|curtain", Over = "span_cable|span_flags|span_lamps", OverEvery = 13f, Awnings = 0.25f, Colours = 1, Fill = 0.62f, Apart = 5.6f, Smalls = 9, Marked = 6, Green = 11, Lamp = "pole_lamp",
                Wall = L("crate cartons sacks", "bench a_sign|jars", "sleepers rails", "drums jerrycans", "pallet_load", "tools genset", "lean_to", "handcart sacks", "planks_lean", "locker bucket", "tarp crate", "cartons bottle_crate"),
                Island = L("wheelset wheelset", "sleepers sleepers", "pallet_load crate sacks", "rails sleepers", "bench bench", "handcart cartons crate", "tarp drums", "brazier stool stool crate", "stall crate", "spool drums"),
                Small = L("litter", "gravel", "bucket", "bottles", "tyre"), Marks = L("m_oil", "m_drift", "m_track", "m_oil", "m_stain") },
            new() { Id = "shore", Pitches = L("fish", "cook", "sell", "boatyard", "wash", "store"), Quay = L("pole_lamp", "pole_lamp bench", "bollard", "crab_pots", "nets", "bench bucket", "bollard crate", "fish_rack", "drum sacks", "crate_open crate_open", "planters"), Heart = L("water_tower", "bus", "basin"), Hall = L("long_table", "hoist"), Scenes = L("boat; tools nets crab_pots sacks; bucket hose; m_puddle", "fish_rack; fish_rack table crab_pots drum; bucket bucket crate_open; m_splash m_puddle", "cook; table bench crab_pots bench; bucket bottles crate_open; m_soot", "stall; crate_open crate nets stool; bucket crate_open litter; m_splash", "workbench; nets planks spool drum; hose bucket; m_oil", "washing; drum table bench; bucket bucket jars; m_puddle"),
                Bays = "partition|curtain", Over = "span_cloth|span_cable|span_lamps|span_flags", OverEvery = 9f, Awnings = 0.25f, Colours = 2, Fill = 0.68f, Apart = 5.2f, Smalls = 10, Marked = 6, Green = 6, Lamp = "pole_lamp",
                Wall = L("nets crab_pots", "crab_pots drum bucket", "nets jars", "planks_lean planks", "drums hose", "washing_wall bucket", "crate sacks", "crate_open crate_open bucket", "bench nets", "lean_to", "tarp crab_pots", "cartons jerrycans"),
                Island = L("boat tools", "fish_rack bucket", "nets crab_pots", "washing", "fish_rack crate_open", "pallet_load nets", "brazier stool bench", "stall crate_open", "boat nets", "spool hose"),
                Small = L("bucket", "hose", "litter", "crate_open", "bottles", "nets"), Marks = L("m_puddle", "m_stain", "m_splash", "m_puddle", "m_moss", "m_tread") },
            new() { Id = "timber", Pitches = L("cook", "wood", "sell", "repair", "wash", "garden"), Quay = L("pole_lamp", "bollard", "logs", "bench bucket", "crate sacks"), Heart = L("water_tower", "hoist"), Hall = L("long_table", "hoist"), Scenes = L("logs; logs chopping planks; gravel; m_track m_leaves", "workbench; planks planks crate drum tools; bucket; m_leaves", "cook; table bench logs bench; bucket jars; m_soot", "stall; crate sacks stool planks; crate_open jars bucket; m_track", "handcart; logs planks crate; bucket; m_track", "table; bench bench crate planters; bottles jars stool; m_drift", "washing; table drum bench; bucket bucket jars; m_puddle"),
                Bays = "partition|curtain", Over = "span_cloth|span_cable|span_lamps", OverEvery = 12f, Awnings = 0.25f, Colours = 3, Fill = 0.66f, Apart = 5.6f, Smalls = 9, Marked = 7, Green = 16, Lamp = "pole_lamp",
                Wall = L("logs chopping", "planks planks", "tools crate", "planks_lean", "sacks bucket crate", "lean_to", "drums hose", "handcart planks", "bench jars", "washing_wall", "tarp planks", "vines logs"),
                Island = L("logs logs", "planks planks", "chopping logs", "handcart logs", "table bench bench", "pallet_load tools", "brazier stool stool logs", "tarp logs", "spool drums", "bed_garden bed_garden"),
                Small = L("bucket", "litter", "gravel", "weeds"), Marks = L("m_track", "m_puddle", "m_leaves", "m_moss", "m_track", "m_drift") },
            new() { Id = "works", Pitches = L("plant", "repair", "store", "eat"), Quay = L("tube_lamp", "bollard", "drums", "spool", "crate cone"), Heart = L("hoist", "bus"), Hall = L("hoist", "long_table"), Scenes = L("workbench; genset drums crate locker; bucket hose bottles cone; m_oil m_stripes", "pallet_load; pallet_load crate drums handcart; cone litter bucket; m_stripes", "spool; spool pipes drum crate; hose bucket cable; m_oil", "genset; drums tools jerrycans crate; hose bucket; m_oil m_stain", "table; bench stool crate cartons; bottles litter; m_stain"),
                Bays = "rack_row|partition|partition", Over = "span_pipe|span_cable|span_cable", OverEvery = 9f, Awnings = 0f, Colours = 4, Fill = 0.62f, Apart = 6.0f, Smalls = 8, Marked = 7, Green = 5, Lamp = "tube_lamp",
                Wall = L("pipe_wall cable", "genset drums cable", "locker tools", "pallet_load crate", "shelf crate bucket", "pipes spool", "drums jerrycans", "cone cartons", "aircon pipe_wall", "planks_lean pipes", "desk cartons", "tarp crate"),
                Island = L("pallet_load pallet_load", "spool pipes", "drums pallet", "jersey cone cone", "tools genset", "table stool stool", "tarp crate", "barrier cone", "pallet_load handcart"),
                Small = L("cone", "litter", "bucket", "bottles", "hose", "tyre"), Marks = L("m_stripes", "m_oil", "m_number", "m_stain", "m_arrow", "m_puddle") },
            new() { Id = "shelter", Pitches = L("cook", "store", "eat", "wash", "repair"), Quay = L("crate", "drums", "bench"), Heart = L("long_table", "basin", "hoist"), Hall = L("long_table", "basin", "hoist"), Scenes = L("table; bench bench cartons crate; bottles stool litter; m_stain", "pallet_load; crate cartons pallet_load; bucket cartons; m_stripes", "planters; planters bench planters; bucket hose; m_puddle", "crate; cartons crate bench; bottles cartons; m_stain"),
                Bays = "partition|curtain|rack_row", BayEvery = 1.4f, Over = "span_pipe|span_cable|span_cable|span_cloth", OverEvery = 8f, Awnings = 0f, Colours = 4, Fill = 0.62f, Apart = 5.6f, Smalls = 6, Marked = 5, Green = 0, Lamp = "tube_lamp",
                Wall = L("bunk crate", "workbench locker", "bunk bunk stool", "pipe_wall cable", "crate cartons", "shelf jerrycans", "locker bucket", "planters planters", "bench cartons", "washing_wall bucket", "drums cable", "aircon crate", "mattress crate", "desk cartons"),
                Island = L("table bench bench", "pallet_load crate", "planters planters bench", "table stool stool", "crate cartons crate", "washing"),
                Small = L("bucket", "cartons", "litter", "bottles", "stool"), Marks = L("m_stripes", "m_number", "m_stain", "m_arrow", "m_puddle") },
            new() { Id = "clean", Pitches = L("lounge", "green"), Quay = L("trough", "bench trough"), Heart = L("basin"), Hall = L("basin"), Scenes = L("desk; monitors planters locker; cartons stool", "table; stool stool bench planters; cartons", "planters; bench planters; stool"),   // (no painted arrow or number on a ward's or an office's floor: V163)
                Bays = "curtain", BayEvery = 2f, Over = "span_cable", OverEvery = 0f, Awnings = 0f, Colours = 6, Fill = 0.42f, Apart = 6.5f, Smalls = 1.5f, Marked = 2, Green = 0, Lamp = "tube_lamp", LampEvery = 14,
                Wall = L("planters planters", "bench planters", "locker locker", "desk cartons", "shelf", "aircon", "monitors", "crate cartons"),
                Island = L("planters bench", "table stool stool", "desk monitors", "planters planters", "bed_garden bench"),
                Small = L("planters", "stool", "cartons"), Marks = L("m_stain") },
            new() { Id = "rich", Pitches = L("lounge", "parterre", "cafe", "pergola", "grove", "green"), Quay = L("trough trough", "lamp_fine trough", "bench trough", "trough lamp_fine trough"), Heart = L("fountain", "basin"), Hall = L("basin"), Scenes = L("parasol; planters bench planters; stool; m_leaves", "bed_garden; bench planters bed_garden; planters; m_leaves", "table; bench planters stool parasol; stool; m_leaves"),
                Bays = "curtain", BayEvery = 3f, Over = "span_lamps|span_lamps|span_flags", OverEvery = 12f, Awnings = 0.3f, Colours = 6, Fill = 0.8f, Apart = 5.6f, Smalls = 0.6f, Marked = 1, Green = 0, Lamp = "lamp_fine", LampEvery = 9,
                Wall = L("trough trough", "bench trough", "a_sign trough", "trough trough trough", "neon_stand trough", "trough lamp_fine trough"),
                Island = L("parasol trough", "trough bench", "trough trough bench", "parasol trough", "trough trough"),
                Small = L("planters", "stool"), Marks = L("m_leaves") },
            new() { Id = "market", Pitches = L("sell_pair", "noodles", "cloth", "wares", "bench_city", "sell", "store"), Quay = L("bollard crate", "crate_open crate_open sacks", "bench", "cartons bags", "planters"), Heart = L("bus", "mast", "basin"), Hall = L("basin", "long_table", "water_tower"), Scenes = L("stall; stall crate_open sacks stool crate; crate_open cartons litter bottles crate_open; m_splash m_stain", "noodle; table stool stool bottle_crate cartons; bottles litter stool bucket; m_splash m_puddle", "cook; table bench bottle_crate crate stool; bottles jars litter bucket; m_soot m_splash", "racks; racks mat cartons stool; cartons litter crate_open; m_stain", "workbench; monitors cartons crate stool; cartons bottles litter; m_oil", "parasol; parasol bottle_crate cartons; bottles litter stool; m_splash", "pallet_load; cartons handcart bags crate; cartons litter bags; m_stripes", "mat; crate_open jars mat stool; jars crate_open litter; m_stain"),
                Bays = "racks|curtain|partition", Over = "span_lamps|span_cable|span_cloth|span_flags|span_cable", OverEvery = 7f, Awnings = 0.4f, Colours = 5, Fill = 0.78f, Apart = 3.6f, Smalls = 14, Marked = 7, Green = 2, Lamp = "tube_lamp", LampEvery = 9,
                Wall = L("noodle", "racks cartons", "neon_stand bottle_crate", "cartons cartons bags", "stall", "shelf crate_open", "aircon cable", "bags cartons", "crate sacks jars", "a_sign crate_open crate_open", "racks mat", "bottle_crate bottle_crate stool", "lean_to", "pipe_wall bags"),
                Island = L("stall crate_open sacks", "stall stall", "noodle bottle_crate", "racks racks mat", "parasol parasol", "bulbs mat table stool", "stall racks", "handcart cartons", "pallet_load cartons", "mat crate_open jars", "table stool stool bottle_crate"),
                Small = L("litter", "litter", "cartons", "bottles", "bags", "stool", "crate_open"), Marks = L("m_splash", "m_stain", "m_puddle", "m_stripes", "m_oil", "m_splash") },
            new() { Id = "street", Pitches = L("noodles", "sell", "barrier", "eat", "bench_city", "store"), Quay = L("tube_lamp", "tube_lamp bench", "bench planters", "bollard", "bollard bottle_crate", "neon_stand crate", "crab_pots", "a_sign bench", "cartons bags", "nets"), Heart = L("bus", "basin", "mast", "car_wreck"), Hall = L("long_table"), Scenes = L("noodle; table stool stool bottle_crate; bottles litter stool; m_splash m_puddle", "stall; crate cartons stool crate_open; crate_open litter bottles; m_stain", "jersey; barrier cone jersey bags; cone litter litter; m_stripes", "parasol; bench planters bottle_crate; bottles litter; m_splash", "pallet_load; cartons handcart bags; cartons litter; m_stripes", "workbench; genset crate drums; bottles litter bucket; m_oil", "table; stool stool bench cartons; bottles litter; m_stain"),
                Bays = "racks|curtain|partition", Over = "span_cable|span_lamps|span_cable|span_cloth", OverEvery = 9f, Awnings = 0.35f, Colours = 5, Fill = 0.68f, Apart = 5.3f, Smalls = 11, Marked = 7, Green = 3, Lamp = "tube_lamp", LampEvery = 10,
                Wall = L("bags cartons", "neon_stand planters", "bench a_sign", "aircon cable bottle_crate", "racks a_sign", "noodle", "cartons bottle_crate", "pipe_wall bags", "trolley bags", "drum cartons", "stall", "planters bench", "jerrycans crate cable"),
                Island = L("noodle bottle_crate", "parasol", "jersey jersey cone", "stall crate", "table stool stool", "barrier cone cone", "handcart cartons", "bulbs table stool", "planters bench planters", "pallet_load crate"),
                Small = L("litter", "litter", "bottles", "cone", "cartons", "bags", "trolley"), Marks = L("m_stripes", "m_arrow", "m_puddle", "m_oil", "m_splash", "m_number", "m_stain") },
            new() { Id = "slum", Pitches = L("sleep", "cook", "sort", "wash", "noodles", "wares", "salvage"), Quay = L("pole_lamp", "bollard", "pole_lamp crate", "bollard", "drum jerrycans", "bench crate", "nets", "crab_pots", "planters", "bucket bench", "crate sacks"), Heart = L("mast", "bus", "long_table", "water_tower"), Hall = L("long_table"), Scenes = L("brazier; bedroll mattress bench crate bags; bottles bucket litter bottles litter; m_soot m_stain", "cook; table bench jerrycans crate bags; bucket jars bottles litter; m_soot m_splash", "tarp; mattress crate jerrycans bags drum; bottles litter cartons; m_puddle", "washing; drum table bench washing; bucket bucket litter; m_puddle m_splash", "workbench; monitors drums cartons tyres; bottles litter cartons; m_oil", "stall; crate_open jerrycans stool cartons; crate_open litter bottles; m_stain", "table; stool stool bottle_crate bench; bottles bottles litter; m_stain"),
                Bays = "curtain|partition|partition", BayEvery = 1.4f, Over = "span_cloth|span_cable|span_cloth|span_lamps|span_pipe", OverEvery = 7f, Awnings = 0.35f, Colours = 5, Fill = 0.78f, Apart = 4.6f, Smalls = 15, Marked = 8, Green = 3, Lamp = "tube_lamp", LampEvery = 9,
                Wall = L("bunk crate jars", "cook jerrycans", "workbench cartons", "mattress crate jars", "washing_wall bucket", "lean_to", "bags bags cartons", "jerrycans bucket drum", "pipe_wall cable", "sheets_lean tyres", "bedding", "shelf cartons", "tarp bags", "noodle", "aircon cable", "drums planks", "door_lean mattress", "racks mat"),
                Island = L("brazier bedroll stool", "washing", "tarp tarp", "table stool bottle_crate", "pallet_load jerrycans", "stall crate_open", "mat jars bucket", "handcart bags", "noodle", "bulbs mat stool", "drums tyres"),
                Small = L("litter", "litter", "bottles", "bags", "bucket", "cartons", "tyre"), Marks = L("m_puddle", "m_splash", "m_stain", "m_soot", "m_puddle", "m_oil") },
            new() { Id = "docks", Pitches = L("store", "plant", "noodles", "boatyard", "fish"), Quay = L("pole_lamp", "tube_lamp crate", "bollard", "bollard crate", "nets", "crab_pots crab_pots", "spool", "drums", "crate crate sacks", "bench"), Heart = L("hoist", "bus", "water_tower"), Hall = L("hoist", "long_table"), Scenes = L("pallet_load; pallet_load crate drums handcart; hose litter bucket cone; m_stripes m_oil", "spool; spool pipes drum; cable hose bucket; m_oil", "noodle; table stool bottle_crate; bottles litter; m_splash", "workbench; genset drums nets crate; bucket hose litter; m_oil", "tarp; drums crate pallet_load; tyre bucket litter; m_puddle", "brazier; bench crate stool; bottles litter; m_soot"),
                Bays = "rack_row|partition", Over = "span_cable|span_lamps|span_cable|span_pipe", OverEvery = 10f, Awnings = 0.15f, Colours = 5, Fill = 0.68f, Apart = 5.6f, Smalls = 10, Marked = 8, Green = 3, Lamp = "tube_lamp",
                Wall = L("pallet_load crate", "drums jerrycans", "crate crate cartons", "nets drum", "spool pipes", "bags cartons", "pipe_wall cable", "tarp crate", "genset drums", "hose bucket", "locker crate", "crab_pots nets"),
                Island = L("pallet_load pallet_load crate", "tarp drums", "jersey cone", "spool spool", "handcart crate", "pipes pallet", "barrier cone cone", "noodle", "crate crate sacks", "genset drums"),
                Small = L("litter", "cone", "bucket", "bottles", "hose", "tyre"), Marks = L("m_stripes", "m_oil", "m_puddle", "m_number", "m_arrow", "m_track") },
            new() { Id = "ruin", Heart = L("car_wreck"), HeartEvery = 17f, Scenes = L("rubble_big; slab timbers rubble roof_down; bricks weeds bricks weeds gravel; m_cracks m_gravel", "roof_down; rubble furniture timbers door_lean; bricks litter weeds weeds; m_drift", "scrap; tyres car_door drum rubble; tyre weeds litter gravel; m_drift m_soot", "shrub; rubble weeds shrub slab; weeds weeds gravel; m_moss", "furniture; timbers rubble mattress; litter bricks bottles weeds; m_drift"),
                Bays = "partition", Over = "span_cable", OverEvery = 22f, Awnings = 0f, Colours = 7, Fill = 0.66f, Apart = 4.8f, Smalls = 13, Marked = 8, Green = 26,
                Wall = L("rubble weeds_line", "timbers bricks", "door_lean rubble", "sheets_lean scrap", "weeds_line shrub", "slab bricks", "furniture weeds_line", "roof_down", "rubble rubble shrub", "vines", "planks_lean timbers", "drum tyres weeds_line"),
                Island = L("rubble_big slab timbers", "roof_down bricks", "slab rubble shrub", "scrap car_door", "furniture timbers", "rubble_big shrub", "pole_down", "shrub shrub weeds", "tyres scrap", "rubble timbers weeds"),
                Small = L("weeds", "bricks", "timbers", "weeds", "litter", "gravel", "tyre", "car_door", "shrub"), Marks = L("m_drift", "m_cracks", "m_gravel", "m_moss", "m_drift", "m_soot") },
            new() { Id = "ruin_city", Heart = L("car_wreck"), HeartEvery = 17f, Scenes = L("rubble_big; slab slab screen_down rubble; bricks gravel weeds litter; m_cracks m_gravel", "jersey; rubble cone scrap jersey; cone gravel litter weeds; m_cracks", "screen_down; rubble trolley slab; litter bricks weeds; m_drift", "roof_down; rubble furniture timbers; bricks weeds litter; m_drift", "scrap; tyres car_door drum; tyre litter gravel; m_soot"),
                Bays = "partition", Over = "span_cable", OverEvery = 20f, Awnings = 0f, Colours = 7, Fill = 0.7f, Apart = 4.8f, Smalls = 14, Marked = 8, Green = 20,
                Wall = L("rubble weeds_line", "slab bricks", "sheets_lean scrap", "roof_down", "screen_down rubble", "door_lean bricks", "aircon rubble", "furniture litter", "weeds_line shrub", "trolley bags", "locker rubble", "pipe_wall weeds_line", "vines"),
                Island = L("rubble_big slab", "slab slab rubble", "jersey rubble cone", "pole_down", "trolley scrap", "screen_down rubble", "shrub shrub", "furniture rubble", "scrap car_door tyres", "roof_down timbers"),
                Small = L("litter", "weeds", "bricks", "gravel", "tyre", "cone", "weeds", "car_door"), Marks = L("m_cracks", "m_drift", "m_gravel", "m_cracks", "m_moss", "m_soot", "m_arrow") },
            new() { Id = "burned", Scenes = L("rubble_big; timbers slab rubble; timbers bricks gravel; m_soot m_soot", "roof_down; furniture timbers rubble; timbers bricks litter; m_soot", "scrap; tyres drums rubble; car_door timbers gravel; m_soot m_drift"),
                Bays = "partition", Over = "span_cable", OverEvery = 24f, Awnings = 0f, Colours = 7, Fill = 0.6f, Apart = 5.2f, Smalls = 12, Marked = 11, Green = 4,
                Wall = L("rubble timbers", "door_lean rubble", "sheets_lean scrap", "roof_down", "furniture timbers", "locker rubble", "slab bricks", "drums scrap", "shelf timbers"),
                Island = L("rubble_big timbers", "roof_down bricks", "scrap tyres", "slab rubble", "furniture timbers", "pole_down", "rubble timbers"),
                Small = L("timbers", "bricks", "gravel", "litter", "timbers", "car_door"), Marks = L("m_soot", "m_soot", "m_drift", "m_cracks", "m_soot", "m_gravel") },
            // rooms people live and work in, by what stands in them
            new() { Id = "home", Scenes = L("cook; table stool crate sacks; bucket jars bottles; m_soot", "mat; table stool stool jars; bottles jars bottles; m_drift", "table; bench bench crate_open; bottles jars litter; m_drift", "spool; stool stool stool; bottles bottles litter; m_stain"),
                Bays = "curtain|partition|curtain", BayEvery = 1.25f, Over = "span_cloth|span_cable", OverEvery = 0f, Awnings = 0f, Colours = 0, Fill = 0.7f, Apart = 2.9f, Smalls = 12, Marked = 3, Green = 0,
                Wall = L("bunk crate", "workbench bucket", "bunk stool jars", "mattress crate", "shelf jars", "crate sacks", "jars bucket", "table stool", "washing_wall bucket", "cartons bottles", "bench jars", "sacks bottle_crate"),
                Island = L("mat", "table stool stool", "mat jars", "bedding"), Small = L("bottles", "bucket", "stool", "jars", "litter"), Marks = L("m_stain", "m_drift") },
            new() { Id = "shop", Scenes = L("rack_row; rack_row crate sacks; crate_open cartons bucket; m_stain", "table; crate_open crate_open racks bottle_crate; crate_open cartons; m_drift", "crate; sacks crate_open jars bottle_crate; crate_open litter; m_stain"),
                Bays = "rack_row|curtain", Over = "span_lamps", OverEvery = 0f, Awnings = 0f, Colours = 0, Fill = 0.78f, Apart = 3.1f, Smalls = 10, Marked = 3, Green = 0,
                Wall = L("shelf shelf", "rack_row sacks", "workbench crate", "crate sacks", "racks crate_open", "jars crate_open", "shelf cartons", "bottle_crate bottle_crate", "sacks sacks", "drum jerrycans"),
                Island = L("crate_open crate_open", "mat crate_open", "table bottle_crate", "racks"), Small = L("crate_open", "cartons", "bucket", "litter", "bottles"), Marks = L("m_stain", "m_drift") },
            new() { Id = "store", Scenes = L("rack_row; rack_row pallet_load crate; cartons bucket timbers; m_stain", "pallet_load; crate drums cartons pallet_load; cartons bucket litter; m_oil", "crate; crate cartons sacks drum; bucket timbers bottles; m_oil", "table; stool stool crate tools; bottles litter; m_stain"),
                Bays = "rack_row|partition|rack_row", BayEvery = 1.25f, Over = "span_cable", OverEvery = 0f, Awnings = 0f, Colours = 1, Fill = 0.8f, Apart = 3.1f, Smalls = 9, Marked = 4, Green = 0,
                Wall = L("shelf crate", "workbench drum", "bunk crate stool", "rack_row crate", "pallet_load", "drums jerrycans", "crate crate sacks", "cartons cartons", "tyres planks_lean", "sheets_lean spool", "tools crate", "sacks sacks"),
                Island = L("pallet_load crate", "crate cartons", "pallet sacks", "tarp drums"), Small = L("cartons", "bucket", "timbers", "litter", "bottles"), Marks = L("m_stain", "m_oil", "m_drift") },
            new() { Id = "ruined_room", Scenes = L("roof_down; rubble timbers furniture; bricks litter bricks; m_drift m_cracks", "rubble_big; timbers slab; bricks gravel weeds; m_cracks", "furniture; locker rubble mattress; litter bottles bricks; m_drift", "rack_row; cartons rubble; litter bottles cartons; m_stain"),
                Bays = "partition|rack_row|partition", Over = "span_cable", OverEvery = 0f, Awnings = 0f, Colours = 7, Fill = 0.76f, Apart = 3.6f, Smalls = 9, Marked = 5, Green = 9,
                Wall = L("furniture rubble", "shelf timbers", "door_lean bricks", "rubble weeds_line", "mattress litter", "locker bricks", "timbers sheets_lean", "vines rubble"),
                Island = L("roof_down", "rubble timbers", "furniture bricks", "rubble_big", "timbers furniture"), Small = L("bricks", "litter", "timbers", "weeds", "bottles", "gravel"), Marks = L("m_drift", "m_cracks", "m_gravel", "m_moss", "m_stain") },
        }.ToDictionary(t => t.Id, t => t);

        /// <summary>What a map is, for its dressing.</summary>
        public static string ThemeOf(string map, CityKit.Style city, RegionKit.Look look, bool ruin)
        {
            if (ruin) return look?.Climate switch { "city" => "ruin_city", "ash" => "burned", _ => "ruin" };
            if (city != null)
                return city.Id switch { "market" => "market", "stacks" or "sink" => "slum", "crown" or "spire" or "halcyon" => "rich", "docks" => "docks", _ => "street" };
            switch (map)
            {
                case "shale": case "tollhouse": case "drywells": case "ninebridge": return "town";
                case "c9_mouth": return "town";   // (forty people live there)
                case "signalhill": return "ruin";
                case "orchard": case "openfield": return "farm";
                case "sump": case "overpass": case "an_spindle": case "rustdogs": case "wheel": case "ds_wade": case "tm_trail": case "nw_bank": return "camp";
                case "cistern9": case "hs_six": return "shelter";
                case "cistern4": case "md_vault": case "an_hall": return "ruined_room";
                case "hc_clinic": case "hc_board": return "clean";
                case "hc_works": case "nw_dam": case "nw_gallery": case "ds_rigs": case "ds_rig_leg": case "ds_terminal": return "works";
                case "md_stacks_9": case "md_stacks_roof": return "slum";
                case "md_spire_top": return "rich";
                case "an_kelso": return "ruin_city";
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
            // (a covered market, a hall of the docks: no home, however many tables are in it)
            if (place is "market" or "street" or "slum" or "docks" && plan.Rooms[room].Width * plan.Rooms[room].Depth > 130f) return place;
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
            public DressKit.Solid[] Walked, Solids;
            public bool Flat;
            /// <summary>All of it over people's heads.</summary>
            public bool Over;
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
                DressKit.Enclose(m);
                f = new Fit { Triangles = m.Triangles, Solids = m.Solids.ToArray(), Walked = m.Solids.Where(s => s.Walk).ToArray(), Lamps = m.Pools.Count };
                var low = 9f;
                foreach (var v in m.V.Concat(m.CutV))
                {
                    low = Math.Min(low, v.Y);
                    f.Height = Math.Max(f.Height, v.Y);
                    if (v.Y > 1.75f) continue;
                    f.X0 = Math.Min(f.X0, v.X); f.X1 = Math.Max(f.X1, v.X); f.Z0 = Math.Min(f.Z0, v.Z); f.Z1 = Math.Max(f.Z1, v.Z);
                }
                f.Flat = f.Height < 0.12f; f.Over = low > 1.5f && low < 9f;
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
        private readonly bool _outside, _open;
        private readonly string _theme, _map;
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
            return Of(map, plan, walk, city, country, ruin);
        }

        /// <summary>Over a walk already worked out, and laid out again where something came to stand in somebody's way
        /// (<see cref="PlaceErrands"/>): the way they take is then kept bare, and what stood in it finds another place.</summary>
        public static PlaceDress Of(MapDef map, PlacePlan plan, PlaceReach walk, CityKit.City city, RegionKit.Region country, bool ruin)
        {
            var errands = new PlaceErrands(map, plan, walk); var bare = new List<List<(float X, float Z)>>(); PlaceDress dress;
            for (var round = 0; ; round++)
            {
                dress = new PlaceDress(map, plan, walk, city, country, ruin, bare);
                var wrong = errands.All.Count == 0 ? null : errands.Broken(dress.Shut); if (wrong == null || wrong.Count == 0 || round == 5) break;
                bare.AddRange(wrong.Select(w => w.Way.Line));
            }
            dress.LaidOutAgain = bare.Count; return dress;
        }
        /// <summary>How many ways had to be kept bare by name.</summary>
        public int LaidOutAgain { get; private set; }

        private PlaceDress(MapDef map, PlacePlan plan, PlaceReach walk, CityKit.City city, RegionKit.Region country, bool ruin, List<List<(float X, float Z)>> bare)
        {
            _was = Was(map); _plan = plan; _walk = walk; _city = city; _country = country; _map = map.Id;
            var cell = PlaceCells.For(map.Id);
            _outside = cell == null || cell.Kind == PlaceCells.Kind.District || cell.Kind == PlaceCells.Kind.Roof;
            _below = cell is { Below: true }; _hangs = _below && cell.Kind == PlaceCells.Kind.Rooms;
            _open = cell != null;   // (a cell's rooms have no roof over them: what is strung there is seen)
            _theme = ThemeOf(map.Id, city?.Style, country?.Look, ruin);
            _seed = PlaceWorks.Seed(map) * 31 + 7;
            _r = new Rng(unchecked((uint)_seed * 2654435761u));
            _n = walk.Columns; _m = walk.Rows;
            _noSolid = new bool[_n * _m]; _noThing = new bool[_n * _m]; _nothing = new bool[_n * _m]; _used = new byte[_n * _m]; _yard = new bool[_n * _m]; _roomAt = new int[_n * _m]; _screen = new bool[_n * _m]; Ways = new bool[_n * _m]; _pack = new bool[_n * _m]; _deck = new bool[_n * _m];
            for (var k = 0; k < _roomAt.Length; k++)
            {
                var (x, z) = walk.Middle(k); var tile = plan.TileAt(x, z);
                _roomAt[k] = tile < 0 ? -1 : plan.RoomAt[tile];
                // (off the map's edge, over water, on the narrow walks over it, on a railway: nothing lies)
                if (tile < 0 || plan.Water[tile] > 0 || plan.Void[tile] || (country != null && (country.Wet[tile] || country.Deck[tile] && Narrow(tile))) || (city != null && (city.Wet[tile] || city.Bridge[tile] && Narrow(tile))))
                {
                    _nothing[k] = true;
                    _deck[k] = tile >= 0 && (city != null && city.Bridge[tile] || country != null && country.Deck[tile]) && Broad(tile) == 2;
                }
            }
            foreach (var p in city?.Props ?? new List<CityKit.Prop>()) if (p.Y < 0.6f) Disc(p.X, p.Z, 0.7f, k => _nothing[k] = true);
            foreach (var t in country?.Tracks ?? new List<RegionKit.Track>())
                Box((t.Ax + t.Bx) / 2, (t.Az + t.Bz) / 2, Math.Abs(t.Bx - t.Ax) / 2 + 1.7f, Math.Abs(t.Bz - t.Az) / 2 + 1.7f, k => _nothing[k] = true);
            // (a floor the map wants bare: the prize ring)
            foreach (var a in map.Bare ?? new List<Area>()) { var (x, z) = plan.Centre(a.X + (a.W - 1) / 2.0, a.Y + (a.H - 1) / 2.0); Box(x, z, a.W * PlacePlan.Tile / 2, a.H * PlacePlan.Tile / 2, k => _nothing[k] = true); }
            // (the yards' own scenes and a hall's porch stand already)
            foreach (var y in PlaceWorks.Yards(map, plan, city, country, ruin)) Disc(y.X, y.Z, y.Radius + 0.1f, k => _nothing[k] = _yard[k] = true);
            foreach (var f in PlaceWorks.Fronts(map, plan, country, ruin)) if (f.Porch) Box(f.X + f.OutX, f.Z + f.OutZ, 1f + 1.05f * Math.Abs(f.OutZ), 1f + 1.05f * Math.Abs(f.OutX), k => _nothing[k] = true);
            _shut = new bool[_n * _m]; for (var k = 0; k < _shut.Length; k++) if (walk.ZoneAt(k) != 0) _openAll++;
            Keep();
            foreach (var p in Posts()) Round(p);
            foreach (var line in bare) for (var k = 1; k < line.Count; k++) Along(line[k - 1], line[k], 0.55f, q => _noSolid[q] = true);
            foreach (var seat in Sitting.Of(plan)) if (seat.Stool) Stool(seat);
            Hearts();   // (before the ways, which go round them)
            FindWays();
            if (Lit && Themes[_theme].Lamp == null) Lamps();   // (where nobody lives what still burns is what one goes by: before anything stands in its place)
            Windows();   // (first, so what stands about them keeps to what is left of the cell's triangles)
            Pitches();
            Bays();
            Quays();
            Company();
            Scenes();
            Walls();
            Islands(0.8f, Around);
            Overhead();
            if (!Lit || Themes[_theme].Lamp != null) Lamps(); else HangLamps();
            Mend();
            Traces();
            Edges();
            Loose();
            Mend();   // (some of what is loose is walked round too)
            Seen(true, true); Seen(false, true);   // (a lamp may have gone with what shut a corner off)
        }

        private Theme At(int k) => Themes[_roomAt[k] >= 0 ? _rooms.TryGetValue(_roomAt[k], out var t) ? t : _rooms[_roomAt[k]] = RoomTheme(_theme, _plan, _roomAt[k]) : _theme];
        private readonly Dictionary<int, string> _rooms = new();
        /// <summary>Somebody keeps lamps burning here, or it is under the ground, where what light there is comes from something.</summary>
        public bool Lit => Themes[_theme].Lamp != null || _below;
        private readonly bool _below, _hangs;   // (under the ground; under a ceiling there, which a lamp can hang from)
        /// <summary>Whose cloths and paints the place has (<see cref="DressKit.Cloths"/>).</summary>
        public int Palette => Themes[_theme].Colours;
        /// <summary>A place whose floors are swept and nobody's yard: its wards, offices and terraces.</summary>
        public bool Fine => _theme is "rich" or "clean";

        /// <summary>The narrow decks two tiles broad: only what stands against their rails (<see cref="Quays"/>).</summary>
        private readonly bool[] _deck;

        /// <summary>A deck two tiles wide or less.</summary>
        private bool Narrow(int tile) => Broad(tile) <= 2;
        private int Broad(int tile)
        {
            int i = tile % _plan.Columns, j = tile / _plan.Columns;
            bool[] wet = _city != null ? _city.Wet : _country.Wet, deck = _city != null ? _city.Bridge : _country.Deck;
            bool Deck(int a, int b) => a >= 0 && b >= 0 && a < _plan.Columns && b < _plan.Rows && (!wet[b * _plan.Columns + a] && !_plan.Void[b * _plan.Columns + a] && _plan.Water[b * _plan.Columns + a] == 0 || deck[b * _plan.Columns + a]);
            int Run(int di, int dj) { var n = 1; for (var s = 1; s < 4 && Deck(i + di * s, j + dj * s); s++) n++; for (var s = 1; s < 4 && Deck(i - di * s, j - dj * s); s++) n++; return n; }
            return Math.Min(Run(1, 0), Run(0, 1));
        }

        private float Floor(int k)
        {
            var tread = _walk.Tread(k);
            if (_city == null && _roomAt[k] >= 0) return Math.Max(tread, _plan.Rooms[_roomAt[k]].Floor == "wood" ? 0.3f : 0.15f);
            return Math.Max(tread, 0.04f);
        }

        /// <summary>How trodden the ground is there: 1 on a way many take, 0 two metres off it; a way of one end's is a thread.</summary>
        public float Worn(float x, float z) { var k = _walk.At(x, z); if (_theme is "rich" or "clean") return 1f; return k < 0 ? 0 : Math.Clamp(1.25f - _tread[k] / 1.6f, 0f, 1f); }   // (theirs is swept: no dust lies off the ways)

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
        /// is cut), its turn, whether it is walked round, soft, unseen.</summary>
        public const int SolidBytes = 11;

        public static byte[] Pack(IReadOnlyList<DressKit.Solid> solids)
        {
            var b = new byte[solids.Count * SolidBytes];
            for (var k = 0; k < solids.Count; k++)
            {
                var t = solids[k]; var o = k * SolidBytes;
                void S(int i, float v) { var n = (short)Math.Clamp((int)Math.Round(v * 100), short.MinValue, short.MaxValue); b[o + i] = (byte)n; b[o + i + 1] = (byte)(n >> 8); }
                byte Eighth(float v) => (byte)Math.Clamp((int)Math.Round(v * 80), 1, 255);
                S(0, t.X); S(2, t.Y); S(4, t.Z); b[o + 6] = Eighth(t.Sx); b[o + 7] = Eighth(t.Sy); b[o + 8] = Eighth(t.Sz); b[o + 9] = (byte)((int)Math.Round(t.Yaw / 360 * 256) & 255); b[o + 10] = (byte)((t.Walk ? 1 : 0) | (t.Soft ? 2 : 0) | (t.Unseen ? 4 : 0));
            }
            return b;
        }

        public static DressKit.Solid UnpackSolid(byte[] b, int k)
        {
            var o = k * SolidBytes; float S(int i) => (short)(b[o + i] | b[o + i + 1] << 8) / 100f;
            return new DressKit.Solid { X = S(0), Y = S(2), Z = S(4), Sx = b[o + 6] / 80f, Sy = b[o + 7] / 80f, Sz = b[o + 8] / 80f, Yaw = b[o + 9] * 360f / 256f, Walk = (b[o + 10] & 1) != 0, Soft = (b[o + 10] & 2) != 0, Unseen = (b[o + 10] & 4) != 0 };
        }

        /// <summary>Every box of what was put down, those that only cast a shadow too.</summary>
        public List<DressKit.Solid> Boxes()
        {
            var all = new List<DressKit.Solid>();
            foreach (var t in Things)
            {
                // (a span's length is in its colours: its boxes are its own)
                if (DressKit.Spans(t.Kind)) { var m = new DressKit.Made(); DressKit.Make(t, m); all.AddRange(m.Solids); continue; }
                foreach (var s in FitOf(t.Kind, t.Seed).Solids) all.Add(Placed(t, s));
            }
            all.AddRange(Posts());
            return all;
        }

        /// <summary>The posts of a named thing people walk under, an arch or a gantry: nothing of it is in the walk by its kind, which has no height.</summary>
        private IEnumerable<DressKit.Solid> Posts()
        {
            foreach (var i in _plan.Items)
                if (PlaceKinds.For(_map, i.Kind, i.Id) is { As: not null, Height: 0f } own)
                {
                    var m = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = own.As, X = i.X, Z = i.Z, Yaw = i.Yaw, Scale = own.Scale * i.Scale }, m);
                    foreach (var s in m.Solids) yield return s;
                }
        }

        // --- the grid ----------------------------------------------------------------------------------------------------

        private void Box(float x, float z, float hx, float hz, Action<int> on, float yaw = 0) => Turned(x, z, yaw, -hx, -hz, hx, hz, k => { on(k); return true; });

        private void Along((float X, float Z) a, (float X, float Z) b, float half, Action<int> on)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            Turned((a.X + b.X) / 2, (a.Z + b.Z) / 2, (float)(Math.Atan2(dx, dz) * 180 / Math.PI), -half, -l / 2 - half, half, l / 2 + half, k => { on(k); return true; });
        }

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
        private float[] Away(Func<int, bool> marked) => Field(k => marked(k) ? 0 : 12f);

        /// <summary>The same from marks that count as so far off themselves.</summary>
        private float[] Field(Func<int, float> from)
        {
            var d = new float[_n * _m];
            for (var k = 0; k < d.Length; k++) d[k] = from(k);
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

        /// <summary>A stool for whoever sits where no chair is near (<see cref="Sitting"/>), on the spot itself, which is kept clear of all else.</summary>
        private void Stool(Sitting.Seat s)
        {
            var k = _walk.At(s.X, s.Z);
            if (k < 0) return;
            var look = (int)((uint)(_seed + k * 7919) % 6u);
            var f = FitOf("stool", look);
            Things.Add(new DressKit.Thing { Kind = "stool", Seed = look, X = s.X, Y = Floor(k), Z = s.Z, Yaw = s.Yaw, Scale = 1, Colours = At(k).Colours });
            var cell = CellOf(s.X, s.Z);
            _tris.TryGetValue(cell, out var used); _tris[cell] = used + f.Triangles; Triangles += f.Triangles;
        }

        /// <summary>The ways: from the arrival to the ways out, then to every end in turn from the nearest way there already is, kept
        /// off the walls. They join as trodden paths do, and leave the ground between them whole.</summary>
        private void FindWays()
        {
            var off = Away(k => _walk.What(k) >= PlaceReach.Thing || _yard[k] || _used[k] == 2);
            var heart = Away(k => _used[k] == 2);   // (a way keeps a stride off what the place gathers round)
            var walked = Ways; var cost = new float[_n * _m]; var from = new int[_n * _m]; var heap = new Heap();
            int Near(float x, float z, float within)
            {
                int best = -1; var d = within * within;
                Turned(x, z, 0, -within, -within, within, within, k => { if (_walk.ZoneAt(k) != 0 && heart[k] > 0.85f) { var (a, b) = _walk.Middle(k); var q = (a - x) * (a - x) + (b - z) * (b - z); if (q < d) { d = q; best = k; } } return true; });
                return best;
            }
            // from an end outwards, to the first way met; every way knows the next step towards the arrival, and how many ends take it
            var on = new int[_n * _m]; Array.Fill(on, -1); var ends = new List<int>();
            bool Join(int start)
            {
                ends.Add(start); if (walked[start]) return true;
                Array.Fill(cost, float.MaxValue); heap.Clear(); cost[start] = 0; from[start] = -1; heap.Add(0, start);
                while (heap.Count > 0)
                {
                    var (c, k) = heap.Take(); if (c > cost[k]) continue;
                    if (walked[k]) { for (var q = k; from[q] >= 0; q = from[q]) { walked[from[q]] = true; on[from[q]] = q; } return true; }
                    int i = k % _n, j = k / _n;
                    for (var dj = -1; dj <= 1; dj++)
                        for (var di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int a = i + di, b = j + dj; if (a < 0 || b < 0 || a >= _n || b >= _m) continue;
                            var q = b * _n + a; if (_walk.ZoneAt(q) == 0 || heart[q] <= 0.85f) continue;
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
            var taken = new int[_n * _m];
            foreach (var e in ends) for (var (q, n) = (e, 0); q >= 0 && n < taken.Length; q = on[q], n++) taken[q]++;
            _tread = Field(k => walked[k] ? taken[k] >= 6 ? 0 : 0.75f - taken[k] * 0.12f : 12f);
        }

        internal sealed class Heap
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
        private float[] _toWay, _tread;

        // --- putting a thing down ----------------------------------------------------------------------------------------

        /// <summary>The cell a point is in: the one the budget is kept for, and the game makes a mesh of.</summary>
        public static (int X, int Z) CellOf(float x, float z) => ((int)Math.Floor(x / Cell), (int)Math.Floor(z / Cell));

        /// <summary>Puts a thing down where it stands clear, else says no.</summary>
        private bool Put(string kind, int look, float x, float z, float yaw, int colours, float around, bool atWall = false, bool over = false, bool across = false, bool dry = false, bool roof = false, bool edge = false)
        {
            if (_below && kind == "parasol") return false;   // (no sun to keep off)
            // (brick lies only where a wall of brick stood; elsewhere what fell was block and stone)
            if (kind is "bricks" or "rubble" or "rubble_big") { var brick = Brick(x, z); if (kind == "bricks") kind = brick ? kind : "blocks"; else look = brick ? look - look % 3 : look % 3 == 0 ? look + 1 : look; }
            // (a shape the eye knows again comes once in a view)
            if (Once.TryGetValue(kind, out var alone) && _once.Take(_group < 0 ? _once.Count : _group).Any(o => o.Kind == kind && (o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z) < alone * alone)) return false;
            var f = FitOf(kind, look);
            var cell = CellOf(x, z);
            _tris.TryGetValue(cell, out var used);
            if (used + f.Triangles > CellTriangles) return false;
            var mid = _walk.At(x, z); if (mid < 0) return false;
            var room = _roomAt[mid]; var floor = Floor(mid); var blocks = f.Walked.Length > 0;
            if (blocks && _shutBy > _openAll * FloorTaken) return false;
            // its own ground: bare, of one level, in one room
            if (roof ? !f.Walked.All(s => Turned(x + Px(yaw, s.X, s.Z), z + Pz(yaw, s.X, s.Z), yaw, -s.Sx / 2 - 0.12f, -s.Sz / 2 - 0.12f, s.Sx / 2 + 0.12f, s.Sz / 2 + 0.12f, k => !_nothing[k] && _walk.What(k) <= PlaceReach.Floor && !_noThing[k] && !_noSolid[k] && _used[k] == 0 && _roomAt[k] == room))
                : !Turned(x, z, yaw, f.X0, f.Z0 , f.X1, f.Z1 - (atWall ? 0.12f : 0), k =>
                (!_nothing[k] || edge && _deck[k]) && _walk.What(k) <= (f.Flat ? PlaceReach.Low : PlaceReach.Floor) && _walk.What(k) != PlaceReach.Drop && (f.Flat || !_noThing[k]) && (over || _used[k] == 0) && _roomAt[k] == room && Math.Abs(Floor(k) - floor) < 0.06f)) return false;
            // (nor does anything that stops a shot stand where the story puts somebody)
            foreach (var s in f.Solids)
                if (!s.Soft && s.Y - s.Sy / 2 < 1.55f && s.Y + s.Sy / 2 > 0.3f)
                {
                    float sx = x + Px(yaw, s.X, s.Z), sz = z + Pz(yaw, s.X, s.Z), reach = (float)Math.Sqrt(s.Sx * s.Sx + s.Sz * s.Sz) / 2 + 0.3f;
                    foreach (var m in _plan.Markers) if (m.Kind is "npc" or "spot" or "spawn" && (m.X - sx) * (m.X - sx) + (m.Z - sz) * (m.Z - sz) < reach * reach) return false;
                }
            if (blocks)
            {
                foreach (var s in f.Walked)
                    if (!Turned(x + Px(yaw, s.X, s.Z), z + Pz(yaw, s.X, s.Z), yaw + s.Yaw, -s.Sx / 2, -s.Sz / 2, s.Sx / 2, s.Sz / 2, k => !_noSolid[k])) return false;
                // the floor before it, or round it: never a gap a person cannot pass
                float g = Around;
                var free = across ? Turned(x, z, yaw, f.X0 + 0.4f, f.Z0 - 1.15f, f.X1, f.Z1 + 1.15f, k => _walk.What(k) < PlaceReach.Thing && _used[k] < 2) && Turned(x, z, yaw, f.X1 + 0.05f, f.Z0 - 0.3f, f.X1 + g, f.Z1 + 0.3f, k => _walk.What(k) < PlaceReach.Thing && _used[k] < 2)
                    : atWall ? Turned(x, z, yaw, f.X0 + 0.1f, f.Z0 - g, f.X1 - 0.1f, f.Z0, k => _walk.What(k) < PlaceReach.Thing && _used[k] < 2)
                    : Turned(x, z, yaw, f.X0 - around, f.Z0 - around, f.X1 + around, f.Z1 + around, k => _walk.What(k) < PlaceReach.Thing && _used[k] < 2 || _own.Contains(k));
                if (!free) return false;
            }
            if (dry) return true;
            if (_hangs && kind is "weeds" or "weeds_line" or "shrub" or "vines") return true;   // (nothing grows wild in a room under the ground: grass stood on a vault's planks, 2026-12-27)
            Things.Add(new DressKit.Thing { Kind = kind, Seed = look, X = x, Y = floor, Z = z, Yaw = yaw, Scale = 1, Colours = colours });
            _tris[cell] = used + f.Triangles; Triangles += f.Triangles;
            if (!roof && (!f.Flat || !over)) Turned(x, z, yaw, f.X0, f.Z0, f.X1, f.Z1, k => { if (_used[k] == 0) _used[k] = 1; return true; });
            Walked(Things[Things.Count - 1], f);
            if (f.Lamps > 0) _lamps.Add((x, z));
            if (alone > 0) _once.Add((kind, x, z));
            return true;
        }
        /// <summary>A wall of brick, standing or down, is near.</summary>
        private bool Brick(float x, float z)
        {
            _bricks ??= (_city != null ? _city.Pieces.Where(p => p.Key == "brick").Select(p => (p.X, p.Z)) : _plan.Walls.Where(w => w.Kind == "brick").SelectMany(w => new[] { (w.Ax, w.Az), ((w.Ax + w.Bx) / 2, (w.Az + w.Bz) / 2), (w.Bx, w.Bz) })).ToArray();
            foreach (var (a, b) in _bricks) if ((a - x) * (a - x) + (b - z) * (b - z) < 49f) return true;
            return false;
        }
        private (float X, float Z)[] _bricks;

        /// <summary>How far apart the things of one unmistakable shape are kept (m).</summary>
        public static readonly Dictionary<string, float> Once = new()
        {
            ["timbers"] = 26, ["blocks"] = 9, ["pole_down"] = 34, ["roof_down"] = 15, ["screen_down"] = 16, ["door_lean"] = 14, ["car_door"] = 11, ["mattress"] = 8, ["chopping"] = 14, ["solar"] = 14, ["dish"] = 14, ["wheelset"] = 9, ["boat"] = 9, ["parasol"] = 6, ["handcart"] = 12, ["furniture"] = 10,
        };
        private readonly List<(string Kind, float X, float Z)> _once = new();
        /// <summary>What the scene being put down already stands on (its things may touch).</summary>
        private readonly HashSet<int> _own = new();

        private static float Px(float yaw, float x, float z) => (float)(x * Math.Cos(yaw * Math.PI / 180) + z * Math.Sin(yaw * Math.PI / 180));
        private static float Pz(float yaw, float x, float z) => (float)(-x * Math.Sin(yaw * Math.PI / 180) + z * Math.Cos(yaw * Math.PI / 180));

        private float R(float a, float b) => (float)_r.Range(a, b);
        private string One(string word) { var of = word.Split('|'); return of[_r.Int(0, of.Length - 1)]; }

        /// <summary>A deck of scenes dealt out before any comes twice.</summary>
        private string Deal(Theme t, bool wall) => Deal(t, wall ? t.Wall : t.Island, wall ? 1 : 0);

        private string Deal(Theme t, string[] from, int which)
        {
            var key = (t.Id, which);
            if (!_decks.TryGetValue(key, out var deck) || deck.Count == 0)
            {
                deck = from.ToList();
                for (var k = deck.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (deck[k], deck[o]) = (deck[o], deck[k]); }
                _decks[key] = deck;
            }
            var s = deck[deck.Count - 1]; deck.RemoveAt(deck.Count - 1);
            return s;
        }
        private readonly Dictionary<(string, int), List<string>> _decks = new();

        // --- along the walls ---------------------------------------------------------------------------------------------

        /// <summary>The faces: runs of bare floor with a wall (or a partition) right behind them, on each of the four sides, in a
        /// shuffled order, so the limit of a cell is no side's alone.</summary>
        private List<(int I, int J, int Di, int Dj, int Len, int Nx, int Nz)> Faces(bool edge = false)
        {
            // (an edge: a rail or nothing behind it, and the drop or the water behind that)
            bool Open(int i, int j, int nx, int nz)
            {
                for (var s = 1; s <= 7; s++)
                {
                    int a = i - nx * s, b = j - nz * s; if (a < 0 || b < 0 || a >= _n || b >= _m) return false;
                    var k = b * _n + a; if (_walk.What(k) == PlaceReach.Drop) return true;
                    if (_walk.What(k) == PlaceReach.Wall || s > 1 && _walk.What(k) < PlaceReach.Thing && !_nothing[k]) return false;
                }
                return false;
            }
            var runs = new List<(int I, int J, int Di, int Dj, int Len, int Nx, int Nz)>();
            foreach (var (nx, nz) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
            {
                bool Face(int i, int j)
                {
                    int bi = i - nx, bj = j - nz;
                    if (i < 0 || j < 0 || i >= _n || j >= _m || bi < 0 || bj < 0 || bi >= _n || bj >= _m) return false;
                    int k = j * _n + i, b = bj * _n + bi;
                    if (edge) return _walk.What(b) >= PlaceReach.Thing && _walk.What(b) != PlaceReach.Wall && _walk.What(k) < PlaceReach.Thing && (!_nothing[k] || _deck[k]) && Open(i, j, nx, nz);
                    return (_walk.What(b) == PlaceReach.Wall || _screen[b]) && !_screen[k] && _walk.What(k) < PlaceReach.Thing && !_nothing[k];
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
            for (var k = runs.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (runs[k], runs[o]) = (runs[o], runs[k]); }
            return runs;
        }
        private bool[] _screen;

        private void Walls()
        {
            foreach (var run in Faces())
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
                    _own.Clear(); var put = 0; var began = t;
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
                    if (put > 1 && _roomAt[at] < 0 && theme.Awnings > 0 && _r.Chance(theme.Awnings)) Awning(sx + ax * (began + t) / 2 + run.Nx * 0.03f, sz + az * (began + t) / 2 + run.Nz * 0.03f, yaw, run, theme);
                    if (put > 0) Foot(sx + ax * (t - 0.8f) + run.Nx * R(0.6f, 1f), sz + az * (t - 0.8f) + run.Nz * R(0.6f, 1f), theme);
                    t += R(0.3f, 1f) + (1 - theme.Fill) * R(0, 2.2f);
                }
            }
        }

        /// <summary>What gathers at the foot of a scene.</summary>
        private void Foot(float x, float z, Theme theme)
        {
            if (theme.Smalls < 3) return;
            if (_r.Chance(0.5)) { var mark = theme.Marks[_r.Int(0, theme.Marks.Length - 1)]; if (!Dark(mark)) Put(mark, _r.Int(0, Looks - 1), x, z, R(0, 360), theme.Colours, 0, over: true); }
            if (_r.Chance(0.35)) Put(One(theme.Green > 8 ? "weeds|litter" : "litter|bottles"), _r.Int(0, Looks - 1), x + R(-0.6f, 0.6f), z + R(-0.4f, 0.4f), R(0, 360), theme.Colours, 0);
        }

        /// <summary>What was spilt or burnt: only ever where something did it.</summary>
        public static bool Dark(string mark) => mark is "m_stain" or "m_oil" or "m_splash" or "m_soot" or "m_puddle";

        /// <summary>What drips, leaks, smokes or is wrung out leaves its mark under it.</summary>
        private void Traces()
        {
            for (var t = Things.Count - 1; t >= 0; t--)
            {
                var thing = Things[t];
                var (mark, often) = thing.Kind switch
                {
                    "cook" or "brazier" => ("m_soot", 0.8f), "genset" or "wheelset" or "workbench" => ("m_oil", 0.6f), "drums" or "jerrycans" => ("m_oil", 0.2f),
                    "aircon" or "washing" or "washing_wall" or "hose" => ("m_puddle", 0.45f), "pipe_wall" => ("m_puddle", 0.25f), "noodle" or "fish_rack" => ("m_splash", 0.6f), "stall" => ("m_stain", 0.35f), _ => (null, 0f),
                };
                if (mark == null || !_r.Chance(often) || Things.Any(o => o.Kind == mark && (o.X - thing.X) * (o.X - thing.X) + (o.Z - thing.Z) * (o.Z - thing.Z) < 9f)) continue;
                var f = FitOf(thing.Kind, thing.Seed); float lx = (f.X0 + f.X1) / 2 + R(-0.3f, 0.3f), lz = f.Z0 + R(-0.25f, 0.35f);
                Put(mark, _r.Int(0, Looks - 1), thing.X + Px(thing.Yaw, lx, lz), thing.Z + Pz(thing.Yaw, lx, lz), R(0, 360), thing.Colours, 0, over: true);
            }
        }

        /// <summary>Cloth or tin out over what stands at a wall, where the wall is high enough for it and it hangs clear of its ends.</summary>
        private void Awning(float x, float z, float yaw, (int I, int J, int Di, int Dj, int Len, int Nx, int Nz) run, Theme theme)
        {
            foreach (var a in new[] { -1.3f, 0f, 1.3f }) if (Top(x + Px(yaw, a, 0.3f), z + Pz(yaw, a, 0.3f)) < 2.9f) return;
            if (_hung.Any(h => (h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z) < 12f)) return;
            if (Hang("awning", _r.Int(0, Looks - 1), x, z, yaw, theme.Colours)) _hung.Add((x, z));
        }
        private readonly List<(float X, float Z)> _hung = new();

        /// <summary>Puts up what stands on nothing: over people's heads, so no floor is asked for.</summary>
        private bool Hang(string kind, int look, float x, float z, float yaw, int colours)
        {
            var m = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = kind, Seed = look, Colours = colours, Scale = 1 }, m);
            var cell = CellOf(x, z); _tris.TryGetValue(cell, out var used); if (used + m.Triangles > CellTriangles) return false;
            var k = _walk.At(x, z); if (k < 0) return false;
            Things.Add(new DressKit.Thing { Kind = kind, Seed = look, X = x, Y = Floor(k), Z = z, Yaw = yaw, Scale = 1, Colours = colours });
            _tris[cell] = used + m.Triangles; Triangles += m.Triangles;
            foreach (var p in m.Pools) _lamps.Add((x + Px(yaw, p.X, p.Z), z + Pz(yaw, p.X, p.Z)));
            return true;
        }

        /// <summary>How high the wall is at a point (0: none there).</summary>
        private float Top(float x, float z)
        {
            if (_top == null)
            {
                _top = new float[_n * _m];
                foreach (var w in _plan.Walls) if (w.Length > 0.1f) Box((w.Ax + w.Bx) / 2, (w.Az + w.Bz) / 2, w.Length / 2 + 0.3f, 0.45f, k => _top[k] = Math.Max(_top[k], w.Height), (float)(Math.Atan2(w.Az - w.Bz, w.Bx - w.Ax) * 180 / Math.PI));
                foreach (var m in _plan.Masses) Box((m.X0 + m.X1) / 2, (m.Z0 + m.Z1) / 2, (m.X1 - m.X0) / 2, (m.Z1 - m.Z0) / 2, k => _top[k] = Math.Max(_top[k], m.Height));
            }
            var at = _walk.At(x, z); return at < 0 ? 0 : _top[at];
        }
        private float[] _top;

        // --- big rooms ---------------------------------------------------------------------------------------------------

        /// <summary>A hall is lived in by corners: screens, curtains and shelving stand out from its walls, two to four metres of
        /// them, so that what follows has a place of its own to be in, and a lane stays past their ends.</summary>
        private void Bays()
        {
            foreach (var run in Faces())
            {
                var length = run.Len * G; if (length < 5.5f || _outside && _roomAt[run.J * _n + run.I] < 0) continue;
                var theme = At(run.J * _n + run.I); if (theme.Bays.Length == 0) continue;
                var yaw = (float)(Math.Atan2(-run.Nz, run.Nx) * 180 / Math.PI); _own.Clear();
                for (var t = R(2.4f, 3.8f) * theme.BayEvery; t < length - 2f;)
                {
                    int i = run.I + run.Di * (int)(t / G), j = run.J + run.Dj * (int)(t / G), deep = 0;
                    while (deep < 48) { int a = i + run.Nx * deep, b = j + run.Nz * deep; if (a < 0 || b < 0 || a >= _n || b >= _m || _walk.What(b * _n + a) >= PlaceReach.Thing || _nothing[b * _n + a]) break; deep++; }
                    if (deep * G < 4.5f) { t += 1f; continue; }
                    var (x, z) = _walk.Middle(j * _n + i); x -= run.Nx * G / 2; z -= run.Nz * G / 2;
                    var word = One(theme.Bays); var from = 0.04f; var put = 0;
                    for (var n = deep * G > 8f ? _r.Int(1, 2) : 1; n > 0; n--)
                    {
                        var look = _r.Int(0, Looks - 1); var f = FitOf(word, look); var at = from - f.X0;
                        if (!Put(word, look, x + run.Nx * at, z + run.Nz * at, yaw, theme.Colours, 0, across: true)) break;
                        foreach (var s in f.Walked) Turned(x + run.Nx * at, z + run.Nz * at, yaw, s.X - s.Sx / 2, s.Z - s.Sz / 2, s.X + s.Sx / 2, s.Z + s.Sz / 2, k => { _screen[k] = true; return true; });
                        from += f.X1 - f.X0 + 0.02f; put++;
                    }
                    t += put > 0 ? R(3.4f, 5f) * theme.BayEvery : 0.75f;
                }
            }
        }

        // --- hearts --------------------------------------------------------------------------------------------------------

        /// <summary>The most hearts a map has besides the story's own large things.</summary>
        private const int MostHearts = 6;
        /// <summary>What a place has and no other: one large thing the eye knows it by.</summary>
        public static readonly Dictionary<string, string> Landmarks = new() { ["sump"] = "trommel", ["saltpan"] = "trailer", ["windpumps"] = "windpump_down", ["signalhill"] = "big_dish" };
        /// <summary>Those whose landmark stands before whoever comes in, and not at the middle (a hill's heart is its bunker).</summary>
        private static readonly HashSet<string> ByTheWayIn = new() { "signalhill" };

        /// <summary>The one large thing a place gathers round: first where most of the story's people are, then by the others in turn
        /// that have none near. It has floor all round it, faces the people, and is put down before the ways are found.</summary>
        private void Hearts()
        {
            var ruined = Ruined.Contains(_theme); var people = _plan.Markers.Where(m => m.Kind is "npc" or "talk" or "container" or "spawn" || ruined && m.Kind is "spot" or "exit").ToList(); if (people.Count == 0) return;
            // (the middle of them all, which is where the eye goes; then whoever has most company)
            var about = people.Where(m => m.Kind is "npc" or "talk" or "container").ToList(); if (about.Count == 0) about = people;
            var middles = new List<(float X, float Z)> { (about.Average(m => m.X), about.Average(m => m.Z)) };
            middles.AddRange(people.OrderByDescending(m => people.Count(o => (o.X - m.X) * (o.X - m.X) + (o.Z - m.Z) * (o.Z - m.Z) < 81f)).Select(m => (m.X, m.Z)));
            var clear = Away(k => _walk.What(k) >= PlaceReach.Low || _nothing[k] || _noThing[k]);
            // (the story's own large things are hearts already)
            // (the place's own landmark stands first, as near the middle as it goes, whatever of the story's stands about)
            var stand = _plan.Items.Where(i => { var m = PlaceKinds.For(_map, i.Kind, i.Id); return m != null && (m.X1 - m.X0) * (m.Z1 - m.Z0) * m.Scale * m.Scale > 3.5f && Math.Min(m.X1 - m.X0, m.Z1 - m.Z0) * m.Scale > 1.4f && m.Height * m.Scale > 1.8f; }).Select(i => (i.X, i.Z)).ToList(); var had = new Dictionary<string, int>(); var put = 0;
            var like = new List<(string Kind, float X, float Z)>();
            if (Landmarks.TryGetValue(_map, out var own))
            {
                var (x, z) = middles[0]; var at = new List<(float D, int K)>(); var spawn = _plan.Markers.Where(m => m.Kind == "spawn").OrderBy(m => m.Id == "start" ? 0 : 1).FirstOrDefault();
                if (ByTheWayIn.Contains(_map) && spawn != null) { var d = Math.Max(1f, (float)Math.Sqrt((x - spawn.X) * (x - spawn.X) + (z - spawn.Z) * (z - spawn.Z))); (x, z) = (spawn.X + (x - spawn.X) / d * 4.2f, spawn.Z + (z - spawn.Z) / d * 4.2f); } for (var k = 0; k < clear.Length; k++) if (clear[k] > 1.6f && _walk.ZoneAt(k) != 0 && _roomAt[k] < 0 && (k % _n + k / _n) % 2 == 0) { var (a, b) = _walk.Middle(k); at.Add(((a - x) * (a - x) + (b - z) * (b - z), k)); }
                foreach (var (d, k) in at.OrderBy(n => n.D).ThenBy(n => n.K))
                {
                    var (a, b) = _walk.Middle(k); var down = false; if (d > 400f) break;
                    // (its front to where the camera stands, unless that is turned)
                    foreach (var turn in new[] { 18f, 44f, 0f, 62f, -20f, 85f, -45f, -90f }) { _own.Clear(); if (!Put(own, _r.Int(0, Looks - 1), a, b, turn, Themes[_theme].Colours, Around)) continue; down = true; break; }
                    if (down) { stand.Add((a, b)); _middles.Add((a, b)); _hearts.Add((a, b)); put++; break; }
                }
            }
            foreach (var (x, z) in middles)
            {
                var near = new List<(float D, int K)>(); const float Within = 11f; if (put >= MostHearts) break;
                if (stand.Any(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) < 196f)) continue;
                Box(x, z, Within, Within, k => { if (clear[k] < 1.6f || _walk.ZoneAt(k) == 0 || (k % _n + k / _n) % 2 != 0) return; var (a, b) = _walk.Middle(k); near.Add(((a - x) * (a - x) + (b - z) * (b - z), k)); });
                // (first what the place has none of, wherever that fits; then what it has, well away from its like)
                foreach (var (n, k) in new[] { true, false }.SelectMany(fresh => near.OrderBy(n => n.D).ThenBy(n => n.K).Take(260).Select(n => (fresh, n.K))))
                {
                    var theme = At(k); var (a, b) = _walk.Middle(k);
                    if (stand.Any(s => (s.X - a) * (s.X - a) + (s.Z - b) * (s.Z - b) < theme.HeartEvery * theme.HeartEvery)) continue;
                    var inside = _roomAt[k] >= 0; var kinds = inside ? theme.Hall : theme.Heart; if (inside && _plan.Rooms[_roomAt[k]].Tiles * PlacePlan.Tile * PlacePlan.Tile < 60f) continue;
                    var toward = (float)(Math.Atan2(a - x, b - z) * 180 / Math.PI); var square = (float)Math.Round(toward / 90) * 90; var down = false;
                    // (what the place has fewest of first)
                    foreach (var kind in kinds.Distinct().OrderBy(w => had.TryGetValue(w, out var h) ? h : 0))
                    {
                        if (n && had.ContainsKey(kind) || like.Any(l => l.Kind == kind && (l.X - a) * (l.X - a) + (l.Z - b) * (l.Z - b) < (kinds.Length > 1 ? 1800f : 1000f))) continue;
                        foreach (var turn in ruined ? new[] { R(0, 360), R(0, 360) } : new[] { 0f, 180f, 90f, -90f })
                        {
                            _own.Clear(); if (!Put(kind, _r.Int(0, Looks - 1), a, b, ruined ? turn : square + turn + (inside ? 0 : R(-7, 7)), theme.Colours, Around)) continue;
                            had[kind] = had.TryGetValue(kind, out var h) ? h + 1 : 1; like.Add((kind, a, b)); down = true; break;
                        }
                        if (down) break;
                    }
                    if (down) { stand.Add((a, b)); _middles.Add((a, b)); put++; break; }
                }
            }
            // (the middle of them all is open ground with something round it whether or not a thing stands there)
            _hearts.AddRange(stand.Where(s => !_hearts.Contains(s))); if (!ruined && !stand.Any(s => (s.X - middles[0].X) * (s.X - middles[0].X) + (s.Z - middles[0].Z) * (s.Z - middles[0].Z) < 80f)) _hearts.Insert(0, middles[0]);
        }

        // --- scenes --------------------------------------------------------------------------------------------------------

        /// <summary>What goes with the story's own things, so none of them stands by itself in the open: the word for its kind, then what is put by it.</summary>
        private static readonly Dictionary<string, string> With = new()
        {
            ["table"] = "stool stool|crate bottles jars|litter", ["crate"] = "sacks|crate_open cartons|crate_open bucket|bottles", ["barrel"] = "drum jerrycans|bucket m_oil", ["barrel_rust"] = "drum jerrycans|tyre m_oil",
            ["cot"] = "crate|crate_open bottles bags|litter", ["bed"] = "crate|stool bottles jars", ["blanket"] = "crate_open bottles litter", ["machine"] = "tools drum|jerrycans cable m_oil", ["shelf"] = "cartons crate_open litter",
            ["locker"] = "cartons|crate_open bags|litter", ["stove"] = "jars sacks|crate bucket m_soot", ["terminal"] = "stool cable cartons", ["car_wreck"] = "tyre car_door|scrap weeds m_oil", ["tire_pile"] = "tyre drum|scrap", ["tank"] = "pipes|jerrycans drum m_puddle",
            ["campfire"] = "bench|logs stool|crate bottles", ["fire_barrel"] = "bench|crate stool bottles m_soot", ["tent"] = "crate bedroll jerrycans|bucket m_tread", ["sandbags"] = "crate jerrycans|bottles", ["pump"] = "bucket drum m_puddle",
            ["debris"] = "blocks|rubble timbers weeds", ["wagon"] = "crate|sacks sacks m_track", ["chair"] = "crate_open|crate bottles", ["rock"] = "weeds weeds", ["dead_tree"] = "logs|weeds weeds",
        };
        /// <summary>The same in a ruin: what is left of it.</summary>
        private static readonly Dictionary<string, string> Left = new()
        {
            ["table"] = "furniture bottles litter m_stain", ["crate"] = "crate_open timbers|litter", ["cot"] = "mattress|cartons bottles litter", ["bed"] = "mattress|timbers litter", ["shelf"] = "cartons litter crate_open", ["locker"] = "cartons litter", ["terminal"] = "cable litter",
        };

        /// <summary>The story's own things that stand alone get what goes with them, close by.</summary>
        private void Company()
        {
            var fine = Fine;
            foreach (var i in _plan.Items)
            {
                var k = _walk.At(i.X, i.Z); if (k < 0 || _yard[k]) continue; var theme = At(k); var ruined = Ruined.Contains(theme.Id); if ((ruined && Left.TryGetValue(i.Kind, out var words) || With.TryGetValue(i.Kind, out words)) == false) continue;
                if (fine) { if (i.Kind != "table") continue; words = "stool stool planters"; }
                if (_plan.Items.Any(o => o != i && (o.X - i.X) * (o.X - i.X) + (o.Z - i.Z) * (o.Z - i.Z) < 3.2f) || Things.Any(o => !o.Kind.StartsWith("m_", StringComparison.Ordinal) && (o.X - i.X) * (o.X - i.X) + (o.Z - i.Z) * (o.Z - i.Z) < 4f)) continue;
                // (its own floor: what is walked round of it, from its middle out)
                _own.Clear(); var reach = 0.3f; Disc(i.X, i.Z, 1.9f, q => { if (_walk.What(q) is PlaceReach.Thing or PlaceReach.Low) { _own.Add(q); var (a, b) = _walk.Middle(q); reach = Math.Max(reach, (float)Math.Sqrt((a - i.X) * (a - i.X) + (b - i.Z) * (b - i.Z))); } });
                // (what lies on the ground has nothing put down on it)
                var lies = i.Kind == "blanket" ? 0.35f : 0f; if (lies > 0) reach = Math.Max(reach, 0.9f);
                var turn = R(0, 360); var n = 0;
                foreach (var word in words.Split(' '))
                {
                    var kind = One(word); var look = _r.Int(0, Looks - 1);
                    if (kind.StartsWith("m_", StringComparison.Ordinal)) { Put(kind, look, i.X + R(-0.7f, 0.7f), i.Z + R(-0.7f, 0.7f), R(0, 360), theme.Colours, 0, over: true); continue; }
                    var f = FitOf(kind, look); var half = Math.Min(f.X1 - f.X0, f.Z1 - f.Z0) / 2;
                    for (var tries = 0; tries < 14; tries++)
                    {
                        // (all on one side of it or the next: a thing has a front and a back)
                        var a = turn + n * 52f + tries * 25f * (tries % 2 == 0 ? 1 : -1); var d = 0.25f + half + tries / 5 * 0.18f + Math.Min(reach, 0.35f + lies + tries * 0.12f);
                        if (Put(kind, look, i.X + Px(a, 0, d), i.Z + Pz(a, 0, d), ruined ? R(0, 360) : kind is "stool" or "bench" ? a : i.Yaw + (_r.Chance(0.7) ? 0 : 90) + R(-9, 9), theme.Colours, Close)) break;
                    }
                    n++;
                }
                _middles.Add((i.X, i.Z));
            }
        }

        /// <summary>What people do there: a scene of ten things about one, beside a way and facing it, with bare ground to the next.
        /// First those by the ways, then the ground behind them.</summary>
        private void Scenes()
        {
            var clear = Away(k => _walk.What(k) >= PlaceReach.Low || _nothing[k] || _noThing[k] || _used[k] == 2);
            var spots = new List<int>();
            for (var j = 2; j < _m; j += 2) for (var i = 2; i < _n; i += 2) { var k = j * _n + i; if (clear[k] >= Close && _walk.ZoneAt(k) != 0) spots.Add(k); }
            for (var k = spots.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (spots[k], spots[o]) = (spots[o], spots[k]); }
            foreach (var near in new[] { true, false })
                foreach (var spot in spots)
                {
                    if (near && (_toWay[spot] < 1.7f || _toWay[spot] > 3.6f)) continue;
                    var (x, z) = _walk.Middle(spot); var theme = At(spot); var least = theme.Apart * (_roomAt[spot] >= 0 ? 1.45f : Ruined.Contains(theme.Id) ? 2.9f : 1.4f); if (Worked(spot) && (_roomAt[spot] < 0 || _open || _grouped.Contains(_roomAt[spot]))) continue;   // (worked ground instead)
                    if (!Settled(spot, theme)) continue;
                    if (theme.Scenes.Length == 0 || _middles.Any(m => (m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z) < least * least)) continue;
                    if (Scene(spot, theme)) _middles.Add((x, z));
                }
        }

        /// <summary>Whether people have settled on this bit of open ground: things gather about where people are and in some parts
        /// besides, and leave whole yards of it bare (a market or a back street is full of them, a field is not). Inside,
        /// everywhere.</summary>
        private bool Settled(int k, Theme theme)
        {
            if (_roomAt[k] >= 0 || !_outside && _city == null) return true;
            _life ??= Life();
            var (x, z) = _walk.Middle(k); var s = 0.7f * Smooth(x / 15f, z / 15f, _seed + 71) + 0.3f * Smooth(x / 6f, z / 6f, _seed + 72) + (Ruined.Contains(theme.Id) ? 0 : 0.34f * Math.Max(0, 1.25f - _life[k] / 8f) - 0.06f);
            return s > (theme.Id is "market" or "slum" ? 0.32f : theme.Id is "street" or "docks" or "shelter" or "works" ? 0.4f : 0.47f);
        }

        /// <summary>Metres to where somebody of the story stands, sits or keeps something.</summary>
        private float[] Life()
        {
            var on = new HashSet<int>();
            foreach (var m in _plan.Markers) if (m.Kind is "npc" or "talk" or "seat" or "fire" or "spot" or "container") { var k = _walk.At(m.X, m.Z); if (k >= 0) on.Add(k); }
            return Away(on.Contains);
        }
        private float[] _life;

        /// <summary>Half the sides of a thing's box, and its middle from where it is put.</summary>
        private static (float Hx, float Hz, float Cx, float Cz) Size(Fit f) => ((f.X1 - f.X0) / 2, (f.Z1 - f.Z0) / 2, (f.X0 + f.X1) / 2, (f.Z0 + f.Z1) / 2);

        /// <summary>How far apart two boxes' middles are when they touch, one from the other at an angle, turned to it by so much.</summary>
        private static float Touch(Fit a, Fit b, float angle, float turned)
        {
            var (ax, az, _, _) = Size(a); var (bx, bz, _, _) = Size(b); double t = turned * Math.PI / 180, g = angle * Math.PI / 180;
            double x = Math.Abs(Math.Cos(t)) * bx + Math.Abs(Math.Sin(t)) * bz + ax, z = Math.Abs(Math.Sin(t)) * bx + Math.Abs(Math.Cos(t)) * bz + az;
            return (float)Math.Min(x / Math.Max(1e-4, Math.Abs(Math.Sin(g))), z / Math.Max(1e-4, Math.Abs(Math.Cos(g))));
        }

        // (from a thing's back round to its front, which is 180: where goods stand by it, where people sit)
        private static readonly float[] Beside = { 90, -90, 40, -40, 0, 125, -125 }, Before = { 180, 150, -150, 90, -90 }, AboutIt = { 125, -125, 60, -60, 180, 0 }, AtTable = { 180, 0, 90, -90 };

        private bool Scene(int spot, Theme theme)
        {
            // (the first of the deck there is room for; one about a mat on the floor only where there is none for the others)
            for (var n = 0; n < Math.Min(5, theme.Scenes.Length); n++)
            {
                var scene = Deal(theme, theme.Scenes, 2); var flat = scene.StartsWith("mat;", StringComparison.Ordinal);
                if ((!flat || n > 2) && Scene(spot, theme, scene)) return true;
                _decks[(theme.Id, 2)].Insert(0, scene);
            }
            return false;
        }

        private bool Scene(int spot, Theme theme, string scene)
        {
            var (x, z) = _walk.Middle(spot); var ruined = Ruined.Contains(theme.Id);
            var parts = scene.Split(';'); var hero = One(parts[0].Trim()); var look = _r.Int(0, Looks - 1); var first = FitOf(hero, look);
            var inside = _roomAt[spot] >= 0; var yaw = ruined ? R(0, 360) : inside ? (float)Math.Round(Facing(spot) / 90 + 1e-3) * 90 + R(-4, 4) : Facing(spot) + R(-9, 9);
            _own.Clear();
            if (!Put(hero, look, x, z, yaw, theme.Colours, Close)) return false;
            var stand = new List<(float X, float Z, float Yaw, Fit F)> { (x, z, yaw, first) };
            bool By((float X, float Z, float Yaw, Fit F) to, string kind, float angle, float turned, float more)
            {
                var o = _r.Int(0, Looks - 1); var f = FitOf(kind, o); var (_, _, cx, cz) = Size(to.F); var (_, _, bx, bz) = Size(f);
                var d = Touch(to.F, f, angle, turned) + more; var own = to.Yaw + turned;
                float lx = cx + d * (float)Math.Sin(angle * Math.PI / 180), lz = cz + d * (float)Math.Cos(angle * Math.PI / 180);
                float px = to.X + Px(to.Yaw, lx, lz) - Px(own, bx, bz), pz = to.Z + Pz(to.Yaw, lx, lz) - Pz(own, bx, bz);
                if (!Put(kind, o, px, pz, own, theme.Colours, Close)) return false;
                stand.Add((px, pz, own, f)); return true;
            }
            var mirror = _r.Chance(0.5) ? 1 : -1; var next = 0;
            foreach (var word in parts[1].Trim().Split(' '))
            {
                var kind = One(word); var sits = kind is "bench" or "stool" or "bedroll" or "mattress";
                var where = !sits ? Beside : hero is "table" or "parasol" or "mat" ? AtTable : hero is "brazier" or "spool" ? AboutIt : hero is "noodle" ? Before : Beside;
                var done = false;
                for (var n = 0; n < where.Length && !done; n++)
                    foreach (var more in new[] { 0.04f, 0.22f, 0.5f })
                    {
                        var angle = where[(n + next) % where.Length] * mirror + R(-8, 8);
                        // (goods stand square to it or across, seats face it, wreckage lies as it fell)
                        var turned = ruined ? R(0, 360) : sits && where != Beside ? angle : (_r.Chance(0.75) ? 0 : 90) + R(-7, 7);
                        if (By(stand[0], kind, angle, turned, sits && hero is "brazier" ? more + 0.3f : more)) { done = true; break; }
                    }
                next++;
            }
            var large = stand.Count;
            foreach (var word in parts[2].Trim().Split(' '))
                for (var n = 0; n < 7; n++)
                    if (By(stand[_r.Int(0, large - 1)], One(word), R(0, 360), R(0, 360), R(0.02f, 0.4f))) break;
            foreach (var word in parts[3].Trim().Split(' '))
                Put(One(word), _r.Int(0, Looks - 1), x + Px(yaw, R(-1f, 1f), R(-1.5f, 0.5f)), z + Pz(yaw, R(-1f, 1f), R(-1.5f, 0.5f)), R(0, 360), theme.Colours, 0, over: true);
            return true;
        }

        // --- overhead ------------------------------------------------------------------------------------------------------

        /// <summary>What is strung over a street, a yard or a hall, from one wall to the other: wires, washing, flags, lamps, pipes.
        /// Not in rooms with a roof on: it is off, with all under it, while anybody is in them.</summary>
        private void Overhead()
        {
            var theme = Themes[_theme]; if (theme.OverEvery <= 0) return;
            var strung = _below && !_hangs ? theme.Over + "|span_lamps|span_lamps" : theme.Over;   // (a street with a deck for its sky is lit from its wires)
            var all = new List<(float X, float Z, float Long, bool AlongX)>();
            for (var j = 1; j < _m; j += 3)
                for (var i = 1; i < _n; i += 3)
                {
                    var k = j * _n + i; if (_walk.What(k) >= PlaceReach.Thing || _roomAt[k] >= 0 && !_open) continue;
                    foreach (var alongX in new[] { true, false })
                    {
                        int di = alongX ? 1 : 0, dj = alongX ? 0 : 1, a = 0, b = 0; const int Most = 62;
                        bool Open(int s) { int p = i + di * s, q = j + dj * s; return p >= 0 && q >= 0 && p < _n && q < _m && _walk.What(q * _n + p) != PlaceReach.Wall && (_open || _roomAt[q * _n + p] < 0); }
                        while (a < Most && Open(a + 1)) a++; while (b < Most && Open(-b - 1)) b++;
                        // (once for each line, from its middle)
                        if (Math.Abs(a - b) > 1 || a + b + 1 < 14 || a + b + 1 > Most) continue;
                        var (x, z) = _walk.Middle(k); x += di * (a - b) * G / 2; z += dj * (a - b) * G / 2; var half = (a + b + 1) * G / 2 + 0.2f;
                        if (Top(x + di * half, z + dj * half) < 2.9f || Top(x - di * half, z - dj * half) < 2.9f) continue;
                        all.Add((x, z, (a + b + 1) * G, alongX));
                    }
                }
            for (var k = all.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (all[k], all[o]) = (all[o], all[k]); }
            var up = new List<(float X, float Z)>();
            foreach (var (x, z, l, alongX) in all)
            {
                if (up.Any(u => (u.X - x) * (u.X - x) + (u.Z - z) * (u.Z - z) < theme.OverEvery * theme.OverEvery)) continue;
                if (Hang(One(strung), _r.Int(0, Looks - 1), x, z, alongX ? 0 : 90, DressKit.Long(theme.Colours, (float)Math.Ceiling(l * 2) / 2))) up.Add((x, z));
            }
            // and where no second wall is in reach, to a post, or between two
            var free = new List<int>();
            for (var k = 0; k < _used.Length; k++) if (_toWay[k] > WayHalf + 0.2f && _toWay[k] < 6f && _used[k] == 0 && !_nothing[k] && _roomAt[k] < 0 && _walk.What(k) <= PlaceReach.Floor && _walk.ZoneAt(k) != 0) free.Add(k);
            for (var n = Math.Min(free.Count, 900); n > 0; n--)
            {
                var k = free[_r.Int(0, free.Count - 1)]; var (x, z) = _walk.Middle(k); var side = _r.Int(0, 3); int di = side == 0 ? 1 : side == 1 ? -1 : 0, dj = side == 2 ? 1 : side == 3 ? -1 : 0;
                if (up.Any(u => (u.X - x) * (u.X - x) + (u.Z - z) * (u.Z - z) < theme.OverEvery * theme.OverEvery * 1.3f)) continue;
                int i = k % _n, j = k / _n, s = 1; bool wall = false; var most = _r.Int(20, 32);
                for (; s <= most; s++) { int p = i + di * s, q = j + dj * s; if (p < 0 || q < 0 || p >= _n || q >= _m || _roomAt[q * _n + p] >= 0) break; if (_walk.What(q * _n + p) == PlaceReach.Wall) { wall = true; break; } }
                if (wall ? s < 15 : s <= most) continue;
                var l = wall ? (s - 0.5f) * G + 0.15f : most * G; float ex = x + di * l, ez = z + dj * l;
                if (wall ? Top(ex, ez) < 2.9f : _walk.At(ex, ez) < 0 || _noSolid[_walk.At(ex, ez)]) continue;
                var half = (float)Math.Round(l * 2) / 4; _own.Clear();
                // (both posts or neither, and none without its line)
                int one = _r.Int(0, Looks - 1), two = _r.Int(0, Looks - 1); float fx = x + di * half * 2, fz = z + dj * half * 2;
                if (!Put("post", one, x, z, 0, theme.Colours, 0.7f, dry: true) || !wall && !Put("post", two, fx, fz, 0, theme.Colours, 0.7f, dry: true)) continue;
                if (!Hang(One(strung == "span_pipe" ? "span_cable" : strung.Replace("|span_pipe", "").Replace("span_pipe|", "")), _r.Int(0, Looks - 1), x + di * half, z + dj * half, di != 0 ? 0 : 90, DressKit.Long(theme.Colours, half * 2))) continue;
                Put("post", one, x, z, 0, theme.Colours, 0.7f); if (!wall) Put("post", two, fx, fz, 0, theme.Colours, 0.7f);
                up.Add((x + di * half, z + dj * half));
            }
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
            // (what fell lies at the foot of what it fell from, and what was thrown out by what else was: the open ground of a ruin is left open)
            var foot = Away(k => _walk.What(k) == PlaceReach.Wall); var told = _middles.ToArray();
            foreach (var spot in spots)
            {
                var (x, z) = _walk.Middle(spot); var theme = At(spot); var least = theme.Apart * apart * (_roomAt[spot] < 0 && Ruined.Contains(theme.Id) ? 1.1f : 1f);
                if (Ruined.Contains(theme.Id) && foot[spot] > 2.8f && !told.Any(m => (m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z) < 30f)) continue; if (Worked(spot) && (_roomAt[spot] < 0 || _open || _grouped.Contains(_roomAt[spot]))) continue;
                if (!Settled(spot, theme)) continue;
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

        private static bool Paved(string floor) => floor is "concrete" or "tile" or "metal" or "asphalt" or "brick";

        /// <summary>Where one surface of the ground meets another: neither ends in a ruled line. What the wind moves lies over it, and
        /// weeds stand in the joint.</summary>
        private void Edges()
        {
            var theme = Themes[_theme]; if (theme.Smalls < 3) return;
            void Edge(int t, int o, float x, float z, bool alongX)
            {
                if (_plan.RoomAt[t] >= 0 || _plan.RoomAt[o] >= 0 || _plan.Ground[t] == null || _plan.Ground[o] == null || _plan.Ground[t] == _plan.Ground[o]) return;
                // (paving ends in a kerb where nobody walks over it, sunk on the ways, and has given way in places)
                bool a = Paved(_plan.Ground[t]), b = Paved(_plan.Ground[o]); var yaw = (alongX ? 0 : 90) + (_r.Chance(0.5) ? 180 : 0); var k = _walk.At(x, z);
                if ((a || b) && k >= 0)
                {
                    var c = _r.Next(); var gone = Ruined.Contains(_theme);
                    var kind = _toWay[k] < 1.1f ? c < 0.7 ? "kerb_worn" : null : a && b && c < 0.35 ? null : c < (gone ? 0.36 : 0.72) ? "kerb" : c < (gone ? 0.8 : 0.93) ? "edge_broken" : "kerb_worn";
                    if (kind != null) Put(kind, _r.Int(0, Looks - 1), x, z, yaw, theme.Colours, 0);
                }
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
                Solids.Clear(); Array.Clear(_used, 0, _used.Length); Array.Clear(_shut, 0, _shut.Length); _shutBy = 0;
                foreach (var p in Posts()) Round(p);
                foreach (var thing in Things)
                {
                    var f = FitOf(thing.Kind, thing.Seed); var id = thing;
                    if (!f.Flat) Turned(id.X, id.Z, id.Yaw, f.X0, f.Z0, f.X1, f.Z1, k => { if (_used[k] == 0) _used[k] = 1; return true; });
                    Walked(id, f);
                }
            }
        }

        /// <summary>A thing's own box where the thing stands.</summary>
        private static DressKit.Solid Placed(in DressKit.Thing t, DressKit.Solid s)
        {
            float x = t.X + Px(t.Yaw, s.X, s.Z), z = t.Z + Pz(t.Yaw, s.X, s.Z);
            s.X = x; s.Z = z; s.Y += t.Y; s.Yaw += t.Yaw;
            return s;
        }

        /// <summary>The floor nobody can stand on any more, how much of it, and how much there was.</summary>
        private readonly bool[] _shut; private int _shutBy; private readonly int _openAll;
        public bool Shut(int k) => _shut[k];

        /// <summary>Marks what of a thing is walked round.</summary>
        private void Walked(in DressKit.Thing t, Fit f)
        {
            foreach (var s in f.Walked) Round(Placed(t, s));
        }

        private void Round(DressKit.Solid w)
        {
            Solids.Add(w);
            Turned(w.X, w.Z, w.Yaw, -w.Sx / 2, -w.Sz / 2, w.Sx / 2, w.Sz / 2, k => { _used[k] = 2; _own.Add(k); return true; });
            const float P = PlaceReach.Radius - 0.05f;
            Turned(w.X, w.Z, w.Yaw, -w.Sx / 2 - P, -w.Sz / 2 - P, w.Sx / 2 + P, w.Sz / 2 + P, k => { if (!_shut[k] && _walk.ZoneAt(k) != 0) { _shut[k] = true; _shutBy++; } return true; });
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
                if ((Worked(k) || _roomAt[k] < 0 || _open) && wall[k] > 0.8f && things[k] > 0.7f) continue;   // (open ground is left empty)
                var by = Math.Max(1f - Math.Min(1f, wall[k] / 2.2f), 0.9f - Math.Min(0.9f, things[k] / 1.8f)) + (Settled(k, theme) ? 0.05f : 0.004f); var patch = Patch(x, z, 5.5f, 11); patch = patch * patch * 2.6f;
                // (0.55 tries a square metre: a hundred square metres get what the theme says)
                if (!_r.Chance(theme.Smalls / 55f * by * patch * 4f)) continue; var kind = theme.Small[_r.Int(0, theme.Small.Length - 1)]; var look = _r.Int(0, Looks - 1);
                // (what is walked round needs its floor about it, so it would always stand alone: only a closed room has it so)
                if ((Worked(k) || _roomAt[k] < 0 || _open) && FitOf(kind, look).Walked.Length > 0) continue;
                Put(kind, look, x, z, R(0, 360), theme.Colours, Around);
            }
            for (var n = (int)(area * 0.8f); n > 0; n--)
            {
                var k = free[_r.Int(0, free.Count - 1)]; var theme = At(k); if (theme.Green <= 0) continue;
                var (x, z) = _walk.Middle(k); x += R(-0.12f, 0.12f); z += R(-0.12f, 0.12f);
                var by = 1.5f * Math.Max(0, 1f - wall[k] / 1.1f) + 0.5f * Math.Max(0, 1f - things[k] / 1.2f) + 0.22f; var patch = Patch(x, z, 4f, 23); patch = patch * patch * 2.6f;
                var worn = Math.Min(1f, _toWay[k] / 1.4f); var open = wall[k] > 1.1f && things[k] > 1.2f; if (open) patch *= patch * 0.62f;   // (in the open it grows in patches, and nothing between them)
                if (_r.Chance(theme.Green / 80f * by * patch * worn * 3.4f)) Put(theme.Green > 14 && patch > 1.1f && _r.Chance(0.3) ? "shrub" : "weeds", _r.Int(0, Looks - 1), x, z, R(0, 360), theme.Colours, 0);
            }
            var signs = new List<(string Kind, float X, float Z)>();
            for (var n = (int)(area * 0.3f); n > 0; n--)
            {
                var k = free[_r.Int(0, free.Count - 1)]; var theme = At(k); if (theme.Marks.Length == 0) continue;
                var patch = Patch(_walk.Middle(k).X, _walk.Middle(k).Z, 7f, 37); if (wall[k] > 1.5f && things[k] > 1.2f) patch *= patch * 1.3f;
                if (!_r.Chance(theme.Marked / 30f * patch * 3f)) continue;
                var kind = theme.Marks[_r.Int(0, theme.Marks.Length - 1)]; var (x, z) = _walk.Middle(k); if (Dark(kind)) continue;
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
            // the map's own lights: what each throws on the floor round it (a point light alone shows on a merged ground only where it is
            // one of the nearest four)
            foreach (var l in _plan.Lamps)
            {
                _lamps.Add((l.X, l.Z)); var k = _walk.At(l.X, l.Z); if (k < 0) continue;
                var tint = new Rgb((l.Color >> 16 & 255) / 255f, (l.Color >> 8 & 255) / 255f, (l.Color & 255) / 255f);
                // (what is not the colour of a screen or a sign, and comes from nothing that stands there, is a lamp somebody hung)
                var hung = _hangs && Math.Min(tint.R, Math.Min(tint.G, tint.B)) > 0.4f && !_plan.Items.Any(i => (i.X - l.X) * (i.X - l.X) + (i.Z - l.Z) * (i.Z - l.Z) < 0.8f);
                Things.Add(new DressKit.Thing { Kind = hung ? "hung_light" : "glow", Seed = DressKit.GlowOf(tint, l.Range * 0.35f), X = l.X, Y = Floor(k), Z = l.Z, Scale = 1, Colours = Themes[_theme].Colours });
            }
            Neon(); if (Themes[_theme].Lamp != null) HangLamps();
            // along the ways, from what is trodden most: beside them, where the next lamp is too far off
            var beside = new List<int>();
            for (var k = 0; k < _toWay.Length; k++) if (_toWay[k] > WayHalf && _toWay[k] < WayHalf + 0.75f && _walk.What(k) <= PlaceReach.Floor && !_nothing[k] && _used[k] == 0) beside.Add(k);
            for (var k = beside.Count - 1; k > 0; k--) { var o = _r.Int(0, k); (beside[k], beside[o]) = (beside[o], beside[k]); }
            _own.Clear();
            foreach (var k in beside)
            {
                // (under the ground where nobody lives, something still burns or the roof has a hole in it)
                var theme = Themes[_theme]; if (!Lit) return; var left = theme.Lamp == null;
                var (x, z) = _walk.Middle(k); var room = _roomAt[k] >= 0 && !left; var every = left ? 6.6f : room || _below ? theme.LampEvery * 0.7f : theme.LampEvery;
                if (_lamps.Any(l => (l.X - x) * (l.X - x) + (l.Z - z) * (l.Z - z) < every * every)) continue;
                Put(room ? "lantern" : theme.Lamp ?? One("beacon|beacon|shaft"), _r.Int(0, Looks - 1), x, z, Facing(k), theme.Colours, Around);
            }
            Seen(true); Seen(false);
        }

        /// <summary>In rooms under the ground a lamp hangs where somebody would have hung one: over whoever has a post there, over a bed, a
        /// table, a bench to work at, inside the door; and where people live, over the ways as far as one lamp's light goes. It takes no floor.</summary>
        private void HangLamps()
        {
            if (!_hangs) return; var theme = Themes[_theme];
            void One(float x, float z, float apart)
            {
                var k = _walk.At(x, z); if (k < 0 || _nothing[k] && !_yard[k] || _walk.What(k) >= PlaceReach.Wall || _lamps.Any(l => (l.X - x) * (l.X - x) + (l.Z - z) * (l.Z - z) < apart * apart)) return;
                var look = _r.Int(0, Looks - 1); var t = FitOf("hung_lamp", look).Triangles; _tris.TryGetValue(CellOf(x, z), out var used); if (used + t > CellTriangles) return;
                Things.Add(new DressKit.Thing { Kind = "hung_lamp", Seed = look, X = x, Y = Floor(k), Z = z, Yaw = _r.Int(0, 3) * 90 + R(-6, 6), Scale = 1, Colours = theme.Colours });
                _tris[CellOf(x, z)] = used + t; Triangles += t; _lamps.Add((x, z));
            }
            foreach (var m in _plan.Markers.Where(m => m.Kind is "npc" or "talk").OrderBy(m => m.X).ThenBy(m => m.Z)) One(m.X, m.Z, 4.4f);
            foreach (var t in Things.Where(t => t.Kind is "table" or "workbench" or "bunk" or "cot" or "desk" or "mattress" or "cook").ToList()) One(t.X, t.Z, 5f);
            foreach (var m in _plan.Markers.Where(m => m.Kind is "spawn" or "exit").OrderBy(m => m.X).ThenBy(m => m.Z)) One(m.X, m.Z, 5f);
            if (theme.Lamp == null) return;
            var on = Enumerable.Range(0, _toWay.Length).Where(k => _toWay[k] < 0.3f).ToArray(); for (var k = on.Length - 1; k > 0; k--) { var o = _r.Int(0, k); (on[k], on[o]) = (on[o], on[k]); }
            foreach (var k in on) { var (x, z) = _walk.Middle(k); One(x, z, 6.4f); }
        }

        /// <summary>Where one comes in, and where the people are, there are never fewer than three lights in view, five in a city: what is short of it is put where
        /// it is darkest there; at the end (<paramref name="low"/>) only what nobody walks round, so nothing is shut off by it.</summary>
        private void Seen(bool arrival, bool low = false)
        {
            if (!Lit || !_plan.Markers.Any(m => m.Kind == "spawn")) return; var frame = Frame(arrival); var theme = Themes[_theme]; var lights = new List<(float X, float Z)>();
            void Count(DressKit.Thing t)
            {
                if (FitOf(t.Kind, t.Seed).Lamps == 0 && !t.Kind.StartsWith("span", StringComparison.Ordinal)) return; var m = new DressKit.Made(); DressKit.Make(t, m);
                foreach (var p in m.Pools) if (frame(p.X, p.Y, p.Z) && !lights.Any(o => (o.X - p.X) * (o.X - p.X) + (o.Z - p.Z) * (o.Z - p.Z) < 6f)) lights.Add((p.X, p.Z));
            }
            foreach (var t in Things) Count(t);
            var least = _city != null ? 5 : 3; if (lights.Count >= least) return;
            // (in the frame with a metre to spare, a lamp's height up)
            var free = new List<int>(); for (var k = 0; k < _used.Length; k++) { if ((k % _n + k / _n) % 2 != 0 || _used[k] != 0 || _nothing[k] && !_deck[k] || _walk.What(k) > PlaceReach.Low) continue; var (x, z) = _walk.Middle(k); if (frame(x - 1, 1.7f, z - 1) && frame(x + 1, 1.7f, z + 1) && frame(x + 1, 1.7f, z - 1) && frame(x - 1, 1.7f, z + 1) && frame(x, 2.9f, z)) free.Add(k); }
            for (var tries = 0; lights.Count < least && free.Count > 0 && tries < 6; tries++)
            {
                // (the darkest first; of two alike the one by a way)
                var done = false;
                foreach (var k in free.OrderByDescending(k => { var (x, z) = _walk.Middle(k); return Math.Min(7f, lights.Select(l => (float)Math.Sqrt((l.X - x) * (l.X - x) + (l.Z - z) * (l.Z - z))).DefaultIfEmpty(5f).Min()) - 0.5f * Math.Abs(_toWay[k] - WayHalf - 0.5f); }).ThenBy(k => k))
                {
                    var (x, z) = _walk.Middle(k); if (lights.Any(l => (l.X - x) * (l.X - x) + (l.Z - z) * (l.Z - z) < 6.5f)) continue;   // (those by a light are the last but for the ways' part in the order)
                    _own.Clear(); var was = Things.Count; var room = _roomAt[k] >= 0 && theme.Lamp != null; var look = _r.Int(0, Looks - 1); if (low && theme.Lamp == null) while (look < Looks - 1 && FitOf("beacon", look).Walked.Length > 0) look++;
                    if (low && theme.Lamp != null || !Put(room ? "lantern" : theme.Lamp ?? "beacon", look, x, z, Facing(k), theme.Colours, Close))
                        if (theme.Lamp == null || !Put("lantern", look, x, z, Facing(k), theme.Colours, 0, edge: true)) continue;   // (no room for a post: one set down on the ground)
                    Count(Things[was]); done = true; free.Remove(k); break;   // (a post's light may fall out of the frame: then one more)
                }
                if (!done) break;
            }
        }

        /// <summary>What a view of a place shows, as the game's camera first stands there: where one comes in, looking to its people, and over the
        /// people themselves (Tests PlacesPlayTests takes the same two; a lens of 28 degrees, 16:9).</summary>
        public Func<float, float, float, bool> Frame(bool arrival) => Frame(_plan, _city, arrival);
        public static Func<float, float, float, bool> Frame(PlacePlan plan, CityKit.City city, bool arrival)
        {
            var spawn = plan.Markers.FirstOrDefault(m => m.Kind == "spawn" && m.Id == "start") ?? plan.Markers.First(m => m.Kind == "spawn"); var life = plan.Markers.Where(m => m.Kind is "npc" or "talk" or "container").ToList();
            float hx = life.Count > 0 ? life.Average(m => m.X) : 0, hz = life.Count > 0 ? life.Average(m => m.Z) : 0; double dx = hx - spawn.X, dz = hz - spawn.Z;
            double yaw = (arrival ? PlaceSight.Open(PlaceSight.Shut(plan, city, spawn.X, spawn.Z), (dx * dx + dz * dz > 16 ? Math.Atan2(dx, dz) * 180 / Math.PI : 30) + 20) : 30) * Math.PI / 180, pitch = (arrival ? 50 : 55) * Math.PI / 180, far = arrival ? 20 : 26, half = Math.Tan(14 * Math.PI / 180);
            double fx = Math.Sin(yaw) * Math.Cos(pitch), fy = -Math.Sin(pitch), fz = Math.Cos(yaw) * Math.Cos(pitch), rx = Math.Cos(yaw), rz = -Math.Sin(yaw), ux = Math.Sin(yaw) * Math.Sin(pitch), uy = Math.Cos(pitch), uz = Math.Cos(yaw) * Math.Sin(pitch);
            double ex = (arrival ? spawn.X : hx) - fx * far, ey = 1.2 - fy * far, ez = (arrival ? spawn.Z : hz) - fz * far;
            return (x, y, z) => { double qx = x - ex, qy = y - ey, qz = z - ez, d = qx * fx + qy * fy + qz * fz; return d > 1 && Math.Abs(qx * rx + qz * rz) < d * half * 16 / 9 && Math.Abs(qx * ux + qy * uy + qz * uz) < d * half; };
        }
    }
}
