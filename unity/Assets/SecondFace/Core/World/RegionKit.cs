using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What makes a place of one region look unlike another's (docs/DESIGN_UNITY.md §3): the country the frontier's buildings
    /// stand in. The Teeth have snow on every ledge, cliffs and pines; the Drowned Shore stands on piles over grey-green
    /// water, salted and rusted; the Wet is mud, moss, cut timber and a log pond; the Ashlands lie under soot; the Line's
    /// towns are built along its track. The buildings themselves stay the frontier builder's; this adds what is round and
    /// under them, from the same plan: the climate that settles on every surface (<see cref="Climate"/>), rock as cliffs, the
    /// water with its banks, quays, decks and piles, the railway's track, low walls, the tall things a map can only mark as a
    /// solid block (a headframe, a mast, a clock tower), lit panes, trees, and what stands about.
    ///
    /// Pure and seeded by the map, in the megacity kit's own pieces (<see cref="CityKit.Piece"/>), so the editor draws both
    /// the same way (merged by cell, dissolving between the camera and the player) and the offline tests walk both.
    /// </summary>
    public static class RegionKit
    {
        // --- the climates and looks ------------------------------------------------------------------------------------

        /// <summary>What settles on a region's surfaces: the colour lying on top faces (snow, salt, ash) and how much of it, the
        /// colour that climbs the walls and runs down them (mud, algae, soot), how much and how high.</summary>
        public sealed class Climate
        {
            public string Id;
            public Rgb Dust, Grime;
            public float DustBy = 1f, GrimeBy = 1f, GrimeHeight = 0.9f;
        }

        private static Rgb C(int hex) => new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
        private static readonly Rgb White = new(1, 1, 1);

        public static readonly Climate[] Climates =
        {
            new() { Id = "teeth", Dust = C(0xe9eef4), DustBy = 5f, Grime = C(0x2a2826), GrimeBy = 0.9f },          // snow
            new() { Id = "wet", Dust = C(0x4d5a32), DustBy = 1.3f, Grime = C(0x23271a), GrimeBy = 1.5f, GrimeHeight = 1.4f },   // moss, rain
            new() { Id = "shore", Dust = C(0xb4b8ae), DustBy = 0.9f, Grime = C(0x263826), GrimeBy = 1.5f, GrimeHeight = 1.1f }, // salt, algae
            new() { Id = "ash", Dust = C(0x5e5b5a), DustBy = 2.4f, Grime = C(0x131211), GrimeBy = 1.5f, GrimeHeight = 1.6f },   // ash, soot
            new() { Id = "rail", Dust = C(0xa89272), DustBy = 0.9f, Grime = C(0x2c2118), GrimeBy = 1.25f, GrimeHeight = 1.2f }, // dust, oil
            new() { Id = "under", Dust = C(0x6a645c), DustBy = 0.6f, Grime = C(0x2a241e), GrimeBy = 1.3f, GrimeHeight = 1.4f },
            new() { Id = "clean", Dust = C(0xe6e6e2), DustBy = 0.15f, Grime = C(0x8a8a86), GrimeBy = 0.12f, GrimeHeight = 0.4f },
            new() { Id = "city", Dust = C(0x8c8478), DustBy = 0.7f, Grime = C(0x2e2822), GrimeBy = 1.2f },
        };

        public sealed class Look
        {
            public string Id, Climate;
            /// <summary>The library surface each floor of the open ground is drawn with; a floor with none is left to the
            /// terrain. The commonest natural floor is the ground itself, worn only here and there (<see cref="Worn"/>).</summary>
            public Dictionary<string, string> Ground;
            public float Worn = 0.5f;
            /// <summary>The water's level, the wading depth and the deep's under it (m); its bed's surface.</summary>
            public float Level = -0.45f, Wade = 0.2f, Deep = 1.8f;
            public string Bed = "mud";
            /// <summary>How wet the ground lies (0 dry .. 1): puddles stand in the low places.</summary>
            public float Damp;
            /// <summary>The sea is the world's own (a rig): nothing is cut or filled, the decks stand on legs.</summary>
            public bool Offshore;
            /// <summary>Under a deck's edge: piles, a hull's plates, legs.</summary>
            public string Under = "piles";
            /// <summary>Grating outside is the railway's track; telegraph poles along it.</summary>
            public bool Rail;
            public string Rock = "rock";
            public float RockRise = 1f;
            /// <summary>The trees that stand at the map's edges (library keys and weights) and how thick (per tile, 0..1).</summary>
            public (string Key, float Weight)[] Trees = Array.Empty<(string, float)>();
            public float Wood = 0f;
            /// <summary>What stands about: the kit's own things on open ground or decks.</summary>
            public (string Own, int Count)[] About = Array.Empty<(string, int)>();
            public Dictionary<string, double> Yards = new();
            /// <summary>The share of windows with a light behind them at night, and its colour.</summary>
            public float Lit = 0.45f;
            public Rgb Lamp = C(0xffb060);
            /// <summary>A tower's faces under a cell on its top: wall colour, lit share.</summary>
            public Rgb Tower = C(0xa8a49c);
            public string TowerBody = "concrete";
            public PlacePlan.Reads Reads;
        }

        private static Dictionary<string, string> G(string dirt, string rubble, string sand = null) => new()
        {
            ["dirt"] = dirt, ["rubble"] = rubble, ["sand"] = sand, ["concrete"] = "concrete", ["asphalt"] = "asphalt", ["metal"] = "metal_plate",
            ["grate"] = "grate", ["tile"] = "tiles", ["wood"] = "planks",
        };

        private static readonly Look Teeth = new()
        {
            Id = "teeth", Damp = 0.12f, Climate = "teeth", Ground = G("stony_ground", "gravel", "snow"), Worn = 0.55f, Bed = "stony_ground", Level = -0.3f,
            Trees = new[] { ("pine", 3f), ("fir", 2f), ("dead_tree_trunk", 0.6f) }, Wood = 0.22f, Lit = 0.5f,
            Yards = new() { ["cookfire"] = 1.2, ["stove"] = 2, ["stores"] = 2, ["workbench"] = 1, ["junk"] = 0.8, ["generator"] = 1, ["rest"] = 0.3, ["garden"] = 0, ["water"] = 0.5 },
        };

        private static readonly Look Skirts = new()
        {
            Id = "skirts", Damp = 0.18f, Climate = "teeth", Ground = G("trail", "rubble", "snow"), Worn = 0.8f, Reads = PlacePlan.Reads.HighFences,
            Trees = new[] { ("pine", 1f), ("dead_tree_trunk", 1f) }, Wood = 0.06f, Lit = 0.6f,
            Yards = new() { ["cookfire"] = 1.5, ["stove"] = 2, ["stores"] = 1.5, ["workbench"] = 1, ["junk"] = 1.5, ["generator"] = 0.6, ["rest"] = 0.8, ["garden"] = 0.2, ["water"] = 1 },
        };

        private static readonly Look Line = new()
        {
            Id = "line", Damp = 0.12f, Climate = "rail", Ground = G("trail", "gravel"), Worn = 0.6f, Rail = true, Bed = "gravel",
            Trees = new[] { ("dead_tree_trunk", 1f), ("shrub_02", 3f) }, Wood = 0.05f, Lit = 0.5f,
            Yards = new() { ["cookfire"] = 1, ["stove"] = 0.6, ["stores"] = 2.2, ["workbench"] = 2, ["junk"] = 1, ["generator"] = 1.2, ["rest"] = 1.2, ["garden"] = 0.5, ["water"] = 0.8 },
        };

        private static readonly Look Shore = new()
        {
            Id = "shore", Damp = 0.42f, Climate = "shore", Ground = G("mud", "gravel", "coast"), Worn = 0.6f, Level = -0.75f, Deep = 1.7f, Bed = "coast",
            Trees = new[] { ("dead_tree_trunk", 1f) }, Wood = 0.03f, About = new[] { ("net_rack", 7), ("skiff", 8) }, Lit = 0.55f, Lamp = C(0xffc070),
            Yards = new() { ["cookfire"] = 1, ["stove"] = 1, ["stores"] = 2, ["workbench"] = 1, ["junk"] = 1, ["generator"] = 0.4, ["rest"] = 1, ["garden"] = 0.2, ["water"] = 1.6 },
        };

        private static readonly Look Hulk = new()
        {
            Id = "hulk", Damp = 0.36f, Climate = "shore", Ground = G("mud", "gravel", "coast"), Level = -0.75f, Deep = 1.7f, Bed = "coast", Under = "hull",
            About = new[] { ("skiff", 2), ("net_rack", 2) }, Lit = 0.1f, Yards = Shore.Yards,
        };

        private static readonly Look Rigs = new()
        {
            Id = "rigs", Damp = 0.34f, Climate = "shore", Ground = G("mud", "gravel", "coast"), Offshore = true, Under = "legs", Lit = 0.5f,
            About = new[] { ("net_rack", 3) }, Yards = Shore.Yards,
        };

        private static readonly Look Wet = new()
        {
            Id = "wet", Damp = 0.5f, Climate = "wet", Ground = G("mud", "forest"), Worn = 0.7f, Level = -0.45f, Bed = "mud", Lit = 0.5f,
            Trees = new[] { ("fir", 3f), ("broadleaf", 1.5f), ("fern_02", 3f), ("tree_stump_01", 1.5f) }, Wood = 0.2f, About = new[] { ("logs", 5) },
            Yards = new() { ["cookfire"] = 0.8, ["stove"] = 1.6, ["stores"] = 2.2, ["workbench"] = 1.6, ["junk"] = 0.6, ["generator"] = 0.8, ["rest"] = 0.8, ["garden"] = 0.6, ["water"] = 0.6 },
        };

        private static readonly Look Timber = new()
        {
            Id = "timber", Damp = 0.46f, Climate = "wet", Ground = G("mud", "forest"), Worn = 0.8f, Level = -0.45f, Bed = "mud", Rail = true, Lit = 0.5f,
            Trees = new[] { ("fir", 3f), ("fern_02", 2f), ("tree_stump_01", 4f) }, Wood = 0.14f, About = new[] { ("logs", 12) }, Yards = Wet.Yards,
        };

        private static readonly Look Ash = new()
        {
            Id = "ash", Climate = "ash", Ground = G("burned", "cracked", "burned"), Worn = 0.6f, Level = -0.7f, Bed = "burned", Lit = 0.25f, Lamp = C(0xff9a50),
            Trees = new[] { ("dead_tree_trunk", 1f), ("dead_tree_trunk_02", 1f) }, Wood = 0.05f,
            Yards = new() { ["cookfire"] = 1, ["stove"] = 0.6, ["stores"] = 1.2, ["workbench"] = 1, ["junk"] = 2.4, ["generator"] = 1.4, ["rest"] = 0.3, ["garden"] = 0, ["water"] = 0.8 },
        };

        // the cells' own
        private static readonly Look Mine = new() { Id = "mine", Damp = 0.26f, Climate = "under", Ground = G("stony_ground", "gravel"), Worn = 1f, Bed = "stony_ground", Level = -0.2f, Lit = 0f };
        private static readonly Look Hollow = new() { Id = "hollow", Damp = 0.5f, Climate = "shore", Ground = G("mud", "gravel"), Worn = 1f, Bed = "coast", Level = -0.25f, Lit = 0f };
        private static readonly Look Gallery = new() { Id = "gallery", Damp = 0.46f, Climate = "wet", Ground = G("mud", "gravel"), Worn = 1f, Bed = "concrete", Level = -0.3f, Lit = 0f };
        private static readonly Look Bunker = new() { Id = "bunker", Damp = 0.55f, Climate = "ash", Ground = G("burned", "rubble"), Worn = 1f, Lit = 0f };
        private static readonly Look Clean = new() { Id = "clean", Climate = "clean", Ground = G("grass", "gravel"), Worn = 1f, Lit = 0.8f, Lamp = C(0xfff0d8), Tower = C(0xe6e4dc), TowerBody = "painted" };
        private static readonly Look Upstairs = new() { Id = "upstairs", Climate = "city", Ground = G("grass_dry", "rubble"), Worn = 1f, Lit = 0.4f, Tower = C(0x9a8a7a),
            Yards = new() { ["cookfire"] = 1, ["stove"] = 1, ["stores"] = 1, ["workbench"] = 1, ["junk"] = 1, ["generator"] = 1, ["rest"] = 1.4, ["garden"] = 2.5, ["water"] = 1.2 } };
        private static readonly Look Archive = new() { Id = "archive", Climate = "clean", Ground = G("concrete", "rubble"), Worn = 1f, Lit = 0f };

        private static readonly Dictionary<string, Look> Looks = new()
        {
            ["hs_skirts"] = Skirts, ["tm_pit"] = Teeth,
            ["rc_fourways"] = Line, ["rc_halt_w"] = Line, ["rc_halt_e"] = Line, ["rc_yard"] = Line, ["rc_kettle"] = Line,
            ["ds_stilts"] = Shore, ["ds_rigs"] = Rigs, ["ds_terminal"] = Hulk,
            ["nw_sawtown"] = Timber, ["nw_dam"] = Wet, ["nw_landing"] = Wet,
            ["an_spindle"] = Ash, ["an_kelso"] = Ash, ["an_pemberton"] = Ash, ["an_saddleback"] = Ash,
            ["hs_six"] = Mine, ["tm_level"] = Mine, ["ds_rig_leg"] = Hollow, ["nw_gallery"] = Gallery, ["an_hall"] = Bunker,
            ["hc_clinic"] = Clean, ["hc_board"] = Clean, ["hc_works"] = Clean, ["md_spire_top"] = Clean,
            ["md_stacks_9"] = Upstairs, ["md_stacks_roof"] = Upstairs, ["md_vault"] = Archive,
        };

        /// <summary>The ruins beside the roads take their region's look.</summary>
        private static readonly Dictionary<string, Look> Regions = new()
        {
            ["teeth"] = Teeth, ["drowned_shore"] = Shore, ["northern_wet"] = Wet, ["ashlands"] = Ash, ["rail_corridor"] = Line,
        };

        /// <summary>A map's look (null: the Sallow's own, the frontier as it is). A ruin's by its region.</summary>
        public static Look LookFor(string map, string region = null) =>
            map == null ? null : Looks.TryGetValue(map, out var l) ? l : region != null && Regions.TryGetValue(region, out l) ? l : null;

        public static Climate ClimateOf(string id) => Climates.FirstOrDefault(c => c.Id == id);

        /// <summary>How a map of the built world is read: its place's own fences, a cell's rock kept.</summary>
        public static PlacePlan.Reads ReadsFor(string map)
        {
            var cell = PlaceCells.For(map);
            var reads = LookFor(map)?.Reads ?? PlacePlan.Reads.Town;
            return cell != null && cell.Kind != PlaceCells.Kind.District ? reads | PlacePlan.Reads.Rim : reads;
        }

        // --- what it makes ---------------------------------------------------------------------------------------------

        /// <summary>A surface on a metre grid (rock over the ground, a bed under it): heights at the corners, the cells drawn.</summary>
        public sealed class Field
        {
            public string Key;
            public bool Walk;
            public float X0, Z0;
            public int Nx, Nz;
            public float[] H;
            public bool[] On;
            public int Cells => On.Count(o => o);
        }

        /// <summary>Rock as cliffs over the tiles that are <paramref name="rock"/>: a metre grid, at the ground along the foot, up
        /// steeply, broken on top (some 4 to 9 m, by <paramref name="rise"/>). The regions' rock and the frontier's.</summary>
        public static Field Cliffs(PlacePlan plan, bool[] rock, int seed, string key, float rise)
        {
            const float T = PlacePlan.Tile;
            int n = plan.Columns, m = plan.Rows, nx = n * 2 + 1, nz = m * 2 + 1;
            var f = new Field { Key = key, X0 = -plan.Width / 2, Z0 = -plan.Depth / 2, Nx = nx, Nz = nz, H = new float[nx * nz], On = new bool[(nx - 1) * (nz - 1)] };
            bool Rock(int i, int j) => i >= 0 && j >= 0 && i < n && j < m && rock[j * n + i];
            for (var q = 0; q < nz; q++)
                for (var p = 0; p < nx; p++)
                {
                    float x = f.X0 + p, z = f.Z0 + q;
                    int ci = (int)Math.Floor((x + plan.Width / 2) / T), cj = (int)Math.Floor((plan.Depth / 2 - z) / T);
                    var d = 12f;
                    for (var dj = -5; dj <= 5; dj++)
                        for (var di = -5; di <= 5; di++)
                        {
                            if (Rock(ci + di, cj + dj)) continue;
                            float tx = -plan.Width / 2 + (ci + di) * T, tz = plan.Depth / 2 - (cj + dj) * T;
                            float ex = Math.Max(0, Math.Max(tx - x, x - tx - T)), ez = Math.Max(0, Math.Max(tz - T - z, z - tz));
                            d = Math.Min(d, (float)Math.Sqrt(ex * ex + ez * ez));
                        }
                    if (d <= 0f) { f.H[q * nx + p] = -0.15f; continue; }
                    // broad blocks (every 3 m a step of its own) and a fine break-up
                    var block = CityKit.Hash(seed, 321, (int)Math.Floor(x / 3f), (int)Math.Floor(z / 3f));
                    var top = (3.6f + block * 2.6f + Math.Min(3f, Math.Max(0, d - 3f) * 0.5f)) * rise;
                    f.H[q * nx + p] = Math.Min(top, 2.6f * d + (CityKit.Hash(seed, 322, p, q) - 0.4f) * 1.1f) + (CityKit.Hash(seed, 323, p, q) - 0.5f) * 0.5f;
                }
            for (var q = 0; q < nz - 1; q++)
                for (var p = 0; p < nx - 1; p++) f.On[q * (nx - 1) + p] = Rock(p / 2, m - 1 - q / 2);
            return f;
        }

        public readonly struct Rectangle
        {
            public readonly float X0, Z0, X1, Z1;
            public Rectangle(float x0, float z0, float x1, float z1) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; }
        }

        /// <summary>A straight run of track between two buffer ends or map edges (its middle line).</summary>
        public sealed class Track
        {
            public float Ax, Az, Bx, Bz;
            public bool AlongX => Math.Abs(Bx - Ax) >= Math.Abs(Bz - Az);
            public float Length => Math.Abs(Bx - Ax) + Math.Abs(Bz - Az);
        }

        /// <summary>A thing put by the look: a kit's own (<see cref="PlaceKinds.Own"/>) or a baked library model.</summary>
        public sealed class Extra
        {
            public string Own, Library;
            public float X, Y, Z, Yaw, Scale = 1f;
        }

        public sealed class Region
        {
            public Look Look;
            public PlacePlan Plan;
            public int CellsX, CellsZ;
            public readonly List<CityKit.Piece> Pieces = new();
            public readonly List<Field> Fields = new();
            /// <summary>The water's sheets (their depth to the bed), and the ground cut away for them.</summary>
            public readonly List<(Rectangle Area, float Depth)> Water = new();
            public readonly List<Rectangle> Holes = new();
            public readonly List<Track> Tracks = new();
            public readonly List<Extra> Extras = new();
            /// <summary>Tiles over water that carry a floor (decks, houses on piles); tiles of open water.</summary>
            public bool[] Deck, Wet;
            /// <summary>Where a prop stands when not at its tile: on the track, on the water, half under it.</summary>
            public readonly Dictionary<int, (float X, float Y, float Z, float Yaw)> Items = new();
            /// <summary>The plan's fences and masses this makes (the frontier builder leaves them out).</summary>
            public readonly HashSet<int> Fences = new(), Masses = new();
            /// <summary>The commonest natural floor: the country's own ground.</summary>
            public string Base;

            public int CellOf(float x, float z)
            {
                var i = Math.Clamp((int)Math.Floor((x + Plan.Width / 2) / CityKit.Cell), 0, CellsX - 1);
                var j = Math.Clamp((int)Math.Floor((z + Plan.Depth / 2) / CityKit.Cell), 0, CellsZ - 1);
                return j * CellsX + i;
            }
        }

        private static bool Natural(string floor) => floor is "sand" or "dirt" or "rubble" or "gravel" or "grass" or "mud";

        public static Region Build(PlacePlan plan, MapDef map, Look look, int seed, PlaceCells.Cell cell = null)
        {
            var r = new Region
            {
                Look = look, Plan = plan, CellsX = Math.Max(1, (int)Math.Ceiling(plan.Width / CityKit.Cell)), CellsZ = Math.Max(1, (int)Math.Ceiling(plan.Depth / CityKit.Cell)),
            };
            new Maker(r, map, seed, cell).Run();
            return r;
        }

        private sealed class Maker
        {
            private readonly Region _r;
            private readonly PlacePlan _p;
            private readonly MapDef _map;
            private readonly Look _l;
            private readonly int _seed, _n, _m;
            private readonly PlaceCells.Cell _cell;
            private const float T = PlacePlan.Tile;
            // each tile: open water (1 shallow, 2 deep), a floor over the water, a void, a wall's or a building's
            private int[] _water;
            private bool[] _over, _void, _built, _rock;
            private string[] _floor;

            public Maker(Region r, MapDef map, int seed, PlaceCells.Cell cell)
            {
                _r = r; _p = r.Plan; _map = map; _l = r.Look; _seed = seed; _n = _p.Columns; _m = _p.Rows; _cell = cell;
            }

            private bool Below => _cell is { Below: true };
            private float H(int a, int b = 0, int c = 0) => CityKit.Hash(_seed, a, b, c);
            private bool In(int i, int j) => i >= 0 && j >= 0 && i < _n && j < _m;
            private (int I, int J) TileAt(float x, float z) => ((int)Math.Floor((x + _p.Width / 2) / T), (int)Math.Floor((_p.Depth / 2 - z) / T));

            private CityKit.Piece Box(string key, float x, float y, float z, float sx, float sy, float sz, Rgb tint, float a = 0.5f, float yaw = 0, float pitch = 0)
            {
                var p = new CityKit.Piece { Key = key, X = x, Y = y, Z = z, SX = sx, SY = sy, SZ = sz, Yaw = yaw, Pitch = pitch, Tint = tint, A = a, Cell = _r.CellOf(x, z) };
                _r.Pieces.Add(p);
                return p;
            }

            private CityKit.Piece Post(string key, float x, float y0, float z, float d, float h, Rgb tint, int sides = 7, float a = 0.5f)
            {
                var p = Box(key, x, y0 + h / 2, z, d, h, d, tint, a);
                p.Shape = CityKit.Shape.Prism; p.Sides = sides;
                return p;
            }

            /// <summary>A bar between two points (a brace, a rail): square, <paramref name="t"/> thick.</summary>
            private void Bar(string key, float ax, float ay, float az, float bx, float by, float bz, float t, Rgb tint, float a = 0.5f)
            {
                float dx = bx - ax, dy = by - ay, dz = bz - az;
                var flat = (float)Math.Sqrt(dx * dx + dz * dz);
                var len = (float)Math.Sqrt(flat * flat + dy * dy);
                if (len < 0.01f) return;
                var yaw = flat < 1e-3f ? 0f : (float)(Math.Atan2(dx, dz) * 180 / Math.PI);
                var pitch = -(float)(Math.Atan2(dy, flat) * 180 / Math.PI);
                Box(key, (ax + bx) / 2, (ay + by) / 2, (az + bz) / 2, t, t, len, tint, a, yaw, pitch).Bottom = true;
            }

            public void Run()
            {
                Tiles();
                Over();
                if (_cell == null || _cell.Below) Waters();
                Decks();
                Rocks();
                if (_l.Rail) Tracks();
                Fences();
                Masses();
                Panes();
                Items();
                if (_cell is { Below: false }) Tower();
                if (_cell == null) { About(); Trees(); }
                if (_l.Rail) Poles();
            }

            // --- reading the tiles ---------------------------------------------------------------------------------------

            private void Tiles()
            {
                var k = _n * _m;
                _water = new int[k]; _over = new bool[k]; _void = new bool[k]; _built = new bool[k]; _rock = new bool[k]; _floor = new string[k];
                for (var j = 0; j < _m; j++)
                    for (var i = 0; i < _n; i++)
                    {
                        var at = j * _n + i;
                        var d = i < _map.Layout[j].Length && _map.Legend.TryGetValue(_map.Layout[j][i].ToString(), out var t) ? t : null;
                        if (d == null || d.Empty == true || _p.Void[at]) { _void[at] = true; continue; }
                        var low = d.Wall != null && ((d.WallHeight ?? 2.6) < PlacePlan.FenceHeight || (d.Wall == "fence" && (_l.Reads & PlacePlan.Reads.HighFences) != 0));
                        if (d.Wall == "rock" && !low) { _rock[at] = Rim(i, j) && _cell == null ? false : true; _floor[at] = d.Floor; if (_rock[at]) _built[at] = false; continue; }
                        if ((d.Wall != null && !low) || _p.RoomAt[at] >= 0) { _built[at] = true; _floor[at] = d.Floor; if (_p.RoomAt[at] >= 0 && d.Wall == null && d.Floor == "water") { _built[at] = false; _water[at] = d.Blocks == true ? 2 : 1; } continue; }
                        _floor[at] = d.Floor;
                        if (d.Floor == "water") _water[at] = d.Blocks == true ? 2 : 1;
                    }
                _r.Base = Enumerable.Range(0, k).Where(q => Natural(_floor[q]) && !_built[q] && !_rock[q]).GroupBy(q => _floor[q]).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key;
            }

            private bool Rim(int i, int j) => i == 0 || j == 0 || i == _n - 1 || j == _m - 1;

            /// <summary>Which floors stand over the water: boards, grating and plate that meet it, and the buildings that stand on
            /// them with no ground beside.</summary>
            private void Over()
            {
                bool DeckFloor(int k) => !_built[k] && !_rock[k] && !_void[k] && _water[k] == 0 && _floor[k] is "wood" or "grate" or "metal";
                // the buildings' tiles in connected blocks
                var block = new int[_n * _m]; var blocks = new List<List<int>>();
                for (var s = 0; s < block.Length; s++)
                {
                    if (!_built[s] || block[s] != 0) continue;
                    var list = new List<int> { s }; blocks.Add(list); block[s] = blocks.Count;
                    for (var q = 0; q < list.Count; q++)
                        foreach (var o in Round(list[q])) if (_built[o] && block[o] == 0) { block[o] = blocks.Count; list.Add(o); }
                }
                bool Solid(int k) => !_built[k] && !_void[k] && _water[k] == 0 && !DeckFloor(k);
                var afloat = blocks.Select(b => !b.Any(k => Round(k).Any(Solid))).ToList();
                var open = new Queue<int>();
                for (var k = 0; k < block.Length; k++) if (_water[k] > 0) open.Enqueue(k);
                while (open.Count > 0)
                {
                    var k = open.Dequeue();
                    foreach (var o in Round(k))
                    {
                        if (_over[o] || _water[o] > 0) continue;
                        if (DeckFloor(o) && !(_l.Rail && _floor[o] == "grate")) { _over[o] = true; open.Enqueue(o); }
                        else if (_built[o] && afloat[block[o] - 1])
                            foreach (var b in blocks[block[o] - 1]) if (!_over[b]) { _over[b] = true; open.Enqueue(b); }
                    }
                }
                if (_l.Offshore) for (var k = 0; k < _over.Length; k++) if (_water[k] == 0) _over[k] = true;
                _r.Deck = _over;
                _r.Wet = _water.Select(w => w > 0).ToArray();
            }

            private IEnumerable<int> Round(int k)
            {
                int i = k % _n, j = k / _n;
                if (i > 0) yield return k - 1;
                if (i < _n - 1) yield return k + 1;
                if (j > 0) yield return k - _n;
                if (j < _m - 1) yield return k + _n;
            }

            /// <summary>Tiles as rectangles, greedily (rows first).</summary>
            private List<(int I0, int J0, int I1, int J1)> Rects(Func<int, bool> on)
            {
                var done = new bool[_n * _m]; var list = new List<(int, int, int, int)>();
                for (var j = 0; j < _m; j++)
                    for (var i = 0; i < _n; i++)
                    {
                        if (done[j * _n + i] || !on(j * _n + i)) continue;
                        var i1 = i; while (i1 + 1 < _n && on(j * _n + i1 + 1) && !done[j * _n + i1 + 1]) i1++;
                        var j1 = j;
                        while (j1 + 1 < _m)
                        {
                            var row = true;
                            for (var x = i; x <= i1 && row; x++) row = on((j1 + 1) * _n + x) && !done[(j1 + 1) * _n + x];
                            if (!row) break;
                            j1++;
                        }
                        for (var y = j; y <= j1; y++) for (var x = i; x <= i1; x++) done[y * _n + x] = true;
                        list.Add((i, j, i1, j1));
                    }
                return list;
            }

            private Rectangle Area((int I0, int J0, int I1, int J1) r)
            {
                var (ax, az) = _p.Centre(r.I0 - 0.5, r.J0 - 0.5); var (bx, bz) = _p.Centre(r.I1 + 0.5, r.J1 + 0.5);
                return new Rectangle(ax, bz, bx, az);
            }

            // --- the water -------------------------------------------------------------------------------------------------

            private float BedAt => _l.Level - _l.Deep;

            private void Waters()
            {
                if (_l.Offshore || !_water.Any(w => w > 0)) return;
                bool Cut(int k) => _water[k] > 0 || (_over[k] && !_l.Offshore);
                foreach (var r in Rects(Cut)) if (!Below) _r.Holes.Add(Area(r));
                foreach (var deep in new[] { false, true })
                    foreach (var r in Rects(k => Cut(k) && (_water[k] == 1) != deep)) _r.Water.Add((Area(r), deep ? _l.Deep : _l.Wade));
                // the bed, a metre grid: from the ground at a bank down to the wade's floor or the deep's; at a quay or a
                // building's foot it is down at once, its wall standing over it
                int nx = _n * 2 + 1, nz = _m * 2 + 1;
                float x0 = -_p.Width / 2, z0 = -_p.Depth / 2;
                var h = new float[nx * nz];
                bool Bank(int i, int j)
                {
                    if (!In(i, j)) return !Below;                       // the country beyond the map's edge
                    var k = j * _n + i;
                    return !Cut(k) && !_built[k] && (_rock[k] || Natural(_floor[k]) || Rim(i, j) && _floor[k] == null);
                }
                for (var q = 0; q < nz; q++)
                    for (var p = 0; p < nx; p++)
                    {
                        float x = x0 + p, z = z0 + q;
                        // to the nearest bank, and to the nearest tile that is waded
                        float bank = 99f, wade = 99f;
                        var (ci, cj) = TileAt(x, z);
                        for (var dj = -4; dj <= 4; dj++)
                            for (var di = -4; di <= 4; di++)
                            {
                                int i = ci + di, j = cj + dj;
                                float tx = -_p.Width / 2 + i * T, tz = _p.Depth / 2 - j * T;
                                float ex = Math.Max(0, Math.Max(tx - x, x - tx - T)), ez = Math.Max(0, Math.Max(tz - T - z, z - tz));
                                var d = (float)Math.Sqrt(ex * ex + ez * ez);
                                if (d < bank && Bank(i, j)) bank = d;
                                if (d < wade && In(i, j) && _water[j * _n + i] == 1) wade = d;
                            }
                        var rough = (H(301, p / 2, q / 2) - 0.5f) * 0.12f;
                        var shallow = Math.Max(_l.Level - _l.Wade, -0.42f * bank);
                        var from = wade < bank ? Math.Max(_l.Level - _l.Wade, -0.42f * bank) - 1.3f * wade : -1.3f * bank;
                        var down = Math.Max(BedAt, from);
                        h[q * nx + p] = wade <= 0f ? shallow + (bank > 0.5f ? rough * 0.4f : 0f) : down + (bank > 0.5f ? rough : 0f);
                    }
                foreach (var deep in new[] { false, true })
                {
                    var f = new Field { Key = _l.Bed, Walk = !deep, X0 = x0, Z0 = z0, Nx = nx, Nz = nz, H = h, On = new bool[(nx - 1) * (nz - 1)] };
                    for (var q = 0; q < nz - 1; q++)
                        for (var p = 0; p < nx - 1; p++)
                        {
                            var (i, j) = (p / 2, _m - 1 - q / 2);
                            var k = j * _n + i;
                            f.On[q * (nx - 1) + p] = Cut(k) && (_water[k] == 1) != deep;
                        }
                    if (f.On.Any(o => o)) _r.Fields.Add(f);
                }
                // where the water meets paving, a building or the map's own dam: a wall down to the bed
                var stone = C(0x9a968c);
                foreach (var (alongZ, line, a0, a1, facing) in Edges(k => Cut(k), (i, j) => In(i, j) ? !Cut(j * _n + i) && !Bank(i, j) : Below))
                {
                    float mid = (a0 + a1) / 2, len = a1 - a0 + 0.3f, y0 = BedAt - 0.1f, off = line + facing * 0.15f;
                    if (alongZ) { Box("concrete", off, (y0 + 0.03f) / 2, mid, 0.3f, 0.03f - y0, len, stone, 1f); Box("concrete", line + facing * 0.2f, 0.06f, mid, 0.4f, 0.1f, len, stone, 0.6f); }
                    else { Box("concrete", mid, (y0 + 0.03f) / 2, off, len, 0.03f - y0, 0.3f, stone, 1f); Box("concrete", mid, 0.06f, line + facing * 0.2f, len, 0.1f, 0.4f, stone, 0.6f); }
                }
            }

            /// <summary>The edges between tiles that are one thing and tiles that are another, in runs: along z at x = line (or along x
            /// at z = line), from a0 to a1, facing the other (+1 towards greater x or z).</summary>
            private IEnumerable<(bool AlongZ, float Line, float A0, float A1, int Facing)> Edges(Func<int, bool> from, Func<int, int, bool> to)
            {
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var alongZ = di != 0;
                    int lines = alongZ ? _n : _m, across = alongZ ? _m : _n;
                    for (var l = 0; l < lines; l++)
                    {
                        var start = -1;
                        for (var a = 0; a <= across; a++)
                        {
                            var on = false;
                            if (a < across) { int i = alongZ ? l : a, j = alongZ ? a : l; on = from(j * _n + i) && to(i + di, j + dj); }
                            if (on && start < 0) start = a;
                            if (on || start < 0) continue;
                            if (alongZ)
                                yield return (true, -_p.Width / 2 + (l + (di > 0 ? 1 : 0)) * T, _p.Depth / 2 - a * T, _p.Depth / 2 - start * T, di);
                            else
                                yield return (false, _p.Depth / 2 - (l + (dj > 0 ? 1 : 0)) * T, -_p.Width / 2 + start * T, -_p.Width / 2 + a * T, -dj);
                            start = -1;
                        }
                    }
                }
            }

            // --- decks -------------------------------------------------------------------------------------------------------

            /// <summary>A steel deck is plates welded edge to edge, some repainted and some gone to rust, with a yellow line round the way that is
            /// kept clear: one bare slab thirty metres long lay there.</summary>
            private void Plates(Rectangle a, bool alongX, Rgb plate)
            {
                float w = a.X1 - a.X0, d = a.Z1 - a.Z0, cx = (a.X0 + a.X1) / 2, cz = (a.Z0 + a.Z1) / 2;
                float run = alongX ? w : d, wide = alongX ? d : w; int nl = Math.Max(1, (int)Math.Round(run / 4.6f)), nw = Math.Max(1, (int)Math.Round(wide / 2.3f)); float pl = run / nl, pw = wide / nw;
                void Lay(string key, float s, float t, float along, float across, float top, Rgb tint, float wear) =>
                    Box(key, alongX ? a.X0 + s : cx - wide / 2 + t, top - 0.015f, alongX ? cz - wide / 2 + t : a.Z0 + s, alongX ? along : across, 0.03f, alongX ? across : along, tint, wear);
                // (three centimetres thick, so the joints between them are true gaps down to the slab)
                var paint = new[] { C(0x5c6e5e), C(0x74604e), C(0x4f6672), C(0x8c5a3a), C(0x6a6258) };
                for (var p = 0; p < nl; p++)
                    for (var q = 0; q < nw; q++)
                    {
                        var u = H(850, (int)(a.X0 + p * 7), (int)(a.Z0 + q * 5)); var by = 0.86f + 0.24f * H(853, p, q);
                        // (the rust sheet is an old white paint half gone: whole plates of it burnt white in the sun; and the painted ones were
                        // painted concrete, whose chips are a hand wide: on steel they read as camouflage)
                        var (key, tint) = u < 0.12f ? ("rust", new Rgb(0.5f, 0.42f, 0.4f)) : u < 0.34f ? ("metal", paint[(int)(H(851, p, q) * paint.Length) % paint.Length]) : ("metal", new Rgb(plate.R * by, plate.G * by, plate.B * by));
                        Lay(key, (p + 0.5f) * pl, (q + 0.5f) * pw, pl - 0.05f, pw - 0.05f, 0.05f, tint, 0.9f);
                    }
                if (wide < 6f) return;
                foreach (var side in new[] { 1.25f, wide - 1.25f })
                    for (var s = 0.6f; s < run - 0.8f; s += 1.1f) if (H(852, (int)(s * 10), (int)side) > 0.25f) Lay("painted", s + 0.4f, side, 0.8f, 0.09f, 0.062f, C(0xb8962e), 1f);
            }

            private void Decks()
            {
                if (!_over.Any(o => o)) return;
                var foot = _l.Offshore ? -12f : BedAt - 0.2f;
                var hull = _l.Under == "hull"; var legs = _l.Under == "legs";
                var timber = C(0x8a7a68); var plate = C(0x7a6a5c);
                foreach (var kind in new[] { "wood", "grate", "metal", "built" })
                    foreach (var r in Rects(k => _over[k] && (_built[k] ? "built" : _floor[k] is "wood" or "grate" ? _floor[k] : "metal") == kind))
                    {
                        var a = Area(r);
                        float w = a.X1 - a.X0, d = a.Z1 - a.Z0, cx = (a.X0 + a.X1) / 2, cz = (a.Z0 + a.Z1) / 2;
                        var wood = kind == "wood" || (kind == "built" && !legs && !hull);
                        var slab = Box(wood ? "planks" : legs || hull ? "metal" : "rust", cx, -0.11f, cz, w, 0.26f, d, wood ? White : plate, 0.8f);
                        slab.Bottom = true;
                        // the bearers under it, across its short way
                        var alongX = w >= d;
                        for (var s = 1f; s < (alongX ? w : d); s += 4f)
                            Box(wood ? "planks" : "metal", alongX ? a.X0 + s : cx, -0.36f, alongX ? cz : a.Z0 + s, alongX ? 0.22f : w - 0.2f, 0.26f, alongX ? d - 0.2f : 0.22f, wood ? White : plate, 1f);
                        if (kind == "metal" && Math.Min(w, d) >= 3.5f) Plates(a, alongX, plate);
                    }
                // what carries it: piles in pairs under its edges, a hull's side, or a rig's legs
                foreach (var (alongZ, line, a0, a1, facing) in Edges(k => _over[k], (i, j) => In(i, j) && _water[j * _n + i] > 0))
                {
                    if (hull)
                    {
                        // plates down to the bed, a rubbing strake along them
                        float mid = (a0 + a1) / 2, len = a1 - a0;
                        if (alongZ) { Box("rust", line - facing * 0.06f, (foot + 0.02f) / 2, mid, 0.12f, 0.02f - foot, len, White, 1f); Box("metal", line + facing * 0.05f, -0.2f, mid, 0.16f, 0.2f, len, plate, 0.8f); }
                        else { Box("rust", mid, (foot + 0.02f) / 2, line - facing * 0.06f, len, 0.02f - foot, 0.12f, White, 1f); Box("metal", mid, -0.2f, line + facing * 0.05f, len, 0.2f, 0.16f, plate, 0.8f); }
                        continue;
                    }
                    var step = legs ? 8f : 4f;
                    var count = Math.Max(1, (int)Math.Round((a1 - a0) / step));
                    for (var q = 0; q <= count; q++)
                    {
                        var at = a0 + (a1 - a0) * q / count;
                        at = Math.Clamp(at, a0 + 0.25f, a1 - 0.25f);
                        var inset = line - facing * (legs ? 0.9f : 0.22f);
                        float x = alongZ ? inset : at, z = alongZ ? at : inset;
                        if (legs) { Post("metal", x, foot, z, 0.9f, -0.2f - foot, C(0xa8542c), 10, 1f); continue; }
                        // every third pile stands on as a mooring post; the rest stop under the boards
                        var up = q % 3 == 1 && H(311, (int)(x * 4), (int)(z * 4)) < 0.7f;
                        Post("planks", x, foot, z, 0.26f, (up ? 0.85f : -0.05f) - foot, White, 7, 1f);
                    }
                    if (legs)
                        for (var q = 0; q < count; q++)
                        {
                            // the bracing between two legs, over the swell
                            float s0 = a0 + (a1 - a0) * q / count, s1 = a0 + (a1 - a0) * (q + 1) / count, inset = line - facing * 0.9f;
                            foreach (var (y0, y1) in new[] { (-7f, -0.8f), (-0.8f, -7f) })
                                if (alongZ) Bar("metal", inset, y0, s0, inset, y1, s1, 0.28f, C(0x8a4a2a), 1f);
                                else Bar("metal", s0, y0, inset, s1, y1, inset, 0.28f, C(0x8a4a2a), 1f);
                        }
                }
                // a kerb beam along the open edges, low enough to step over
                foreach (var (alongZ, line, a0, a1, facing) in Edges(k => _over[k] && !_built[k], (i, j) => In(i, j) && _water[j * _n + i] == 2))
                {
                    float mid = (a0 + a1) / 2, len = a1 - a0, at = line - facing * 0.1f;
                    if (alongZ) Box(legs || hull ? "metal" : "planks", at, 0.11f, mid, 0.16f, 0.18f, len, legs || hull ? C(0xc8a030) : White, 0.8f);
                    else Box(legs || hull ? "metal" : "planks", mid, 0.11f, at, len, 0.18f, 0.16f, legs || hull ? C(0xc8a030) : White, 0.8f);
                }
            }

            // --- rock --------------------------------------------------------------------------------------------------------

            /// <summary>Rock as cliffs (<see cref="Cliffs"/>).
            /// Under the ground (a level cut in rock) it stops at the cutaway's height, flat: the rock goes on over it, unseen.</summary>
            private void Rocks()
            {
                if (!_rock.Any(r => r)) return;
                for (var q = 0; q < _p.Masses.Count; q++) if (_p.Masses[q].Kind == "rock") _r.Masses.Add(q);
                if (Below)
                {
                    foreach (var r in Rects(k => _rock[k]))
                    {
                        var a = Area(r);
                        Box("rock", (a.X0 + a.X1) / 2, 0.55f, (a.Z0 + a.Z1) / 2, a.X1 - a.X0, 1.3f, a.Z1 - a.Z0, C(0x8a8580), 0.8f);
                    }
                    return;
                }
                _r.Fields.Add(Cliffs(_p, _rock, _seed, _l.Rock, _l.RockRise));
            }

            // --- the railway -------------------------------------------------------------------------------------------------

            /// <summary>The track: bands of grating one or two tiles wide and six long, east–west first, then north–south; carried on
            /// through a road that crosses them.</summary>
            private void Tracks()
            {
                var used = new bool[_n * _m];
                bool Rail(int i, int j) => In(i, j) && _map.Layout[j].Length > i && _map.Legend.TryGetValue(_map.Layout[j][i].ToString(), out var d) && d.Wall == null && d.Floor == "grate";
                foreach (var alongX in new[] { true, false })
                {
                    int lines = alongX ? _m : _n, along = alongX ? _n : _m;
                    bool On(int l, int a) => alongX ? Rail(a, l) && !used[l * _n + a] : Rail(l, a) && !used[a * _n + l];
                    for (var l = 0; l < lines; l++)
                        for (var a = 0; a < along; a++)
                        {
                            if (!On(l, a)) continue;
                            var e = a; while (On(l, e + 1 < along ? e + 1 : a - 1) && e + 1 < along) e++;
                            if (e - a + 1 < 6 && !(alongX ? false : e - a + 1 >= 4)) { a = e; continue; }
                            // a run lying across a longer band the other way belongs to it
                            if (alongX && Enumerable.Range(a, e - a + 1).All(q => Rail(q, l - 1) && Rail(q, l - 2) && Rail(q, l + 1))) { a = e; continue; }
                            var wide = l + 1 < lines && Enumerable.Range(a, e - a + 1).All(q => On(l + 1, q)) ? 2 : 1;
                            // over a crossing road: on to the next run of the same line
                            var end = e;
                            while (true)
                            {
                                var g = end + 1; while (g < along && g - end <= 6 && !On(l, g)) g++;
                                if (g >= along || !On(l, g) || g - end > 6 || Enumerable.Range(end + 1, g - end - 1).Any(q => { var k = alongX ? l * _n + q : q * _n + l; return _rock[k] || (_built[k] && _p.RoomAt[k] < 0 && !Doorway(k)); })) break;
                                end = g; while (end + 1 < along && On(l, end + 1)) end++;
                            }
                            for (var q = a; q <= end; q++) for (var w = 0; w < wide; w++) used[alongX ? (l + w) * _n + q : q * _n + l + w] = true;
                            var c = l + (wide - 1) / 2.0;
                            var (ax, az) = alongX ? _p.Centre(a - 0.5, c) : _p.Centre(c, end + 0.5);
                            var (bx, bz) = alongX ? _p.Centre(end + 0.5, c) : _p.Centre(c, a - 0.5);
                            _r.Tracks.Add(new Track { Ax = ax, Az = az, Bx = bx, Bz = bz });
                            a = end;
                        }
                }
                foreach (var t in _r.Tracks) Lay(t);
            }

            private bool Doorway(int k) => _floor[k] != null && _map.Layout[k / _n].Length > k % _n && _map.Legend[_map.Layout[k / _n][k % _n].ToString()].Wall == null;

            /// <summary>Half the way between the rails; the top of a rail over the ground.</summary>
            public const float Gauge = 0.72f, RailTop = 0.24f;

            /// <summary>The top of the stones between the sleepers (3 cm under the sleepers' own tops, as a bed is packed and as far as two floors must be apart not to flicker, NoFloorLiesInAnother:
            /// until 2026-12-27 they lay 12 cm under, and a foot between two sleepers sank that far, V93), half the way across them, and how far out their shoulder runs.</summary>
            public const float BedTop = 0.13f, BedHalf = 1.42f, BedShoulder = 0.3f;

            private void Lay(Track t)
            {
                var len = t.Length; var ax = t.AlongX;
                float dx = ax ? 1 : 0, dz = ax ? 0 : 1;
                float x0 = Math.Min(t.Ax, t.Bx), z0 = Math.Min(t.Az, t.Bz);
                // in lengths: a rail joint every 12 m, a sleeper every 0.7 (none on a road or under a floor)
                for (var s = 0f; s < len - 0.1f; s += 12f)
                {
                    var e = Math.Min(len, s + 12f); var mid = (s + e) / 2;
                    foreach (var side in new[] { -Gauge, Gauge })
                        Box("rust", x0 + dx * mid + dz * side, RailTop - 0.07f, z0 + dz * mid + dx * side, ax ? e - s - 0.02f : 0.08f, 0.14f, ax ? 0.08f : e - s - 0.02f, White, 0.4f);
                }
                float bedFrom = -1f, bedTo = 0f;
                void Bed()
                {
                    if (bedFrom < 0f) return;
                    // (in lengths of 12 m, as the rails: a piece belongs to the cell its middle lies in)
                    for (var s = bedFrom; s < bedTo - 0.05f; s += 12f)
                    {
                        float l = Math.Min(12f, bedTo - s), at = s + l / 2; const float thick = 0.1f;
                        Box("gravel", x0 + dx * at, BedTop - 0.1f, z0 + dz * at, ax ? l : BedHalf * 2f, 0.2f, ax ? BedHalf * 2f : l, White, 0.5f);
                        // its shoulders, down into the ground
                        var fall = BedTop + 0.02f; var steep = (float)Math.Atan2(fall, BedShoulder); var wide = (float)Math.Sqrt(fall * fall + BedShoulder * BedShoulder);
                        foreach (var side in new[] { -1f, 1f })
                        {
                            var off = side * (BedHalf + BedShoulder / 2 - (float)Math.Sin(steep) * thick / 2);
                            Box("gravel", x0 + dx * at + dz * off, BedTop - fall / 2 - (float)Math.Cos(steep) * thick / 2, z0 + dz * at + dx * off, l, thick, wide, White, 0.5f, ax ? 0f : 90f, side * steep * 180f / (float)Math.PI);
                        }
                    }
                    bedFrom = -1f;
                }
                for (var s = 0.35f; s < len; s += 0.7f)
                {
                    float x = x0 + dx * s, z = z0 + dz * s;
                    var (i, j) = TileAt(x, z);
                    var k = In(i, j) ? j * _n + i : -1;
                    if (k < 0 || _built[k] || _floor[k] is "asphalt" or "concrete" or "wood") { Bed(); continue; }
                    if (bedFrom < 0f) bedFrom = s - 0.35f;
                    bedTo = Math.Min(len, s + 0.35f);
                    var skew = (H(331, (int)(x * 7), (int)(z * 7)) - 0.5f) * 5f;
                    Box("planks", x, 0.085f, z, ax ? 0.24f : 2.5f, 0.15f, ax ? 2.5f : 0.24f, White * (0.8f + 0.3f * H(332, (int)(x * 7), (int)(z * 7))), 0.8f, skew);
                }
                Bed();
            }

            private Track On(float x, float z, float within)
            {
                Track best = null; var d = within;
                foreach (var t in _r.Tracks)
                {
                    var q = CityKit.SegDist(x, z, t.Ax, t.Az, t.Bx, t.Bz);
                    if (q < d) { d = q; best = t; }
                }
                return best;
            }

            /// <summary>Telegraph poles along the longest track, 24 m apart, off the walk; a wire's insulators on their arms.</summary>
            private void Poles()
            {
                var main = _r.Tracks.Where(t => t.AlongX).OrderByDescending(t => t.Length).FirstOrDefault();
                if (main == null) return;
                var last = (X: float.NaN, Z: 0f);
                foreach (var side in new[] { -1f, 1f })
                {
                    var set = new List<(float X, float Z)>();
                    for (var x = main.Ax + 6f; x < main.Bx - 2f; x += 24f)
                        for (var off = 2.6f; off <= 5f; off += 0.8f)
                        {
                            var z = main.Az + side * off;
                            if (!Free(x, z, 1.3f)) continue;
                            set.Add((x, z)); break;
                        }
                    if (set.Count < 2) continue;
                    foreach (var (x, z) in set)
                    {
                        Post("planks", x, 0f, z, 0.24f, 7.2f, White, 7, 0.8f);
                        Box("planks", x, 6.7f, z, 0.12f, 0.12f, 1.9f, White, 0.6f).Bottom = true;
                        foreach (var a in new[] { -0.8f, -0.4f, 0.4f, 0.8f }) Post("painted", x, 6.76f, z + a, 0.1f, 0.16f, C(0x9fc4b4), 6, 0.2f);
                        if (!float.IsNaN(last.X)) foreach (var a in new[] { -0.8f, 0.8f }) Wire(last.X, 6.85f, last.Z + a, x, 6.85f, z + a);
                        last = (x, z);
                    }
                    return;
                }
            }

            private void Wire(float ax, float ay, float az, float bx, float by, float bz)
            {
                const int parts = 4;
                for (var q = 0; q < parts; q++)
                {
                    float u = q / (float)parts, v = (q + 1) / (float)parts;
                    float Y(float t) => ay + (by - ay) * t - 0.9f * 4f * t * (1 - t);
                    Bar("metal", ax + (bx - ax) * u, Y(u), az + (bz - az) * u, ax + (bx - ax) * v, Y(v), az + (bz - az) * v, 0.03f, C(0x2a2a28), 0.2f);
                }
            }

            // --- low walls, fences -----------------------------------------------------------------------------------------

            private void Fences()
            {
                for (var q = 0; q < _p.Fences.Count; q++)
                {
                    var f = _p.Fences[q];
                    if (f.Room >= 0) continue;
                    float dx = f.Bx - f.Ax, dz = f.Bz - f.Az, len = (float)Math.Sqrt(dx * dx + dz * dz);
                    var solid = f.Kind is "concrete" or "brick" or "metal";
                    var mesh = f.Kind == "fence" && f.Height > 1.6f;
                    if (!solid && !mesh) continue;
                    _r.Fences.Add(q);
                    if (len > 1e-3f) { dx /= len; dz /= len; } else { dx = 1; dz = 0; }
                    var ax = Math.Abs(dx) > 0.5f;
                    void Run(float s0, float s1, float y0, float y1, float thick, string key, Rgb tint, float a = 0.7f)
                    {
                        if (s1 - s0 < 0.02f) return;
                        var m = (s0 + s1) / 2;
                        Box(key, f.Ax + dx * m, (y0 + y1) / 2, f.Az + dz * m, ax ? s1 - s0 : thick, y1 - y0, ax ? thick : s1 - s0, tint, a);
                    }
                    var parts = new List<(float A, float B)>(); var from = -0.15f;
                    foreach (var g in f.Gates.OrderBy(g => g.At)) { parts.Add((from, g.At - g.Width / 2)); from = g.At + g.Width / 2; }
                    parts.Add((from, len + 0.15f));
                    foreach (var (a, b) in parts)
                    {
                        if (b - a < 0.05f) continue;
                        if (solid)
                        {
                            var steel = f.Kind == "metal";
                            Run(a, b, 0, f.Height, steel ? 0.12f : 0.3f, steel ? "rust" : f.Kind, f.Kind == "concrete" ? C(0xb2ada2) : White);
                            Run(a, b, f.Height, f.Height + (steel ? 0.06f : 0.1f), steel ? 0.24f : 0.38f, steel ? "metal" : "concrete", steel ? C(0x6a5a4c) : C(0xc4bfb4));
                            if (steel) for (var s = a + 1f; s < b; s += 2f) Run(s - 0.05f, s + 0.05f, 0, f.Height, 0.3f, "metal", C(0x6a5a4c));
                            continue;
                        }
                        // tall mesh on posts, a strand along its top
                        Run(a, b, 0.05f, f.Height, 0.03f, "grate", C(0x9a9a94), 0.4f);
                        for (var s = a; s <= b + 0.01f; s += 2f) Run(Math.Min(s, b) - 0.04f, Math.Min(s, b) + 0.04f, 0, f.Height + 0.25f, 0.08f, "metal", C(0x55524c));
                        Run(a, b, f.Height + 0.14f, f.Height + 0.17f, 0.03f, "rust", White);
                    }
                }
            }

            // --- what a map marks as a solid block ---------------------------------------------------------------------------

            private void Masses()
            {
                for (var q = 0; q < _p.Masses.Count; q++)
                {
                    var m = _p.Masses[q];
                    if (m.Kind == "rock") continue;
                    _r.Masses.Add(q);
                    float w = m.X1 - m.X0, d = m.Z1 - m.Z0, cx = (m.X0 + m.X1) / 2, cz = (m.Z0 + m.Z1) / 2;
                    if (Below)
                    {
                        // under the ground a thick wall is always seen cut: a low block with its cap
                        Box(Body(m.Kind), cx, 0.6f, cz, w, 1.2f, d, Tint(m.Kind), 0.7f);
                        Box("concrete", cx, 1.217f, cz, w, 0.034f, d, C(0x18181a), 0f);   // (the cut itself: all but black, or half the picture was a bare slab)
                        continue;
                    }
                    if (m.Height >= 10f && m.Kind == "metal") { Lattice(m, _l.Climate == "teeth"); continue; }
                    if (m.Height >= 10f) { Clock(m); continue; }
                    Box(Body(m.Kind), cx, m.Height / 2, cz, w, m.Height, d, Tint(m.Kind), 0.8f);
                    Box("concrete", cx, m.Height + 0.06f, cz, w + 0.2f, 0.12f, d + 0.2f, C(0xb8b3a8), 0.6f);
                    if (w >= 3.5f && d >= 3.5f && m.Height < 10f) Top(m, q);
                    if (m.Height < 6f || Math.Max(w, d) < 8f) continue;
                    // a great wall: buttresses up its long faces, the lift joints between its pours, damp down it
                    var alongX = w >= d;
                    for (var s = 1.5f; s < (alongX ? w : d) - 1f; s += 5f)
                        foreach (var side in new[] { -1f, 1f })
                            Box("concrete", alongX ? m.X0 + s : cx + side * (w / 2 + 0.25f), m.Height * 0.46f, alongX ? cz + side * (d / 2 + 0.25f) : m.Z0 + s, alongX ? 0.9f : 0.5f, m.Height * 0.92f, alongX ? 0.5f : 0.9f, C(0xa8a398), 1f);
                    for (var y = 2.4f; y < m.Height - 1f; y += 2.4f) Box("concrete", cx, y, cz, w + 0.06f, 0.07f, d + 0.06f, C(0x7c776e), 1f);
                }
            }

            /// <summary>The top of a block as wide as a house is a roof: felt within a kerb, its seams tarred, and on it what a roof carries. (In the
            /// ridge's tower it was half the picture, one white slab.)</summary>
            private void Top(PlacePlan.Mass m, int q)
            {
                float x0 = m.X0 + 0.35f, x1 = m.X1 - 0.35f, z0 = m.Z0 + 0.35f, z1 = m.Z1 - 0.35f, y = m.Height + 0.12f, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
                var felt = _l.Climate == "clean" ? C(0x6c7072) : C(0x5c5a56);
                Box("concrete", cx, y + 0.01f, cz, x1 - x0, 0.03f, z1 - z0, felt, 0.6f);
                for (var s = 1.6f + H(840, q); s < x1 - x0 - 0.5f; s += 2.2f) Box("concrete", x0 + s, y + 0.03f, cz, 0.1f, 0.02f, z1 - z0, C(0x3c3b39), 0.3f);
                var things = Math.Min(12, 1 + (int)((x1 - x0) * (z1 - z0) / 11f)); var taken = new List<(float X, float Z)>();
                for (var n = 0; n < things; n++)
                {
                    float x = x0 + 0.9f + H(841, q, n) * Math.Max(0f, x1 - x0 - 1.8f), z = z0 + 0.9f + H(842, q, n) * Math.Max(0f, z1 - z0 - 1.8f), u = H(843, q, n);
                    if (taken.Any(t => Math.Abs(t.X - x) < 2f && Math.Abs(t.Z - z) < 2f)) continue; taken.Add((x, z));
                    if (u < 0.45f)
                    {
                        // a cooler on its feet, its fan
                        Box("metal", x, y + 0.5f, z, 1.2f, 0.8f, 0.9f, C(0xb4b8b4), 0.9f); Post("steel", x, y + 0.9f, z, 0.7f, 0.05f, C(0x26282a), 10, 0.3f);
                        Box("steel", x, y + 0.06f, z, 1.3f, 0.12f, 0.14f, C(0x4a4c4e));
                    }
                    else if (u < 0.65f) { Post("tin", x, y, z, 0.5f, 0.7f, White, 8); Post("tin", x, y + 0.7f, z, 0.8f, 0.08f, White, 8); }
                    else if (u < 0.82f) Box("metal", x, y + 0.2f, z, 1.5f, 0.4f, 1.1f, C(0x7c8a90), 0.7f);
                    else Box("tin", x, y + 0.04f, z, 1.7f, 0.03f, 1.1f, White, 0.8f, H(844, q, n) * 14f - 7f);
                    // a run of pipe to the edge
                    if (n % 3 == 0) Box("steel", (x + x1) / 2, y + 0.16f, z + 0.3f, x1 - x, 0.1f, 0.1f, C(0x6a6c6a));
                }
            }

            private string Body(string kind) => kind switch { "brick" => "brick", "metal" => "metal", "wood" => "planks", "scrap" => "scrap", _ => _l.Climate == "clean" ? "painted" : "concrete" };
            private Rgb Tint(string kind) => kind switch { "metal" => C(0x8a857c), "concrete" => _l.Climate == "clean" ? C(0xf0eee8) : C(0xb0aba0), _ => White };

            /// <summary>A steel tower on four legs: a mast with its stays' rings and red lamps, or a pit's headframe with its wheels.</summary>
            private void Lattice(PlacePlan.Mass m, bool pit)
            {
                float cx = (m.X0 + m.X1) / 2, cz = (m.Z0 + m.Z1) / 2, half = Math.Min(m.X1 - m.X0, m.Z1 - m.Z0) / 2 - 0.4f;
                var steel = C(pit ? 0x7a5a44 : 0x8a4a3a);
                // its footing: a plinth nobody walks through
                Box("concrete", cx, 0.45f, cz, m.X1 - m.X0, 0.9f, m.Z1 - m.Z0, C(0xa8a398), 0.9f);
                var top = m.Height; var neck = pit ? 0.75f : 0.22f; const int bays = 5;
                (float X, float Z) Leg(int c, float y) { var h = half * (1 - (1 - neck) * y / top); return (cx + (c is 0 or 3 ? -h : h), cz + (c < 2 ? -h : h)); }
                for (var b = 0; b < bays; b++)
                {
                    float y0 = 0.9f + (top - 0.9f) * b / bays, y1 = 0.9f + (top - 0.9f) * (b + 1) / bays;
                    for (var c = 0; c < 4; c++)
                    {
                        var (ax, az) = Leg(c, y0); var (bx, bz) = Leg(c, y1); var n = (c + 1) % 4;
                        var (nx, nz) = Leg(n, y0); var (ux, uz) = Leg(n, y1);
                        Bar("metal", ax, y0, az, bx, y1, bz, 0.26f, steel, 0.9f);
                        Bar("metal", ax, y0, az, ux, y1, uz, 0.12f, steel, 0.9f);
                        Bar("metal", nx, y0, nz, bx, y1, bz, 0.12f, steel, 0.9f);
                        Bar("metal", bx, y1, bz, ux, y1, uz, 0.14f, steel, 0.9f);
                    }
                }
                if (pit)
                {
                    // the sheave deck and its two wheels, the winding house's side of it a raking strut
                    Box("planks", cx, top + 0.08f, cz, half * 2f, 0.16f, half * 2f, White, 0.8f).Bottom = true;
                    foreach (var s in new[] { -0.7f, 0.7f })
                    {
                        const int spokes = 10; const float r = 1.5f; var y = top + 1.7f;
                        for (var k = 0; k < spokes; k++)
                        {
                            double a = k * Math.PI * 2 / spokes, b = (k + 1) * Math.PI * 2 / spokes;
                            float ay = y + (float)Math.Sin(a) * r, az = cz + (float)Math.Cos(a) * r, by = y + (float)Math.Sin(b) * r, bz = cz + (float)Math.Cos(b) * r;
                            Bar("rust", cx + s, ay, az, cx + s, by, bz, 0.16f, White);
                            if (k % 2 == 0) Bar("rust", cx + s, y, cz, cx + s, ay, az, 0.07f, White);
                        }
                        Bar("metal", cx + s, top + 0.1f, cz - 0.9f, cx + s, y, cz, 0.16f, steel); Bar("metal", cx + s, top + 0.1f, cz + 0.9f, cx + s, y, cz, 0.16f, steel);
                    }
                }
                else
                {
                    Post("metal", cx, top, cz, 0.18f, 5f, steel, 6);
                    foreach (var y in new[] { top * 0.55f, top, top + 5f })
                    {
                        var lamp = Post("light", cx, y, cz, 0.36f, 0.36f, C(0xff2a18), 6, 1f);
                        lamp.Pattern = CityKit.Pattern.Tube;
                    }
                    // dishes on its ring, turned out
                    foreach (var (yaw, y) in new[] { (30f, top * 0.7f), (150f, top * 0.8f), (270f, top * 0.62f) })
                    {
                        var a = yaw * Math.PI / 180;
                        var dish = Box("painted", cx + (float)Math.Sin(a) * 1.4f, y, cz + (float)Math.Cos(a) * 1.4f, 1.7f, 0.25f, 1.7f, C(0xd8d5cc), 0.9f, yaw, 78f);
                        dish.Shape = CityKit.Shape.Prism; dish.Sides = 12;
                    }
                }
            }

            /// <summary>A clock tower: a brick shaft in stages, a lit face on each side, a roof to a point.</summary>
            private void Clock(PlacePlan.Mass m)
            {
                float w = m.X1 - m.X0, d = m.Z1 - m.Z0, cx = (m.X0 + m.X1) / 2, cz = (m.Z0 + m.Z1) / 2, h = m.Height;
                var body = Body(m.Kind); var stone = C(0xb8b0a0);
                Box(body, cx, 1.0f, cz, w, 2.0f, d, Tint(m.Kind), 1f); Box("concrete", cx, 2.06f, cz, w + 0.25f, 0.16f, d + 0.25f, stone);
                float sw = w * 0.72f, sd = d * 0.72f;
                Box(body, cx, (2.1f + h) / 2, cz, sw, h - 2.1f, sd, Tint(m.Kind), 0.8f);
                foreach (var c in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                    Box(body, cx + c.Item1 * sw / 2, (2.1f + h) / 2, cz + c.Item2 * sd / 2, 0.7f, h - 2.1f, 0.7f, Tint(m.Kind) * 0.9f, 0.8f);
                Box("concrete", cx, h * 0.55f, cz, sw + 0.4f, 0.22f, sd + 0.4f, stone); Box("concrete", cx, h + 0.15f, cz, sw + 0.9f, 0.3f, sd + 0.9f, stone);
                foreach (var (nx, nz) in new[] { (0f, 1f), (0f, -1f), (1f, 0f), (-1f, 0f) })
                {
                    var yaw = (float)(Math.Atan2(nx, nz) * 180 / Math.PI);
                    var off = (Math.Abs(nx) > 0 ? sw : sd) / 2;
                    float x = cx + nx * (off + 0.08f), z = cz + nz * (off + 0.08f), y = h * 0.8f, r = Math.Min(sw, sd) * 0.27f;
                    var face = Box("light", x, y, z, r * 2, 0.16f, r * 2, C(0xfff0c8), 1f, yaw, 90f);
                    face.Shape = CityKit.Shape.Prism; face.Sides = 16; face.Pattern = CityKit.Pattern.Tube;
                    // the hands: stopped at the same hour on every side
                    float tx = nz, tz = -nx;
                    Bar("metal", x + nx * 0.1f, y, z + nz * 0.1f, x + nx * 0.1f + tx * r * 0.45f, y + r * 0.35f, z + nz * 0.1f + tz * r * 0.45f, 0.1f, C(0x201c18));
                    Bar("metal", x + nx * 0.1f, y, z + nz * 0.1f, x + nx * 0.1f - tx * r * 0.2f, y - r * 0.75f, z + nz * 0.1f - tz * r * 0.2f, 0.08f, C(0x201c18));
                }
                // the roof in shrinking steps of tin
                for (var q = 0; q < 5; q++) { var s = 1f - q * 0.19f; Box("tin", cx, h + 0.3f + q * 0.7f + 0.35f, cz, (sw + 0.7f) * s, 0.7f, (sd + 0.7f) * s, White, 0.6f); }
            }

            // --- light behind the windows -----------------------------------------------------------------------------------

            private void Panes()
            {
                if (Below || _l.Lit <= 0f) return;
                for (var q = 0; q < _p.Walls.Count; q++)
                {
                    var w = _p.Walls[q];
                    if (!w.Exterior || w.Room < 0 || w.Kind == "scrap") continue;
                    var len = w.Length; if (len < 0.1f) continue;
                    float dx = (w.Bx - w.Ax) / len, dz = (w.Bz - w.Az) / len;
                    var lift = CityKit.FloorTop(_p.Rooms[w.Room]);
                    var warm = H(341, w.Room) < _l.Lit;
                    foreach (var o in w.Openings.Where(o => o.Kind == PlacePlan.OpeningKind.Window))
                    {
                        var lit = warm && H(342, q, (int)(o.At * 10)) < 0.75f;
                        var p = Box("light", w.Ax + dx * o.At, lift + (o.Sill + o.Top) / 2, w.Az + dz * o.At, o.Width, o.Top - o.Sill, 0f, _l.Lamp, lit ? 1f : 0f, (float)(Math.Atan2(w.OutX, w.OutZ) * 180 / Math.PI));
                        p.Shape = CityKit.Shape.Quad; p.Pattern = CityKit.Pattern.Pane; p.Building = w.Room;
                    }
                }
            }

            // --- the map's things on the track and the water -----------------------------------------------------------------

            private void Items()
            {
                var ends = new List<(float X, float Z)>();
                for (var q = 0; q < _p.Items.Count; q++)
                {
                    var it = _p.Items[q];
                    var model = PlaceKinds.For(_p.Id, it.Kind, it.Id);
                    if (model == null) continue;
                    var (i, j) = TileAt(it.X, it.Z);
                    var k = In(i, j) ? j * _n + i : -1;
                    if (model.Rail)
                    {
                        var t = On(it.X, it.Z, 3.2f);
                        if (t == null) continue;
                        var yaw = t.AlongX ? it.Id != null && H(351, q) < 0.5f ? 180f : 0f : 90f;
                        // not through the track's end
                        var reach = (model.X1 - model.X0) / 2 * model.Scale + 0.3f;
                        float At(float v, float a, float b) => b - a < 2 * reach ? (a + b) / 2 : Math.Clamp(v, a + reach, b - reach);
                        _r.Items[q] = (t.AlongX ? At(it.X, Math.Min(t.Ax, t.Bx), Math.Max(t.Ax, t.Bx)) : t.Ax, RailTop, t.AlongX ? t.Az : At(it.Z, Math.Min(t.Az, t.Bz), Math.Max(t.Az, t.Bz)), yaw);
                        continue;
                    }
                    if (k >= 0 && model.Afloat) { _r.Items[q] = (it.X, _water[k] > 0 ? _l.Offshore ? -1f : _l.Level : 0.35f, it.Z, it.Yaw); continue; }
                    if (k >= 0 && _water[k] > 0 && !_l.Offshore) _r.Items[q] = (it.X, _water[k] == 1 ? _l.Level - _l.Wade : _l.Level - 0.45f, it.Z, it.Yaw);
                }
            }

            // --- a cell on a tower's top ---------------------------------------------------------------------------------------

            /// <summary>The tower under a roof or a top floor: its faces down past the ground, their windows lit, a kerb along
            /// every open edge.</summary>
            private void Tower()
            {
                var foot = -_cell.Y - PlaceCells.TowerFoot;
                foreach (var r in Rects(k => !_void[k]))
                {
                    var a = Area(r);
                    float w = a.X1 - a.X0, d = a.Z1 - a.Z0, cx = (a.X0 + a.X1) / 2, cz = (a.Z0 + a.Z1) / 2;
                    Box(_l.TowerBody, cx, -0.62f, cz, w, 1.2f, d, _l.Tower, 0.5f).Bottom = true;
                    var body = Box("light", cx, (foot - 1.2f) / 2, cz, w - 0.6f, -1.2f - foot, d - 0.6f, _l.Tower, _l.Lit);
                    body.Pattern = CityKit.Pattern.Grid; body.P = _l.Climate == "clean" ? 0.85f : 0.55f;
                }
                foreach (var (alongZ, line, a0, a1, facing) in Edges(k => !_void[k], (i, j) => !In(i, j) || _void[j * _n + i]))
                {
                    float mid = (a0 + a1) / 2, len = a1 - a0, at = line - facing * 0.15f;
                    foreach (var (y, h, t, key) in new[] { (0.25f, 0.5f, 0.3f, _l.TowerBody), (0.95f, 0.06f, 0.06f, "metal") })
                        if (alongZ) Box(key, at, y, mid, t, h, len, key == "metal" ? C(0x55524c) : _l.Tower, 0.5f); else Box(key, mid, y, at, len, h, t, key == "metal" ? C(0x55524c) : _l.Tower, 0.5f);
                    for (var s = a0 + 1f; s < a1; s += 2f)
                        if (alongZ) Box("metal", at, 0.72f, s, 0.06f, 0.46f, 0.06f, C(0x55524c)); else Box("metal", s, 0.72f, at, 0.06f, 0.46f, 0.06f, C(0x55524c));
                }
            }

            // --- what stands about -------------------------------------------------------------------------------------------

            private List<(float X, float Z)> _keep;

            /// <summary>Open walkable ground (or deck) with nothing of the map's within a reach.</summary>
            private bool Free(float x, float z, float within, bool water = false)
            {
                _keep ??= _p.Items.Select(i => (i.X, i.Z)).Concat(_p.Markers.Where(m => m.W == 0).Select(m => (m.X, m.Z))).ToList();
                for (var a = 0; a < 9; a++)
                {
                    var t = a * Math.PI / 4;
                    var (i, j) = a == 8 ? TileAt(x, z) : TileAt(x + (float)Math.Cos(t) * within, z + (float)Math.Sin(t) * within);
                    if (!In(i, j)) return false;
                    var k = j * _n + i;
                    if (_built[k] || _rock[k] || _void[k] || (_water[k] == 2) != water || (!water && _water[k] > 0)) return false;
                }
                foreach (var (kx, kz) in _keep) if ((kx - x) * (kx - x) + (kz - z) * (kz - z) < (within + 1.4f) * (within + 1.4f)) return false;
                foreach (var m in _p.Markers) if (m.W > 0 && Math.Abs(m.X - x) < m.W / 2 + within && Math.Abs(m.Z - z) < m.D / 2 + within) return false;
                foreach (var w in _p.Walls)
                {
                    if (CityKit.SegDist(x, z, w.Ax, w.Az, w.Bx, w.Bz) < within + 0.25f) return false;
                    var len = w.Length; if (len < 0.1f) continue;
                    foreach (var o in w.Openings)
                    {
                        if (o.Kind == PlacePlan.OpeningKind.Window) continue;
                        float ox = w.Ax + (w.Bx - w.Ax) / len * o.At, oz = w.Az + (w.Bz - w.Az) / len * o.At;
                        if ((ox - x) * (ox - x) + (oz - z) * (oz - z) < (within + 2.2f) * (within + 2.2f)) return false;
                    }
                }
                foreach (var f in _p.Fences)
                {
                    if (CityKit.SegDist(x, z, f.Ax, f.Az, f.Bx, f.Bz) < within + 0.25f) return false;
                    var len = (float)Math.Sqrt((f.Bx - f.Ax) * (f.Bx - f.Ax) + (f.Bz - f.Az) * (f.Bz - f.Az)); if (len < 0.1f) continue;
                    foreach (var g in f.Gates)
                    {
                        float ox = f.Ax + (f.Bx - f.Ax) / len * g.At, oz = f.Az + (f.Bz - f.Az) / len * g.At;
                        if ((ox - x) * (ox - x) + (oz - z) * (oz - z) < (within + 2.2f) * (within + 2.2f)) return false;
                    }
                }
                foreach (var t in _r.Tracks) if (CityKit.SegDist(x, z, t.Ax, t.Az, t.Bx, t.Bz) < within + 1.4f) return false;
                return true;
            }

            /// <summary>The look's own things: boats moored off a deck's edge, the rest on open ground beside where people work.</summary>
            private void About()
            {
                foreach (var (own, count) in _l.About)
                {
                    var model = PlaceKinds.Own[own];
                    var half = Math.Max(model.X1 - model.X0, model.Z1 - model.Z0) / 2 * 0.95f;
                    var got = 0;
                    if (model.Afloat)
                    {
                        // alongside a deck, a boat's half beam and a hand's breadth off it
                        foreach (var (alongZ, line, a0, a1, facing) in Edges(k => _over[k] && !_built[k], (i, j) => In(i, j) && _water[j * _n + i] == 2).OrderBy(e => H(361, (int)(e.Line * 2), (int)(e.A0 * 2))))
                        {
                            if (got >= count) break;
                            if (a1 - a0 < 2 * half + 1f) continue;
                            var at = a0 + half + 0.5f + H(362, (int)(line * 2), (int)(a0 * 2)) * (a1 - a0 - 2 * half - 1f);
                            var off = line + facing * (Math.Max(-model.Z0, model.Z1) + 0.25f);
                            float x = alongZ ? off : at, z = alongZ ? at : off;
                            if (!Free(x, z, 0.8f, true) || !Clear(x, z, half * 2)) continue;
                            _r.Extras.Add(new Extra { Own = own, X = x, Y = _l.Offshore ? -1f : _l.Level, Z = z, Yaw = (alongZ ? 90f : 0f) + (H(363, got) < 0.5f ? 180f : 0f) + (H(364, got) - 0.5f) * 8f });
                            _keep.Add((x, z)); got++;
                        }
                        continue;
                    }
                    foreach (var (x, z, u) in Spots(371 + own.Length))
                    {
                        if (got >= count) break;
                        if (!Free(x, z, half + 0.7f) || !Clear(x, z, half + 3f)) continue;
                        _r.Extras.Add(new Extra { Own = own, X = x, Z = z, Yaw = (int)(u * 4) * 90f + (u * 40f % 1f - 0.5f) * 14f });
                        _keep.Add((x, z)); got++;
                    }
                }
            }

            private bool Clear(float x, float z, float within) => _r.Extras.All(e => (e.X - x) * (e.X - x) + (e.Z - z) * (e.Z - z) > within * within);

            /// <summary>Points over the map in a seeded order, a tile and a half apart and jittered.</summary>
            private IEnumerable<(float X, float Z, float U)> Spots(int salt)
            {
                var list = new List<(float, float, float)>();
                for (var z = -_p.Depth / 2 + 2f; z < _p.Depth / 2 - 1f; z += 3f)
                    for (var x = -_p.Width / 2 + 2f; x < _p.Width / 2 - 1f; x += 3f)
                    {
                        int a = (int)((x + 500) * 2), b = (int)((z + 500) * 2);
                        list.Add((x + (H(salt, a, b) - 0.5f) * 2f, z + (H(salt + 1, a, b) - 0.5f) * 2f, H(salt + 2, a, b)));
                    }
                return list.OrderBy(p => p.Item3);
            }

            /// <summary>Trees round the map's edges, thinning in: on its natural ground, never where they would stand between the
            /// camera and the middle of the place.</summary>
            private void Trees()
            {
                if (_l.Trees.Length == 0 || _l.Wood <= 0f) return;
                var total = _l.Trees.Sum(t => t.Weight);
                foreach (var (x, z, u) in Spots(381))
                {
                    var edge = Math.Min(_p.Width / 2 - Math.Abs(x), _p.Depth / 2 - Math.Abs(z));
                    if (edge > 16f) continue;
                    var (i, j) = TileAt(x, z);
                    if (!In(i, j) || !Natural(_floor[j * _n + i]) || _rock[j * _n + i]) continue;
                    if (H(384, i, j) > _l.Wood * (1.6f - edge / 12f)) continue;
                    var roll = H(385, i, j) * total; var key = _l.Trees[0].Key;
                    foreach (var t in _l.Trees) { roll -= t.Weight; if (roll <= 0) { key = t.Key; break; } }
                    var tall = key is "pine" or "fir" or "broadleaf";
                    // a grown tree only along the outermost strip, clear of buildings
                    if (tall && edge > 7f) continue;
                    if (!Free(x, z, tall ? 1.6f : 0.9f) || !Clear(x, z, tall ? 4.5f : 2f)) continue;
                    _r.Extras.Add(new Extra { Library = key, X = x, Y = -0.05f, Z = z, Yaw = u * 360f, Scale = 0.85f + H(386, i, j) * 0.4f });
                }
            }
        }
    }
}
