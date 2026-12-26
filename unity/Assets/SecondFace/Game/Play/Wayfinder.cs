using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.Scene;
using SecondFace.Core.World;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// Where the tracked objective is met, for the compass, the HUD and the map: the place that holds its map, and once the player
    /// is there, the person its words name. A place the player does not know of yet is not pointed at (finding it is the quest),
    /// nor is anything inside the place but a person who stands there, or a thing its words name.
    /// </summary>
    public static class Wayfinder
    {
        /// <summary>The world's place an objective is met in (null: not said, not in the world, or not known to the player).</summary>
        public static string Place(Walkabout w, ObjectivePlace at)
        {
            if (w?.Game == null || at?.Map == null || w.Stage?.World?.Layout is not { } layout) return null;
            var id = w.PlaceOf(at.Map) ?? Goto.Resolve(at.Map, null, w.PlaceOf)?.Place;
            return id != null && layout.Places.ContainsKey(id) && (id == w.Game.LocationId || Journey.Known(w.Game, id)) ? id : null;
        }

        /// <summary>The bearing to it from where the player stands, degrees clockwise from north (null: nothing to point at).</summary>
        public static float? Bearing(Walkabout w, ObjectivePlace at)
        {
            if (Place(w, at) is not { } id || w.Walker == null) return null;
            var from = WorldOrigin.ToWorld(w.Walker.transform.position);
            // (sent to several, "at the pumps, the saloon, the store": the nearest who is about. With no needle a newcomer tried nineteen
            // other things first, twenty minutes, played 2026-12-26)
            if (at.Among is { Length: > 0 } some && id == w.Game.LocationId)
            {
                float? best = null; var near = float.MaxValue;
                foreach (var n in some)
                    if (Stands(w, id, n, true) is { } p && (p.x - from.x) * (p.x - from.x) + (p.z - from.z) * (p.z - from.z) is var d && d < near)
                    { near = d; best = Toward(from, p); }
                return best;
            }
            Vector3 to;
            if (id != w.Game.LocationId)
            {
                var c = w.Stage.World.Layout.Places[id].Centre;
                if (c == null) return null;
                to = new Vector3(c[0], from.y, c[1]);
            }
            else
            {
                if (Stands(w, id, at.Npc, false) is { } p) to = p;
                else if (at.Thing != null && w.Thing(at.Map, at.Thing) is { } thing) to = WorldOrigin.ToWorld(thing.transform.position);
                else return null;
            }
            return Toward(from, to);
        }

        /// <summary>The bearing from one point of the world to another (null: as good as there).</summary>
        private static float? Toward(Vector3 from, Vector3 to)
        {
            float x = to.x - from.x, z = to.z - from.z;
            return x * x + z * z < 4f ? null : Mathf.Repeat(Mathf.Atan2(x, z) * Mathf.Rad2Deg, 360f);
        }

        /// <summary>Where someone of the place the player is in stands, the world's metres (null: nobody there by that id, or away;
        /// with <paramref name="about"/> only somebody who is up).</summary>
        private static Vector3? Stands(Walkabout w, string place, string npc, bool about)
        {
            if (!Kept(w, place, npc, out var r, out var e) || (about && Routine.Hidden(e))) return null;
            var p = r.Person;
            if (p != null && !p.Inside && p.gameObject.activeInHierarchy) return WorldOrigin.ToWorld(p.transform.position);
            // (too far off to be drawn, or gone in to bed: where their day has them, their own door by night. The needle went out at
            // nightfall for whoever slept, and a newcomer tried everybody else for a quarter of an hour, played 2026-12-26)
            return e?.Activity != "away" && w.People.Town(place) is { } folk ? WorldOrigin.ToWorld(folk.Where(r.Map, r.Post, e)) : null;
        }

        /// <summary>Someone of a place and what their day has them at now (false: nobody there by that id). Of somebody a map places twice
        /// (asleep in their bed, and come out with a blanket) the one who is about.</summary>
        private static bool Kept(Walkabout w, string place, string npc, out Resident r, out ScheduleEntry e)
        {
            r = null; e = null;
            if (w.People == null || npc == null) return false;
            var hour = w.People.Clock != null ? w.People.Clock.Hour : 12.0;
            foreach (var x in w.People.ResidentsOf(place))
            {
                if (x.Id != npc && x.Def?.Id != npc) continue;
                var now = Routine.Now(x.Placement, x.Def, hour);
                if (r != null && Routine.Hidden(now)) continue;
                var about = r != null && !Routine.Hidden(e);
                if (about && !(r.Person == null && x.Person != null)) continue;
                r = x; e = now;
            }
            return r != null;
        }

        /// <summary>Until when the person an objective is met with is out of sight, and whether asleep (null: they are about, are not in the place
        /// the player is in, or it is not a person).</summary>
        public static (double Until, bool Asleep)? Waits(Walkabout w, ObjectivePlace at)
        {
            if (at?.Npc == null || Place(w, at) is not { } id || id != w.Game.LocationId || !Kept(w, id, at.Npc, out var r, out var e) || !Routine.Hidden(e)) return null;
            return Routine.Back(r.Placement, r.Def, w.People.Clock != null ? w.People.Clock.Hour : 12.0) is { } until ? (until, e.Activity == "sleep") : null;
        }

        /// <summary>How near the player's own mark is reached, metres: it has done its work and goes.</summary>
        public const float Reached = 8f;

        /// <summary>The bearing to the player's own mark (null: none); one come to is taken off.</summary>
        public static float? Marked(Walkabout w)
        {
            if (w?.Game?.Mark is not { Length: 2 } m || w.Walker == null) return null;
            var from = WorldOrigin.ToWorld(w.Walker.transform.position);
            float x = m[0] - from.x, z = m[1] - from.z;
            if (x * x + z * z < Reached * Reached) { w.Game.Mark = null; return null; }
            return Mathf.Repeat(Mathf.Atan2(x, z) * Mathf.Rad2Deg, 360f);
        }

        /// <summary>Marks a point of the ground (Unity's): false when the player as good as stands on it.</summary>
        public static bool Mark(Walkabout w, Vector3 ground)
        {
            if (w?.Game == null || w.Walker == null) return false;
            var at = WorldOrigin.ToWorld(ground); var from = WorldOrigin.ToWorld(w.Walker.transform.position);
            if (new Vector2(at.x - from.x, at.z - from.z).magnitude < Reached) return false;
            w.Game.Mark = new[] { at.x, at.z };
            return true;
        }
    }
}
