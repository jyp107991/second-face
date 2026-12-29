using System.Collections.Generic;

namespace SecondFace.Core.Content
{
    /// <summary>
    /// Whose work is in the game, as the credits page shows it (P12). Every licence that asks for its author to be named is
    /// here, with the words it asks for; what asks for nothing is thanked. The full record, with the pieces taken and what was
    /// done to them, is <c>docs/CREDITS.md</c>; <c>CreditsTests</c> keeps the two together.
    /// </summary>
    public static class Credits
    {
        public sealed class Line
        {
            /// <summary>Who made it.</summary>
            public string Who;
            /// <summary>What of theirs is here.</summary>
            public string What;
            /// <summary>The licence, or the words it asks for.</summary>
            public string Terms;
        }

        public sealed class Section { public string Key; public List<Line> Lines = new(); }

        private static Line L(string who, string what, string terms) => new() { Who = who, What = what, Terms = terms };

        private const string By3 = "Creative Commons Attribution 3.0", By4 = "Creative Commons Attribution 4.0", Zero = "Public domain (CC0)";

        /// <summary>The MIT License's own words, which it asks to go with what it covers.</summary>
        public const string Mit = "MIT License. Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the \"Software\"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions: The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software. THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.";

        public static readonly List<Section> All = new()
        {
            new Section { Key = "motion", Lines =
            {
                L("ACCAD, The Ohio State University", "Captured motion", "Open Motion Project by ACCAD/The Ohio State University is licensed under a Creative Commons Attribution 3.0 Unported License. Cut, looped and fitted to the game's people."),
                L("CMU Graphics Lab", "Captured motion", "The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217."),
                L("Quaternius", "Universal Animation Library 1 and 2", Zero),
            } },
            new Section { Key = "people", Lines =
            {
                L("Microsoft", "Rocketbox Avatar Library: the people's bodies, faces and clothes", "MIT License. Copyright (c) Microsoft Corporation."),
                L("K. Kärkkäinen and J. Joo", "FairFace: the measured variety of the people's faces", By4 + ". Fitted to the game's faces; no photograph is included."),
                L("J. Martinez and others, Meta", "Ava-256: the measured shape and skin of seven of the people's faces", "Creative Commons Attribution-NonCommercial 4.0. Fitted to the game's faces and changed; for a game that is not sold."),
                L("MakeHuman community", "Base shapes, skins, hair and garments", Zero + ". Thanks to Data Collection AB, Joel Palmius, Jonas Hauquier, Manuel Bastioni, aethelraed, cortu, culturalibre, donitz, frankyaye, joachip, joepal, jujube, kwnet, learning, matcreator, namuhekam, rehmanpolanski, sonntag78, spamrakuen, thegreatengineer and toigo."),
                L("Elvaerwyn, grinsegold, culturalibre, drednicolson, dressupdoc, ews, gredal, janexx, maciekg, madmanny, mindfront, punkduck, scailman", "Garments, beards and hair from the MakeHuman community", By4 + ". Refitted, dyed and weathered."),
                L("ComplexAce and Hope", "Reom", "Creative Commons Attribution"),
                L("Olaf Delgado-Friedrichs, phantom3D, MikeJ, DieTrying, Fenrissa and others", "Antonia Polygon", By3),
                L("OwlishMedia", "Hair strands", Zero),
            } },
            new Section { Key = "world", Lines =
            {
                L("Poly Haven", "Ground, walls, rocks, plants and weapons, by Mateusz Sadek, Ulan Cabanilla, James Ray Cock, Alexander Otterbeck, Will Evarts, Enrique Martín, singaii, Rico Cilliers and others", Zero),
                L("LonesomeDucky, Lucian Pavel, Jean PFP", "Rifle, revolver and shotgun, from OpenGameArt", Zero),
            } },
            new Section { Key = "sound", Lines =
            {
                L("Scott Buckley (www.scottbuckley.com.au)", "Music: The Weight of Air \u2013 Katabasis I, Hiraeth, Hymn to the Dawn, In This Moment, Machina, Neon, Solace, Shadows and Dust, Ephemera, Permafrost, Signal to Noise, Decoherence", By4 + ". Cut, faded and levelled."),
                L("Kevin MacLeod (incompetech.com)", "Music: Industrial Cinematic, Master Disorder, Satiate, The Escalation, Night of Chaos, Mirage, Sardana, Crowd Hammer, Stay the Course, Man Down", By4 + ". Cut, faded and levelled."),
                L("Jason Shaw (audionautix.com)", "Music: Front Porch Sitter, Cold Morning, On Walden Pond", By4 + ". Cut, faded and levelled."),
                L("Mike Koenig (SoundBible.com)", "Guns: Pop Clip In, Chambering A Round, Loading Shotgun, Pump Shotgun, 40 Smith Wesson 8x, AR-15 Gunfire, Double Barrel Shotgun Firing, 10 Guage Shotgun, Bullet Whizzing By", By3 + ". Cut, filtered and levelled."),
                L("ermfilm (freesound.org, in the FSD50K dataset)", "Guns: Uzi-serial-fire_96kHz-24bit", By3 + ". Cut, filtered and levelled."),
                L("USC Cinematic Arts, the Sunset Editorial collection, the field recordists of radio aporee, the National Park Service and the MSU Acoustic Atlas, and others", "Weather, places, steps, doors, blows and animals", "Public domain. The full list is in docs/CREDITS_AUDIO.md."),
            } },
            new Section { Key = "type", Lines =
            {
                L("The Chakra Petch Project Authors", "Chakra Petch", "SIL Open Font License 1.1"),
                L("The Big Shoulders Project Authors", "Big Shoulders Stencil", "SIL Open Font License 1.1"),
            } },
            new Section { Key = "made", Lines =
            {
                L("Unity Technologies", "Unity 6", "Made with Unity"),
                L("James Newton-King", "Json.NET", "MIT License. Copyright (c) 2007 James Newton-King."),
            } },
        };
    }
}
