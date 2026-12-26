using System.Collections.Generic;
using System.Linq;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// Who the player may be, from the people they chose: a photographed face of that people, and where the library has fewer than
    /// <see cref="Enough"/> of them the faces of the peoples nearest it in looks (docs/PEOPLE_RESEARCH.md §7, "Bases by nearness"),
    /// never one from far off. (The whole library followed: "East Asian" went on to blondes after its third face, and an East
    /// African woman began as a north European, 2026-12-23.)
    /// </summary>
    public static class PlayerPeople
    {
        public const int Enough = 3;

        private static readonly Dictionary<string, string[]> Nearest = new()
        {
            ["north_european"] = new[] { "mediterranean" },
            ["mediterranean"] = new[] { "latin_american", "south_asian" },
            ["west_african"] = new[] { "east_african", "caribbean" },
            ["east_african"] = new[] { "west_african", "caribbean" },
            ["east_asian"] = new[] { "southeast_asian" },
            ["southeast_asian"] = new[] { "east_asian" },
            ["south_asian"] = new[] { "latin_american", "mediterranean" },
            ["latin_american"] = new[] { "mediterranean", "south_asian" },
            ["indigenous_american"] = new[] { "latin_american", "southeast_asian", "east_asian" },
        };

        /// <summary>The faces offered, their own people's first, by age within a people. Office and hospital wear only from a people that has
        /// nobody else.</summary>
        public static List<RbPerson> Of(bool male, string people)
        {
            var own = Bodies.People(people);
            var l = new List<RbPerson>();
            foreach (var p in new[] { own }.Concat(own != null && Nearest.TryGetValue(own, out var next) ? next : new string[0]))
            {
                if (l.Count >= Enough) break;
                var fit = RbPeople.All.Where(x => x.Male == male && x.Face && x.Roles.Length > 0 && x.People == p).OrderBy(x => x.Age).ThenBy(x => x.Id).ToList();
                var wear = fit.Where(x => x.Style != "formal" && x.Style != "medic").ToList();
                l.AddRange(wear.Count > 0 ? wear : fit);
            }
            return l.Count > 0 ? l : RbPeople.PlayerChoices(male, people);
        }
    }
}
