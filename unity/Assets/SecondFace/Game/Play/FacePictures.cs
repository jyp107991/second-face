using System.Collections.Generic;
using SecondFace.Core.Content;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>A body's portrait for the pages, let go with the body it is of: a portrait is kept by the body, and people are made and
    /// put away all day long (six of the walker's and one of every person looked at stayed in memory after each round of the places,
    /// the long play of 2026-12-22). A named person's last one is kept, small, by who they are: put away and brought again they are
    /// spoken to before they are dressed, and their page showed the letter of their name (two talks of the first hour, 2026-12-26).</summary>
    [DisallowMultipleComponent]
    public sealed class FacePictures : MonoBehaviour
    {
        /// <summary>Their picture, drawn in the next frame's step and kept by their body. Whoever is not dressed yet has none to draw (it was
        /// drawn of nobody and kept so: a fighter's card stood blank in the turn order for the whole fight, 2026-12-27): as they were last
        /// seen, or null, and asked again later.</summary>
        public static RenderTexture Of(GameObject person)
        {
            if (person == null) return null;
            if (person.GetComponentInChildren<Animator>() == null) return Last(person);
            if (!person.TryGetComponent<FacePictures>(out var its))
            {
                its = person.AddComponent<FacePictures>();
                its._who = Who(person);
                TheirAge.ForPicture(person);
            }
            return its._drawn = Portraits.Of(person);
        }

        /// <summary>How many people's last pictures are kept (256 KB each).</summary>
        public const int Most = 24;
        private static readonly List<(string Who, RenderTexture Rt)> Kept = new();
        private string _who;
        private RenderTexture _drawn;

        /// <summary>The last picture of a named person who stands here and is not dressed yet; null when none was drawn.</summary>
        public static RenderTexture Last(GameObject person)
        {
            var who = Who(person);
            var i = who == null ? -1 : Kept.FindIndex(k => k.Who == who);
            return i >= 0 && Kept[i].Rt != null && Kept[i].Rt.IsCreated() ? Kept[i].Rt : null;
        }

        /// <summary>Who of the content's named people a body is (null: one of the crowd, whose body can be another the next time).</summary>
        private static string Who(GameObject person) =>
            person != null && person.TryGetComponent<Townsperson>(out var p) && p.Def?.Id is { } id && Registry.Npcs.ContainsKey(id) ? id : null;

        private void OnDestroy()
        {
            if (_who != null && _drawn != null && _drawn.IsCreated() && Portraits.Ready(_drawn)) Keep(_who, _drawn);
            Portraits.Forget(gameObject);
        }

        private static void Keep(string who, RenderTexture drawn)
        {
            var i = Kept.FindIndex(k => k.Who == who);
            var to = i >= 0 ? Kept[i].Rt : null;
            if (i >= 0) Kept.RemoveAt(i);
            else if (Kept.Count >= Most) { to = Kept[0].Rt; Kept.RemoveAt(0); }   // (the one longest unseen gives its place)
            if (to == null) to = new RenderTexture(drawn.width, drawn.height, 0, drawn.format) { name = "portrait kept" };
            var was = RenderTexture.active;
            Graphics.Blit(drawn, to);
            RenderTexture.active = was;
            Kept.Add((who, to));
        }
    }
}
