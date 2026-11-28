using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.World;
using SecondFace.Game.People;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>TEMP (relaunch 17, never committed; ruled 2026-11-28 ~18:25Z): who of each place's people falls back to the MakeHuman
    /// bases. The game's own assignment, read off PeopleService (Fill's npc markers and their placements, AddExtras' extras placed by
    /// Townsfolk.Where's rule, AssignPeople's rule over RbPeople.Named and RbPeople.Pick), over the 13 built places (their prefabs'
    /// markers) and Meridian's md_* maps from their map data (no prefab yet: every placement, extras placed where their first entry has a
    /// tile or a spot of the map). Two modes: the placements' conditions at a new game's state, and every condition true. Counts only, and
    /// each fallback by sex, age band, trade and kind (named or extra), with an extra's own id (x_..., neutral).</summary>
    public class AssignProbeTests
    {
        private sealed class R { public string Id; public NpcDef Def; public bool Male; public bool Named; }

        [Test]
        public void WhoFallsBackToTheBases()
        {
            var db = new ContentDb();
            foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
            Registry.Load(db);
            RbPeople.Reset();
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            Assert.That(cat, Is.Not.Null, "the catalogue");
            var built = cat.Ids();
            var places = (JObject)JObject.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "world", "places.json")))["places"];
            var game = States.NewGame("shale", 0, 0);
            var lines = new List<string>();
            lines.Add($"Rocketbox built {built.Count}: men {RbPeople.All.Count(p => p.Male && built.Contains(p.Id))}, women {RbPeople.All.Count(p => !p.Male && built.Contains(p.Id))}");
            var totals = new Dictionary<string, int>();
            foreach (var all in new[] { false, true })
            {
                lines.Add(all ? "== every condition true" : "== the conditions at a new game's state");
                var groups = new List<(string Id, List<R> People)>();
                foreach (var path in Directory.GetFiles("Assets/SecondFace/Prefabs/places", "*.prefab").OrderBy(p => p, System.StringComparer.Ordinal))
                {
                    var id = Path.GetFileNameWithoutExtension(path);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'));
                    if (prefab == null) continue;
                    var main = places?[id]?["map"]?.ToString();
                    if (string.IsNullOrEmpty(main)) main = id;
                    var marks = prefab.GetComponentsInChildren<PlaceMarker>();
                    var spots = new HashSet<(string, string)>(marks.Where(m => m.Kind == "spot").Select(m => (string.IsNullOrEmpty(m.Map) ? main : m.Map, m.Id)));
                    var rs = new List<R>();
                    foreach (var m in marks)
                    {
                        if (m.Kind != "npc" || !Registry.Maps.TryGetValue(string.IsNullOrEmpty(m.Map) ? main : m.Map, out var map)) continue;
                        var pl = map.Npcs?.FirstOrDefault(p => (p.Id ?? p.Def) == m.Id);
                        if (pl == null || !Registry.Npcs.TryGetValue(pl.Def, out var def)) continue;
                        if (!all && pl.If != null && !Logic.Test(pl.If, game)) continue;
                        rs.Add(new R { Id = m.Id, Def = def, Male = Routine.Male(def.Look), Named = true });
                    }
                    var maps = new HashSet<string> { main };
                    foreach (var m in marks) if (!string.IsNullOrEmpty(m.Map)) maps.Add(m.Map);
                    foreach (var mapId in maps.OrderBy(x => x == main ? 0 : 1).ThenBy(x => x, System.StringComparer.Ordinal))
                    {
                        if (!Registry.Maps.TryGetValue(mapId, out var map) || map.Extras == null) continue;
                        foreach (var x in Extras.Of(map))
                        {
                            if (x.At != null && mapId != main) continue;
                            var first = x.Placement.Schedule?.FirstOrDefault(e => e.Activity != "away");
                            var placed = !(x.Spot == null && x.At == null) && (first?.At != null || (first?.Spot != null && spots.Contains((map.Id, first.Spot))));
                            if (!placed) continue;
                            rs.Add(new R { Id = x.Def.Id, Def = x.Def, Male = x.Male, Named = false });
                        }
                    }
                    groups.Add((id, rs));
                }
                foreach (var map in Registry.Maps.Values.Where(m => m.Id.StartsWith("md_")).OrderBy(m => m.Id, System.StringComparer.Ordinal))
                {
                    var rs = new List<R>();
                    foreach (var pl in map.Npcs ?? new List<SecondFace.Core.Scene.NpcPlacement>())
                    {
                        if (!Registry.Npcs.TryGetValue(pl.Def, out var def)) continue;
                        if (!all && pl.If != null && !Logic.Test(pl.If, game)) continue;
                        rs.Add(new R { Id = pl.Id ?? pl.Def, Def = def, Male = Routine.Male(def.Look), Named = true });
                    }
                    if (map.Extras != null)
                        foreach (var x in Extras.Of(map))
                        {
                            var first = x.Placement.Schedule?.FirstOrDefault(e => e.Activity != "away");
                            var placed = !(x.Spot == null && x.At == null) && (first?.At != null || (first?.Spot != null && map.Spots != null && map.Spots.ContainsKey(first.Spot)));
                            if (!placed) continue;
                            rs.Add(new R { Id = x.Def.Id, Def = x.Def, Male = x.Male, Named = false });
                        }
                    groups.Add((map.Id + " (map data)", rs));
                }
                foreach (var (gid, rs) in groups)
                {
                    // AssignPeople's rule (PeopleService): the named first, then the extras, no two of the place the same person
                    var used = new HashSet<string>();
                    var falls = new List<string>();
                    int kids = 0, pool = 0;
                    foreach (var r in rs.OrderBy(r => Registry.Npcs.ContainsKey(r.Def.Id) ? 0 : 1))
                    {
                        var named = Registry.Npcs.ContainsKey(r.Def.Id);
                        var p = named ? RbPeople.Named(r.Def, r.Male) : null;
                        if (p == null || used.Contains(p.Id) || !built.Contains(p.Id))
                        {
                            var avoid = new HashSet<string>(used);
                            foreach (var q in RbPeople.All) if (!built.Contains(q.Id)) avoid.Add(q.Id);
                            p = RbPeople.Pick(r.Id, r.Male, r.Def.Look?.Age ?? 35.0, r.Def.Role, r.Def.Look?.Ancestry, avoid);
                            if (p != null && avoid.Contains(p.Id)) p = null;
                        }
                        if (p == null)
                        {
                            var age = r.Def.Look?.Age ?? 35.0;
                            if (age < 16) kids++; else pool++;
                            falls.Add($"{(r.Male ? "m" : "f")} {(age < 16 ? "child" : age < 30 ? "16-29" : age < 50 ? "30-49" : "50+")} {r.Def.Role ?? "-"} {(r.Named ? "named" : "extra " + r.Id)}");
                            continue;
                        }
                        used.Add(p.Id);
                    }
                    int men = rs.Count(r => r.Male), women = rs.Count - men;
                    lines.Add($"{gid}: {rs.Count} people ({rs.Count(r => r.Named)} named, {rs.Count(r => !r.Named)} extras; {men} m, {women} f); fall back {kids + pool} (children {kids}, adults {pool}){(falls.Count > 0 ? ": " + string.Join("; ", falls) : "")}");
                    var key = all ? "all" : "start";
                    totals[key + " people"] = (totals.TryGetValue(key + " people", out var a) ? a : 0) + rs.Count;
                    totals[key + " children"] = (totals.TryGetValue(key + " children", out var b) ? b : 0) + kids;
                    totals[key + " adults"] = (totals.TryGetValue(key + " adults", out var c) ? c : 0) + pool;
                }
            }
            lines.Add("totals: " + string.Join(", ", totals.Select(kv => $"{kv.Key} {kv.Value}")));
            File.WriteAllLines(Path.Combine(Application.dataPath, "..", "test-results", "assign_probe.txt"), lines);
            Debug.Log("ASSIGN PROBE\n" + string.Join("\n", lines));
        }
    }
}
