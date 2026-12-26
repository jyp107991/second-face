using System.Collections.Generic;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What the passing of time does to the world, whoever moved the clock (walking, a camp, a road, a conversation that
    /// lasted until morning): the timers that came due, the world's events that were waiting for their hour, the news on
    /// its way between towns, the body's daily business. Safe to call as often as one likes: each thing happens once.
    /// Nothing here is a deadline (owner): an event waits for the player to be where it happens.
    /// </summary>
    public static class Elapsed
    {
        public sealed class Result
        {
            /// <summary>The world's events that came about now.</summary>
            public List<string> Events = new();
            public int Timers;
            /// <summary>The player's chrome that went without its upkeep (the pieces' names).</summary>
            public List<string> Neglected = new();
            /// <summary>Those who travel with the player came up to their level.</summary>
            public bool Grew;
            /// <summary>Something changed that the places' people should be looked at again for.</summary>
            public bool Moved => Timers > 0 || Events.Count > 0;
        }

        /// <param name="indoors">The player is under a roof (the game knows; a road or a camp is not).</param>
        /// <param name="road">The time passed on the road: nothing that waits for the player in a place happens there meanwhile, whichever
        /// place the game still has them in.</param>
        public static Result Step(GameState g, ILogicHost host = null, bool indoors = false, bool road = false)
        {
            var r = new Result { Timers = Logic.RunTimers(g, host), Events = Frontier.RunWorldEvents(g, Registry.WorldEvents, host, road ? false : (bool?)null) };
            r.Grew = Growth.KeepPace(g);
            foreach (var s in Traits.Together(g))
            {
                // (a chem wears off, a wound of the last fight closes)
                if (Sheet.TickEffects(s, (int)g.Minutes).Count > 0) s.Hp = System.Math.Min(s.Hp, Sheet.Derived(s).MaxHp);
                Traits.Keep(s, Traits.Night(g.Minutes), indoors);
            }
            var today = Clock.DayOf(g.Minutes);
            if (g.World.BodyDay == today) return r;
            Frontier.SpreadNews(g, Registry.Settlements);
            Body(g, today, r.Neglected);
            Camps(g);
            return r;
        }

        /// <summary>The days the body has not lived yet: chrome wants its upkeep (from the pack, or it wears), and the mind
        /// comes back a part of the way each day.</summary>
        private static void Body(GameState g, int today, List<string> neglected)
        {
            var from = g.World.BodyDay;
            g.World.BodyDay = today;
            var pc = g.Pc;
            if (from == null || pc.Sheet.Chrome == null) return;
            for (var day = from.Value + 1; day <= today; day++)
            {
                foreach (var slot in Chrome.TickUpkeep(pc.Sheet, day, item => Inv.RemoveItem(pc.Inventory, item, 1) > 0))
                    neglected.Add(Chrome.Def(pc.Sheet.Chrome[slot].Id)?.Name ?? slot);
                Chrome.SettleDrift(pc.Sheet, Sheet.Attr(pc.Sheet, "grit"));
            }
        }

        /// <summary>Which settlement a camp that moves is by (<c>&lt;id&gt;_near</c>, which people's directions to it read). In this
        /// world it stands on its first pitch, where the ground was made for it, so that is where people say it is.</summary>
        private static void Camps(GameState g)
        {
            foreach (var kv in Travel.PlaceMoving(Registry.WorldMap, 0)) g.Flags[kv.Key + "_near"] = kv.Value;
        }
    }
}
