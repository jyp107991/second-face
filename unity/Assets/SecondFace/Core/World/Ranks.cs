using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What a rank in a faction is worth in play (DESIGN §2d): its stores stand open (<see cref="Opens"/>), its people come when a
    /// fight starts (<see cref="StandsWith"/>), its law is a word people stop for (<see cref="Word"/>), its boards keep more work
    /// (<see cref="Papers"/>). The faction's own flag is asked for by name here; what is lost with the rank is lost at once, because
    /// nothing is written down but the rank itself (<see cref="Factions.SyncMembership"/>). A cover opens doors and gives nothing else.
    /// </summary>
    public static class Ranks
    {
        /// <summary>The flags of those who give the orders: held in a faction, its rank and file take the player's side.</summary>
        public static readonly string[] Commands = { "frontier_justice", "dog_command", "grand_factor_ear", "warden_command", "tenured_standing", "gang_command", "board_audience" };

        /// <summary>The flags of those whose word is the law where their faction has its home.</summary>
        public static readonly string[] Laws = { "militia_authority", "warden_authority" };

        /// <summary>Whether the player's rank in this faction, openly held, carries a flag.</summary>
        public static bool Holds(GameState g, string faction, string flag)
        {
            var m = faction == null ? null : Factions.Of(g, faction);
            return m != null && m.Cover == null && Registry.Factions.TryGetValue(faction, out var def)
                && def.Ranks.Take(Factions.RankIndex(def, m.Rank) + 1).Any(r => r.Flags?.Contains(flag) == true);
        }

        /// <summary>Whether the player gives the orders in this faction.</summary>
        public static bool Leads(GameState g, string faction) => Commands.Any(f => Holds(g, faction, f));

        // ---- doors and stores

        /// <summary>Whether a rank opens this (an <c>access</c> id): a store, a bed, a gate. The content asks with <c>{ access: id }</c>.</summary>
        public static bool Opens(GameState g, string accessId) => Factions.HasAccess(g, Registry.Factions, accessId);

        // ---- people who come

        /// <summary>From this much courage somebody goes into a fight that is not theirs.</summary>
        public const int Brave = 50;

        /// <summary>
        /// Whether somebody standing by takes the player's side in a fight that starts: rank and file of a faction the player gives
        /// orders in, armed, and never against their own. People with a name and a story are not ordered about (whoever of them comes,
        /// comes by a condition of their own, <see cref="NpcDef.Ally"/>, or is marked as one who <see cref="NpcDef.Musters"/>), so
        /// nobody the story needs can be got killed this way.
        /// </summary>
        public static bool StandsWith(GameState g, NpcDef who, IEnumerable<NpcDef> against)
        {
            if (who?.Faction == null || !RankAndFile(who) || who.Equip == null || who.Equip.Count == 0 || (who.Courage ?? 0) < Brave || !Leads(g, who.Faction)) return false;
            return !against.Any(a => a != null && (a.Faction == who.Faction || (a.Team != null && a.Team == who.Team)));
        }

        private static bool RankAndFile(NpcDef n) => n.Musters == true || n.Minor == true || (n.Dialogue == null && n.Ally == null);

        // ---- the law's word

        /// <summary>Whether the player's badge is good here: a fight can be stopped by a word, once, as by one who knows how to (a
        /// parley, <see cref="Combat.Combatant.Lawful"/>).</summary>
        public static bool Word(GameState g)
        {
            var here = RegionsHere(g);
            return Registry.Factions.Values.Any(f => Laws.Any(l => Holds(g, f.Id, l)) && HomeRegion(f) is { } r && here.Contains(r));
        }

        /// <summary>What Shale pays the Sheriff's Hand for each raider the Sallow is rid of, dead or given up.</summary>
        public const int BountyEach = 10;

        /// <summary>Pays the bounty for those beaten in a fight that was won; what was paid.</summary>
        public static int Bounty(GameState g, IEnumerable<string> beaten)
        {
            if (!Sheet.HasFlag(g.Pc.Sheet, "frontier_justice")) return 0;
            var home = Registry.Factions.Values.FirstOrDefault(f => Holds(g, f.Id, "frontier_justice"));
            if (home == null || HomeRegion(home) is not { } r || !RegionsHere(g).Contains(r)) return 0;
            var paid = BountyEach * beaten.Distinct().Count(id => Registry.Npcs.TryGetValue(id, out var n) && n.Role == "raider" && n.Faction != home.Id);
            g.Pc.Inventory.Tolls += paid;
            return paid;
        }

        // ---- roads

        /// <summary>Whether whoever waits on this leg is known of before they are met: the Saints hear the roads about their city, and
        /// their first voice hears every road.</summary>
        public static bool Forewarned(GameState g, WorldMap m, string from, string to)
        {
            if (Sheet.HasFlag(g.Pc.Sheet, "saints_chorus")) return true;
            if (!Sheet.HasFlag(g.Pc.Sheet, "saints_prophecy")) return false;
            return Registry.Factions.Values.Any(f => Holds(g, f.Id, "saints_prophecy") && HomeRegion(f) is { } r && (RegionOf(m, from) == r || RegionOf(m, to) == r));
        }

        // ---- work

        /// <summary>How many more papers a faction's board keeps up for one it listens to.</summary>
        public static int Papers(GameState g, string faction) => Holds(g, faction, "futures_access") || Holds(g, faction, "shift_voice") ? 1 : 0;

        /// <summary>How much more a board pays the player for their rank (0: nothing): union scale, wherever the union's country is.</summary>
        public static double Raise(GameState g, string settlement)
        {
            if (!Sheet.HasFlag(g.Pc.Sheet, "shift_command") || settlement == null || !Registry.Settlements.TryGetValue(settlement, out var s)) return 0;
            return Registry.Factions.Values.Any(f => Holds(g, f.Id, "shift_command") && HomeRegion(f) == s.Region) ? Dialogue.Talents.More - 1 : 0;
        }

        // ---- prices

        /// <summary>What a merchant of a faction asks of a member of its rival.</summary>
        public const double RivalMul = 1.1;

        /// <summary>Whether the player is sworn to a faction this one will not share a member with (a paper of theirs is nobody's enemy).</summary>
        public static bool Rival(GameState g, string faction) =>
            faction != null && Registry.Factions.TryGetValue(faction, out var def) && !Factions.IsMember(g, Registry.Factions, faction)
            && g.World.MembershipOf.Any(kv => kv.Value.Status == "member" && kv.Value.Cover == null && Registry.Factions.TryGetValue(kv.Key, out var mine)
                && !Factions.IsPaper(mine, kv.Value.Rank) && ((def.Conflicts?.Contains(kv.Key) ?? false) || (mine.Conflicts?.Contains(faction) ?? false)));

        /// <summary>Whether this merchant buys whatever the player brings: the Gilt's fence, from its crew.</summary>
        public static bool Fences(GameState g, string merchantFaction) => Holds(g, merchantFaction, "gilt_fence");

        /// <summary>Whether a surgeon asks no fee of the player: one of the Menders' Code does not charge another. The Concern's surgeons
        /// are not of it.</summary>
        public static bool Colleague(GameState g, NpcDef surgeon) =>
            Sheet.HasFlag(g.Pc.Sheet, "mender_surgery") && surgeon != null && (surgeon.Faction == null || Holds(g, surgeon.Faction, "mender_surgery"));

        // ---- where

        private static string HomeRegion(FactionDef f) => f.Home != null && Registry.Settlements.TryGetValue(f.Home, out var s) ? s.Region : null;

        private static string RegionOf(WorldMap m, string location) => location != null && m.Locations.TryGetValue(location, out var l) ? l.Region : null;

        /// <summary>The country the player is in now: a town's or a place's own; on the road, that of both its ends.</summary>
        public static HashSet<string> RegionsHere(GameState g)
        {
            var m = Registry.WorldMap;
            var r = new HashSet<string>();
            void Add(string region) { if (region != null) r.Add(region); }
            if (Journey.Stopped(g) is { } stop) { Add(RegionOf(m, stop.LegFrom)); Add(RegionOf(m, stop.LegTo)); }
            if (r.Count > 0 || g.LocationId == null) return r;
            if (Registry.Maps.TryGetValue(g.LocationId, out var map) && map.Settlement != null && Registry.Settlements.TryGetValue(map.Settlement, out var town)) Add(town.Region);
            if (r.Count == 0) Add(RegionOf(m, g.LocationId) ?? m.Locations.Values.FirstOrDefault(l => l.Map == g.LocationId)?.Region);
            return r;
        }

        // ---- said and shown

        /// <summary>The event a rank reached or lost raises (<see cref="ILogicHost.Event"/>), with the faction, the rank and <c>how</c>:
        /// joined, raised, lowered, expelled or left.</summary>
        public const string Event = "rank";

        /// <summary>What is said when a rank is reached or lost (<c>rank.joined</c> and the rest), with what it gives; null for none.</summary>
        public static string Line(string faction, string rank, string how, Func<string, object[], string> words)
        {
            if (faction == null || !Registry.Factions.TryGetValue(faction, out var def)) return null;
            var r = def.Ranks.Find(x => x.Id == rank);
            var line = words("rank." + how, new object[] { def.Name, r?.Title ?? "" });
            return (how == "joined" || how == "raised") && !string.IsNullOrEmpty(r?.Gives) ? line + " " + r.Gives : line;
        }

        /// <summary>The factions the player belongs to or did, for the notebook's people: each with its ranks, the held ones ticked and
        /// what each gives, and how the next is come by. The ones left behind come after, closed.</summary>
        public static List<NoteEntry> Entries(GameState g, Func<string, object[], string> words)
        {
            var list = new List<NoteEntry>();
            foreach (var kv in g.World.MembershipOf)
            {
                if (!Registry.Factions.TryGetValue(kv.Key, out var def)) continue;
                var m = kv.Value; var at = Factions.RankIndex(def, m.Rank); var live = m.Status == "member";
                var e = new NoteEntry
                {
                    Id = "faction_" + def.Id, Title = def.Name, Day = m.Since, Closed = !live, Status = live ? "" : m.Status,
                    Where = live && at >= 0 ? def.Ranks[at].Title : "",
                };
                if (!string.IsNullOrEmpty(def.Desc)) e.Body.Add(def.Desc);
                for (var i = 0; live && i < def.Ranks.Count; i++)
                {
                    var r = def.Ranks[i];
                    if (i > at + 1) break;   // (the rank after the next is not talked of yet)
                    e.Items.Add(new NoteItem { Text = string.IsNullOrEmpty(r.Gives) ? r.Title : words("rank.row", new object[] { r.Title, r.Gives }), Done = i <= at, Optional = false });
                    if (i == at + 1 && !string.IsNullOrEmpty(r.How)) e.Body.Add(words("rank.next", new object[] { r.Title, r.How }));
                }
                list.Add(e);
            }
            return list.OrderBy(e => e.Closed).ThenByDescending(e => e.Day).ToList();
        }
    }
}
