using System;
using SecondFace.Core.Content;
using SecondFace.Core.State;

namespace SecondFace.Core.World
{
    /// <summary>
    /// Where the player is, by any of the names the content uses. The open world knows its places by their own ids (the
    /// Skirts are <c>skirts</c>), the content was written on maps (<c>hs_skirts</c>, and <c>hs_six</c> under it), and a city
    /// is spoken of whole (<c>meridian</c>). A condition or an event that names one of them holds there.
    /// </summary>
    public static class Here
    {
        /// <summary>The map walked on now: the room or the storey last entered (<see cref="GameState.MapId"/>), else the
        /// place's own.</summary>
        public static string Map(GameState g) => !string.IsNullOrEmpty(g.MapId) ? g.MapId : MapOf(g.LocationId);

        /// <summary>The map a place of the open world stands on (the place's own id when it is a map's).</summary>
        public static string MapOf(string place)
        {
            if (string.IsNullOrEmpty(place)) return null;
            if (Registry.WorldMap?.Locations != null && Registry.WorldMap.Locations.TryGetValue(place, out var l) && !string.IsNullOrEmpty(l?.Map)) return l.Map;
            // (a city's districts are placed as sites of their own)
            const string site = "site_";
            return place.StartsWith(site, StringComparison.Ordinal) ? place.Substring(site.Length) : place;
        }

        /// <summary>A place's name as the player knows it: its map's own (Knock, not the shelter under it), else the world map's; with
        /// <paramref name="road"/> the world map's first, as a sign on the road has it. A city's district has its map's name alone (its id
        /// stood on the screen, V120).</summary>
        public static string Name(string place, bool road = false)
        {
            if (string.IsNullOrEmpty(place)) return "";
            var map = Registry.Maps != null && Registry.Maps.TryGetValue(MapOf(place) ?? place, out var m) && !string.IsNullOrEmpty(m.Name) ? m.Name : null;
            var world = Registry.WorldMap?.Locations != null && Registry.WorldMap.Locations.TryGetValue(place, out var l) && !string.IsNullOrEmpty(l?.Name) ? l.Name : null;
            return (road ? world ?? map : map ?? world) ?? place;
        }

        /// <summary>The name of where the player walks now: the storey's or the room's own (the Sink under a city's Precinct was headed "the
        /// Precinct", 2026-12-28), else the place's.</summary>
        public static string Walked(GameState g) =>
            Registry.Maps != null && Map(g) is { } on && Registry.Maps.TryGetValue(on, out var m) && !string.IsNullOrEmpty(m.Name) ? m.Name : Name(g.LocationId);

        /// <summary>The player has come to a place, or into one of its maps.</summary>
        public static bool Enter(GameState g, string place, string map)
        {
            if (map == MapOf(place)) map = null;   // (the place's own: said by the place)
            if (g.LocationId == place && g.MapId == map) return false;
            g.LocationId = place;
            g.MapId = map;
            return true;
        }

        /// <summary>The player is where <paramref name="name"/> says: that map; or that place, or that town, when no map has
        /// the name (the clinic is not the gardens, and both are the arcology).</summary>
        public static bool Is(GameState g, string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var map = Map(g);
            if (map == name) return true;
            if (Registry.Maps.ContainsKey(name)) return Alias(g, name, map);
            return g.LocationId == name || (map != null && Registry.Maps.TryGetValue(map, out var m) && m.Settlement == name);
        }

        /// <summary>A map that shares its name with the place it is under (Knock's place is <c>cistern9</c>, as is the shelter's
        /// own map): only the map itself, once it is known which is walked on.</summary>
        private static bool Alias(GameState g, string name, string map) =>
            g.LocationId == name && !Registry.Maps.ContainsKey(map ?? "");
    }
}
