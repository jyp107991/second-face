using System.Collections.Generic;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// The machines among the people (V125): a few of the cast are written as machines, plated in grey with a lens where a face would be, and were
    /// drawn as men in office clothes. They are all of one make: one body of the library stands and moves for them (<see cref="Body"/>,
    /// <see cref="RbCastData"/>), and Game <c>MachineShell</c> puts the plating on it (tools/unity/people/machine.py makes it). How worn each is, and
    /// what it has that another has not, is as it is written.
    /// </summary>
    public static class Machines
    {
        public const string Body = "Male_Adult_11";

        /// <summary>What one of them has of its own: pieces over the common make (the lens cracked, a hairline in it, a cap, an assessor's files: a door in the chest, a case on the back), and how worn and dirty it is (0..1).</summary>
        public sealed class Make
        {
            public string[] Pieces = System.Array.Empty<string>();
            public double Wear, Grime;
        }

        public static readonly IReadOnlyDictionary<string, Make> All = new Dictionary<string, Make>
        {
            ["npc_ar_01"] = new Make { Pieces = new[] { "hairline", "cap" }, Wear = 0.7, Grime = 0.6 },
            ["npc_md_nine"] = new Make { Pieces = new[] { "cracked", "files" }, Wear = 0.55, Grime = 0.5 },
            ["npc_nw_04"] = new Make { Wear = 0.08, Grime = 0.05 },
        };

        public static bool Is(string npc) => npc != null && All.ContainsKey(npc);
    }
}
