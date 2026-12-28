using System;

namespace SecondFace.Core.World
{
    public static partial class DressKit
    {
        /// <summary>Every kind of thing the kit makes.</summary>
        public static readonly string[] Kinds =
        {
            "crate", "crate_open", "cartons", "sacks", "jars", "drum", "drums", "jerrycans", "bucket", "bottles", "bottle_crate", "pallet", "pallet_load", "planks", "planks_lean", "sheets_lean", "pipes",
            "tyres", "tyre", "spool", "bricks", "rubble", "rubble_big", "slab", "timbers", "scrap", "cable", "pipe_wall", "hose", "tarp", "lean_to", "stall", "table", "bench", "stool", "mattress", "bedroll",
            "mat", "washing", "washing_wall", "signboard", "a_sign", "jersey", "barrier", "cone", "bags", "litter", "weeds", "weeds_line", "shrub", "sandbags", "handcart", "brazier", "lantern", "bulbs", "neon_stand",
            "genset", "aircon", "pole_down", "door_lean", "furniture", "shelf", "locker", "fish_rack", "nets", "crab_pots", "boat", "logs", "chopping", "sleepers", "rails", "wheelset", "ore", "mine_tub",
            "solar", "dish", "desk", "monitors", "planters", "bed_garden", "vines", "stakes", "car_door", "parasol", "noodle", "racks", "bedding", "tools", "gravel", "pit_props", "trolley", "roof_down", "screen_down",
            "pole_lamp", "tube_lamp", "window_adobe", "window_brick", "window_wood", "window_concrete", "window_scrap", "window_metal", "glow", "hung_lamp", "hung_light",
            "kerb", "kerb_worn", "edge_broken", "cook", "workbench", "bunk", "partition", "curtain", "rack_row", "post", "awning", "span_cable", "span_cloth", "span_flags", "span_lamps", "span_pipe",
            // (what lies on the ground alone: one mark each)
            "m_stain", "m_oil", "m_soot", "m_puddle", "m_cracks", "m_drift", "m_gravel", "m_stripes", "m_arrow", "m_number", "m_leaves", "m_splash", "m_track", "m_tread", "m_moss",
            // (in the place of the kits' own: DressKit.Props)
            "tent", "cot", "blanket", "porch_door", "porch_bench", "porch_store", "door_awning",
            // (what a place gathers round: DressKit.Hearts)
            "bus", "water_tower", "long_table", "hoist", "basin", "car_wreck",
            // (worked ground, quays, the rich quarter: DressKit.Pitches)
            "canopy", "bollard", "trough", "lounge", "lamp_fine", "pergola",
            // (a place's own landmark, and what says what a ruin was: DressKit.Wrecks)
            "trailer", "trommel", "forecourt", "tractor", "school_desks", "saw_bench", "pump_set", "sign_down", "windpump_down", "big_dish",
            // (blocks where no brick was ever laid; what still gives light where nobody keeps a lamp; the middle of a deck and of a rich court)
            "blocks", "beacon", "shaft", "mast", "fountain",
            // (in the place of a named prop's model: PlaceKinds.MadeOf)
            "recliner", "bike", "crane_arm", "pumps", "inverter",
            "book_table", "hatch_shut", "hatch_hand", "hatch_open", "round_door", "white_arch", "gantry", "trunk_cab", "cable_trunk", "hopper", "renderer", "hook_board",
            "drawer_wall", "cold_drawers", "brass_slot", "lectern", "orange_tree", "lens_lamp", "station_clock", "drum_tower", "cable_tower", "cairn_pole", "cairn_small",
            "grave", "open_graves", "survey", "horn_speaker", "valve_wheel", "lever_bank", "gauge_panel", "crank_gen", "snare", "mast_head", "lattice_down", "big_stump",
            "bell_post", "flag_pole", "drain", "slate_post", "cage_ladder", "weighbridge", "door_counter", "drum_stove", "buggy", "buggy_long", "car_cloth", "lorry", "lorry_down", "tent_grey", "camp_fly", "portraits",
        };

        private sealed partial class Maker
        {
            public void Run(string kind)
            {
                switch (kind)
                {
                    case "blocks": Blocks(); break;
                    case "beacon": Beacon(); break;
                    case "shaft": Shaft(); break;
                    case "mast": Mast(); break;
                    case "fountain": Fountain(); break;
                    case "tent": Tent(); break;
                    case "cot": Cot(); break;
                    case "blanket": Blanket(); break;
                    case "recliner": Recliner(); break;
                    case "bike": Bike(); break;
                    case "crane_arm": CraneArm(); break;
                    case "pumps": PumpSet(true); break;
                    case "inverter": Inverter(); break;
                    case "book_table": BookTable(); break;
                    case "hatch_shut": HatchShut(); break;
                    case "hatch_hand": HatchHand(); break;
                    case "hatch_open": HatchOpen(); break;
                    case "round_door": RoundDoor(); break;
                    case "white_arch": WhiteArch(); break;
                    case "gantry": Gantry(); break;
                    case "trunk_cab": TrunkCab(); break;
                    case "cable_trunk": CableTrunk(); break;
                    case "hopper": Hopper(); break;
                    case "renderer": Renderer(); break;
                    case "hook_board": HookBoard(); break;
                    case "drawer_wall": DrawerWall(); break;
                    case "cold_drawers": ColdDrawers(); break;
                    case "brass_slot": BrassSlot(); break;
                    case "lectern": Lectern(); break;
                    case "orange_tree": OrangeTree(); break;
                    case "lens_lamp": LensLamp(); break;
                    case "station_clock": StationClock(); break;
                    case "drum_tower": DrumTower(); break;
                    case "cable_tower": CableTower(); break;
                    case "cairn_pole": CairnPole(); break;
                    case "cairn_small": CairnSmall(); break;
                    case "grave": Grave(); break;
                    case "open_graves": OpenGraves(); break;
                    case "survey": Survey(); break;
                    case "horn_speaker": HornSpeaker(); break;
                    case "valve_wheel": ValveWheel(); break;
                    case "lever_bank": LeverBank(); break;
                    case "gauge_panel": GaugePanel(); break;
                    case "crank_gen": CrankGen(); break;
                    case "snare": Snare(); break;
                    case "mast_head": MastHead(); break;
                    case "lattice_down": LatticeDown(); break;
                    case "big_stump": BigStump(); break;
                    case "bell_post": BellPost(); break;
                    case "flag_pole": FlagPole(); break;
                    case "drain": Drain(); break;
                    case "slate_post": SlatePost(); break;
                    case "cage_ladder": CageLadder(); break;
                    case "weighbridge": Weighbridge(); break;
                    case "door_counter": DoorCounter(); break;
                    case "drum_stove": DrumStove(); break;
                    case "buggy": Buggy(); break;
                    case "buggy_long": BuggyLong(); break;
                    case "car_cloth": CarCloth(); break;
                    case "lorry": Lorry(); break;
                    case "lorry_down": LorryDown(); break;
                    case "tent_grey": TentGrey(); break;
                    case "camp_fly": CampFly(); break;
                    case "portraits": Portraits(); break;
                    case "porch_door": Porch(0); break;
                    case "porch_bench": Porch(1); break;
                    case "porch_store": Porch(2); break;
                    case "door_awning": DoorAwning(); break;
                    case "bus": Bus(); break;
                    case "water_tower": WaterTower(); break;
                    case "long_table": LongTable(); break;
                    case "hoist": Hoist(); break;
                    case "basin": Basin(); break;
                    case "car_wreck": CarWreck(); break;
                    case "canopy": Canopy(); break;
                    case "bollard": Bollard(); break;
                    case "trough": Trough(); break;
                    case "lounge": Lounge(); break;
                    case "lamp_fine": LampFine(); break;
                    case "pergola": Pergola(); break;
                    case "trailer": Trailer(); break;
                    case "trommel": Trommel(); break;
                    case "forecourt": Forecourt(); break;
                    case "tractor": Tractor(); break;
                    case "school_desks": SchoolDesks(); break;
                    case "saw_bench": SawBench(); break;
                    case "pump_set": PumpSet(); break;
                    case "sign_down": SignDown(); break;
                    case "windpump_down": WindpumpDown(); break;
                    case "big_dish": BigDish(); break;
                    case "crate": Crates(_r.Int(1, 3)); break;
                    case "crate_open": Under(0, 0, 0.7f, 0.5f); Open(0, 0, 0, 0.66f, 0.34f, 0.46f); Solid(0, 0.17f, 0, 0.6f, 0.3f, 0.42f, 0, false); break;
                    case "cartons": Cartons(_r.Int(2, 5)); break;
                    case "sacks": Sacks(_r.Int(3, 7)); break;
                    case "jars": for (var k = _r.Int(2, 5); k > 0; k--) Jar(R(-0.45f, 0.45f), R(-0.25f, 0.25f), R(0.8f, 1.3f)); break;
                    case "drum": Drum(0, 0, Half(0.2)); break;
                    case "drums": Drum(-0.36f, 0, false); Drum(0.32f, R(-0.1f, 0.1f), false); if (Half()) Drum(0, -0.58f, false); break;
                    case "jerrycans": for (var k = _r.Int(2, 4); k > 0; k--) Jerry(-0.5f + k * 0.26f, R(-0.08f, 0.08f)); break;
                    case "bucket": Bucket(0, 0); if (Half()) Bucket(R(0.35f, 0.45f), R(-0.2f, 0.2f)); break;
                    case "bottles": Bottles(0, 0, 0, 0.32f, _r.Int(4, 9)); break;
                    case "bottle_crate": { var n = _r.Int(1, 3); for (var k = 0; k < n; k++) BottleCrate(k * 0.02f, k * 0.27f, R(-6, 6), k == n - 1); break; }
                    case "pallet": Pallet(); break;
                    case "pallet_load": Pallet(); Load(); break;
                    case "planks": Planks(); break;
                    case "planks_lean": Lean(Skin.Planks, _r.Int(3, 7), true); break;
                    case "sheets_lean": Lean(Pick(Skin.Tin, Skin.Rust, Skin.Scrap, Skin.Tin), _r.Int(2, 4), false); break;
                    case "pipes": Pipes(); break;
                    case "tyres":
                    {
                        var n = _r.Int(2, 4);
                        for (var k = 0; k < n; k++) Tyre(R(-0.06f, 0.06f), 0.11f + k * 0.21f, R(-0.06f, 0.06f), Turn.None);
                        if (Half(0.7)) Tyre(0.55f, 0.3f, 0.05f, Turn.Yaw(R(-30, 30)) * Turn.Roll(68));
                        Under(0, 0, 0.75f, 0.75f); Solid(0, n * 0.105f, 0, 0.52f, n * 0.2f, 0.52f, 0, true); break;
                    }
                    case "tyre": Tyre(0, 0.11f, 0, Turn.None); Under(0, 0, 0.75f, 0.75f); break;
                    case "spool": Spool(); break;
                    case "bricks": Bricks(); break;
                    case "rubble": Rubble(R(0.6f, 1f), _r.Int(9, 15)); break;
                    case "rubble_big": Rubble(R(1.3f, 1.8f), _r.Int(18, 28)); break;
                    case "slab": Slab(); break;
                    case "timbers":
                        for (var k = _r.Int(3, 7); k > 0; k--)
                        {
                            Push(R(-0.35f, 0.35f), 0.04f + (k % 3) * 0.02f, (k - 3) * 0.15f + R(-0.05f, 0.05f), Turn.Yaw(R(-9, 9)) * Turn.Roll(R(-2, 2)));
                            Box(0, 0, 0, R(0.8f, 2.2f), R(0.05f, 0.1f), R(0.08f, 0.16f), Skin.Planks, Shade(Wood(), R(0.5f, 0.9f))); Pop();
                        }
                        Under(0, 0, 1.5f, 0.9f, 0.4f); break;
                    case "scrap": Scrap(); break;
                    case "cable": Cable(); break;
                    case "pipe_wall": PipeWall(); break;
                    case "hose": Hose(); break;
                    case "tarp": Tarp(); break;
                    case "lean_to": LeanTo(); break;
                    case "stall": Stall(); break;
                    case "table": Table(R(1.1f, 1.6f), 0.7f); break;
                    case "bench": Bench(R(1.3f, 1.8f)); break;
                    case "stool": Stool(0, 0); break;
                    case "mattress": Mattress(); break;
                    case "bedroll": Bedroll(); break;
                    case "mat": Mat(R(1.3f, 2.1f), R(0.8f, 1.3f)); break;
                    case "washing": Washing(true); break;
                    case "washing_wall": Washing(false); break;
                    case "signboard": SignBoard(); break;
                    case "a_sign": ASign(); break;
                    case "jersey": Jersey(); break;
                    case "barrier": Barrier(); break;
                    case "cone": Cone(0, 0); if (Half(0.4)) { Push(R(0.4f, 0.8f), 0.13f, R(-0.3f, 0.3f), Turn.Yaw(R(0, 360)) * Turn.Pitch(86)); Cone(0, 0); Pop(); } break;
                    case "bags": Bags(_r.Int(3, 7)); break;
                    case "litter": Litter(_r.Int(8, 16), R(0.8f, 1.5f)); break;
                    case "weeds": Weeds(_r.Int(5, 11), R(0.3f, 0.95f)); break;
                    case "weeds_line": for (var k = _r.Int(8, 14); k > 0; k--) Weed(R(-1.2f, 1.2f), R(-0.34f, 0.02f)); break;
                    case "shrub": Shrub(); break;
                    case "sandbags": Sandbags(); break;
                    case "handcart": Handcart(); break;
                    case "brazier": Brazier(); break;
                    case "lantern": Lantern(0, 0, 0, true); break;
                    case "glow": Lamp(0, 0, 3f + _look % 4 * 0.8f, Glows[_look / 4 % Glows.Length], 0.85f, 2.4f); break;
                    case "bulbs": Bulbs(); break;
                    case "kerb": case "kerb_worn": Kerb(kind == "kerb_worn"); break;
                    case "edge_broken": BrokenEdge(); break;
                    case "cook": Cook(); break;
                    case "workbench": Workbench(); break;
                    case "bunk": Bunk(); break;
                    case "partition": Partition(); break;
                    case "curtain": Curtain(); break;
                    case "rack_row": RackRow(); break;
                    case "awning": Awning(); break;
                    case "post":
                        if (_n == 6) { Pole(0, 0, 0, 0, 3.2f, 0, 0.035f, Skin.Steel, Pale, 6); Lathe(0, 0, 0, new[] { (0.24f, 0f), (0.24f, 0.05f), (0.06f, 0.11f) }, 10, Skin.Concrete, C(0xb4b2ac)); Under(0, 0, 0.5f, 0.5f); Solid(0, 1.6f, 0, 0.14f, 3.2f, 0.14f, 0, true); break; }
                        Pole(0, 0, 0, 0, 3.2f, 0, 0.05f, Half(0.7) ? Skin.Bark : Skin.Rust, Shade(C(0x9a7c5c), R(0.85f, 1.1f)), 6); Mound(0, 0, 0.26f, 0.26f, 0.14f, Skin.Rubble, C(0xa8a297), 6);
                        if (Half(0.4)) Box(0, 2.95f, 0, 0.5f, 0.06f, 0.06f, Skin.Planks, Wood());
                        Under(0, 0, 0.4f, 0.4f); Solid(0, 1.6f, 0, 0.14f, 3.2f, 0.14f, 0, true); break;
                    case "span_cable": case "span_cloth": case "span_flags": case "span_lamps": case "span_pipe": Span(kind, _long); break;
                    case "neon_stand": NeonStand(); break;
                    case "genset": Genset(); break;
                    case "aircon": Box(0, 0.32f, 0, 0.8f, 0.6f, 0.34f, Skin.Paint, C(0xb8b4a8)); Push(-0.12f, 0.32f, -0.175f, Turn.Pitch(-90)); Lathe(0, 0, 0, new[] { (0.22f, 0f), (0.21f, 0.02f) }, 10, Skin.Plain, Dark); Pop(); Under(0, 0, 0.8f, 0.4f); Solid(0, 0.32f, 0, 0.72f, 0.56f, 0.28f); break;
                    case "pole_down": PoleDown(); break;
                    case "door_lean":
                        Push(0, 0, -0.05f, Turn.Pitch(R(8, 14))); Box(0, 1f, 0, 0.86f, 2f, 0.045f, Half() ? Skin.Planks : Skin.Paint, Cloth(), 1, true); Box(0.33f, 1f, -0.04f, 0.05f, 0.05f, 0.05f, Skin.Steel, Iron); Pop();
                        Under(0, 0.05f, 0.9f, 0.3f); Solid(0, 0.95f, 0.18f, 0.8f, 1.8f, 0.14f); break;
                    case "furniture": Furniture(); break;
                    case "shelf": Shelf(); break;
                    case "locker": Locker(); break;
                    case "fish_rack": FishRack(); break;
                    case "nets": Nets(); break;
                    case "crab_pots": for (var k = 0; k < 4; k++) Pot(k == 3 ? 0.3f : (k - 1) * 0.62f, k == 3 ? 0.36f : 0, R(-0.05f, 0.05f)); Under(0, 0, 2f, 0.7f); Solid(0, 0.18f, 0, 1.7f, 0.34f, 0.5f, 0, true); break;
                    case "boat": Boat(); break;
                    case "logs": Logs(); break;
                    case "chopping": Chopping(); break;
                    case "sleepers": Sleepers(); break;
                    case "rails": Rails(); break;
                    case "wheelset":
                        Push(0, 0.42f, 0, Turn.Roll(90)); Cyl(0, -0.75f, 0, 0.42f, 0.09f, 12, Skin.Rust, Own); Cyl(0, 0.66f, 0, 0.42f, 0.09f, 12, Skin.Rust, Own); Cyl(0, -0.9f, 0, 0.07f, 1.8f, 6, Skin.Steel, Iron); Pop();
                        Under(0, 0, 1.7f, 0.5f); foreach (var s in new[] { -1, 1 }) Solid(s * 0.7f, 0.42f, 0, 0.08f, 0.76f, 0.56f, 0, true); Solid(0, 0.42f, 0, 1.4f, 0.1f, 0.1f, 0, true); break;
                    case "ore":
                        Mound(0, 0, R(0.9f, 1.3f), R(0.7f, 1f), R(0.4f, 0.7f), Skin.Rubble, C(0x6a625c));
                        for (var k = 0; k < 9; k++) Chunk(R(-1f, 1f), 0.08f, R(-0.8f, 0.8f), R(0.12f, 0.3f), R(0.1f, 0.22f), R(0.12f, 0.28f), Skin.Concrete, C(0x6a625c));
                        Under(0, 0, 2.4f, 2f); Solid(0, 0.18f, 0, 1.2f, 0.36f, 0.9f, 0, true); break;
                    case "mine_tub": Tub(); break;
                    case "solar": Solar(); break;
                    case "dish": Dish(); break;
                    case "desk": Desk(); break;
                    case "monitors":
                        Desk();
                        for (var k = 0; k < 2; k++)
                        {
                            Push(-0.3f + k * 0.55f, 0.74f, 0.1f, Turn.Yaw(R(-20, 20))); Box(0, 0.2f, 0, 0.42f, 0.32f, 0.05f, Skin.Plain, Dark);
                            if (Half(0.4)) Printed(0, 0.2f, -0.03f, 0.37f, 0.26f, C(0x60c0a0), 0.6f);
                            Pop();
                        }
                        break;
                    case "planters": for (var k = _r.Int(2, 4); k > 0; k--) Planter(-0.8f + k * 0.44f, R(-0.06f, 0.06f)); Under(0, 0, 1.4f, 0.5f); break;
                    case "bed_garden": GardenBed(); break;
                    case "vines":
                        for (var k = _r.Int(5, 9); k > 0; k--) Card(R(-1f, 1f), R(0f, 1.1f), -0.05f - R(0, 0.06f), R(0.6f, 1f), R(0.7f, 1.4f), R(-14, 14), Skin.Leaf, Shade(C(0x6f8a45), R(0.7f, 1.15f)), _r.Int(0, 3), -4);
                        break;
                    case "stakes":
                        for (var k = 0; k < 5; k++) { Push(-0.9f + k * 0.45f, 0, R(-0.1f, 0.1f), Turn.Yaw(R(-15, 15)) * Turn.Pitch(R(-34, -20))); Lathe(0, 0, 0, new[] { (0.045f, 0f), (0.04f, 1.1f), (0.004f, 1.3f) }, 5, Skin.Planks, Wood(), false); Pop(); }
                        Under(0, 0, 2f, 0.6f, 0.35f); Solid(0, 0.4f, -0.2f, 1.9f, 0.8f, 0.4f); break;
                    case "car_door":
                        Push(0, 0.03f, 0, Turn.Yaw(R(0, 360)) * Turn.Roll(R(-3, 3))); Box(0, 0.03f, 0, 1.05f, 0.06f, 0.62f, Skin.Paint, Shade(Pick(Drums), 0.85f)); Box(0.05f, 0.05f, 0.44f, 0.8f, 0.04f, 0.3f, Skin.Rust, Own, 0.9f); Pop();
                        Under(0, 0, 1.1f, 0.9f, 0.4f); break;
                    case "parasol": Parasol(); break;
                    case "noodle": Noodle(); break;
                    case "racks": Racks(); break;
                    case "bedding": Mat(1.8f, 0.7f); In(R(-0.3f, 0.3f), 0, -0.9f, R(-15, 15), () => Mat(1.7f, 0.7f)); In(0.5f, 0, -1.7f, 0, Bedroll); break;
                    case "tools": Tools(); break;
                    case "gravel":
                        Blot(Mark.Gravel, 0, 0, R(1.6f, 3f), R(1.4f, 2.4f), C(0x7e766a), 0.75f);
                        for (var k = 0; k < 7; k++) Chunk(R(-0.9f, 0.9f), 0.03f, R(-0.8f, 0.8f), R(0.06f, 0.15f), R(0.05f, 0.1f), R(0.06f, 0.14f), Skin.Concrete, Shade(C(0x9a9184), R(0.75f, 1.1f)));
                        break;
                    case "pit_props":
                        for (var k = 0; k < 6; k++) { Push(0, 0.1f + k / 3 * 0.17f, -0.2f + k % 3 * 0.2f + (k > 2 ? 0.1f : 0), Turn.Roll(-90)); Cyl(0, -1.1f, 0, 0.09f, 2.2f, 6, Skin.Bark, Shade(C(0x9a7a5a), R(0.8f, 1.1f))); Pop(); }
                        Under(0, 0, 2.3f, 0.8f); Solid(0, 0.2f, 0, 2.1f, 0.4f, 0.5f, 0, true); break;
                    case "trolley": Trolley(); break;
                    case "roof_down": RoofDown(); break;
                    case "screen_down":
                        Push(0, 0, -0.1f, Turn.Yaw(R(-12, 12)) * Turn.Pitch(R(18, 30))); Box(0, 0.6f, 0, 1.9f, 1.1f, 0.08f, Skin.Steel, Dark); Printed(0, 0.6f, -0.05f, 1.76f, 0.96f, C(0x3a4a5a)); Pop();
                        Under(0, 0.2f, 1.9f, 0.7f); Solid(0, 0.5f, 0.2f, 1.7f, 0.9f, 0.3f); break;
                    case "pole_lamp":
                    {
                        // a salvaged pole, a tin shade on its arm
                        var y = R(2.5f, 2.9f); var wood = Half(0.6); var tint = Pick(Lights);
                        Pole(0, 0, 0, 0, y, 0, wood ? 0.045f : 0.035f, wood ? Skin.Bark : Skin.Steel, wood ? C(0x9a7c5c) : Iron, 6); Pole(0, y - 0.12f, 0, 0, y + 0.02f, -0.55f, 0.02f, Skin.Steel, Iron, 4); Pole(0, y - 0.55f, 0, 0, y - 0.05f, -0.4f, 0.012f, Skin.Steel, Iron, 3);
                        Lathe(0, y - 0.2f, -0.52f, new[] { (0.2f, 0f), (0.06f, 0.16f), (0.03f, 0.22f) }, 9, Half(0.5) ? Skin.Tin : Skin.Paint, Half() ? Pale : Cloth()); Glow(0, y - 0.21f, -0.52f, 0.12f, tint, 2.2f);
                        Mound(0, 0, 0.2f, 0.2f, 0.12f, Skin.Rubble, C(0xa8a297), 6); Lamp(0, -0.55f, 6f, tint, 1f, 2.3f); Under(0, 0, 0.3f, 0.3f); Solid(0, y / 2, 0, 0.12f, y, 0.12f, 0, true); break;
                    }
                    case "tube_lamp":
                    {
                        // a strip light on a stand of pipe, its cable trailing
                        var y = R(1.9f, 2.4f); var tint = Half(0.45) ? Pick(Neons) : Pick(C(0xd8f0ff), C(0xfff0c8), C(0xc8ffe8));
                        for (var k = 0; k < 3; k++) { var a = k * 2.09f; Pole((float)Math.Cos(a) * 0.26f, 0, (float)Math.Sin(a) * 0.26f, 0, 0.5f, 0, 0.014f, Skin.Steel, Iron, 3); }
                        Pole(0, 0.45f, 0, 0, y, 0, 0.018f, Skin.Steel, Iron, 4); Box(0, y - 0.45f, -0.05f, 0.11f, 1.1f, 0.05f, Skin.Paint, C(0xb8b4a8)); _life = 2.6f; Box(0, y - 0.45f, -0.09f, 0.04f, 1f, 0.03f, Skin.Plain, tint); _life = 0;
                        Tube(new[] { (0f, 0.5f, 0.02f), (0.1f, 0.02f, 0.2f), (0.4f, 0.02f, 0.25f), (0.75f, 0.02f, 0.1f) }, 0.012f, 3, Skin.Plain, Dark);
                        Lamp(0, -0.8f, 4.6f, tint, 1f); Under(0, 0, 0.5f, 0.5f, 0.4f); Solid(0, y / 2, 0, 0.2f, y, 0.2f, 0, true); break;
                    }
                    case "hung_lamp": { var strip = _n == 6 || _n == 4 && Half(0.4); Hung(strip ? Pick(C(0xe8f2ff), C(0xfff2d8), C(0xe4ffec)) : Pick(Lights), 5.2f, strip); break; }
                    case "hung_light": { var tint = Glows[_look / 4 % Glows.Length]; Hung(tint, 4.2f + _look % 4 * 0.6f, tint.B > tint.R * 0.95f); break; }
                    case "window_adobe": case "window_brick": case "window_wood": case "window_concrete": case "window_scrap": case "window_metal":
                    {
                        // a curtain in an opening of its wall (its foot at the room's floor), lit from behind when it is dark, and what falls out
                        var (_, w, sill, top) = PlacePlan.WindowOf(kind.Substring(7)); var y = (sill + top) / 2; var h = top - sill; var tint = Pick(C(0xffc070), C(0xffb060), C(0xffd090), C(0xf0a050));
                        var drawn = R(0.3f, 0.48f); _life = 0.3f;   // (cloth with a lamp behind it, not the lamp: at 1 it burned out to white)
                        Box(-w / 2 + w * drawn / 2, y, 0.02f, w * drawn, h, 0.02f, Skin.Canvas, Shade(tint, 0.8f)); Box(w / 2 - w * drawn / 2, y, 0.02f, w * drawn, h, 0.02f, Skin.Canvas, Shade(tint, 0.72f)); Box(0, y, 0.05f, w, h, 0.01f, Skin.Plain, tint); _life = 0;
                        Box(0, y, -0.01f, 0.03f, h, 0.03f, Skin.Planks, Wood()); Box(0, y + h * 0.12f, -0.01f, w, 0.03f, 0.03f, Skin.Planks, Wood());
                        Lamp(0, -0.7f, 3.6f, tint, 0.9f, y); break;
                    }
                    case "m_stain": Spilt(Mark.Stain, R(0.8f, 1.7f), C(0x4a4034), R(0.18f, 0.32f)); break;
                    case "m_oil": Spilt(Mark.Oil, R(0.5f, 1.1f), C(0x241e18), R(0.34f, 0.55f)); break;
                    case "m_soot": Blot(Mark.Soot, 0, 0, R(1.4f, 3.2f), R(1.4f, 3f), C(0x1a1614), R(0.5f, 0.75f)); break;
                    case "m_puddle": Blot(Mark.Puddle, 0, 0, R(1f, 2.8f), R(0.8f, 2.2f), C(0x3a3c3a), 0.75f); break;
                    case "m_cracks": Blot(Mark.Cracks, 0, 0, R(2f, 3.6f), R(2f, 3.4f), C(0x24201c), 0.85f); break;
                    case "m_drift": Blot(Mark.Drift, 0, 0, R(1.6f, 4f), R(1.2f, 2.8f), Drifts[_n], R(0.5f, 0.8f)); break;
                    case "m_gravel": Blot(Mark.Gravel, 0, 0, R(1.4f, 3f), R(1.2f, 2.6f), C(0x847a6e), 0.8f); break;
                    case "m_stripes": Blot(Mark.Stripes, 0, 0, R(1.6f, 3f), R(0.8f, 1.6f), Half(0.6) ? C(0xd0a030) : C(0xd8d4c8), 0.7f, 0); break;
                    case "m_arrow": Blot(Mark.Arrow, 0, 0, 1f, 2f, C(0xd8d4c8), 0.65f, 0); break;
                    case "m_number": Blot(Mark.Number, 0, 0, 1.5f, 1.5f, Half() ? C(0xd8d4c8) : C(0xc86a3a), 0.6f, 0); break;
                    case "m_leaves": Blot(Mark.Leaves, 0, 0, R(1.4f, 3f), R(1.2f, 2.6f), Pick(C(0x9a7a3a), C(0x8a5a30), C(0x7a7a3a)), 0.95f); break;
                    case "m_splash": Spilt(Mark.Splash, R(0.6f, 1.2f), C(0x3a342c), 0.36f); break;
                    case "m_track": Blot(Mark.Track, 0, 0, R(2f, 2.4f), R(3f, 5f), C(0x4a3c2c), 0.45f, 0); break;
                    case "m_tread": Blot(Mark.Tread, 0, 0, 2f, R(2f, 4f), C(0x3a3026), 0.45f, 0); break;
                    case "m_moss": Blot(Mark.Moss, 0, 0, R(1f, 2.6f), R(0.8f, 2f), C(0x6a7a38), R(0.5f, 0.8f)); break;
                    default: throw new ArgumentException($"no thing is called {kind}");
                }
            }

            // --- goods -----------------------------------------------------------------------------------------------------

            private void Crates(int n)
            {
                float w = R(0.55f, 0.75f), h = R(0.4f, 0.55f), d = R(0.45f, 0.6f);
                Crate(0, 0, 0, w, h, d, R(-6, 6));
                Under(0, 0, w, d); Solid(0, h / 2, 0, w - 0.1f, h - 0.05f, d - 0.1f);
                if (n > 1) { var s = w * 0.98f; Crate(s + 0.04f, 0, R(-0.06f, 0.06f), w * 0.85f, h * 0.9f, d * 0.9f, R(-12, 12)); Under(s, 0, w, d); Solid(s, h * 0.45f, 0, w * 0.75f, h * 0.85f, d * 0.75f); }
                if (n > 2) { Crate(w * 0.4f, h, 0, w * 0.8f, h * 0.8f, d * 0.85f, R(-20, 20)); Solid(w * 0.4f, h * 1.4f, 0, w * 0.7f, h * 0.7f, d * 0.7f, 0, false); }
            }

            private void Crate(float x, float y, float z, float w, float h, float d, float yaw)
            {
                Push(x, y, z, Turn.Yaw(yaw));
                var tint = Half(0.3) ? Cloth() : Wood(); var paint = Half(0.3) ? Skin.Paint : Skin.Planks;
                Box(0, h / 2, 0, w - 0.04f, h - 0.02f, d - 0.04f, Skin.Planks, Shade(tint, 0.72f));
                // a frame round the lid, posts at the corners
                foreach (var s in new[] { -1, 1 })
                {
                    Box(s * (w / 2 - 0.035f), h - 0.02f, 0, 0.07f, 0.05f, d, paint, tint);
                    Box(0, h - 0.02f, s * (d / 2 - 0.035f), w - 0.14f, 0.05f, 0.07f, paint, tint);
                    Box(s * (w / 2 - 0.03f), h / 2 - 0.02f, -d / 2 + 0.03f, 0.07f, h - 0.04f, 0.07f, paint, tint);
                    Box(s * (w / 2 - 0.03f), h / 2 - 0.02f, d / 2 - 0.03f, 0.07f, h - 0.04f, 0.07f, paint, tint);
                }
                Pop();
            }

            /// <summary>An open box of something: fruit, tins, folded cloth.</summary>
            private void Open(float x, float y, float z, float w, float h, float d)
            {
                var tint = Wood();
                Push(x, y, z);
                foreach (var s in new[] { -1, 1 }) { Box(s * (w / 2 - 0.015f), h / 2, 0, 0.03f, h, d, Skin.Planks, tint); Box(0, h / 2, s * (d / 2 - 0.015f), w - 0.06f, h, 0.03f, Skin.Planks, tint); }
                var what = Pick(Goods); var cloth = Half(0.3);
                Box(0, h * 0.4f, 0, w - 0.06f, h * 0.8f, d - 0.06f, cloth ? Skin.Canvas : Skin.Plain, Shade(cloth ? Cloth() : what, 0.6f));
                var n = Math.Min(9, Math.Max(3, (int)(w * d * 40)));
                for (var k = 0; k < n; k++)
                    if (cloth) Box(R(-0.3f, 0.3f) * w, h * 0.82f, R(-0.3f, 0.3f) * d, w * 0.36f, 0.06f, d * 0.3f, Skin.Canvas, Cloth());
                    else Lump(R(-0.38f, 0.38f) * w, h * 0.72f, R(-0.36f, 0.36f) * d, 0.06f, 0.055f, 0.06f, 0, Skin.Plain, Shade(what, R(0.8f, 1.15f)), 5, 2);
                Pop();
            }

            private void Cartons(int n)
            {
                float x = -0.3f;
                for (var k = 0; k < n; k++)
                {
                    float w = R(0.3f, 0.55f), h = R(0.22f, 0.42f), d = R(0.28f, 0.45f); var up = k == n - 1 && n > 2;
                    var tint = Shade(C(0xb08a5c), R(0.8f, 1.1f));
                    if (up) Push(R(-0.1f, 0.2f), 0.3f, 0, Turn.Yaw(R(-30, 30)));
                    else { Push(x, 0, R(-0.12f, 0.05f), Turn.Yaw(R(-25, 25))); Under(0, 0, w, d); Solid(0, h / 2, 0, w * 0.85f, h * 0.9f, d * 0.85f, 0, false); }
                    Box(0, h / 2, 0, w, h, d, Skin.Carton, tint, R(0.93f, 1f));
                    if (Half()) { Flat(-w / 2 - 0.08f, h + 0.02f, 0, 0.2f, d, 0, 0, Skin.Carton, Shade(tint, 1.05f)); Flat(w / 2 + 0.07f, h - 0.03f, 0, 0.18f, d, 0, 0, Skin.Carton, tint); }
                    Pop();
                    if (!up) x += w * 0.95f + 0.05f;
                }
            }

            private void Sacks(int n)
            {
                var tint = Half(0.7) ? C(0xb09a72) : Cloth(); var skin = Half(0.8) ? Skin.Burlap : Skin.Canvas; var row = Math.Max(2, (n + 1) / 2);
                for (var k = 0; k < n; k++)
                {
                    var up = k >= row; var i = up ? k - row + 0.5f : k;
                    Lump((i - (row - 1) / 2f) * 0.42f, up ? 0.2f : 0, R(-0.08f, 0.04f), 0.26f, 0.15f, 0.36f, R(-14, 14), skin, Shade(tint, R(0.82f, 1.12f)), 7, 2);
                }
                Under(0, 0, row * 0.42f, 0.75f); Solid(0, 0.2f, 0, row * 0.4f, n > row ? 0.46f : 0.24f, 0.5f, 0, n > row);
            }

            private void Jar(float x, float z, float s)
            {
                var tint = Shade(Pick(C(0xb0673f), C(0x9a5a3a), C(0xc9a070), C(0x6f7f7a)), R(0.85f, 1.1f));
                Lathe(x, 0, z, new[] { (0.09f * s, 0f), (0.17f * s, 0.12f * s), (0.18f * s, 0.24f * s), (0.09f * s, 0.38f * s), (0.11f * s, 0.43f * s) }, 8, Skin.Plaster, tint, true, 0.05f, Dark);
                Under(x, z, 0.35f * s, 0.35f * s); Solid(x, 0.2f * s, z, 0.25f * s, 0.36f * s, 0.25f * s, 0, false);
            }

            private void Drum(float x, float z, bool fallen)
            {
                var skin = Half(0.35) ? Skin.Rust : Skin.Paint; var tint = skin == Skin.Rust ? Own : Shade(Pick(Drums), R(0.8f, 1.05f));
                Push(x, fallen ? 0.29f : 0, z, fallen ? Turn.Yaw(R(-40, 40)) * Turn.Pitch(90) : Turn.None);
                Lathe(0, fallen ? -0.44f : 0, 0, new[] { (0.285f, 0f), (0.285f, 0.29f), (0.3f, 0.3f), (0.285f, 0.31f), (0.285f, 0.58f), (0.3f, 0.59f), (0.285f, 0.6f), (0.285f, 0.88f) }, 10, skin, tint, true, 0.025f, Half(0.3) ? Dark : Shade(tint, 0.9f));
                Pop();
                Under(x, z, fallen ? 0.75f : 0.62f, fallen ? 0.95f : 0.62f); Solid(x, fallen ? 0.27f : 0.42f, z, 0.46f, fallen ? 0.5f : 0.84f, fallen ? 0.75f : 0.46f, 0, true);
            }

            private void Jerry(float x, float z)
            {
                var tint = Shade(Pick(C(0xb03a2a), C(0x4f5f3a), C(0x2f5f8a), C(0xd8b060), C(0xd8d4c8)), R(0.85f, 1.05f));
                Push(x, 0, z, Turn.Yaw(R(-15, 15)));
                Box(0, 0.19f, 0, 0.17f, 0.38f, 0.34f, Skin.Paint, tint, 0.94f); Box(0, 0.41f, 0.02f, 0.03f, 0.05f, 0.2f, Skin.Paint, Shade(tint, 0.8f)); Box(0, 0.41f, -0.13f, 0.06f, 0.06f, 0.06f, Skin.Plain, Dark);
                Pop();
                Under(x, z, 0.22f, 0.36f); Solid(x, 0.18f, z, 0.12f, 0.34f, 0.28f, 0, false);
            }

            private void Bucket(float x, float z)
            {
                var tin = Half(0.6); var tint = tin ? C(0x9a9c9a) : Cloth();
                Lathe(x, 0, z, new[] { (0.12f, 0f), (0.165f, 0.27f), (0.175f, 0.28f) }, 9, tin ? Skin.Tin : Skin.Plain, tint, true, R(0.05f, 0.2f), Half() ? C(0x4a5a58) : Shade(tint, 0.6f));
                Under(x, z, 0.3f, 0.3f); Solid(x, 0.13f, z, 0.22f, 0.24f, 0.22f, 0, false);
            }

            private void Bottles(float x, float y, float z, float spread, int n)
            {
                for (var k = 0; k < n; k++)
                {
                    var s = R(0.85f, 1.2f); var tint = Shade(Pick(Glass), R(0.9f, 1.2f)); var down = Half(0.25) && y < 0.01f;
                    Push(x + R(-spread, spread), y + (down ? 0.04f : 0), z + R(-spread, spread) * 0.7f, down ? Turn.Yaw(R(0, 360)) * Turn.Pitch(90) : Turn.None);
                    Lathe(0, 0, 0, new[] { (0.04f * s, 0f), (0.04f * s, 0.15f * s), (0.014f * s, 0.2f * s), (0.014f * s, 0.26f * s) }, 5, Skin.Plain, tint, false);
                    Pop();
                }
            }

            private void BottleCrate(float x, float y, float yaw, bool top)
            {
                Push(x, y, 0, Turn.Yaw(yaw));
                var tint = Cloth();
                foreach (var s in new[] { -1, 1 }) { Box(s * 0.2f, 0.13f, 0, 0.02f, 0.26f, 0.3f, Skin.Plain, tint); Box(0, 0.13f, s * 0.15f, 0.4f, 0.26f, 0.02f, Skin.Plain, tint); }
                Box(0, 0.05f, 0, 0.38f, 0.1f, 0.28f, Skin.Plain, Dark);
                if (top) for (var k = 0; k < 6; k++) Lathe(-0.13f + k % 3 * 0.13f, 0.1f, k < 3 ? -0.07f : 0.07f, new[] { (0.04f, 0f), (0.04f, 0.13f), (0.014f, 0.2f) }, 5, Skin.Plain, Pick(Glass));
                Pop();
                if (y < 0.01f) Under(x, 0, 0.42f, 0.32f);
                Solid(x, y + 0.13f, 0, 0.36f, 0.24f, 0.26f, yaw, false);
            }

            private void Pallet()
            {
                var tint = Wood();
                Push(0, 0, 0, Turn.Yaw(R(-5, 5)));
                for (var k = 0; k < 3; k++) Box(-0.52f + k * 0.52f, 0.055f, 0, 0.09f, 0.1f, 1f, Skin.Planks, Shade(tint, 0.7f), 1, true);
                for (var k = 0; k < 6; k++) if (!Half(0.08)) Box(0, 0.12f, -0.45f + k * 0.18f, 1.18f, 0.025f, 0.12f, Skin.Planks, Shade(tint, R(0.85f, 1.1f)));
                Pop();
                Under(0, 0, 1.2f, 1f, 0.7f); Solid(0, 0.07f, 0, 1.1f, 0.12f, 0.95f, 0, false);
            }

            private void Load()
            {
                switch (_r.Int(0, 3))
                {
                    case 0: for (var k = 0; k < 6; k++) Lump(-0.3f + k % 3 * 0.3f, 0.13f + k / 3 * 0.19f, 0, 0.19f, 0.13f, 0.42f, R(-6, 6), Skin.Burlap, Shade(C(0xb09a72), R(0.8f, 1.1f)), 7, 2); Solid(0, 0.35f, 0, 0.95f, 0.45f, 0.75f); break;
                    case 1: { var t = Cloth(); for (var k = 0; k < 5; k++) Box(k == 4 ? -0.1f : -0.28f + k % 2 * 0.56f, 0.28f + k / 2 * 0.31f, 0, 0.54f, 0.3f, 0.86f, Skin.Carton, Shade(C(0xb08a5c), R(0.85f, 1.05f))); Box(0, 0.75f, 0, 1.14f, 0.02f, 0.06f, Skin.Plain, t); Solid(0, 0.45f, 0, 1.02f, 0.66f, 0.78f); break; }
                    case 2: Push(0, 0.13f, 0); for (var k = 0; k < 4; k++) { var skin = Half(0.4) ? Skin.Rust : Skin.Paint; Lathe(k % 2 * 0.58f - 0.29f, 0, k / 2 * 0.5f - 0.25f, new[] { (0.24f, 0f), (0.24f, 0.7f) }, 9, skin, skin == Skin.Rust ? Own : Pick(Drums), true, 0.02f); } Pop(); Solid(0, 0.48f, 0, 0.95f, 0.66f, 0.85f); break;
                    default: for (var j = 0; j < 4; j++) for (var i = 0; i < 4; i++) if (j < 3 || Half(0.6)) Box(-0.41f + i * 0.275f, 0.205f + j * 0.15f, 0, 0.26f, 0.14f, R(0.8f, 0.95f), Skin.Brick, Shade(C(0xa8705a), R(0.8f, 1.1f))); Solid(0, 0.42f, 0, 1f, 0.55f, 0.82f); break;
                }
            }

            // --- stuff to build with ---------------------------------------------------------------------------------------

            private void Planks()
            {
                float l = R(1.8f, 2.8f); var n = _r.Int(2, 4);
                for (var j = 0; j < n; j++)
                    for (var i = 0; i < 4; i++)
                        if (j < n - 1 || Half(0.6)) { Push(R(-0.12f, 0.12f), 0.05f + j * 0.055f, -0.3f + i * 0.2f, Turn.Yaw(R(-2.5f, 2.5f) * (j + 1))); Box(0, 0, 0, l * R(0.86f, 1f), 0.045f, 0.18f, Skin.Planks, Shade(Wood(), R(0.85f, 1.1f))); Pop(); }
                Under(0, 0, l, 0.85f); Solid(0, n * 0.03f, 0, l * 0.88f, n * 0.055f, 0.7f, 0, false);
            }

            /// <summary>Boards or sheets leant on the wall behind.</summary>
            private void Lean(Skin skin, int n, bool boards)
            {
                var own = skin is Skin.Rust or Skin.Scrap;
                for (var k = 0; k < n; k++)
                {
                    float h = boards ? R(1.2f, 2.3f) : R(1f, 1.9f), w = boards ? R(0.12f, 0.24f) : R(0.7f, 1.1f);
                    Push(boards ? -0.5f + k * 0.2f + R(-0.05f, 0.05f) : R(-0.5f, 0.5f), 0, -0.02f - k * 0.03f, Turn.Roll(R(-7, 7)) * Turn.Pitch(R(8, 12)));
                    Box(0, h / 2, 0, w, h, boards ? 0.035f : 0.02f, skin, own ? Own : boards ? Wood() : Half(0.4) ? Cloth() : C(0xa8a8a2), 1, boards || skin == Skin.Tin);
                    Pop();
                }
                Under(0, 0.08f, 1.3f, 0.5f, 0.45f); Solid(0, 0.7f, 0.14f, 1.05f, 1.4f, 0.14f);
            }

            private void Pipes()
            {
                float l = R(1.8f, 3f), r = R(0.05f, 0.09f); var skin = Pick(Skin.Rust, Skin.Steel, Skin.Plain, Skin.Concrete); var tint = skin == Skin.Rust ? Own : skin == Skin.Plain ? Cloth() : Pale;
                var row = _r.Int(3, 5);
                for (var j = 0; j < 3; j++)
                    for (var i = 0; i < row - j; i++)
                    {
                        if (j == 2 && Half()) continue;
                        Push(R(-0.12f, 0.12f), r + j * r * 1.75f, (i - (row - j - 1) / 2f) * r * 2.05f, Turn.Roll(-90)); Cyl(0, -l / 2, 0, r, l, 6, skin, Shade(tint, R(0.85f, 1.1f))); Pop();
                    }
                Under(0, 0, l, row * r * 2.2f); Solid(0, r * 2, 0, l * 0.92f, r * 4, row * r * 1.7f, 0, r * 4 > 0.3f);
            }

            /// <summary>A tyre lying on its side; one <paramref name="on"/> a wheel is only what is seen of it, its outer side up.</summary>
            private void Tyre(float x, float y, float z, Turn turn, bool on = false)
            {
                Push(x, y, z, turn);
                var tint = Shade(C(0x34322f), R(0.85f, 1.2f)); const int N = 11;
                var ring = on ? new[] { (0.31f, -0.1f), (0.335f, 0f), (0.31f, 0.1f), (0.2f, 0.08f) } : new[] { (0.2f, -0.08f), (0.31f, -0.1f), (0.335f, 0f), (0.31f, 0.1f), (0.2f, 0.08f), (0.19f, -0.08f) };
                var prev = -1;
                for (var k = 0; k < ring.Length; k++)
                {
                    var (r, h) = ring[k]; var a = ring[Math.Max(0, k - 1)]; var b = ring[Math.Min(ring.Length - 1, k + 1)];
                    float dy = b.Item2 - a.Item2, dr = a.Item1 - b.Item1, l = Math.Max(1e-4f, (float)Math.Sqrt(dy * dy + dr * dr)); var first = _m.V.Count;
                    for (var s = 0; s <= N; s++) { var t = s * 2 * Math.PI / N; float c = (float)Math.Cos(t), q = (float)Math.Sin(t); V(false, c * r, h, q * r, c * dy / l, dr / l, q * dy / l, -q, 0, c, s * 0.3f, k * 0.12f, Skin.Plain, tint); }
                    if (prev >= 0) for (var s = 0; s < N; s++) Quad(false, prev + s, first + s, first + s + 1, prev + s + 1);
                    prev = first;
                }
                Pop();
            }

            private void Spool()
            {
                var flat = Half(0.6); var tint = Wood(); var r = R(0.4f, 0.55f); var y = flat ? 0 : -0.35f;
                Push(0, flat ? 0 : r, 0, flat ? Turn.None : Turn.Yaw(R(-20, 20)) * Turn.Pitch(90));
                Cyl(0, y, 0, r, 0.06f, 12, Skin.Planks, tint); var wound = Half(); Cyl(0, y + 0.06f, 0, r * 0.62f, 0.58f, 10, wound ? Skin.Plain : Skin.Planks, wound ? Dark : Shade(tint, 0.7f), false); Cyl(0, y + 0.64f, 0, r, 0.06f, 12, Skin.Planks, tint);
                Pop();
                Under(0, 0, r * 2, flat ? r * 2 : 0.8f); Solid(0, flat ? 0.34f : r, 0, r * 1.6f, flat ? 0.66f : r * 1.8f, flat ? r * 1.6f : 0.6f);
                if (flat && Half(0.6)) Bottles(0, 0.7f, 0, r * 0.5f, 3);
            }

            private void Bricks()
            {
                var tint = Pick(C(0xa07c64), C(0xac9078), C(0x9a9088)); var n = _r.Int(4, 6);
                for (var j = 0; j < 3; j++) for (var i = 0; i < n; i++) if (j < 2 || Half(0.6)) Box((i - n / 2f) * 0.13f, 0.05f + j * 0.085f, R(-0.02f, 0.02f), 0.115f, 0.075f, 0.24f, Skin.Brick, Shade(tint, R(0.75f, 1.15f)));
                for (var k = _r.Int(4, 8); k > 0; k--) Chunk(R(-0.8f, 0.8f), 0.04f, R(-0.6f, 0.4f), 0.22f, 0.07f, 0.11f, Skin.Brick, Shade(tint, R(0.75f, 1.1f)), 0.12f);
                Under(0, 0, 0.9f, 0.4f); Solid(0, 0.12f, 0, 0.7f, 0.22f, 0.22f, 0, false);
            }

            /// <summary>Breeze blocks, what is left of a pile of them and those that fell.</summary>
            private void Blocks()
            {
                var tint = Shade(Pick(C(0xa8a297), C(0x9a958c), C(0xb0a48e)), R(0.86f, 1.04f)); var n = _r.Int(2, 4);
                void Block(float x, float y, float z, float yaw)
                {
                    Push(x, y, z, Turn.Yaw(yaw)); Box(0, 0.095f, 0, 0.39f, 0.19f, 0.19f, Skin.Concrete, Shade(tint, R(0.85f, 1.1f)));
                    foreach (var s in new[] { -0.09f, 0.09f }) Flat(s, 0.194f, 0, 0.12f, 0.1f, 0, 0, Skin.Plain, C(0x3a3631)); Pop();
                }
                for (var j = 0; j < 2; j++) for (var i = 0; i < n - j; i++) if (j == 0 || Half(0.7)) Block((i - (n - j - 1) / 2f) * 0.41f, j * 0.195f, R(-0.02f, 0.02f), R(-4, 4));
                for (var k = _r.Int(2, 4); k > 0; k--) { float a = R(0, 6.28f), d = R(0.75f, 1.1f); if (Half(0.45)) Block((float)Math.Cos(a) * d, 0, (float)Math.Sin(a) * d * 0.8f, R(0, 360)); else Chunk((float)Math.Cos(a) * d, 0.07f, (float)Math.Sin(a) * d * 0.8f, 0.24f, 0.15f, 0.18f, Skin.Concrete, Shade(tint, R(0.8f, 1.05f))); }
                Under(0, 0, n * 0.41f, 0.4f); Solid(0, 0.18f, 0, n * 0.4f, 0.36f, 0.2f, 0, true);
            }

            // --- ruin ------------------------------------------------------------------------------------------------------

            private void Rubble(float r, int n)
            {
                var brick = _look % 3 == 0; var tint = brick ? C(0xa48c76) : Shade(C(0xa8a297), R(0.8f, 1.05f));
                Blot(Mark.Gravel, 0, 0, r * 3.2f, r * 2.8f, Shade(tint, 0.72f), 0.7f);
                Mound(0, 0, r * 0.85f, r * 0.7f, r * 0.34f, Skin.Rubble, Shade(tint, 0.85f));
                for (var k = 0; k < n; k++)
                {
                    float a = R(0, 6.28f), d = r * (float)Math.Sqrt(R(0, 1)) * 1.05f, s = R(0.14f, 0.42f) * (1.1f - 0.45f * d / r) * (0.7f + 0.3f * r);
                    Chunk((float)Math.Cos(a) * d, Math.Max(0.05f, r * 0.34f * (1 - d / r) + s * 0.15f), (float)Math.Sin(a) * d * 0.85f, s, s * R(0.45f, 0.8f), s * R(0.6f, 1f), brick && Half(0.6) ? Skin.Brick : Skin.Concrete, Shade(tint, R(0.75f, 1.15f)));
                }
                for (var k = _r.Int(1, 3); k > 0; k--) { float a = R(0, 6.28f); Tube(new[] { (0f, 0.05f, 0f), ((float)Math.Cos(a) * r * 0.5f, r * 0.45f, (float)Math.Sin(a) * r * 0.5f), ((float)Math.Cos(a + 0.4f) * r * 0.95f, r * R(0.35f, 0.7f), (float)Math.Sin(a + 0.4f) * r * 0.9f) }, 0.012f, 3, Skin.Rust, Own); }
                if (Half()) { Push(R(-0.3f, 0.3f) * r, r * 0.25f, R(-0.3f, 0.3f) * r, Turn.Yaw(R(0, 360)) * Turn.Roll(R(8, 24))); Box(0, 0, 0, r * 1.3f, 0.09f, 0.13f, Skin.Planks, Shade(Wood(), 0.7f)); Pop(); }
                Under(0, 0, r * 2, r * 1.7f, 0.5f);
                if (r > 1.1f) Solid(0, r * 0.14f, 0, r * 1.05f, r * 0.36f, r * 0.85f, 0, true); else Solid(0, 0.08f, 0, r, 0.16f, r * 0.8f, 0, false);
            }

            private void Slab()
            {
                var tint = Shade(C(0xa8a297), R(0.8f, 1.05f)); float w = R(1.3f, 2.2f), d = R(0.9f, 1.4f), tilt = R(6, 18);
                Push(0, (float)Math.Sin(tilt * Math.PI / 180) * d / 2 + 0.04f, 0, Turn.Yaw(R(-30, 30)) * Turn.Pitch(tilt)); Box(0, 0, 0, w, 0.17f, d, Skin.Concrete, tint, R(0.9f, 0.97f), false, true);
                for (var k = 0; k < 4; k++) Tube(new[] { (-w * 0.4f + k * w * 0.25f, 0f, -d * 0.45f), (-w * 0.4f + k * w * 0.25f + R(-0.1f, 0.1f), R(-0.02f, 0.12f), -d * 0.45f - R(0.15f, 0.4f)) }, 0.012f, 3, Skin.Rust, Own);
                Pop();
                for (var k = 0; k < 6; k++) Chunk(R(-w * 0.7f, w * 0.7f), 0.05f, R(-d * 0.8f, d * 0.8f), R(0.1f, 0.26f), R(0.08f, 0.16f), R(0.1f, 0.22f), Skin.Concrete, Shade(tint, R(0.8f, 1.1f)));
                Under(0, 0, w, d); Solid(0, 0.18f, 0, w * 0.8f, 0.36f, d * 0.8f, 0, true);
            }

            private void Scrap()
            {
                // (what is long was thrown on one way: bars that lie across one another read as an X from above)
                Mound(0, 0, 0.8f, 0.6f, 0.2f, Skin.Rust, Own); var lie = R(0, 360);
                for (var k = _r.Int(7, 12); k > 0; k--)
                {
                    var what = _r.Int(0, 4); var bar = what is 2 or 4;
                    Push(R(-0.7f, 0.7f), R(0.08f, 0.35f), R(-0.5f, 0.5f), Turn.Yaw(bar ? lie + R(-8, 8) : R(0, 360)) * Turn.Roll(bar ? R(-9, 9) : R(-28, 28)));
                    switch (what)
                    {
                        case 0: Box(0, 0, 0, R(0.4f, 0.9f), 0.02f, R(0.3f, 0.6f), Pick(Skin.Scrap, Skin.Rust), Own, 1, false, true); break;
                        case 1: Box(0, 0, 0, R(0.4f, 0.8f), 0.02f, R(0.3f, 0.6f), Skin.Paint, Shade(Pick(Drums), 0.85f), 1, false, true); break;
                        case 2: Push(0, 0, 0, Turn.Roll(90)); Cyl(0, -0.5f, 0, R(0.03f, 0.06f), R(0.7f, 1.3f), 6, Pick(Skin.Rust, Skin.Steel), Pale); Pop(); break;
                        case 3: Chunk(0, 0, 0, R(0.2f, 0.4f), R(0.15f, 0.3f), R(0.2f, 0.35f), Skin.Steel, Iron, 0.1f); break;
                        default: Box(0, 0, 0, R(0.5f, 1.1f), 0.05f, 0.05f, Skin.Rust, Own); break;
                    }
                    Pop();
                }
                if (Half()) Tyre(R(-0.4f, 0.4f), 0.2f, R(0.1f, 0.3f), Turn.Yaw(R(0, 360)) * Turn.Roll(R(20, 50)));
                Blot(Mark.Oil, R(-0.3f, 0.3f), R(-0.6f, 0), 1.4f, 1.1f, C(0x2a2018), 0.6f); Under(0, 0, 1.7f, 1.3f); Solid(0, 0.18f, 0, 1.2f, 0.36f, 0.8f, 0, true);
            }

            private void PoleDown()
            {
                var l = R(4f, 6f); Push(0, 0.11f, 0, Turn.Roll(-90)); Cyl(0, -l / 2, 0, 0.1f, l, 7, Skin.Bark, C(0x8a7258)); Pop();
                Push(l * 0.36f, 0.1f, 0.62f, Turn.Yaw(R(-15, 15))); Box(0, 0, 0, 0.1f, 0.1f, 1.15f, Skin.Planks, C(0x7a6450)); Pop();   // (half its crossarm)
                for (var c = 0; c < 3; c++) { var z = -0.7f + c * 0.7f; Tube(new[] { (l * 0.36f, 0.15f, z), (l * 0.1f, 0.03f, z * 1.5f + R(-0.4f, 0.4f)), (-l * 0.2f, 0.02f, z * 1.8f + R(-0.5f, 0.5f)), (-l * 0.5f, 0.02f, z * 1.2f + R(-0.8f, 0.8f)) }, 0.013f, 3, Skin.Plain, Dark); }
                Under(0, 0, l, 0.4f); Solid(0, 0.1f, 0, l * 0.96f, 0.16f, 0.16f, 0, false);
            }

            private void Furniture()
            {
                switch (_r.Int(0, 3))
                {
                    case 0:   // a bed's frame and its springs
                        Box(0, 0.3f, 0, 1.8f, 0.05f, 0.85f, Skin.Rust, Own);
                        foreach (var s in new[] { -1, 1 }) { var h = s < 0 ? 0.85f : 0.6f; foreach (var q in new[] { -1, 1 }) Pole(s * 0.88f, 0, q * 0.4f, s * 0.88f, h, q * 0.4f, 0.02f, Skin.Rust, Own, 4); Pole(s * 0.88f, h - 0.02f, -0.4f, s * 0.88f, h - 0.02f, 0.4f, 0.018f, Skin.Rust, Own, 4); }
                        Under(0, 0, 1.8f, 0.9f, 0.45f); Solid(0, 0.4f, 0, 1.7f, 0.2f, 0.75f, 0, true); break;
                    case 1:   // a wardrobe on its face
                        Push(0, 0, 0, Turn.Yaw(R(-8, 8))); Box(0, 0.24f, 0, 1.75f, 0.46f, 0.85f, Skin.Planks, Shade(Wood(), 0.8f)); Flat(0.2f, 0.5f, 0.1f, 0.7f, 0.8f, 20, 8, Skin.Planks, Wood()); Pop();
                        Under(0, 0, 1.8f, 0.95f); Solid(0, 0.22f, 0, 1.6f, 0.42f, 0.75f, 0, true); break;
                    case 2:   // an armchair with its stuffing out
                    {
                        var t = Shade(Cloth(), 0.85f);
                        Push(0, 0, 0, Turn.Yaw(R(-30, 30))); Box(0, 0.22f, 0, 0.75f, 0.4f, 0.7f, Skin.Canvas, t); Box(0, 0.6f, 0.3f, 0.75f, 0.5f, 0.17f, Skin.Canvas, Shade(t, 0.92f), 0.94f);
                        foreach (var s in new[] { -1, 1 }) Box(s * 0.36f, 0.42f, 0, 0.15f, 0.24f, 0.68f, Skin.Canvas, Shade(t, 0.95f));
                        Lump(0.1f, 0.4f, -0.05f, 0.14f, 0.05f, 0.12f, 0, Skin.Canvas, Pale, 6, 2); Pop();
                        Under(0, 0, 0.85f, 0.8f); Solid(0, 0.35f, 0.05f, 0.72f, 0.62f, 0.6f); break;
                    }
                    default:  // a table on its side, a stool
                        Push(0, 0.42f, 0, Turn.Yaw(R(-12, 12)) * Turn.Pitch(82)); Box(0, 0, 0, 1.3f, 0.05f, 0.8f, Skin.Planks, Wood(), 1, false, true); foreach (var s in new[] { -1, 1 }) Box(s * 0.55f, -0.36f, 0.3f, 0.06f, 0.7f, 0.06f, Skin.Planks, Wood()); Pop();
                        Stool(0.9f, -0.35f); Under(0, 0, 1.4f, 0.6f, 0.45f); Solid(0, 0.4f, 0, 1.2f, 0.75f, 0.12f); break;
                }
            }

            /// <summary>Sheets of a roof come down, on their rafters.</summary>
            private void RoofDown()
            {
                for (var k = 0; k < 4; k++) { Push(-0.9f + k * 0.6f, 0.12f, R(-0.2f, 0.2f), Turn.Yaw(R(-8, 8)) * Turn.Pitch(R(-6, 14))); Box(0, 0, 0, 0.08f, 0.1f, R(1.6f, 2.2f), Skin.Planks, Shade(Wood(), 0.65f), 1, true); Pop(); }
                for (var k = _r.Int(3, 5); k > 0; k--) { Push(R(-0.9f, 0.9f), 0.2f + k * 0.05f, R(-0.4f, 0.4f), Turn.Yaw(R(-35, 35)) * Turn.Pitch(R(-12, 16)) * Turn.Roll(R(-10, 10))); var rust = Half(); Box(0, 0, 0, R(0.7f, 1f), 0.02f, R(1.2f, 1.8f), rust ? Skin.Rust : Skin.Tin, rust ? Own : C(0x9a9890), 1, false, true); Pop(); }
                for (var k = 0; k < 6; k++) Chunk(R(-1.2f, 1.2f), 0.06f, R(-1f, 1f), R(0.1f, 0.25f), 0.1f, R(0.1f, 0.2f), Skin.Concrete, Shade(C(0xa59a88), R(0.8f, 1.05f)));
                Under(0, 0, 2.4f, 2f, 0.6f); Solid(0, 0.2f, 0, 1.9f, 0.36f, 1.5f, 0, true);
            }

            // --- wires and pipes -------------------------------------------------------------------------------------------

            /// <summary>Cables along the foot of a wall, a junction box on them.</summary>
            private void Cable()
            {
                for (var c = _r.Int(2, 3); c > 0; c--)
                {
                    var p = new (float, float, float)[8]; float z = R(-0.2f, 0.05f), w = R(0.04f, 0.12f), f = R(1f, 3f);
                    for (var k = 0; k < p.Length; k++) p[k] = (-1.4f + k * 0.4f, 0.022f, z + (float)Math.Sin(k * f) * w);
                    Tube(p, 0.018f, 3, Skin.Plain, Half(0.7) ? Dark : Cloth());
                }
                if (Half(0.4)) Box(R(-0.8f, 0.8f), 0.12f, 0.05f, 0.3f, 0.22f, 0.14f, Skin.Paint, Shade(Cloth(), 0.9f));
            }

            private void PipeWall()
            {
                var y = R(0.25f, 0.6f); var skin = Pick(Skin.Rust, Skin.Paint, Skin.Steel); var tint = skin == Skin.Rust ? Own : skin == Skin.Paint ? Shade(Cloth(), 0.9f) : Pale;
                foreach (var (h, r) in new[] { (y, 0.07f), (y + 0.22f, 0.045f) })
                {
                    Push(0, h, 0.02f, Turn.Roll(-90)); Cyl(0, -1.5f, 0, r, 3f, 7, skin, tint, false); foreach (var j in new[] { -0.9f, 0.6f }) Cyl(0, j, 0, r * 1.45f, 0.08f, 7, skin, Shade(tint, 0.85f)); Pop();
                }
                foreach (var x in new[] { -1f, 0.9f }) Box(x, (y + 0.25f) / 2, 0.06f, 0.05f, y + 0.25f, 0.08f, Skin.Steel, Iron);
                if (Half()) { Push(0.2f, y, -0.12f, Turn.Pitch(-90)); Cyl(0, 0, 0, 0.11f, 0.03f, 8, Skin.Paint, C(0xb0382a)); Pop(); }
                if (Half()) Blot(Mark.Splash, R(-0.6f, 0.6f), -0.35f, 1f, 0.8f, C(0x3a3a34), 0.6f);
                Solid(0, y, 0.02f, 2.9f, 0.3f, 0.1f, 0, false);
            }

            private void Hose()
            {
                var p = new (float, float, float)[26]; var tint = Pick(C(0x2f6a4a), C(0xb0502a), C(0x38342f));
                for (var k = 0; k < p.Length; k++) { var a = k * 0.72f; var r = 0.3f + 0.05f * (float)Math.Sin(k * 1.7f); p[k] = k < 22 ? ((float)Math.Cos(a) * r, 0.025f + k * 0.003f, (float)Math.Sin(a) * r) : (-0.3f - (k - 21) * 0.26f, 0.025f, 0.1f + (float)Math.Sin(k) * 0.12f); }
                Tube(p, 0.024f, 4, Skin.Plain, tint); Under(0, 0, 0.7f, 0.7f, 0.35f);
            }

            // --- cloth -----------------------------------------------------------------------------------------------------

            /// <summary>A tarpaulin roped down over goods.</summary>
            private void Tarp()
            {
                float w = R(1.4f, 2f), d = R(1f, 1.4f), h = R(0.5f, 0.9f), px = R(0, 9), pz = R(0, 9); var tint = Cloth();
                float H(float u, float v)
                {
                    float a = Math.Min(u, 1 - u), b = Math.Min(v, 1 - v), e = Math.Min(1, Math.Min(a * w, b * d) / 0.24f);
                    return 0.02f + h * e * e * (3 - 2 * e) * (0.82f + 0.18f * (float)(Math.Sin(u * 5 + px) * Math.Cos(v * 4 + pz)));
                }
                Sheet(8, 6, (u, v) => ((u - 0.5f) * w * (1.12f - 0.12f * H(u, v) / h), H(u, v), (v - 0.5f) * d * (1.12f - 0.12f * H(u, v) / h)), w, d, Skin.Canvas, (u, v) => Shade(tint, 0.85f + 0.15f * H(u, v) / h));
                foreach (var x in new[] { -0.25f, 0.28f }) Tube(new[] { (x * w, 0.02f, -d * 0.56f), (x * w, h * 0.96f, -d * 0.22f), (x * w, h * 1.02f, 0.05f), (x * w, h * 0.96f, d * 0.24f), (x * w, 0.02f, d * 0.56f) }, 0.014f, 3, Skin.Burlap, Pale);
                Under(0, 0, w, d); Solid(0, h * 0.42f, 0, w * 0.76f, h * 0.8f, d * 0.72f);
            }

            /// <summary>A canopy off the wall behind on two poles, things kept under it.</summary>
            private void LeanTo()
            {
                float w = R(2.2f, 3f), d = R(1.3f, 1.6f), y0 = R(2.15f, 2.4f), y1 = y0 - R(0.3f, 0.5f), z0 = d / 2 + 0.05f; var tin = Half(0.35); var tint = Cloth();
                Sheet(tin ? 1 : 6, tin ? 1 : 4, (u, v) => ((u - 0.5f) * w, y1 + (y0 - y1) * v - (tin ? 0 : 0.14f * (float)(Math.Sin(u * Math.PI) * Math.Sin(v * Math.PI))), z0 - (1 - v) * d), w, d, tin ? Skin.Tin : Skin.Canvas, (u, v) => tin ? C(0x9a9890) : tint, (u, v) => tin ? 0 : -0.015f * (1 - v));
                foreach (var s in new[] { -1, 1 }) { Pole(s * (w / 2 - 0.08f), 0, z0 - d + 0.08f, s * (w / 2 - 0.08f), y1 + 0.03f, z0 - d + 0.05f, 0.035f, Skin.Planks, Wood()); Solid(s * (w / 2 - 0.08f), y1 / 2, z0 - d + 0.08f, 0.12f, y1, 0.12f, 0, true); }
                Pole(-w / 2, y1, z0 - d + 0.05f, w / 2, y1, z0 - d + 0.05f, 0.03f, Skin.Planks, Wood());
                Solid(0, (y0 + y1) / 2 - 0.06f, z0 - d / 2, w * 0.96f, 0.05f, d * 0.94f, 0, false);
                In(-w * 0.24f, 0, z0 - 0.4f, 0, () => { if (Half()) Crates(2); else Sacks(5); });
                In(w * 0.26f, 0, z0 - 0.42f, 0, () => { if (Half()) Drum(0, 0, false); else Cartons(3); });
                if (Half(0.6)) Lantern(R(-0.4f, 0.4f), y1 - 0.52f, z0 - d + 0.1f, false);
            }

            /// <summary>A trader's stall: a striped canopy on four poles, a counter with goods, more behind it and before it.</summary>
            private void Stall()
            {
                float w = R(2.1f, 2.7f), d = R(1.4f, 1.7f), y = R(2.05f, 2.25f); var a = Cloth(); var b = Half(0.6) ? C(0xe6dcc4) : Cloth(); var wood = Wood(); const int N = 6; var steel = Half();
                for (var k = 0; k < N; k++)
                {
                    var c = k % 2 == 0 ? a : b; var u0 = k / (float)N;
                    Sheet(1, 3, (u, v) => ((u0 + u / N - 0.5f) * w * 1.08f, y - 0.32f * v * v - (v > 0.99f ? 0.12f : 0), d / 2 + 0.1f - v * (d + 0.35f)), w / N, d, Skin.Canvas, (u, v) => c, (u, v) => -0.02f * v);
                }
                foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Pole(sx * w / 2, 0, sz * d / 2, sx * w / 2, sz > 0 ? y : y - 0.18f, sz * d / 2, 0.03f, steel ? Skin.Steel : Skin.Planks, steel ? Pale : wood);
                Solid(0, y - 0.16f, -0.05f, w, 0.05f, d * 1.05f, 0, false);
                // the counter and what is on it
                var cz = -d / 2 + 0.3f; var skirt = Half(0.4);
                Box(0, 0.4f, cz, w - 0.15f, 0.78f, 0.55f, skirt ? Skin.Canvas : Skin.Planks, skirt ? Cloth() : Shade(wood, 0.85f)); Box(0, 0.81f, cz, w - 0.05f, 0.05f, 0.68f, Skin.Planks, Shade(wood, 1.05f));
                Solid(0, 0.4f, cz, w - 0.2f, 0.76f, 0.5f); Under(0, cz, w, 0.8f, 0.7f);
                for (var k = 0; k < 4; k++)
                {
                    var x = (k - 1.5f) * (w - 0.5f) / 3.4f;
                    switch (_r.Int(0, 4))
                    {
                        case 0: Bottles(x, 0.84f, cz, 0.16f, 4); break;
                        case 1: Box(x, 0.88f, cz, 0.36f, 0.08f, 0.3f, Skin.Canvas, Cloth()); Box(x + 0.02f, 0.95f, cz, 0.32f, 0.07f, 0.28f, Skin.Canvas, Cloth()); break;
                        default: Open(x, 0.835f, cz, 0.4f, 0.13f, 0.4f); break;
                    }
                }
                In(-w * 0.32f, 0, 0.35f, R(-10, 10), () => Crates(1)); In(w * 0.26f, 0, 0.36f, 0, () => Sacks(3));
                In(w * 0.3f, 0, cz - 0.6f, 0, () => { Open(0, 0, 0, 0.5f, 0.26f, 0.4f); Under(0, 0, 0.5f, 0.4f); });
                if (Half(0.7)) Lantern(R(-0.5f, 0.5f), y - 0.75f, cz - 0.1f, false);
            }

            /// <summary>What was spilt, more than once: one place of it, one or two beside it and drops, no two alike.</summary>
            private void Spilt(Mark mark, float size, Rgb tint, float a)
            {
                Blot(mark, 0, 0, size, size * R(0.55f, 1f), tint, a);
                for (var k = _r.Int(1, 3); k > 0; k--) { float t = R(0, 6.28f), d = size * R(0.35f, 0.75f), s = size * R(0.22f, 0.6f); Blot(mark, (float)Math.Cos(t) * d, (float)Math.Sin(t) * d, s, s * R(0.5f, 1f), tint, a * R(0.6f, 1f)); }
            }

            /// <summary>A line of washing between two posts, or along a wall.</summary>
            private void Washing(bool posts)
            {
                float w = R(2.6f, 3.4f), y = R(1.75f, 2.05f), z = posts ? 0 : -0.12f;
                if (posts) foreach (var s in new[] { -1, 1 }) { Pole(s * w / 2, 0, 0, s * (w / 2 + 0.05f), y + 0.12f, 0, 0.035f, Skin.Planks, Wood()); Under(s * w / 2, 0, 0.2f, 0.2f); Solid(s * w / 2, y / 2, 0, 0.1f, y, 0.1f, 0, true); }
                float Y(float x) => y - 0.1f * (1 - 4 * x * x / (w * w));
                Tube(new[] { (-w / 2, y, z), (-w / 4, Y(-w / 4), z), (0f, Y(0), z), (w / 4, Y(w / 4), z), (w / 2, y, z) }, 0.009f, 3, Skin.Burlap, Pale);
                for (var x = -w / 2 + 0.25f; x < w / 2 - 0.3f;)
                {
                    float cw = R(0.35f, 0.8f), ch = R(0.45f, 1f); if (x + cw > w / 2 - 0.1f) break;
                    var tint = Half(0.3) ? C(0xe0dccf) : Cloth(); float x0 = x, ph = R(0, 6);
                    Sheet(4, 4, (u, v) => (x0 + u * cw, Y(x0 + u * cw) - v * ch, z + 0.05f * (float)Math.Sin(u * 6 + ph) * v), cw, ch, Skin.Canvas, (u, v) => Shade(tint, v > 0.9f ? 0.9f : 1), (u, v) => -0.07f * v);
                    Solid(x0 + cw / 2, y - 0.1f - ch / 2, z, cw * 0.9f, ch * 0.9f, 0.03f, 0, false, true);
                    x += cw + R(0.06f, 0.35f);
                }
            }

            private void Mattress()
            {
                float w = R(1.7f, 1.9f), d = R(0.75f, 0.95f); var tint = Pick(C(0xcfc6b0), C(0xa8b4b8), C(0xc8a890), C(0xb8b098)); var blanket = Cloth();
                Push(0, 0, 0, Turn.Yaw(R(-6, 6)));
                Box(0, 0.075f, 0, w, 0.15f, d, Skin.Canvas, tint, 0.96f); Lump(-w / 2 + 0.24f, 0.13f, 0, 0.17f, 0.05f, 0.27f, 0, Skin.Canvas, Shade(tint, 1.12f), 7, 2);
                Sheet(5, 3, (u, v) => (w * (0.02f + u * 0.46f), 0.175f + 0.025f * (float)Math.Sin(u * 9 + v * 4) - (v < 0.01f || v > 0.99f ? 0.1f : 0), (v - 0.5f) * d * 1.08f), 0.9f, d, Skin.Canvas, (u, v) => blanket);
                Pop();
                Under(0, 0, w, d, 0.6f); Solid(0, 0.07f, 0, w * 0.94f, 0.13f, d * 0.9f, 0, false);
            }

            private void Bedroll()
            {
                var tint = Cloth();
                Push(0, 0, 0, Turn.Yaw(R(-15, 15)));
                Sheet(6, 3, (u, v) => ((u - 0.5f) * 1.75f, 0.035f + 0.02f * (float)Math.Sin(u * 7 + v * 5), (v - 0.5f) * 0.62f), 1.75f, 0.62f, Skin.Canvas, (u, v) => u < 0.2f ? Shade(tint, 1.2f) : tint);
                Push(-0.78f, 0.1f, 0, Turn.Pitch(90)); Cyl(0, -0.3f, 0, 0.09f, 0.6f, 7, Skin.Canvas, Shade(tint, 0.85f)); Pop();
                Pop();
                Under(0, 0, 1.75f, 0.65f, 0.4f);
            }

            /// <summary>A woven mat or a rug, its bands of colour.</summary>
            private void Mat(float w, float d)
            {
                var a = Cloth(); var b = Cloth(); var c = Shade(Cloth(), 0.8f); var yaw = R(-8, 8);
                Push(0, 0, 0, Turn.Yaw(yaw));
                Sheet(12, 3, (u, v) => ((u - 0.5f) * w, 0.02f + 0.008f * (float)Math.Sin(u * 11 + v * 7), (v - 0.5f) * d), w, d, Half() ? Skin.Burlap : Skin.Canvas, (u, v) => { var k = (int)(u * 11.99f); return k is 0 or 11 ? c : k is 2 or 9 ? b : k is 5 or 6 && v > 0.2f && v < 0.8f ? b : a; });
                Pop();
                Under(0, 0, w, d, 0.3f, yaw);
            }

            /// <summary>A rail of clothes for sale.</summary>
            private void Racks()
            {
                var w = R(1.3f, 1.8f); foreach (var s in new[] { -1, 1 }) { Pole(s * w / 2, 0, 0, s * w / 2, 1.5f, 0, 0.02f, Skin.Steel, Iron, 4); Pole(s * w / 2, 0.02f, -0.28f, s * w / 2, 0.02f, 0.28f, 0.02f, Skin.Steel, Iron, 4); }
                Pole(-w / 2, 1.5f, 0, w / 2, 1.5f, 0, 0.016f, Skin.Steel, Iron, 4);
                for (var x = -w / 2 + 0.1f; x < w / 2 - 0.05f; x += R(0.07f, 0.13f)) { float h = R(0.6f, 0.95f), x0 = x; var t = Cloth(); Sheet(2, 2, (u, v) => (x0 + 0.02f * (float)Math.Sin(v * 3 + x0 * 9), 1.47f - v * h, (u - 0.5f) * (0.36f + 0.1f * v)), 0.45f, h, Skin.Canvas, (u, v) => t); }
                Under(0, 0, w, 0.6f, 0.45f); Solid(0, 1f, 0, w * 0.95f, 0.8f, 0.3f, 0, true);
            }

            private void Parasol()
            {
                var a = Cloth(); var b = Half() ? C(0xe8e0cc) : a; var y = R(2f, 2.3f); const int N = 8; const float Rad = 1.15f;
                Push(0, 0, 0, Turn.Roll(R(-5, 5))); Pole(0, 0, 0, 0, y + 0.3f, 0, 0.022f, Skin.Steel, Pale, 5);
                for (var k = 0; k < N; k++) { float t0 = k * 6.2832f / N, t1 = (k + 1) * 6.2832f / N; var c = k % 2 == 0 ? a : b; Sheet(1, 2, (u, v) => { var t = t0 + (t1 - t0) * u; return ((float)Math.Cos(t) * Rad * v, y + 0.3f - 0.32f * v * v - (v > 0.99f ? 0.03f : 0), (float)Math.Sin(t) * Rad * v); }, 0.9f, Rad, Skin.Canvas, (u, v) => c, (u, v) => -0.012f * v); }
                Pop();
                Cyl(0, 0.7f, 0, 0.42f, 0.035f, 10, Skin.Plain, Pick(C(0xd8d4c8), a)); Lathe(0, 0, 0, new[] { (0.24f, 0f), (0.2f, 0.07f) }, 8, Skin.Concrete, Pale); for (var k = 0; k < 3; k++) Stool((float)Math.Cos(k * 2.1f + 0.4f) * 0.8f, (float)Math.Sin(k * 2.1f + 0.4f) * 0.8f); Bottles(0, 0.735f, 0, 0.18f, 3);
                Under(0, 0, 0.9f, 0.9f, 0.5f); Solid(0, 0.55f, 0, 0.6f, 0.36f, 0.6f, 0, true); Solid(0, y + 0.1f, 0, 1.75f, 0.05f, 1.75f, 0, false); Solid(0, y + 0.1f, 0, 1.75f, 0.05f, 1.75f, 45, false);   // (two squares crossed: a round shadow)
            }

            // --- furniture and signs ---------------------------------------------------------------------------------------

            private void Table(float w, float d)
            {
                var tint = Wood(); var metal = Half(0.25);
                Box(0, 0.73f, 0, w, 0.05f, d, metal ? Skin.Steel : Skin.Planks, metal ? Pale : tint);
                foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Box(sx * (w / 2 - 0.07f), 0.35f, sz * (d / 2 - 0.07f), 0.06f, 0.7f, 0.06f, metal ? Skin.Steel : Skin.Planks, Shade(tint, 0.75f));
                Under(0, 0, w, d); Solid(0, 0.6f, 0, w * 0.92f, 0.22f, d * 0.88f, 0, true);
                Bottles(-w * 0.25f, 0.755f, 0, 0.12f, _r.Int(1, 3)); Push(w * 0.18f, 0.755f, 0, Turn.Yaw(R(-30, 30))); Box(0, 0.05f, 0, 0.28f, 0.1f, 0.2f, Skin.Paint, Cloth()); Pop(); Flat(0, 0.762f, -0.12f, 0.3f, 0.22f, R(-30, 30), 0, Skin.Print, Pale);
                Lathe(w * 0.38f, 0.755f, -0.1f, new[] { (0.035f, 0f), (0.045f, 0.09f) }, 7, Skin.Tin, Pale, true, 0.03f, Dark);
            }

            private void Bench(float w)
            {
                var tint = Half(0.3) ? Cloth() : Wood();
                Box(0, 0.44f, 0.08f, w, 0.04f, 0.16f, Skin.Planks, tint); Box(0, 0.44f, -0.1f, w, 0.04f, 0.16f, Skin.Planks, Shade(tint, 0.92f));
                foreach (var s in new[] { -1, 1 }) Box(s * (w / 2 - 0.15f), 0.21f, 0, 0.06f, 0.42f, 0.32f, Skin.Planks, Shade(tint, 0.7f), 0.8f);
                Under(0, 0, w, 0.4f); Solid(0, 0.36f, 0, w * 0.94f, 0.12f, 0.3f, 0, true);
            }

            private void Stool(float x, float z)
            {
                var tint = Half(0.4) ? Cloth() : Wood();
                Cyl(x, 0.4f, z, 0.17f, 0.04f, 8, Half(0.5) ? Skin.Planks : Skin.Plain, tint);
                for (var k = 0; k < 3; k++) { var a = k * 2.09f; Pole(x + (float)Math.Cos(a) * 0.17f, 0, z + (float)Math.Sin(a) * 0.17f, x + (float)Math.Cos(a) * 0.09f, 0.41f, z + (float)Math.Sin(a) * 0.09f, 0.016f, Skin.Steel, Iron, 3); }
                Under(x, z, 0.38f, 0.38f); Solid(x, 0.36f, z, 0.26f, 0.08f, 0.26f, 0, false);
            }

            private void SignBoard()
            {
                float w = R(1f, 1.6f), h = R(0.5f, 0.8f), y = R(0.7f, 1.1f); var wood = Wood(); var paint = Cloth();
                Push(0, 0, 0, Turn.Roll(R(-3, 3)));
                foreach (var s in new[] { -1, 1 }) Box(s * w * 0.38f, (y + h) / 2, 0.03f, 0.07f, y + h, 0.05f, Skin.Planks, Shade(wood, 0.8f));
                Box(0, y + h / 2, 0, w, h, 0.03f, Half() ? Skin.Planks : Skin.Paint, paint); Printed(0, y + h / 2, -0.02f, w * 0.84f, h * 0.7f, Half() ? C(0xf0e8d0) : Dark);
                Pop();
                Under(0, 0, w, 0.25f, 0.4f); Solid(0, y + h / 2, 0, w * 0.94f, h * 0.94f, 0.05f, 0, false); Solid(0, 0.4f, 0, w * 0.8f, 0.8f, 0.05f, 0, true);
            }

            private void ASign()
            {
                var tint = Cloth();
                foreach (var s in new[] { -1, 1 }) { Push(0, 0, s * 0.2f, Turn.Pitch(-s * 13)); Box(0, 0.42f, 0, 0.55f, 0.84f, 0.025f, Skin.Planks, tint); if (s < 0) Printed(0, 0.46f, -0.02f, 0.45f, 0.6f, C(0xf0e8d0)); Pop(); }
                Under(0, 0, 0.6f, 0.5f); Solid(0, 0.4f, 0, 0.5f, 0.76f, 0.2f);
            }

            private void Shelf()
            {
                float w = R(1.1f, 1.5f), h = R(1.3f, 1.7f); var metal = Half(); var skin = metal ? Skin.Steel : Skin.Planks; var tint = metal ? C(0x8a8a86) : Wood(); const int Rows = 3;
                foreach (var s in new[] { -1, 1 }) foreach (var q in new[] { -0.17f, 0.17f }) Box(s * w / 2, h / 2, q, 0.045f, h, 0.045f, skin, Shade(tint, 0.8f));
                for (var k = 0; k <= Rows; k++)
                {
                    var y = 0.12f + k * (h - 0.2f) / Rows; Box(0, y, 0, w, 0.03f, 0.4f, skin, tint, 1, false, true);
                    for (var x = -w / 2 + 0.16f; x < w / 2 - 0.12f; x += R(0.2f, 0.42f))
                    {
                        if (!Half(0.72)) continue;
                        var g = R(0.1f, 0.22f);
                        if (Half(0.3)) Lathe(x, y + 0.015f, 0, new[] { (0.06f, 0f), (0.06f, g) }, 6, Half() ? Skin.Tin : Skin.Plain, Half() ? Pale : Pick(Goods));
                        else Box(x, y + 0.015f + g / 2, R(-0.05f, 0.05f), R(0.14f, 0.26f), g, 0.24f, Pick(Skin.Carton, Skin.Paint, Skin.Canvas), Half() ? C(0xb08a5c) : Cloth());
                    }
                }
                Under(0, 0, w, 0.45f); Solid(0, h / 2, 0, w * 0.95f, h * 0.95f, 0.3f);
            }

            private void Locker()
            {
                var tint = Shade(Pick(C(0x7f8f94), C(0x5f7a6a), C(0x8a7f6a)), R(0.85f, 1.05f)); var n = _r.Int(2, 4);
                for (var k = 0; k < n; k++)
                {
                    var x = (k - (n - 1) / 2f) * 0.42f; Box(x, 0.9f, 0, 0.4f, 1.8f, 0.45f, Skin.Paint, Shade(tint, R(0.9f, 1.08f)));
                    if (Half(0.35)) { Box(x, 0.92f, -0.226f, 0.36f, 1.7f, 0.01f, Skin.Plain, Dark); Push(x - 0.2f, 0.92f, -0.23f, Turn.Yaw(R(40, 80))); Box(0.19f, 0, 0, 0.38f, 1.7f, 0.02f, Skin.Paint, Shade(tint, 0.85f)); Pop(); }
                    else for (var j = 0; j < 3; j++) Box(x, 1.5f + j * 0.05f, -0.228f, 0.2f, 0.015f, 0.01f, Skin.Plain, Dark);
                }
                Under(0, 0, n * 0.42f, 0.5f); Solid(0, 0.88f, 0, n * 0.39f, 1.72f, 0.36f);
            }

            private void Desk()
            {
                var tint = Pick(C(0xc8c4b8), C(0x9aa4a6), C(0xb09a78)); float w = R(1.2f, 1.5f);
                Box(0, 0.72f, 0, w, 0.04f, 0.68f, Skin.Paint, tint); foreach (var s in new[] { -1, 1 }) Box(s * (w / 2 - 0.22f), 0.35f, 0, 0.4f, 0.7f, 0.6f, Skin.Paint, Shade(tint, 0.85f));
                for (var k = 0; k < 4; k++) Flat(R(-0.5f, 0.5f), 0.745f + k * 0.002f, R(-0.2f, 0.2f), 0.21f, 0.29f, R(0, 360), 0, Skin.Print, Pale, 0, 0, 0.5f, 0.5f);
                Under(0, 0, w, 0.75f); Solid(0, 0.36f, 0, w * 0.94f, 0.7f, 0.58f);
                for (var k = 0; k < 5; k++) Flat(R(-0.9f, 0.9f), 0.03f, R(-0.9f, -0.4f), 0.21f, 0.29f, R(0, 360), R(0, 8), Skin.Print, Shade(Pale, R(0.8f, 1)), 0, 0, 0.5f, 0.5f);
            }

            // --- the street ------------------------------------------------------------------------------------------------

            private void Jersey()
            {
                var tint = Shade(C(0xa8a49a), R(0.85f, 1.05f)); const float L = 1.9f;
                Push(0, 0, 0, Turn.Yaw(R(-4, 4)));
                Box(0, 0.1f, 0, L, 0.2f, 0.55f, Skin.Concrete, tint); Box(0, 0.32f, 0, L, 0.24f, 0.5f, Skin.Concrete, tint, 0.62f); Box(0, 0.62f, 0, L * 0.985f, 0.4f, 0.26f, Skin.Concrete, tint, 0.85f);
                if (Half(0.4)) for (var k = 0; k < 4; k++) Box(-0.7f + k * 0.46f, 0.62f, -0.118f, 0.22f, 0.2f, 0.03f, Skin.Paint, k % 2 == 0 ? C(0xc03a2a) : C(0xe8e0d0));
                Pop();
                Under(0, 0, L, 0.6f, 0.7f); Solid(0, 0.4f, 0, L * 0.96f, 0.78f, 0.26f);
            }

            private void Barrier()
            {
                foreach (var s in new[] { -1, 1 }) foreach (var q in new[] { -1, 1 }) Pole(s * 0.7f, 0, q * 0.25f, s * 0.7f, 0.95f, q * 0.02f, 0.025f, Skin.Planks, Wood(), 4);
                for (var k = 0; k < 6; k++) Box(-0.75f + k * 0.3f, 0.82f, -0.05f, 0.3f, 0.16f, 0.03f, Skin.Paint, k % 2 == 0 ? C(0xd06a20) : C(0xe8e2d4));
                Under(0, 0, 1.6f, 0.5f, 0.35f); Solid(0, 0.6f, 0, 1.6f, 0.6f, 0.06f, 0, true);
            }

            private void Cone(float x, float z)
            {
                var orange = C(0xd8561c);
                Box(x, 0.02f, z, 0.34f, 0.04f, 0.34f, Skin.Plain, C(0xb04a18)); Lathe(x, 0.04f, z, new[] { (0.13f, 0f), (0.1f, 0.15f) }, 8, Skin.Plain, orange, false); Lathe(x, 0.04f, z, new[] { (0.1f, 0.15f), (0.065f, 0.31f) }, 8, Skin.Plain, C(0xe4e0d6), false); Lathe(x, 0.04f, z, new[] { (0.065f, 0.31f), (0.025f, 0.48f) }, 8, Skin.Plain, orange);
                Under(x, z, 0.36f, 0.36f); Solid(x, 0.2f, z, 0.14f, 0.36f, 0.14f, 0, false);
            }

            private void Bags(int n)
            {
                for (var k = 0; k < n; k++)
                {
                    float s = R(0.2f, 0.32f), x = R(-0.6f, 0.6f), z = R(-0.25f, 0.2f), y = k > 3 ? 0.25f : 0; var tint = Pick(C(0x26282a), C(0x26282a), C(0xd8d6cc), C(0x35506a), C(0x3a4a35));
                    Lump(x, y, z, s, s * 0.75f, s * 0.95f, R(0, 360), Skin.Plain, tint, 7, 3, 0.16f); Lathe(x, y + s * 1.44f, z, new[] { (0.03f, 0f), (0.06f, 0.07f) }, 5, Skin.Plain, tint, false);
                    if (y == 0) Under(x, z, s * 2, s * 2);
                }
                Solid(0, 0.2f, 0, 1f, 0.36f, 0.45f, 0, true); Blot(Mark.Stain, R(-0.3f, 0.3f), -0.4f, 1.6f, 1.2f, C(0x3a3428), 0.55f);
            }

            private void Litter(int n, float r)
            {
                for (var k = 0; k < n; k++)
                {
                    float a = R(0, 6.28f), d = r * (float)Math.Sqrt(R(0, 1)), x = (float)Math.Cos(a) * d, z = (float)Math.Sin(a) * d;
                    switch (_r.Int(0, 6))
                    {
                        case 0: case 1: case 2: Flat(x, 0.03f, z, R(0.12f, 0.3f), R(0.1f, 0.22f), R(0, 360), R(0, 12), Skin.Print, Shade(C(0xe0d8c4), R(0.75f, 1.05f)), 0, _r.Int(0, 1) * 0.5f, 0.5f, 0.5f); break;
                        case 3: Flat(x, 0.028f, z, R(0.25f, 0.5f), R(0.2f, 0.4f), R(0, 360), R(0, 6), Skin.Carton, Shade(C(0xb08a5c), R(0.75f, 1.05f))); break;
                        case 4: Push(x, 0.035f, z, Turn.Yaw(R(0, 360)) * Turn.Pitch(90)); { var tin = Half(); Cyl(0, 0, 0, 0.033f, 0.11f, 6, tin ? Skin.Tin : Skin.Paint, tin ? Pale : Cloth()); } Pop(); break;
                        case 5: Flat(x, 0.03f, z, R(0.12f, 0.3f), R(0.12f, 0.26f), R(0, 360), R(4, 18), Skin.Plain, Cloth()); break;
                        default: Bottles(x, 0, z, 0.02f, 1); break;
                    }
                }
            }

            private void Trolley()
            {
                var down = Half(); var y = down ? -0.6f : 0;
                Push(0, down ? 0.28f : 0, 0, down ? Turn.Yaw(R(0, 360)) * Turn.Pitch(88) : Turn.Yaw(R(0, 360)));
                var c = C(0x9a9c9a);
                foreach (var z in new[] { -1, 1 }) { Pole(-0.4f, y + 0.12f, z * 0.2f, 0.35f, y + 0.12f, z * 0.24f, 0.014f, Skin.Steel, c, 3); Pole(0.35f, y + 0.12f, z * 0.24f, 0.42f, y + 1f, z * 0.26f, 0.014f, Skin.Steel, c, 3); Sheet(1, 1, (u, v) => (-0.46f + u * 0.85f, y + 0.45f + v * 0.42f, z * (0.2f + 0.06f * v)), 0.85f, 0.42f, Skin.Net, (a, b) => c); }
                Sheet(1, 1, (u, v) => (-0.4f + u * 0.78f, y + 0.45f, (v - 0.5f) * 0.4f), 0.8f, 0.4f, Skin.Net, (a, b) => c); Sheet(1, 1, (u, v) => (-0.46f - 0.04f * v, y + 0.45f + v * 0.42f, (u - 0.5f) * 0.44f), 0.44f, 0.42f, Skin.Net, (a, b) => c); Pole(0.42f, y + 1f, -0.26f, 0.42f, y + 1f, 0.26f, 0.02f, Skin.Plain, C(0xb03a2a), 4);
                Pop(); Under(0, 0, 0.9f, 0.7f, 0.4f); Solid(0, 0.3f, 0, 0.5f, 0.5f, 0.4f, 0, true);
            }

            /// <summary>A cook's counter with stools before it, steam pots, a lit sign over it.</summary>
            private void Noodle()
            {
                var tint = Cloth(); var neon = Pick(Neons); const float W = 2.2f;
                Box(0, 0.48f, 0, W, 0.96f, 0.6f, Skin.Paint, tint); Box(0, 0.98f, -0.08f, W + 0.1f, 0.05f, 0.85f, Skin.Planks, Wood()); foreach (var s in new[] { -1, 1 }) Pole(s * W / 2, 0.9f, 0.25f, s * W / 2, 2.2f, 0.25f, 0.03f, Skin.Steel, Iron, 5);
                // (its roof is what the camera sees: striped cloth, tin sheets off something else, a tarpaulin with a patch on it)
                switch (_look % 3)
                {
                    case 0: { var o = C(0xcbbd9c); for (var k = 0; k < 6; k++) { var c = k % 2 == 0 ? tint : o; var u0 = k / 6f; Sheet(1, 3, (u, v) => ((u0 + u / 6 - 0.5f) * (W + 0.3f), 2.25f - 0.28f * v * v - (v > 0.99f ? 0.1f : 0), 0.45f - v * 1.35f), W / 6, 1.4f, Skin.Canvas, (u, v) => c, (u, v) => -0.015f * v); } break; }
                    case 1: for (var k = 0; k < 4; k++) { var rust = Half(0.4); Push(-0.96f + k * 0.64f, 2.14f + k % 2 * 0.018f, -0.22f, Turn.Pitch(-11 + R(-1.5f, 1.5f))); Box(0, 0, 0, 0.7f, 0.02f, 1.4f + R(-0.08f, 0.1f), rust ? Skin.Rust : Skin.Tin, rust ? Own : Shade(C(0x9a9c98), R(0.8f, 1.05f)), 1, true); Pop(); } Lathe(R(-0.7f, 0.7f), 2.19f, -0.1f, new[] { (0.2f, 0f), (0.23f, 0.06f), (0.2f, 0.12f) }, 9, Skin.Plain, C(0x33302c), true, 0.07f, Dark); break;
                    default: { var o = Shade(tint, 0.72f); Sheet(6, 3, (u, v) => ((u - 0.5f) * (W + 0.3f), 2.25f - 0.28f * v * v - 0.05f * (float)Math.Sin(u * 9.42f) * (float)Math.Sin(u * 9.42f), 0.45f - v * 1.35f), W, 1.4f, Skin.Canvas, (u, v) => Shade(tint, 1f - 0.14f * v), (u, v) => -0.015f * v); Push(R(-0.6f, 0.6f), 2.225f, 0.02f, Turn.Yaw(R(-12, 12)) * Turn.Pitch(-7)); Box(0, 0, 0, 0.62f, 0.012f, 0.5f, Skin.Canvas, o); Pop(); break; }
                }
                Box(0, 2f, -0.62f, W * 0.8f, 0.3f, 0.06f, Skin.Paint, Dark); Printed(0, 2f, -0.66f, W * 0.76f, 0.26f, neon, 2f);
                for (var k = 0; k < 2; k++) Lathe(-0.6f + k * 0.5f, 1f, 0.08f, new[] { (0.15f, 0f), (0.16f, 0.22f) }, 9, Skin.Tin, Pale, true, 0.05f, C(0x8a6a44)); for (var k = 0; k < 4; k++) Lathe(0.3f + k * 0.18f, 1f, -0.25f, new[] { (0.035f, 0f), (0.07f, 0.06f) }, 7, Skin.Plain, Pick(C(0xe8e4d8), C(0x3f7f9a), C(0xb04a3a)), true, 0.03f, C(0xc89a50));
                for (var k = 0; k < 3; k++) Stool(-0.7f + k * 0.7f, -0.85f);
                Lamp(0, -0.8f, 4.5f, neon, 0.7f); Lamp(0, 0.1f, 3f, Lights[0], 0.9f); Under(0, 0, W, 0.8f, 0.7f); Solid(0, 0.5f, 0, W * 0.95f, 0.95f, 0.5f); Solid(0, 2.12f, -0.2f, W, 0.05f, 1.2f, 0, false); Blot(Mark.Splash, 0.4f, -0.8f, 1.6f, 1f, C(0x2e2a26), 0.6f);
            }

            // --- what grows ------------------------------------------------------------------------------------------------

            private void Weed(float x, float z)
            {
                float h = R(0.2f, 0.6f), w = h * R(0.9f, 1.4f), yaw = R(0, 180); var c = _r.Int(0, 3); var tint = Shade(Pick(Greens), R(0.8f, 1.1f));
                Card(x, 0, z, w, h, yaw, Skin.Grass, tint, c, R(-12, 12)); Card(x, 0, z, w, h, yaw + 85, Skin.Grass, tint, c + 1, R(-12, 12));
            }
            private void Weeds(int n, float r) { for (var k = 0; k < n; k++) Weed(R(-r, r), R(-r, r)); if (Half(0.6)) Blot(Mark.Moss, 0, 0, r * 3.2f, r * 2.8f, C(0x6f7a40), 0.5f); }

            private void Shrub()
            {
                float s = R(0.5f, 0.95f); var tint = Shade(Pick(C(0x77794f), C(0x8c8459), C(0x5f6e48)), R(0.85f, 1.1f));
                // (sprays out of one root, the lowest nearly flat: from above, where the camera is, a crown and not a ring)
                foreach (var (n, low, high, y, w, h) in new[] { (5, 60f, 76f, 0.03f, 0.75f, 0.8f), (5, 34f, 50f, 0.06f, 0.75f, 0.85f), (4, 8f, 22f, 0.1f, 0.65f, 0.85f) })
                    for (var k = 0; k < n; k++) { float a = (k + n * 0.13f) * 6.283f / n + R(-0.3f, 0.3f); Card((float)Math.Cos(a) * s * 0.06f, y, (float)Math.Sin(a) * s * 0.06f, s * w * R(0.85f, 1.15f), s * h * R(0.85f, 1.15f), 90 - a * 57.3f, Skin.Leaf, Shade(tint, (low > 50 ? 0.82f : low > 20 ? 1f : 1.18f) * R(0.88f, 1.12f)), _r.Int(0, 3), R(low, high)); }
                Under(0, 0, s * 1.4f, s * 1.4f, 0.5f); Solid(0, s * 0.4f, 0, s * 0.8f, s * 0.7f, s * 0.8f, 0, true, true);
            }

            private void Planter(float x, float z)
            {
                var tint = Half() ? Cloth() : C(0xa8623f); float r = R(0.13f, 0.2f), h = R(0.2f, 0.34f);
                if (Half(0.4)) { Box(x, h / 2, z, r * 2, h, r * 2, Skin.Planks, Wood()); Flat(x, h + 0.004f, z, r * 1.8f, r * 1.8f, 0, 0, Skin.Earth, C(0x5a4636)); }
                else Lathe(x, 0, z, new[] { (r * 0.75f, 0f), (r, h) }, 8, Half() ? Skin.Tin : Skin.Plaster, tint, true, 0.03f, C(0x5a4636));
                var leaf = Shade(Pick(C(0x7a9a48), C(0x5f8a4a), C(0x8fa050)), R(0.85f, 1.1f)); var high = R(0.25f, 0.6f); var c = _r.Int(0, 3); var skin = Half(0.6) ? Skin.Leaf : Skin.Grass;
                for (var k = 0; k < 3; k++) Card(x, h - 0.02f, z, high * 1.1f, high, k * 60 + R(-10, 10), skin, leaf, c + k, R(-10, 10));
                Solid(x, (h + high * 0.8f) / 2, z, r * 2f, h + high * 0.8f, r * 2f, 0, true, true);
            }

            private void GardenBed()
            {
                float w = R(1.8f, 2.6f), d = R(0.8f, 1.1f); var tint = Wood();
                Box(0, 0.1f, 0, w - 0.06f, 0.16f, d - 0.06f, Skin.Earth, C(0x6f5844));
                foreach (var s in new[] { -1, 1 }) { Box(0, 0.12f, s * d / 2, w, 0.24f, 0.05f, Skin.Planks, tint); Box(s * w / 2, 0.12f, 0, 0.05f, 0.24f, d, Skin.Planks, tint); }
                var leaf = Pick(C(0x7a9a48), C(0x5f8a4a), C(0x9aa050)); var skin = Half(0.7) ? Skin.Leaf : Skin.Grass;
                for (var x = -w / 2 + 0.22f; x < w / 2 - 0.1f; x += 0.3f)
                    for (var q = -1; q <= 1; q += 2)
                    {
                        if (!Half(0.88)) continue;
                        var h = R(0.2f, 0.4f); var yaw = R(0, 90);
                        Card(x, 0.17f, q * d * 0.22f, h * 1.2f, h, yaw, skin, Shade(leaf, R(0.8f, 1.15f)), _r.Int(0, 3)); Card(x, 0.17f, q * d * 0.22f, h * 1.2f, h, yaw + 90, skin, Shade(leaf, R(0.8f, 1.15f)), _r.Int(0, 3));
                    }
                Under(0, 0, w, d, 0.5f); Solid(0, 0.1f, 0, w * 0.97f, 0.22f, d * 0.95f, 0, false);
            }

            // --- work ------------------------------------------------------------------------------------------------------

            private void Sandbags()
            {
                var tint = Shade(C(0xb0a07c), R(0.85f, 1.05f));
                for (var j = 0; j < 3; j++) for (var i = 0; i < 4 - j % 2; i++) if (j < 2 || Half(0.7)) Lump(-0.75f + i * 0.5f + j % 2 * 0.25f, j * 0.18f, R(-0.03f, 0.03f), 0.27f, 0.1f, 0.18f, R(-7, 7), Skin.Burlap, Shade(tint, R(0.85f, 1.1f)), 7, 2);
                Under(0, 0, 2.1f, 0.5f, 0.7f); Solid(0, 0.26f, 0, 1.85f, 0.5f, 0.26f, 0, true);
            }

            private void Wheel(float x, float y, float z, float r)
            {
                Push(x, y, z, Turn.Pitch(90));
                Lathe(0, -0.03f, 0, new[] { (r, 0f), (r, 0.06f) }, 10, Skin.Planks, C(0x6a5a48)); Lathe(0, -0.05f, 0, new[] { (0.05f, 0f), (0.05f, 0.11f) }, 6, Skin.Steel, Iron); Pop();
            }

            private void Handcart()
            {
                var tint = Half(0.4) ? Cloth() : Wood();
                Push(0, 0, 0, Turn.Yaw(R(-8, 8)));
                Push(0, 0.5f, 0, Turn.Roll(R(-6, 6)));
                Box(0, 0, 0, 1.3f, 0.05f, 0.7f, Skin.Planks, tint); foreach (var s in new[] { -1, 1 }) { Box(0, 0.14f, s * 0.34f, 1.3f, 0.24f, 0.03f, Skin.Planks, Shade(tint, 0.9f)); Pole(0.6f, 0, s * 0.3f, 1.35f, 0.12f, s * 0.24f, 0.022f, Skin.Planks, Wood(), 4); }
                Box(-0.64f, 0.14f, 0, 0.03f, 0.24f, 0.7f, Skin.Planks, Shade(tint, 0.9f));
                for (var k = 0; k < 4; k++) Lump(-0.4f + k * 0.2f, 0.02f, R(-0.1f, 0.1f), 0.2f, 0.12f, 0.24f, R(-40, 40), Skin.Burlap, Shade(Half() ? C(0xb09a72) : Cloth(), R(0.85f, 1.1f)), 7, 2);
                Pop();
                Wheel(-0.1f, 0.34f, 0.42f, 0.34f); Wheel(-0.1f, 0.34f, -0.42f, 0.34f); Pole(0.55f, 0.48f, 0, 0.62f, 0, 0, 0.022f, Skin.Planks, Wood(), 4);
                Pop();
                Under(0, 0, 1.4f, 0.95f); Solid(0, 0.5f, 0, 1.2f, 0.4f, 0.6f);
            }

            private void Genset()
            {
                var tint = Shade(Pick(C(0xc8902a), C(0xa83a2a), C(0x3f6a4a)), R(0.85f, 1.05f));
                Box(0, 0.1f, 0, 0.95f, 0.06f, 0.55f, Skin.Steel, Dark); Box(-0.12f, 0.36f, 0, 0.55f, 0.44f, 0.42f, Skin.Paint, tint, 0.95f); Box(0.32f, 0.3f, 0, 0.26f, 0.32f, 0.34f, Skin.Steel, Iron);
                foreach (var s in new[] { -1, 1 }) { Pole(-0.45f, 0.05f, s * 0.27f, -0.45f, 0.66f, s * 0.27f, 0.018f, Skin.Steel, Dark, 4); Pole(0.45f, 0.05f, s * 0.27f, 0.45f, 0.66f, s * 0.27f, 0.018f, Skin.Steel, Dark, 4); Pole(-0.46f, 0.66f, s * 0.27f, 0.46f, 0.66f, s * 0.27f, 0.018f, Skin.Steel, Dark, 4); }
                Tube(new[] { (0.4f, 0.03f, 0f), (0.8f, 0.03f, 0.1f), (1.1f, 0.03f, -0.1f), (1.4f, 0.03f, 0.05f) }, 0.018f, 3, Skin.Plain, Dark);
                Blot(Mark.Oil, 0.2f, -0.2f, 1.5f, 1.2f, C(0x1e1812), 0.75f); Under(0, 0, 1f, 0.6f); Solid(0, 0.35f, 0, 0.88f, 0.6f, 0.46f);
            }

            private void Tools()
            {
                var t = Cloth(); Sheet(4, 3, (u, v) => ((u - 0.5f) * 1.4f, 0.018f + 0.008f * (float)Math.Sin(u * 8 + v * 6), (v - 0.5f) * 0.95f), 1.4f, 0.95f, Skin.Canvas, (u, v) => t);
                for (var k = 0; k < 6; k++) { Push(-0.5f + k * 0.19f, 0.045f, R(-0.15f, 0.15f), Turn.Yaw(R(-12, 12))); var steel = Half(); Box(0, 0, 0, 0.03f, 0.03f, R(0.22f, 0.4f), steel ? Skin.Steel : Skin.Planks, steel ? Pale : Wood()); Box(0, 0.005f, 0.17f, R(0.05f, 0.14f), 0.04f, 0.05f, Skin.Steel, Iron); Pop(); }
                In(0.45f, 0, 0.6f, 20, () => { Box(0, 0.12f, 0, 0.45f, 0.22f, 0.22f, Skin.Paint, C(0xa83a2a)); Pole(-0.15f, 0.27f, 0, 0.15f, 0.27f, 0, 0.012f, Skin.Steel, Pale, 3); Under(0, 0, 0.5f, 0.3f); Solid(0, 0.1f, 0, 0.38f, 0.2f, 0.16f, 0, false); });
                Blot(Mark.Oil, R(-0.4f, 0.4f), -0.4f, 1f, 0.8f, C(0x1e1812), 0.6f); Under(0, 0, 1.4f, 0.95f, 0.25f);
            }

            private void FishRack()
            {
                var w = R(1.8f, 2.4f);
                foreach (var s in new[] { -1, 1 }) foreach (var q in new[] { -1, 1 }) Pole(s * w / 2, 0, q * 0.4f, s * w / 2, 1.55f, 0, 0.028f, Skin.Planks, Wood(), 4);
                for (var j = 0; j < 3; j++)
                    foreach (var q in j == 0 ? new[] { 0 } : new[] { -1, 1 })
                    {
                        float y = 1.5f - j * 0.42f, z = q * 0.12f * j; Pole(-w / 2, y, z, w / 2, y, z, 0.014f, Skin.Planks, Wood(), 3);
                        for (var x = -w / 2 + 0.14f; x < w / 2 - 0.08f; x += R(0.17f, 0.27f)) if (Half(0.8)) Lathe(x, y - 0.32f, z, new[] { (0.012f, 0f), (0.045f, 0.2f), (0.004f, 0.32f) }, 3, Skin.Plain, Shade(Pick(C(0xb8a890), C(0x9a8a78), C(0xc8b49a)), R(0.85f, 1.1f)), false);
                    }
                Under(0, 0, w, 0.9f, 0.35f); Solid(0, 0.9f, 0, w * 0.95f, 1.2f, 0.1f, 0, true);
            }

            private void Nets()
            {
                var tint = Pick(C(0x3f7f7a), C(0xb0602f), C(0x5a6a4a), C(0x3a5a86)); float r = R(0.6f, 0.9f);
                Lump(0, 0, 0, r, 0.13f, r * 0.8f, R(0, 360), Skin.Burlap, Shade(tint, 0.7f), 9, 2, 0.14f);
                Sheet(6, 5, (u, v) => { float x = (u - 0.5f) * 2.3f * r, z = (v - 0.5f) * 1.9f * r, q = x * x / (r * r) + z * z / (r * r * 0.7f); return (x, 0.03f + 0.28f * Math.Max(0, 1 - q * 0.8f) + 0.03f * (float)Math.Sin(u * 9 + v * 8), z); }, 2.3f * r, 1.9f * r, Skin.Net, (u, v) => tint);
                for (var k = _r.Int(4, 8); k > 0; k--) Lump(R(-r, r), R(0.02f, 0.2f), R(-r, r) * 0.7f, 0.08f, 0.055f, 0.08f, 0, Skin.Plain, Pick(C(0xe07a2a), C(0xe8e2d0), C(0xd8b030)), 6, 3);
                Under(0, 0, r * 2.1f, r * 1.7f); Solid(0, 0.16f, 0, r * 1.3f, 0.3f, r, 0, false);
            }

            private void Pot(float x, float y, float z)
            {
                Push(x, y, z, Turn.Yaw(R(-6, 6))); var t = Wood(); var net = C(0x4a6a5a); Box(0, 0.03f, 0, 0.56f, 0.05f, 0.56f, Skin.Planks, t);
                foreach (var s in new[] { -1, 1 }) { foreach (var q in new[] { -1, 1 }) Pole(s * 0.26f, 0, q * 0.26f, s * 0.26f, 0.34f, q * 0.26f, 0.014f, Skin.Planks, t, 3); Pole(-0.26f, 0.34f, s * 0.26f, 0.26f, 0.34f, s * 0.26f, 0.014f, Skin.Planks, t, 3); Pole(s * 0.26f, 0.34f, -0.26f, s * 0.26f, 0.34f, 0.26f, 0.014f, Skin.Planks, t, 3); }
                Flat(0, 0.34f, 0, 0.52f, 0.52f, 0, 0, Skin.Net, net); Sheet(1, 1, (u, v) => ((u - 0.5f) * 0.52f, v * 0.34f, -0.26f), 0.52f, 0.34f, Skin.Net, (a, b) => net); Sheet(1, 1, (u, v) => (-0.26f, v * 0.34f, (u - 0.5f) * 0.52f), 0.52f, 0.34f, Skin.Net, (a, b) => net);
                Pop();
            }

            /// <summary>A hull upside down on two trestles.</summary>
            private void Boat()
            {
                float l = R(2.6f, 3.4f), w = R(1f, 1.25f); var tint = Cloth(); var keel = Shade(tint, 0.7f);
                Push(0, 0.28f, 0, Turn.Roll(R(-2, 2)));
                Sheet(10, 6, (u, v) => { var s = u * 2 - 1; var half = w / 2 * (float)Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(s), 2.4)), 0.7); var a = (v - 0.5f) * Math.PI; return (s * l / 2, 0.5f * (float)Math.Cos(a) * (0.55f + 0.45f * half / (w / 2)), (float)Math.Sin(a) * half); }, l, w, Skin.Planks, (u, v) => v > 0.42f && v < 0.58f ? keel : tint);
                Pop();
                foreach (var s in new[] { -1, 1 }) { Box(s * l * 0.28f, 0.27f, 0, 0.08f, 0.07f, w * 0.95f, Skin.Planks, Wood()); foreach (var q in new[] { -1, 1 }) Pole(s * l * 0.28f, 0, q * w * 0.42f, s * l * 0.28f, 0.27f, q * w * 0.34f, 0.03f, Skin.Planks, Wood(), 4); }
                Under(0, 0, l, w); Solid(0, 0.45f, 0, l * 0.75f, 0.45f, w * 0.66f);
            }

            private void Logs()
            {
                float l = R(1.6f, 2.6f), r = R(0.11f, 0.16f); var row = _r.Int(3, 5);
                for (var j = 0; j < 3; j++) for (var i = 0; i < row - j; i++) { Push(R(-0.1f, 0.1f), r + j * r * 1.72f, (i - (row - j - 1) / 2f) * r * 2.05f, Turn.Roll(-90)); Lathe(0, -l / 2, 0, new[] { (r, 0f), (r * 0.94f, l) }, 7, Skin.Bark, Shade(C(0x9a7c5c), R(0.8f, 1.1f)), false); Lathe(0, l / 2 - 0.01f, 0, new[] { (r * 0.93f, 0f), (r * 0.92f, 0.012f) }, 7, Skin.Planks, C(0xd0ac78)); Pop(); }
                Blot(Mark.Gravel, 0, -0.4f, l * 1.2f, 1.4f, C(0xb89868), 0.6f); Under(0, 0, l, row * r * 2.2f); Solid(0, r * 2.2f, 0, l * 0.95f, r * 4.2f, row * r * 1.6f, 0, true);
            }

            private void Chopping()
            {
                Lathe(0, 0, 0, new[] { (0.27f, 0f), (0.24f, 0.12f), (0.23f, 0.42f) }, 9, Skin.Bark, C(0x9a7c5c), false); Lathe(0, 0.41f, 0, new[] { (0.23f, 0f), (0.225f, 0.012f) }, 9, Skin.Planks, C(0xd0ac78));
                Push(0.05f, 0.42f, 0, Turn.Yaw(R(0, 360)) * Turn.Roll(38)); Box(0.3f, 0.02f, 0, 0.72f, 0.035f, 0.045f, Skin.Planks, Wood()); Box(-0.02f, 0, 0, 0.09f, 0.16f, 0.03f, Skin.Steel, Pale); Pop();
                for (var k = _r.Int(8, 13); k > 0; k--) { float a = R(0, 6.28f), d = R(0.4f, 1f); Push((float)Math.Cos(a) * d, 0.06f, (float)Math.Sin(a) * d, Turn.Yaw(R(0, 360))); Box(0, 0, 0, 0.36f, 0.1f, 0.11f, Skin.Planks, Shade(C(0xc8a474), R(0.75f, 1.1f)), 0.55f); Pop(); }
                Blot(Mark.Gravel, 0, 0, 2.2f, 2f, C(0xc8a474), 0.65f); Under(0, 0, 0.6f, 0.6f); Solid(0, 0.2f, 0, 0.36f, 0.4f, 0.36f, 0, true);
            }

            private void Sleepers()
            {
                var n = _r.Int(2, 4);
                for (var j = 0; j < n; j++) for (var i = 0; i < 4; i++) if (j < n - 1 || Half(0.7)) { Push(0, 0.08f + j * 0.16f, 0, Turn.Yaw(j % 2 * 90 + R(-2, 2))); Box(0, 0, -0.6f + i * 0.4f, 1.9f, 0.15f, 0.25f, Skin.Planks, Shade(C(0x5f4f42), R(0.8f, 1.2f))); Pop(); }
                Blot(Mark.Oil, 0, 0, 2.4f, 2.2f, C(0x2a221a), 0.45f); Under(0, 0, 2f, 1.9f); Solid(0, n * 0.08f, 0, 1.7f, n * 0.16f, 1.6f, 0, n > 1);
            }

            private void Rails()
            {
                var l = R(2.4f, 3.6f);
                foreach (var x in new[] { -0.8f, 0.8f }) Box(x, 0.02f, 0, 0.2f, 0.04f, 1.2f, Skin.Planks, Wood());
                for (var k = 0; k < 4; k++) { Push(R(-0.2f, 0.2f), 0.03f, -0.35f + k * 0.22f, Turn.Yaw(R(-3, 3))); Box(0, 0.015f, 0, l, 0.03f, 0.13f, Skin.Rust, Own); Box(0, 0.08f, 0, l, 0.1f, 0.03f, Skin.Rust, Own); Box(0, 0.14f, 0, l, 0.04f, 0.07f, Skin.Steel, Pale); Pop(); }
                Under(0, 0, l, 1f); Solid(0, 0.09f, 0, l * 0.95f, 0.16f, 0.8f, 0, false);
            }

            private void Tub()
            {
                var rust = Half(0.6); Push(0, 0, 0, Turn.Yaw(R(-4, 4)));
                Push(0, 0.62f, 0, Turn.Roll(180)); Box(0, 0, 0, 1.25f, 0.62f, 0.8f, rust ? Skin.Rust : Skin.Paint, rust ? Own : Pick(Drums), 0.72f); Pop();
                Push(0, 0.86f, 0); Mound(0, 0, 0.56f, 0.36f, 0.2f, Skin.Rubble, C(0x6f6862), 8); Pop();
                foreach (var s in new[] { -1, 1 }) foreach (var q in new[] { -1, 1 }) { Push(s * 0.36f, 0.17f, q * 0.34f, Turn.Pitch(q * 90)); Lathe(0, -0.03f, 0, new[] { (0.17f, 0f), (0.17f, 0.06f) }, 9, Skin.Steel, Iron); Pop(); }
                Pop(); Under(0, 0, 1.3f, 0.85f); Solid(0, 0.55f, 0, 1.1f, 0.7f, 0.62f);
            }

            private void Solar()
            {
                foreach (var x in new[] { -0.55f, 0.55f }) { Pole(x, 0, 0.3f, x, 0.75f, 0.3f, 0.02f, Skin.Steel, Pale, 4); Pole(x, 0, -0.35f, x, 0.3f, -0.35f, 0.02f, Skin.Steel, Pale, 4); }
                Push(0, 0.55f, 0, Turn.Pitch(-32)); Box(0, 0, 0, 1.6f, 0.04f, 0.95f, Skin.Steel, Pale, 1, false, true); for (var i = 0; i < 4; i++) for (var j = 0; j < 2; j++) Box(-0.585f + i * 0.39f, 0.022f, -0.225f + j * 0.45f, 0.37f, 0.012f, 0.42f, Skin.Plain, Shade(C(0x1e2f4a), R(0.85f, 1.15f))); Pop();
                Tube(new[] { (0.5f, 0.3f, 0.3f), (0.6f, 0.02f, 0.35f), (1f, 0.02f, 0.4f) }, 0.012f, 3, Skin.Plain, Dark); Under(0, 0, 1.5f, 0.9f, 0.5f); foreach (var k in new[] { -1, 0, 1 }) Solid(0, 0.43f + k * 0.165f, k * 0.27f, 1.5f, 0.06f, 0.27f, 0, true);
            }

            private void Dish()
            {
                Pole(0, 0, 0, 0, 0.75f, 0, 0.035f, Skin.Steel, Iron, 6); Box(0, 0.03f, 0, 0.5f, 0.06f, 0.5f, Skin.Concrete, Pale);
                Push(0, 0.85f, 0, Turn.Yaw(R(0, 360)) * Turn.Pitch(-48)); Lathe(0, 0, 0, new[] { (0.02f, 0f), (0.25f, 0.05f), (0.45f, 0.18f) }, 12, Skin.Paint, C(0xc8c4b8), false); Pole(0, 0.02f, 0, 0, 0.42f, 0, 0.012f, Skin.Steel, Iron, 3); Box(0, 0.42f, 0, 0.07f, 0.06f, 0.07f, Skin.Plain, Dark); Pop();
                Under(0, 0, 0.6f, 0.6f); Solid(0, 0.6f, 0, 0.4f, 1f, 0.4f);
            }

            // --- lights ----------------------------------------------------------------------------------------------------

            private void Brazier()
            {
                Lathe(0, 0, 0, new[] { (0.27f, 0f), (0.28f, 0.62f) }, 10, Skin.Rust, Own, true, 0.1f, Dark);
                for (var k = 0; k < 6; k++) { _life = R(0.5f, 1.4f); Chunk(R(-0.16f, 0.16f), 0.55f, R(-0.16f, 0.16f), 0.13f, 0.09f, 0.1f, Skin.Plain, Pick(C(0xff6a1a), C(0xff9030), C(0xff4a10))); }
                _life = 0;
                for (var k = 0; k < 3; k++) { Push(R(-0.1f, 0.1f), 0.6f, R(-0.1f, 0.1f), Turn.Yaw(R(0, 360)) * Turn.Roll(R(20, 45))); Box(0, 0, 0, 0.5f, 0.05f, 0.06f, Skin.Planks, C(0x3a2c22)); Pop(); }
                Blot(Mark.Soot, 0, 0, 1.8f, 1.8f, C(0x1a1614), 0.7f); Lamp(0, 0, 5.4f, C(0xff8a3a), 1.1f, 0.9f); Under(0, 0, 0.6f, 0.6f); Solid(0, 0.3f, 0, 0.42f, 0.56f, 0.42f);
            }

            private void Lantern(float x, float y, float z, bool ground)
            {
                var tint = Pick(Lights);
                Box(x, y + 0.02f, z, 0.13f, 0.04f, 0.13f, Skin.Steel, Dark); _life = 1.6f; Box(x, y + 0.13f, z, 0.09f, 0.17f, 0.09f, Skin.Plain, tint); _life = 0; Box(x, y + 0.24f, z, 0.14f, 0.05f, 0.14f, Skin.Steel, Dark, 0.4f);
                if (!ground) Pole(x, y + 0.26f, z, x, y + 0.6f, z, 0.006f, Skin.Steel, Dark, 3);
                Lamp(x, z, ground ? 3.2f : 4.2f, tint, 0.8f, ground ? 0.45f : 1.8f);
            }

            /// <summary>A light on its flex from a ceiling, over what people do there: a strip light on two chains where there is a mains, else what
            /// somebody made one of (a cut jug, bottles, a caged work light, a storm lantern). What shines is seen from above: a shade of tin would
            /// hide it. Nothing of it is lower than a tall man reaches.</summary>
            private void Hung(Rgb tint, float reach, bool strip)
            {
                float top = 2.95f, y = R(2.12f, 2.3f), run = R(0.9f, 1.8f), to = R(0, 6.28f); var dark = Dark;
                Tube(new[] { (0f, top, 0f), ((float)Math.Cos(to) * run * 0.5f, top - 0.05f, (float)Math.Sin(to) * run * 0.5f), ((float)Math.Cos(to) * run, top, (float)Math.Sin(to) * run) }, 0.012f, 3, Skin.Plain, dark);
                if (strip)
                {
                    var l = R(1.1f, 1.5f); foreach (var s in new[] { -1, 1 }) Pole(s * l * 0.4f, y + 0.05f, 0, s * l * 0.4f, top, 0, 0.007f, Skin.Steel, Iron, 3);
                    Box(0, y + 0.05f, 0, l, 0.05f, 0.09f, Skin.Paint, Pale); _life = 2.4f; foreach (var z in new[] { -0.085f, 0.085f }) Box(0, y + 0.03f, z, l * 0.94f, 0.045f, 0.045f, Skin.Plain, tint); _life = 0;
                    Lamp(0, 0, reach * 1.05f, tint, 1f, y); return;
                }
                Pole(0, y + 0.2f, 0, 0, top, 0, 0.009f, Skin.Plain, dark, 3);
                switch (_r.Int(0, 3))
                {
                    case 0:   // the upper half of a water jug, the light coming through it
                        _life = 1.5f; Lathe(0, y, 0, new[] { (0.17f, 0f), (0.16f, 0.1f), (0.07f, 0.19f), (0.045f, 0.24f) }, 9, Skin.Plain, tint); _life = 0; Box(0, y + 0.25f, 0, 0.07f, 0.05f, 0.07f, Skin.Plain, dark); break;
                    case 1:   // three bottles round a ring, a bulb in each
                        for (var k = 0; k < 3; k++)
                        {
                            var a = k * 2.09f + to; float bx = (float)Math.Cos(a) * 0.13f, bz = (float)Math.Sin(a) * 0.13f, down = R(0f, 0.08f); _life = 1.7f; Cyl(bx, y - down, bz, 0.045f, 0.17f, 6, Skin.Plain, Half(0.7) ? tint : Shade(Pick(C(0xa0ffb0), C(0xffd080)), 0.9f)); _life = 0;
                            Pole(bx, y + 0.17f - down, bz, 0, y + 0.3f, 0, 0.008f, Skin.Plain, dark, 3);
                        }
                        break;
                    case 2:   // a work light in its cage
                        _life = 2.2f; Lathe(0, y + 0.02f, 0, new[] { (0.03f, 0f), (0.06f, 0.05f), (0.06f, 0.13f), (0.03f, 0.18f) }, 7, Skin.Plain, tint); _life = 0; Box(0, y + 0.21f, 0, 0.1f, 0.06f, 0.1f, Skin.Paint, C(0xd0a030));
                        for (var k = 0; k < 4; k++) { var a = k * 1.571f; float cx = (float)Math.Cos(a) * 0.09f, cz = (float)Math.Sin(a) * 0.09f; Pole(cx, y - 0.02f, cz, cx * 0.8f, y + 0.19f, cz * 0.8f, 0.006f, Skin.Steel, Iron, 3); }
                        break;
                    default:   // a storm lantern on a hook
                        Box(0, y, 0, 0.15f, 0.04f, 0.15f, Skin.Steel, dark); _life = 1.8f; Box(0, y + 0.1f, 0, 0.11f, 0.16f, 0.11f, Skin.Plain, tint); _life = 0; Box(0, y + 0.2f, 0, 0.12f, 0.04f, 0.12f, Skin.Steel, dark, 0.5f); break;
                }
                Lamp(0, 0, reach, tint, 1f, y);
            }

            /// <summary>Bulbs on a wire between two poles.</summary>
            private void Bulbs()
            {
                float w = R(4f, 5.5f), y = R(2.6f, 3f); var p = new (float X, float Y, float Z)[9]; var many = Half(0.3); var steel = Half() || _n == 6;
                foreach (var s in new[] { -1, 1 }) { Pole(s * w / 2, 0, 0, s * w / 2, y + 0.05f, 0, 0.035f, steel ? Skin.Steel : Skin.Planks, Wood()); Under(s * w / 2, 0, 0.2f, 0.2f); Solid(s * w / 2, y / 2, 0, 0.09f, y, 0.09f, 0, true); }
                for (var k = 0; k < p.Length; k++) { var u = k / (float)(p.Length - 1) * 2 - 1; p[k] = (u * w / 2, y - 0.35f * (1 - u * u), 0); }
                Tube(p, 0.01f, 3, Skin.Plain, Dark);
                for (var k = 1; k < p.Length - 1; k++) Glow(p[k].X, p[k].Y - 0.07f, 0, 0.09f, many ? Pick(Neons) : Pick(Lights), 2f);
                Lamp(-w / 4, 0, 3.4f, Lights[0], 0.8f); Lamp(w / 4, 0, 3.4f, Lights[0], 0.8f);
            }

            /// <summary>A light nobody lit: a wall lamp hanging from its own wire on a piece of its conduit, the sign over a way out, a work lamp on its
            /// stand, its cells good for a hundred years.</summary>
            private void Beacon()
            {
                switch (_look % 3)
                {
                    case 0:  // a caged lamp on a length of pipe set upright in rubble
                    {
                        var tint = Pick(C(0xffb048), C(0xffc878), C(0xff7a3c)); var h = R(1.5f, 1.9f);
                        Mound(0, 0, 0.32f, 0.28f, 0.16f, Skin.Rubble, C(0xa8a297), 7); Pole(0, 0, 0, 0.04f, h, 0, 0.03f, Skin.Rust, Own); Box(0.04f, h, -0.05f, 0.3f, 0.2f, 0.07f, Skin.Steel, Iron);
                        _life = 2.2f; Box(0.04f, h, -0.11f, 0.24f, 0.14f, 0.06f, Skin.Plain, tint); _life = 0; for (var k = -1; k <= 1; k++) Box(0.04f + k * 0.08f, h, -0.15f, 0.012f, 0.18f, 0.02f, Skin.Steel, Dark);
                        Tube(new[] { (0.04f, h - 0.1f, 0.02f), (0.2f, h * 0.4f, 0.1f), (0.5f, 0.02f, 0.3f), (1.1f, 0.02f, 0.2f) }, 0.012f, 3, Skin.Plain, Dark);
                        Lamp(0, -0.5f, 5.2f, tint, 1f, h); Under(0, 0, 0.5f, 0.5f); Solid(0, h / 2, 0, 0.14f, h, 0.14f, 0, true); break;
                    }
                    case 1:  // the green sign over a door, come down and leaning on a block
                    {
                        var tint = Pick(C(0x70ffb0), C(0x90ffc8), C(0xff6a50)); Block(0.1f, 0.28f); Block(-0.32f, 0.3f);
                        Push(0, 0.3f, 0.02f, Turn.Yaw(R(-10, 10)) * Turn.Pitch(-24)); Box(0, 0, 0, 0.92f, 0.3f, 0.08f, Skin.Paint, C(0x2c3230)); _life = 1.9f; Box(0, 0, -0.045f, 0.84f, 0.22f, 0.012f, Skin.Plain, tint); _life = 0;
                        Box(-0.24f, 0, -0.053f, 0.22f, 0.05f, 0.004f, Skin.Plain, C(0x16302a)); Box(0.16f, 0, -0.053f, 0.32f, 0.09f, 0.004f, Skin.Plain, C(0x16302a)); Pop();
                        Tube(new[] { (0.4f, 0.3f, 0.06f), (0.8f, 0.03f, 0.2f), (1.3f, 0.02f, -0.1f) }, 0.012f, 3, Skin.Plain, Dark);
                        void Block(float x, float z) => Box(x, 0.095f, z, 0.39f, 0.19f, 0.19f, Skin.Concrete, Shade(C(0xa39d90), R(0.8f, 1f)));
                        Lamp(0, -0.7f, 4.4f, tint, 0.9f, 0.7f); Under(0, 0.1f, 1f, 0.5f); Solid(0, 0.25f, 0.1f, 0.95f, 0.5f, 0.4f, 0, true); break;
                    }
                    default:  // a work lamp on three legs, its case beside it
                    {
                        var tint = Pick(C(0xe8f0ff), C(0xffe2b0)); const float h = 1.45f; for (var k = 0; k < 3; k++) { var a = k * 2.094f; Pole((float)Math.Cos(a) * 0.42f, 0, (float)Math.Sin(a) * 0.42f, 0, h - 0.35f, 0, 0.016f, Skin.Steel, C(0xb88a30), 4); }
                        Pole(0, h - 0.4f, 0, 0, h, 0, 0.018f, Skin.Steel, Iron, 4); Push(0, h, 0, Turn.Pitch(R(18, 34))); foreach (var s in new[] { -0.19f, 0.19f }) { Box(s, 0, 0, 0.32f, 0.26f, 0.08f, Skin.Paint, C(0xc09030)); _life = 2.4f; Box(s, 0, -0.045f, 0.27f, 0.21f, 0.012f, Skin.Plain, tint); _life = 0; } Pop();
                        Box(0.6f, 0.13f, 0.25f, 0.42f, 0.26f, 0.28f, Skin.Paint, C(0x5a6468), 0.96f); Tube(new[] { (0f, h - 0.1f, 0.05f), (0.2f, 0.3f, 0.2f), (0.45f, 0.1f, 0.25f) }, 0.012f, 3, Skin.Plain, Dark);
                        Lamp(0, -1f, 5.6f, tint, 1f, h); Under(0, 0, 0.8f, 0.8f, 0.35f); Under(0.6f, 0.25f, 0.42f, 0.28f); Solid(0, h / 2, 0, 0.5f, h, 0.5f, 0, true); Solid(0.6f, 0.13f, 0.25f, 0.42f, 0.26f, 0.28f, 0, true); break;
                    }
                }
            }

            /// <summary>Daylight down a hole in the roof, and what has grown under it: a heap of what fell, ferns and grass on it.</summary>
            private void Shaft()
            {
                float r = R(0.95f, 1.3f); var tint = Shade(C(0xa8a297), R(0.85f, 1f)); Blot(Mark.Moss, 0, 0, r * 4.4f, r * 4f, C(0x6f7a40), 0.8f); Mound(0, 0, r, r * 0.85f, r * 0.36f, Skin.Earth, C(0x7a6a50)); Mound(r * 0.3f, -r * 0.2f, r * 0.6f, r * 0.5f, r * 0.42f, Skin.Rubble, tint);
                for (var k = 0; k < 9; k++) { float a = R(0, 6.28f), d = r * R(0.55f, 1.15f), s = R(0.16f, 0.4f); Chunk((float)Math.Cos(a) * d, 0.08f, (float)Math.Sin(a) * d * 0.85f, s, s * 0.6f, s * 0.8f, Skin.Concrete, Shade(tint, R(0.8f, 1.1f))); }
                for (var k = 0; k < 16; k++) { float a = R(0, 6.28f), d = r * (float)Math.Sqrt(R(0, 1)) * 1.2f; Push((float)Math.Cos(a) * d, Math.Max(0, r * 0.32f * (1 - d / r)), (float)Math.Sin(a) * d * 0.85f, Turn.Yaw(0)); Weed(0, 0); Pop(); }
                for (var q = 0; q < 4; q++) { float cx = R(-0.6f, 0.6f) * r, cz = R(-0.5f, 0.5f) * r, y = r * 0.3f * (1 - (float)Math.Sqrt(cx * cx + cz * cz) / r); var leaf = Shade(Pick(C(0x5f7f42), C(0x74904c), C(0x7f8a4c)), R(0.85f, 1.1f)); for (var k = 0; k < 6; k++) { float a = k * 1.05f + q, s = R(0.34f, 0.6f); Card(cx + (float)Math.Cos(a) * 0.1f, y, cz + (float)Math.Sin(a) * 0.1f, s, s * 0.9f, 90 - a * 57.3f, Skin.Leaf, Shade(leaf, R(0.85f, 1.15f)), _r.Int(0, 3), R(24, 52)); } }
                Lamp(0, 0, 5.4f, C(0xdce8f4), 1.05f, 3.2f); Under(0, 0, r * 2, r * 1.7f, 0.4f); Solid(0, r * 0.18f, 0, r * 1.2f, Math.Max(0.46f, r * 0.42f), r, 0, true);
            }

            private void NeonStand()
            {
                var tint = Pick(Neons); var other = Pick(Neons); float w = R(0.5f, 0.8f), h = R(1.1f, 1.7f);
                Box(0, 0.05f, 0, w * 1.1f, 0.1f, 0.4f, Skin.Steel, Dark); Box(0, 0.1f + h / 2, 0, w, h, 0.14f, Skin.Paint, C(0x26262c));
                Printed(0, 0.1f + h / 2, -0.08f, w * 0.8f, h * 0.86f, tint, 1.6f);
                _life = 2.4f; foreach (var s in new[] { -1, 1 }) Box(s * w / 2, 0.1f + h / 2, -0.07f, 0.035f, h, 0.035f, Skin.Plain, other); Box(0, 0.1f + h, -0.07f, w, 0.035f, 0.035f, Skin.Plain, other); _life = 0;
                Lamp(0, -0.9f, 3.4f, tint, 1.1f); Under(0, 0, w * 1.1f, 0.45f); Solid(0, h / 2, 0, w * 0.9f, h, 0.12f);
            }
        }
    }
}
