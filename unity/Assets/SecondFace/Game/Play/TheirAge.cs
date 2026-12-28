using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// Everyone looks as old as they are (CLAUDE.md §2, pass 8). The people are the library's, and the library is young: one woman of
    /// it is past forty and nobody past sixty, so of the 56 named women of fifty and more 49 wore a face under forty
    /// (2026-12-23). Whoever is older than the face that stands for them wears it with the years between on it, as the player does in
    /// the pictures of later (<see cref="AgedFace"/>: their own photograph, lined, the hair grey from fifty-five by their age, or as grey as they are written).
    /// Whoever is written with a scar wears it the same way (43 named people were, and none of it was to be seen).
    /// Only those within <see cref="Near"/> m, one more at a time, and in small textures, for a head seen from the game's camera is some
    /// fifty pixels high: under a megabyte a person. Their picture on a page and a camera brought close get finer ones.
    /// The few who are machines (<see cref="Machines"/>) have no years: here they are given their plating (<see cref="MachineShell"/>).
    /// </summary>
    public sealed class TheirAge : MonoBehaviour
    {
        public const float Near = 45f, Away = 55f, Tick = 0.25f;
        /// <summary>The textures' size (<see cref="AgedFace.Smaller"/>) in the world, and for a page's picture or a near camera.</summary>
        public const int Far = 2, Close = 1;
        /// <summary>A face this many pixels wide wants the finer textures.</summary>
        public const float CloseAt = 90f;

        public Walkabout Walkabout;

        private static TheirAge _here;
        private readonly Dictionary<AgedFace, int> _pictured = new();
        private float _next;

        private void OnEnable() => _here = this;
        private void OnDisable() { if (_here == this) _here = null; }

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Tick;
            var people = Walkabout != null ? Walkabout.People : null;
            if (people == null || people.Rocketbox == null || Walkabout.Walker == null) return;
            foreach (var gone in _pictured.Where(kv => kv.Key == null || Time.frameCount > kv.Value).Select(kv => kv.Key).ToList()) _pictured.Remove(gone);
            var from = Walkabout.Walker.transform.position;
            var room = 1;
            foreach (var r in people.Residents)
                if (r.Rb != null && r.Person != null) See(r.Person, r.Rb, from, ref room);
            var party = Walkabout.Party;
            if (party == null) return;
            foreach (var p in party.Following.Concat(party.WaitingFigures)) See(p, FaceOf(p), from, ref room);
        }

        private void See(Townsperson p, RbPerson face, Vector3 from, ref int room)
        {
            if (Machines.Is(p.Def?.Id)) { MachineShell.Put(p.gameObject, p.Def.Id); return; }   // (at any distance: nobody watches a man become a machine)
            if (Eyewear.Put(p.gameObject, p.Def?.Id, face?.Id) is { } worn) worn.Worn.enabled = Core.Npc.EyewearOf.Has(p.Def.Id, Walkabout.Game);   // (what was given away is worn no longer)
            var years = Ageing.YearsOn(p.Def?.Look?.Age, face);
            var scar = Bodies.ScarOf(p.Def?.Look?.Over);
            var white = (float)Ageing.White(p.Def?.Look);
            if (years == 0 && scar == null && white <= 0f) return;
            var to = p.transform.position - from; to.y = 0f;
            var far = to.magnitude;
            if (!p.TryGetComponent<AgedFace>(out var aged))
            {
                if (far > Near || room <= 0) return;
                room--;
                Put(p.gameObject, face, years, scar, white, Far);
                return;
            }
            if (far > Away) { Destroy(aged); return; }
            aged.Redraw(_pictured.ContainsKey(aged) ? Close : Size(p, aged.Smaller));
        }

        /// <summary>The textures' size a person's face asks for from the camera (not back and forth about the line).</summary>
        private int Size(Townsperson p, int now)
        {
            var cam = Walkabout.Stage != null ? Walkabout.Stage.Camera : null;
            if (cam == null || cam.orthographic) return Far;
            var d = Vector3.Distance(cam.transform.position, p.transform.position + Vector3.up * 1.6f);
            var wide = 0.2f / Mathf.Max(0.1f, 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * cam.pixelHeight;
            return wide > (now <= Close ? CloseAt * 0.8f : CloseAt) ? Close : Far;
        }

        /// <summary>The face a person of the world stands in.</summary>
        private RbPerson FaceOf(Townsperson p) =>
            p.Def == null ? null : Walkabout.People?.Resident(p.Id)?.Rb ?? RbPeople.Named(p.Def, Routine.Male(p.Def.Look));

        /// <summary>A person's picture is about to be made: with their years on it, in the finer textures while it is drawn.</summary>
        public static void ForPicture(GameObject body)
        {
            if (_here == null || _here.Walkabout == null || _here.Walkabout.People?.Rocketbox == null || body == null || !body.TryGetComponent<Townsperson>(out var p)) return;
            if (Machines.Is(p.Def?.Id)) { MachineShell.Put(body, p.Def.Id); return; }
            var face = _here.FaceOf(p);
            Eyewear.Put(body, p.Def?.Id, face?.Id);
            var years = Ageing.YearsOn(p.Def?.Look?.Age, face);
            if (!body.TryGetComponent<AgedFace>(out var aged)) aged = Put(body, face, years, Bodies.ScarOf(p.Def?.Look?.Over), (float)Ageing.White(p.Def?.Look), Close);
            if (aged == null) return;
            aged.Redraw(Close);
            _here._pictured[aged] = Time.frameCount + 10;
        }

        /// <summary>Puts a person's years and their scar on the body that stands for them (null when they are no older than its face, have none and are not grey).</summary>
        public static AgedFace Put(GameObject body, NpcDef who, RbPerson face, int smaller)
        {
            if (Machines.Is(who?.Id)) { MachineShell.Put(body, who.Id); return null; }
            Eyewear.Put(body, who?.Id, face?.Id);
            return Put(body, face, Ageing.YearsOn(who?.Look?.Age, face), Bodies.ScarOf(who?.Look?.Over), (float)Ageing.White(who?.Look), smaller);
        }

        private static AgedFace Put(GameObject body, RbPerson face, int years, string scar, float white, int smaller)
        {
            if (face == null || years == 0 && scar == null && white <= 0f) return null;
            // (the shape goes with the years where the head has the sculptor's shapes)
            if (years > 0 && face.Face && body.GetComponentInChildren<People.FaceSculpt>() == null) body.AddComponent<People.FaceSculpt>();
            return AgedFace.Put(body, new PlayerLook { Rb = face.Id, Body = face.Male ? "m" : "f", Scar = scar }, years, smaller, white);
        }
    }
}
