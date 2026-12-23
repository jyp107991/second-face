using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>What the player is doing now, as far as a tip needs to know it.</summary>
    public sealed class TipFacts
    {
        public GameState Game;
        /// <summary>The player is about, with no page open and nobody fighting.</summary>
        public bool Free;
        /// <summary>How far they have walked (metres) and turned the view (degrees) since the game was taken up.</summary>
        public double Walked, Turned;
        public bool Sneaking;
        /// <summary>A conversation is open, and one of its answers asks for a skill or an attribute.</summary>
        public bool Check;
        /// <summary>It is the player's turn in a fight.</summary>
        public bool Turn;
    }

    /// <summary>
    /// The one-time tips (P12, DESIGN_UNITY §5.8): a line the first time something can be done, said when it can be done, once
    /// on this device. The words are the interface's (<c>tip.&lt;id&gt;</c>). Nothing waits for them and nothing depends on them;
    /// the settings turn them off, and turning them on again tells them afresh.
    /// </summary>
    public static class Tips
    {
        public sealed class Tip
        {
            public string Id;
            public Func<TipFacts, bool> When;
            /// <summary>Done already (nothing left to say): it counts as told without being shown.</summary>
            public Func<TipFacts, bool> Known = _ => false;
        }

        /// <summary>The least time between two of them, in seconds, and how long one stays.</summary>
        public const float Gap = 12f, Stay = 14f;
        /// <summary>Seconds it takes to read one: taken away sooner by a page or a fight, it is told again another time.</summary>
        public const float Read = 4f;

        private static CharacterSheet Pc(TipFacts f) => f.Game.Pc.Sheet;
        private static bool HasWeapon(TipFacts f) => f.Game.Pc.Inventory.Items.Any(i => Items.Has(i.Def) && Items.Def(i.Def).Weapon != null);

        /// <summary>All of them, the ones to tell first at the top.</summary>
        public static readonly List<Tip> All = new()
        {
            // in a fight
            new Tip { Id = "fight_points", When = f => f.Turn },
            new Tip { Id = "fight_target", When = f => f.Turn },
            new Tip { Id = "fight_cover", When = f => f.Turn },
            // in a conversation
            new Tip { Id = "checks", When = f => f.Check },
            // on one's feet
            new Tip { Id = "walk", When = f => f.Free, Known = f => f.Walked > 12 },
            new Tip { Id = "turn", When = f => f.Free && f.Walked > 6, Known = f => f.Turned > 120 },
            new Tip { Id = "touch", When = f => f.Free && f.Walked > 14 },
            new Tip { Id = "laden", When = f => f.Free && Inv.Overloaded(f.Game.Pc.Inventory, Pc(f)) },
            new Tip { Id = "hurt", When = f => f.Free && Pc(f).Hp > 0 && Pc(f).Hp * 2 < Sheet.Derived(Pc(f)).MaxHp },
            new Tip { Id = "rads", When = f => f.Free && Pc(f).Rads >= 100 },
            new Tip { Id = "level", When = f => f.Free && SheetDraft.Waiting(Pc(f)) },
            new Tip { Id = "sneak", When = f => f.Free && f.Sneaking },
            new Tip { Id = "notebook", When = f => f.Free && Notebook.Tracked(f.Game) != null && f.Walked > 30 },
            // (the first time that two things one has noticed belong together)
            new Tip { Id = "leads", When = f => f.Free && Frontier.Ripe(f.Game, Registry.Conclusions).Any(), Known = f => f.Game.World.Conclusions.Count > 0 },
            new Tip { Id = "arm", When = f => f.Free && f.Walked > 30 && HasWeapon(f) && f.Game.Pc.Inventory.EquippedAt("primary") == null },
            new Tip { Id = "companion", When = f => f.Free && f.Game.World.Party.Count > 0 },
            new Tip { Id = "chrome", When = f => f.Free && Pc(f).Chrome != null && Pc(f).Chrome.Values.Any(c => c?.UpkeepDue != null) },
            // (the first place whose people sleep on what the player wants)
            new Tip { Id = "night", When = f => f.Free && f.Walked > 20 && f.Game.FlagTruthy("visited_overpass") },
            new Tip { Id = "map", When = f => f.Free && f.Game.World.KnownLocations.Count > 2 && f.Walked > 60 },
        };

        /// <summary>The tip to show now (null: none), given those told. The ones the player has shown they know are added to
        /// <paramref name="told"/> on the way.</summary>
        public static string Next(TipFacts f, ICollection<string> told)
        {
            if (f?.Game == null) return null;
            foreach (var t in All)
            {
                if (told.Contains(t.Id)) continue;
                if (t.Known(f)) { told.Add(t.Id); continue; }
                if (t.When(f)) return t.Id;
            }
            return null;
        }
    }
}
