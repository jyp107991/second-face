using System.Collections.Generic;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What the maps' words are built as: a prop's kind → its model (and the room it takes, for the walk's check), the floors
    /// and walls the builder knows. The maps were written with a small set of kinds, and use the nearest one for a thing that
    /// has none (a boat is a <c>wagon</c>, a railway coach a <c>car_wreck</c>, a cable car a <c>machine</c>): those few are
    /// told apart by their map or their id and get the model they stand for. Pure data, shared by the editor's builder and
    /// the offline tests; the sizes are the models' own (measured from the files, x across, z along, metres, the front at -z).
    /// </summary>
    public static class PlaceKinds
    {
        public const string Frontier = "Assets/SecondFace/Kits/Frontier/", Furnish = "Assets/SecondFace/Kits/Furnish/", Shelter = "Assets/SecondFace/Kits/Shelter/",
            Regions = "Assets/SecondFace/Kits/Regions/", Nature = "Assets/SecondFace/Models/Nature/";

        public sealed class Model
        {
            public readonly string Path;
            public readonly float X0, Z0, X1, Z1, Height, Scale;
            /// <summary>It stands on the railway's track where the map has one under it, turned along it.</summary>
            public readonly bool Rail;
            /// <summary>It lies on the water (its waterline at its own zero).</summary>
            public readonly bool Afloat;
            /// <summary>What the dressing makes in its place (<see cref="DressKit"/>'s name for it), where the file shows another thing of its size.</summary>
            public readonly string As;
            public Model(string path, float x0, float z0, float x1, float z1, float height, float scale = 1f, bool rail = false, bool afloat = false, string made = null)
            {
                Path = path; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Height = height; Scale = scale; Rail = rail; Afloat = afloat; As = made;
            }
        }

        /// <summary>What has a front that people look into, open or work at, and a back that is bare (with every thing that has a shape of its own): with its front
        /// to the wall it stands at it is turned round (<see cref="PlacePlan"/>).</summary>
        public static readonly HashSet<string> Fronted = new() { "shelf", "terminal", "locker", "stove", "machine", "counter" };
        public static bool HasFront(string map, string kind, string id) => Fronted.Contains(kind) || For(map, kind, id)?.As != null;

        /// <summary>A map's prop kind → its model.</summary>
        public static readonly Dictionary<string, Model> Props = new()
        {
            ["counter"] = new(Furnish + "counter.fbx", -1.02f, -0.44f, 1.02f, 0.35f, 1.08f),
            ["table"] = new(Furnish + "table.fbx", -0.65f, -0.42f, 0.65f, 0.43f, 1.01f),
            ["chair"] = new(Furnish + "chair.fbx", -0.23f, -0.22f, 0.23f, 0.22f, 0.96f),
            ["bed"] = new(Furnish + "bed.fbx", -1.01f, -0.5f, 1.04f, 0.5f, 0.75f),
            ["cot"] = new(Furnish + "cot.fbx", -0.95f, -0.35f, 0.95f, 0.35f, 0.46f),
            ["shelf"] = new(Furnish + "shelf.fbx", -0.8f, -0.2f, 0.8f, 0.2f, 1.9f),
            ["stove"] = new(Furnish + "stove.fbx", -0.31f, -0.27f, 0.31f, 0.25f, 2.55f),
            ["machine"] = new(Furnish + "machine.fbx", -0.75f, -0.42f, 0.75f, 0.42f, 1.35f),
            ["sandbags"] = new(Furnish + "sandbags.fbx", -1.01f, -0.17f, 1.01f, 0.19f, 0.71f),
            ["fire_barrel"] = new(Furnish + "fire_barrel.fbx", -0.31f, -0.31f, 0.31f, 0.32f, 0.94f),
            ["pump"] = new(Furnish + "hand_pump.fbx", -0.6f, -0.6f, 0.6f, 1.05f, 1.46f),
            ["tent"] = new(Furnish + "tent.fbx", -1.3f, -0.96f, 1.27f, 0.96f, 1.5f),
            ["planter"] = new(Furnish + "planter.fbx", -0.46f, -0.46f, 0.46f, 0.46f, 0.72f),
            ["debris"] = new(Furnish + "debris.fbx", -1.09f, -0.88f, 0.89f, 0.95f, 0.54f),
            ["tire_pile"] = new(Furnish + "tire_pile.fbx", -0.38f, -0.38f, 1.07f, 0.48f, 0.79f),
            ["car_wreck"] = new(Furnish + "car_wreck.fbx", -2.12f, -0.89f, 2.12f, 0.89f, 1.36f),
            ["campfire"] = new(Furnish + "campfire.fbx", -0.66f, -0.67f, 0.67f, 0.67f, 0.25f),
            ["wagon"] = new(Furnish + "wagon.fbx", -2.8f, -0.95f, 1.52f, 0.95f, 1.28f),
            ["blanket"] = new(Furnish + "blanket.fbx", -0.9f, -0.6f, 1, 0.6f, 0.11f),
            ["vault_door"] = new(Furnish + "vault_door.fbx", 0.53f, 0.13f, 5.3f, 1.05f, 4.05f),
            ["barrel"] = new(Frontier + "barrel_rust.fbx", -0.31f, -0.31f, 0.31f, 0.32f, 0.9f),
            ["barrel_rust"] = new(Frontier + "barrel_rust.fbx", -0.31f, -0.31f, 0.31f, 0.32f, 0.9f),
            ["crate"] = new(Frontier + "crate_stack.fbx", -0.42f, -0.42f, 1.27f, 0.52f, 1.6f),
            ["lamp_post"] = new(Frontier + "lamp_post.fbx", -0.05f, -0.11f, 0.56f, 0.11f, 3.2f),
            ["sign"] = new(Frontier + "sign_post.fbx", -0.55f, -0.05f, 0.75f, 0.05f, 2.4f),
            ["tank"] = new(Frontier + "water_tank.fbx", -1.23f, -1.23f, 1.25f, 1.23f, 3.3f),
            ["windpump"] = new(Frontier + "windpump.fbx", -1.35f, -1.02f, 1.35f, 1.5f, 8.55f),
            ["fence_post"] = new(Frontier + "fence_post.fbx", -0.06f, -0.06f, 0.06f, 0.06f, 1.3f),
            ["locker"] = new(Shelter + "locker.fbx", -0.25f, -0.27f, 0.25f, 0.25f, 1.9f),
            ["terminal"] = new(Shelter + "terminal.fbx", -0.4f, -0.32f, 0.4f, 0.3f, 1.4f),
            ["pipe_h"] = new(Shelter + "pipe_straight.fbx", -2, -0.19f, 2, 0.19f, 0.19f),
            ["dead_tree"] = new(Nature + "dead_tree_trunk.fbx", -1.28f, -0.12f, 1.77f, 0.15f, 0.29f),
            ["rock"] = new(Nature + "namaqualand_boulder_03.fbx", -1.22f, -1.5f, 1.18f, 1.56f, 1.47f, scale: 0.6f),   // (boulder_01 was baked with ten times its triangles)
            ["rock_small"] = new(Nature + "namaqualand_rocks_01_v1.fbx", -0.11f, -0.11f, 0.12f, 0.11f, 0.15f),
            ["cactus"] = new(Nature + "quiver_tree_02.fbx", -0.44f, -0.42f, 0.43f, 0.46f, 1.47f, scale: 0.6f),
            ["hound_dormant"] = new(Regions + "hound.fbx", -1.21f, -0.47f, 0.87f, 0.47f, 1.04f),
            ["horse"] = new(Regions + "tack_rail.fbx", -1.46f, -0.4f, 1.46f, 1.13f, 1.32f),
        };

        /// <summary>The regions' own things, by the kit's name.</summary>
        public static readonly Dictionary<string, Model> Own = new()
        {
            ["railcar"] = new(Regions + "railcar.fbx", -4.72f, -1.6f, 4.72f, 1.42f, 4.23f, rail: true),
            ["stock_car"] = new(Regions + "stock_car.fbx", -4.03f, -1.39f, 4.03f, 1.37f, 3.6f, rail: true),
            ["engine"] = new(Regions + "engine.fbx", -4.09f, -1.42f, 4.09f, 1.42f, 3.6f, rail: true),
            ["handcar"] = new(Regions + "handcar.fbx", -0.97f, -0.77f, 0.97f, 0.77f, 1.65f, rail: true),
            ["tram"] = new(Regions + "tram.fbx", -3.97f, -1.41f, 3.97f, 1.13f, 4),
            ["signal"] = new(Regions + "signal.fbx", -0.35f, -0.35f, 1.35f, 0.44f, 6.65f),
            ["buffer_stop"] = new(Regions + "buffer_stop.fbx", -0.37f, -1.25f, 1.56f, 1.25f, 1.35f, rail: true),
            ["skiff"] = new(Regions + "skiff.fbx", -2.52f, -0.86f, 2.2f, 0.86f, 0.97f, afloat: true),
            ["launch"] = new(Regions + "launch.fbx", -3.4f, -1.33f, 3.23f, 1.33f, 3.2f, afloat: true),
            ["barge"] = new(Regions + "barge.fbx", -4.87f, -1.86f, 6.23f, 1.86f, 3.25f, afloat: true),
            ["net_rack"] = new(Regions + "net_rack.fbx", -1.7f, -0.53f, 1.7f, 0.53f, 2.1f),
            ["cable_car"] = new(Regions + "cable_car.fbx", -3.2f, -1.18f, 3.2f, 1.16f, 5),
            ["mine_cage"] = new(Regions + "mine_cage.fbx", -1, -1.09f, 1, 1, 5.1f),
            ["digger"] = new(Regions + "digger.fbx", -3.02f, -1.09f, 2.14f, 1.09f, 2.1f),
            ["winch"] = new(Regions + "winch.fbx", -1.91f, -0.85f, 1.15f, 0.86f, 1.71f),
            ["saw_bench"] = new(Regions + "saw_bench.fbx", -3, -1.65f, 3.1f, 1.4f, 1.63f),
            ["logs"] = new(Regions + "logs.fbx", -1.92f, -0.67f, 1.97f, 0.67f, 0.94f),
            ["solar_rack"] = new(Regions + "solar_rack.fbx", -1.01f, -0.74f, 1.01f, 0.74f, 1.56f),
            ["server_rack"] = new(Regions + "server_rack.fbx", -1.05f, -0.5f, 1.05f, 0.59f, 2.66f),
            ["kite"] = new(Regions + "kite.fbx", -1.52f, -2.42f, 1.2f, 2.42f, 1.62f),
            ["perch"] = new(Regions + "perch.fbx", -0.75f, -1.23f, 1.4f, 1.23f, 3.67f),
            ["escalator"] = new(Regions + "escalator.fbx", -2.63f, -1.02f, 2.63f, 1.02f, 3.7f),
            ["crane"] = new(Regions + "crane.fbx", -1.85f, -1.85f, 1.85f, 1.9f, 0f),   // (a portal: people walk under it, between its legs)
            ["lift"] = new(Regions + "lift.fbx", -1.15f, -0.33f, 1.15f, 0.5f, 3.01f),
            ["recliner"] = new(Furnish + "bed.fbx", -1.01f, -0.5f, 1.04f, 0.5f, 0.75f, made: "recliner"),
            ["well"] = new(Frontier + "well.fbx", -1.2f, -1.18f, 1.65f, 1.18f, 2.76f),
            ["bike"] = new(Furnish + "machine.fbx", -1.06f, -0.5f, 1.06f, 0.3f, 1.12f, made: "bike"),
            ["crane_arm"] = new(Furnish + "machine.fbx", -1.92f, -0.72f, 1.8f, 0.72f, 2.86f, made: "crane_arm"),
            ["pumps"] = new(Furnish + "machine.fbx", -1.35f, -0.6f, 1.71f, 0.5f, 2.02f, scale: 1.7f, made: "pumps"),
            ["inverter"] = new(Furnish + "machine.fbx", -0.95f, -0.4f, 0.95f, 0.97f, 1.9f, made: "inverter"),
            // (what a page describes and its map had only a sign, a cabinet or a heap for, DressKit.Named; the file under each is near it in size: it is what is walked round, tapped and shot at. The two
            // people walk under have no height, and their posts are walked round as the dressing's things are: PlaceDress.Boxes)
            ["book_table"] = new(Furnish + "table.fbx", -0.68f, -0.42f, 0.68f, 0.42f, 1.01f, made: "book_table"),
            ["hatch_shut"] = new(Furnish + "blanket.fbx", -0.62f, -0.62f, 0.62f, 0.62f, 0.19f, made: "hatch_shut"),
            ["hatch_hand"] = new(Furnish + "blanket.fbx", -0.62f, -0.62f, 0.62f, 0.62f, 0.19f, made: "hatch_hand"),
            ["hatch_open"] = new(Furnish + "table.fbx", -0.62f, -0.64f, 0.62f, 0.62f, 1.13f, made: "hatch_open"),
            ["round_door"] = new(Regions + "server_rack.fbx", -1.1f, -0.16f, 1.1f, 0.26f, 2.8f, made: "round_door"),
            ["white_arch"] = new(Frontier + "fence_post.fbx", -1.05f, -0.4f, 1.05f, 0.34f, 0, made: "white_arch"),
            ["gantry"] = new(Frontier + "fence_post.fbx", -2.48f, -0.38f, 2.48f, 0.38f, 0, made: "gantry"),
            ["trunk_cab"] = new(Regions + "server_rack.fbx", -1.05f, -0.58f, 1.05f, 0.58f, 2.25f, made: "trunk_cab"),
            ["cable_trunk"] = new(Furnish + "machine.fbx", -0.66f, -0.52f, 0.66f, 1, 1.8f, made: "cable_trunk"),
            ["hopper"] = new(Furnish + "machine.fbx", -0.56f, -0.46f, 0.56f, 0.46f, 2.95f, made: "hopper"),
            ["renderer"] = new(Shelter + "terminal.fbx", -0.44f, -0.57f, 0.44f, 0.52f, 1.27f, made: "renderer"),
            ["hook_board"] = new(Furnish + "shelf.fbx", -0.88f, -0.23f, 0.88f, 0.23f, 1.8f, made: "hook_board"),
            ["drawer_wall"] = new(Regions + "server_rack.fbx", -1.05f, -0.5f, 1.05f, 0.43f, 2.5f, made: "drawer_wall"),
            ["cold_drawers"] = new(Regions + "server_rack.fbx", -1.05f, -0.5f, 1.05f, 0.43f, 2.5f, made: "cold_drawers"),
            ["brass_slot"] = new(Shelter + "locker.fbx", -0.27f, -0.27f, 0.27f, 0.27f, 1.41f, made: "brass_slot"),
            ["lectern"] = new(Shelter + "terminal.fbx", -0.38f, -0.3f, 0.38f, 0.3f, 1.18f, made: "lectern"),
            ["orange_tree"] = new(Furnish + "planter.fbx", -0.75f, -0.75f, 0.75f, 0.75f, 2.65f, made: "orange_tree"),
            ["lens_lamp"] = new(Furnish + "planter.fbx", -0.46f, -0.46f, 0.46f, 0.46f, 2.05f, made: "lens_lamp"),
            ["station_clock"] = new(Furnish + "fire_barrel.fbx", -0.65f, -0.27f, 0.65f, 0.27f, 3.85f, made: "station_clock"),
            ["drum_tower"] = new(Frontier + "water_tank.fbx", -1.32f, -1.32f, 1.32f, 1.32f, 5.4f, made: "drum_tower"),
            ["cable_tower"] = new(Frontier + "water_tank.fbx", -1.25f, -1.25f, 1.25f, 1.25f, 6.65f, made: "cable_tower"),
            ["cairn_pole"] = new(Furnish + "planter.fbx", -0.66f, -0.62f, 0.68f, 0.6f, 2.5f, made: "cairn_pole"),
            ["cairn_small"] = new(Furnish + "planter.fbx", -0.56f, -0.56f, 0.56f, 0.56f, 0.65f, made: "cairn_small"),
            ["grave"] = new(Furnish + "bed.fbx", -1.08f, -0.56f, 1.16f, 0.56f, 1.05f, made: "grave"),
            ["open_graves"] = new(Furnish + "tent.fbx", -1.6f, -1.06f, 1.8f, 1.04f, 1.02f, made: "open_graves"),
            ["survey"] = new(Shelter + "terminal.fbx", -1.44f, -0.5f, 1.44f, 0.7f, 1.55f, made: "survey"),
            ["horn_speaker"] = new(Shelter + "locker.fbx", -0.28f, -0.35f, 0.28f, 0.3f, 2.3f, made: "horn_speaker"),
            ["valve_wheel"] = new(Furnish + "machine.fbx", -0.86f, -0.5f, 0.86f, 0.36f, 1.08f, made: "valve_wheel"),
            ["lever_bank"] = new(Furnish + "machine.fbx", -0.76f, -0.34f, 0.76f, 0.45f, 1.6f, made: "lever_bank"),
            ["gauge_panel"] = new(Furnish + "shelf.fbx", -0.72f, -0.16f, 0.72f, 0.2f, 1.62f, made: "gauge_panel"),
            ["crank_gen"] = new(Furnish + "table.fbx", -0.6f, -0.44f, 0.76f, 0.44f, 1, made: "crank_gen"),
            ["snare"] = new(Furnish + "blanket.fbx", -0.62f, -0.58f, 0.62f, 0.58f, 0.6f, made: "snare"),
            ["mast_head"] = new(Furnish + "planter.fbx", -0.6f, -0.6f, 0.7f, 0.45f, 2.5f, made: "mast_head"),
            ["lattice_down"] = new(Furnish + "debris.fbx", -1.25f, -1, 1.2f, 1, 0.7f, made: "lattice_down"),
            ["big_stump"] = new(Furnish + "planter.fbx", -0.85f, -0.85f, 0.85f, 0.85f, 0.6f, made: "big_stump"),
            ["bell_post"] = new(Furnish + "fire_barrel.fbx", -0.28f, -0.28f, 0.58f, 0.28f, 2.8f, made: "bell_post"),
            ["flag_pole"] = new(Furnish + "fire_barrel.fbx", -0.25f, -0.25f, 0.54f, 0.25f, 5.9f, made: "flag_pole"),
            ["slate_post"] = new(Furnish + "fire_barrel.fbx", -0.44f, -0.1f, 0.44f, 0.15f, 2f, made: "slate_post"),
            ["cage_ladder"] = new(Furnish + "fire_barrel.fbx", -0.85f, -0.1f, -0.12f, 0.35f, 5.3f, made: "cage_ladder"),
            ["door_counter"] = new(Furnish + "counter.fbx", -1.02f, -0.44f, 1.02f, 0.37f, 1.12f, made: "door_counter"),
            ["drum_stove"] = new(Furnish + "stove.fbx", -0.42f, -0.33f, 0.42f, 0.46f, 2.55f, made: "drum_stove"),
            // (a plate in the ground, walked over; its hut is among the dressing's boxes)
            ["weighbridge"] = new(Frontier + "fence_post.fbx", -3.1f, -2.35f, 3.5f, 1.55f, 0f, made: "weighbridge"),
            ["drain"] = new(Furnish + "shelf.fbx", -1.05f, -0.35f, 1.05f, 0.42f, 1.6f, made: "drain"),
            ["buggy"] = new(Furnish + "car_wreck.fbx", -1.84f, -1, 1.86f, 1, 1.52f, made: "buggy"),
            ["buggy_long"] = new(Furnish + "car_wreck.fbx", -2.08f, -1, 1.86f, 1, 1.72f, made: "buggy_long"),
            ["car_cloth"] = new(Furnish + "car_wreck.fbx", -2.15f, -0.95f, 2.15f, 0.95f, 1.45f, made: "car_cloth"),
            ["lorry"] = new(Furnish + "car_wreck.fbx", -4.57f, -1.25f, 4.55f, 1.25f, 3.3f, made: "lorry"), ["lorry_down"] = new(Furnish + "car_wreck.fbx", -4.6f, -1.25f, 4.55f, 1.25f, 3.3f, made: "lorry_down"),
            ["tent_grey"] = new(Furnish + "tent.fbx", -1.3f, -0.96f, 1.27f, 0.96f, 1.5f, made: "tent_grey"), ["camp_fly"] = new(Furnish + "table.fbx", -1.42f, -1.17f, 2.87f, 1.17f, 2.15f, made: "camp_fly"),
            ["portraits"] = new(Furnish + "shelf.fbx", -1.5f, -0.3f, 1.5f, 0.3f, 2.12f, made: "portraits"),
        };

        /// <summary>A named prop that stands for something its kind has no word for.</summary>
        private static readonly Dictionary<string, string> ById = new()
        {
            // the Teeth: the cable cars and their engine house, the pit's cage and bucket line, the digger below
            ["hs_car"] = "cable_car", ["hc_car"] = "cable_car", ["hs_cablehouse"] = "winch", ["tm_cage"] = "mine_cage", ["tm_lv_cage"] = "mine_cage", ["tm_bucket"] = "winch", ["tm_digger"] = "digger",
            // the Line: engines, handcars, rolling stock
            ["rc_fw_handcar"] = "handcar", ["rc_hw_handcar"] = "handcar", ["rc_yd_dorcas"] = "engine", ["rc_yd_sixty"] = "engine", ["an_shunter"] = "engine", ["dk_engine"] = "engine",
            ["rc_yd_van"] = "stock_car", ["rc_hw_car"] = "railcar", ["dk_car"] = "railcar", ["dk_buffer"] = "buffer_stop", ["dr_buffer"] = "buffer_stop", ["mk_tram"] = "tram", ["lr_tram"] = "tram", ["st_tram"] = "tram", ["bw_tram"] = "tram", ["md_tram"] = "tram", ["rc_yd_car"] = "railcar", ["rc_kt_car"] = "railcar", ["rc_kt_stock"] = "stock_car", ["dr_tram"] = "tram", ["dk_tram"] = "tram",
            // the water: what floats
            ["ds_tideboat"] = "launch", ["ds_curlew"] = "launch", ["ds_sow"] = "barge", ["ds_launch"] = "launch", ["ds_skiff"] = "skiff", ["dk_barge"] = "barge", ["dk_barge_sign"] = "slate_post", ["dk_cab"] = "cage_ladder", ["dk_weighbridge"] = "weighbridge", ["dk_espe_counter"] = "door_counter", ["dk_espe_stove"] = "drum_stove", ["dk_tideboat"] = "launch",
            ["dk_crane1"] = "crane", ["dk_crane2"] = "crane", ["dk_crane6"] = "crane", ["dk_cradle"] = "winch",
            // the Wet: the saw, the ferry's winch
            ["nw_st_saw"] = "saw_bench", ["nw_ll_winch"] = "winch",
            // the machines
            ["an_perch"] = "perch", ["an_hangar_kite"] = "kite", ["an_lt"] = "server_rack", ["a3_vault_core"] = "server_rack",
            ["cr_lift"] = "lift", ["cr_service_lift"] = "lift", ["ar_lift"] = "lift", ["hc_lift"] = "lift", ["hc_lift_clinic"] = "lift", ["hc_lift_board"] = "lift", ["hc_lift_works"] = "lift", ["an_inverter"] = "inverter",
            // indoors
            ["hc_keeperchair"] = "recliner", ["ds_kai"] = "cot",
            // what a thing's name says it is, where its map had no word for it but a machine, a tank, a screen or a sign
            ["windpump"] = "windpump", ["or_well"] = "well", ["bike_a"] = "bike", ["bike_b"] = "bike", ["sp_crane"] = "crane_arm", ["pump_1"] = "pumps", ["pump_2"] = "pumps", ["mk_escalator"] = "escalator", ["hs_cage"] = "mine_cage", ["hs_six_cage"] = "mine_cage",
            // what the page describes stands there (V176)
            ["nw_st_tally"] = "book_table", ["rc_fw_register"] = "book_table", ["ds_book"] = "book_table", ["post_table"] = "book_table", ["ledger_desk"] = "book_table", ["diary_table"] = "book_table", ["nb_ledgers"] = "book_table",
            ["sp_runner_ledger"] = "book_table", ["c4_diary_table"] = "book_table", ["ca_copydesk"] = "book_table", ["rc_he_accounts"] = "book_table", ["of_cellar"] = "hatch_shut", ["ds_cap"] = "hatch_shut",
            ["bw_hatch"] = "hatch_hand", ["hc_tunnel_in"] = "hatch_open", ["ds_leg_hatch"] = "hatch_open", ["ds_stump_dive"] = "hatch_open", ["ar_plate"] = "round_door", ["hc_gate"] = "white_arch", ["dr_start"] = "gantry",
            ["hc_trunk"] = "trunk_cab", ["a3_vault_trunk"] = "cable_trunk", ["a3_vault_drop"] = "hopper", ["ar_render"] = "renderer", ["ar_hooks"] = "hook_board", ["ar_reserves"] = "drawer_wall", ["hc_coldstore"] = "cold_drawers",
            ["ar_drop"] = "brass_slot", ["hc_lectern"] = "lectern", ["cr_lectern"] = "lectern", ["hc_orange"] = "orange_tree", ["ds_lean_lamp"] = "lens_lamp", ["rc_fw_clock"] = "station_clock", ["rc_hw_tower"] = "drum_tower",
            ["rc_he_bucket"] = "cable_tower", ["tm_col"] = "cairn_pole", ["of_fresh_grave"] = "cairn_small", ["rc_kt_grave"] = "grave", ["hs_graves"] = "open_graves", ["dk_theodolite"] = "survey", ["speaker"] = "horn_speaker",
            ["dw_valve"] = "valve_wheel", ["wp_valvehouse"] = "lever_bank", ["dw_panel"] = "gauge_panel", ["c4_crank"] = "crank_gen", ["snare_a"] = "snare", ["snare_b"] = "snare", ["snare_c"] = "snare", ["mast_head"] = "mast_head",
            ["mast_crown"] = "lattice_down", ["nw_st_stump"] = "big_stump", ["nw_st_pen"] = "logs", ["md_bell"] = "bell_post", ["an_flag"] = "flag_pole", ["md_drain_sign"] = "drain", ["dr_heron"] = "buggy",
            ["dr_mule"] = "buggy_long", ["an_sp_covered"] = "car_cloth",
            // what comes with a scene and goes again (V205)
            ["md_gate_car"] = "lorry", ["dk_car_up"] = "lorry", ["dk_car_down"] = "lorry_down", ["c9_car"] = "lorry_down", ["c9_tent_a"] = "tent_grey", ["c9_tent_b"] = "tent_grey", ["c9_tent_c"] = "tent_grey", ["c9_camp_fly"] = "camp_fly",
            ["cr_prints_a"] = "portraits", ["cr_prints_b"] = "portraits", ["of_wagon_a"] = "wagon", ["of_wagon_b"] = "wagon", ["of_wagon_c"] = "wagon",
        };

        private static Model Named(string own) => Own.TryGetValue(own, out var m) ? m : Props[own];

        /// <summary>A kind that stands for something else all over one map.</summary>
        private static readonly Dictionary<(string Map, string Kind), string> ByMap = new()
        {
            [("rc_yard", "car_wreck")] = "stock_car", [("rc_kettle", "car_wreck")] = "stock_car",
            [("nw_sawtown", "pipe_h")] = "logs", [("nw_landing", "pipe_h")] = "logs",
            [("an_pemberton", "counter")] = "solar_rack", [("md_vault", "machine")] = "server_rack",
        };

        /// <summary>The model a map's prop is built as (null: none is known for its kind).</summary>
        public static Model For(string map, string kind, string id)
        {
            if (id != null && ById.TryGetValue(id, out var own)) return Named(own);
            if (kind != null && map != null && ByMap.TryGetValue((map, kind), out own)) return Own[own];
            return kind != null && Props.TryGetValue(kind, out var m) ? m : null;
        }

        /// <summary>What the dressing makes in a named prop's place (null: it is drawn as its file is).</summary>
        public static string MadeOf(string id) => id != null && ById.TryGetValue(id, out var own) ? Named(own).As : null;

        /// <summary>The floors a legend may name.</summary>
        public static readonly HashSet<string> Floors = new() { "sand", "dirt", "rubble", "concrete", "asphalt", "metal", "grate", "tile", "wood", "water" };
        /// <summary>The walls a legend may name.</summary>
        public static readonly HashSet<string> Walls = new() { "adobe", "brick", "concrete", "wood", "metal", "scrap", "rock", "fence" };
        /// <summary>The roofs a legend may name.</summary>
        public static readonly HashSet<string> Roofs = new() { "flat", "tin", "pitched", "none" };

        /// <summary>What a map uses that the builder does not know: its floors, walls, roofs, props and tiles with no legend.</summary>
        public static List<string> Unknown(MapDef map)
        {
            var found = new List<string>();
            void Say(string what) { if (!found.Contains(what)) found.Add(what); }
            foreach (var row in map.Layout)
                foreach (var ch in row)
                    if (map.Legend == null || !map.Legend.TryGetValue(ch.ToString(), out var d) || d == null) Say($"tile '{ch}'");
                    else
                    {
                        if (d.Wall == null && d.Empty != true && d.Floor != null && !Floors.Contains(d.Floor)) Say($"floor {d.Floor}");
                        if (d.Wall != null && !Walls.Contains(d.Wall)) Say($"wall {d.Wall}");
                        if (d.Roof != null && !Roofs.Contains(d.Roof)) Say($"roof {d.Roof}");
                        if (d.Prop != null && For(map.Id, d.Prop, null) == null) Say($"prop {d.Prop}");
                    }
            foreach (var p in map.Props ?? new List<Scene.PropPlacement>())
                if (For(map.Id, p.Kind, p.Id) == null) Say($"prop {p.Kind}");
            return found;
        }
    }
}
