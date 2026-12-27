using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Sound;
using UnityEngine;

namespace SecondFace.Game.Sound
{
    /// <summary>
    /// Footsteps (DESIGN_UNITY §7): a step is heard when a foot that was up comes down, whoever's it is, on whatever it
    /// comes down on. The feet are read after everything that moves them has run and are never touched. The player and the
    /// few people nearest; someone sneaking is barely heard.
    /// </summary>
    [DefaultExecutionOrder(30000)]
    public sealed class Footfalls : MonoBehaviour
    {
        public SoundService Service;
        /// <summary>People whose steps are followed, and how near they have to be, m.</summary>
        public const int Most = 7;
        public const float Within = 16f;
        /// <summary>A foot is up past this over where it stands, and down again within that (m at a grown person's size).</summary>
        public const float Up = 0.05f, Down = 0.02f;

        private sealed class Feet
        {
            public Animator Of; public Transform L, R, Root;
            public float RestL, RestR; public bool UpL, UpR; public Vector3 Was; public float Speed; public bool Player;
        }

        private readonly Dictionary<Animator, Feet> _feet = new();
        private float _next;
        private static readonly int SneakId = Animator.StringToHash("Sneak");

        private void LateUpdate()
        {
            var w = Service != null ? Service.Walkabout : null;
            if (w == null || w.Walker == null || Time.deltaTime <= 0f) return;
            if (Time.unscaledTime >= _next) { _next = Time.unscaledTime + 0.5f; Choose(w); }
            foreach (var f in _feet.Values)
            {
                if (f.Of == null || !f.Of.isActiveAndEnabled) continue;
                var at = f.Root.position;
                var v = at - f.Was; f.Was = at; v.y = 0f;
                var speed = v.magnitude / Time.deltaTime;
                if (speed < 12f) f.Speed = Mathf.Lerp(f.Speed, speed, 1f - Mathf.Exp(-Time.deltaTime / 0.12f));   // (a set-down is no stride)
                Foot(f, f.L, ref f.RestL, ref f.UpL);
                Foot(f, f.R, ref f.RestR, ref f.UpR);
            }
        }

        private void Foot(Feet f, Transform foot, ref float rest, ref bool up)
        {
            var h = foot.position.y - f.Root.position.y;
            // where the foot stands is the lowest it has lately been: slopes and shoes are not lifts
            rest = h < rest ? h : Mathf.Lerp(rest, h, 1f - Mathf.Exp(-Time.deltaTime / 1.5f));
            if (!up) { up = h > rest + Up; return; }
            if (h > rest + Down) return;
            up = false;
            if (f.Speed < 0.25f) return;   // (shifting their weight)
            var sneak = f.Of.GetBool(SneakId);
            var gain = sneak ? 0.12f : f.Speed > 2.2f ? 0.55f : 0.35f;
            Service.Play(Soundscape.Step(Service.Def, Ground(foot.position)), foot.position, f.Player ? gain : gain * 0.7f, 2.5f, 26f, null, 180, 0.07f);
        }

        private void Choose(SecondFace.Game.Play.Walkabout w)
        {
            var me = w.Walker.transform.position;
            var near = w.People != null
                ? w.People.StandingPeople.Select(p => p.GetComponentInChildren<Animator>()).Where(a => a != null && (a.transform.position - me).sqrMagnitude < Within * Within)
                    .OrderBy(a => (a.transform.position - me).sqrMagnitude).Take(Most - 1).ToList()
                : new List<Animator>();
            if (w.Walker.Animator != null) near.Add(w.Walker.Animator);
            foreach (var gone in _feet.Keys.Where(a => a == null || !near.Contains(a)).ToList()) _feet.Remove(gone);
            foreach (var a in near)
            {
                if (_feet.ContainsKey(a) || !a.isHuman) continue;
                var l = a.GetBoneTransform(HumanBodyBones.LeftFoot); var r = a.GetBoneTransform(HumanBodyBones.RightFoot);
                if (l == null || r == null || !Has(a)) continue;
                _feet[a] = new Feet { Of = a, L = l, R = r, Root = a.transform, Was = a.transform.position, RestL = l.position.y - a.transform.position.y, RestR = r.position.y - a.transform.position.y, Player = a == w.Walker.Animator };
            }
        }

        private static bool Has(Animator a) { foreach (var p in a.parameters) if (p.nameHash == SneakId) return true; return false; }

        // ---- the ground

        private static readonly RaycastHit[] Hits = new RaycastHit[8];
        private static readonly Dictionary<string, string> Named = new();

        /// <summary>What is underfoot, by the table's name for it: the terrain's strongest layer, or the material of the
        /// floor, road or slab stood on.</summary>
        public string Ground(Vector3 foot)
        {
            var n = Physics.RaycastNonAlloc(foot + Vector3.up * 0.4f, Vector3.down, Hits, 0.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = -1;
            for (var i = 0; i < n; i++)
            {
                if (Hits[i].collider is CharacterController || Hits[i].rigidbody != null) continue;   // (somebody lying there)
                if (best < 0 || Hits[i].distance < Hits[best].distance) best = i;
            }
            if (best < 0) return null;
            if (Hits[best].collider.TryGetComponent<Terrain>(out var t)) return Painted(t, Hits[best].point);
            var on = Hits[best].collider.name; if (on.StartsWith(World.PlaceFloors.Named, System.StringComparison.Ordinal)) return Known(on.Substring(World.PlaceFloors.Named.Length));
            return Hits[best].collider.TryGetComponent<Renderer>(out var r) && r.sharedMaterial != null ? Known(r.sharedMaterial.name) : null;
        }

        private string Painted(Terrain t, Vector3 at)
        {
            var d = t.terrainData;
            var p = at - t.transform.position;
            var a = d.GetAlphamaps(Mathf.Clamp((int)(p.x / d.size.x * d.alphamapWidth), 0, d.alphamapWidth - 1), Mathf.Clamp((int)(p.z / d.size.z * d.alphamapHeight), 0, d.alphamapHeight - 1), 1, 1);
            var layers = d.terrainLayers;
            var best = -1;
            for (var i = 0; i < a.GetLength(2) && i < layers.Length; i++) if (best < 0 || a[0, 0, i] > a[0, 0, best]) best = i;
            return best >= 0 && layers[best] != null ? Known(layers[best].name) : null;
        }

        /// <summary>The table's ground an asset is named after ("Road_asphalt", "wood_floor", "terrain_grass_dry"): the longest
        /// that its name holds.</summary>
        private string Known(string asset)
        {
            if (Named.TryGetValue(asset, out var k)) return k;
            var low = asset.ToLowerInvariant();
            foreach (var g in Service.Def.Steps.Keys) if (low.Contains(g) && (k == null || g.Length > k.Length)) k = g;
            return Named[asset] = k;
        }
    }
}
