using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using SecondFace.Game.People;
using UnityEditor;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The layers a Rocketbox person wears over their own clothes (the wardrobe rule; owner 2026-11-06: "a stroll in
    /// california"), cut from that person's own skin: each layer keeps the triangles of the body's surface that lie where
    /// the garment lies (by the bone that moves them and by height against the body's own joints), offsets them outward by
    /// the cloth's thickness along the surface's normals, hems the open edges back to the body, and keeps each vertex's own
    /// bone weights, so the layer fits this body exactly and moves with it, never through it. UVs are a box projection at
    /// the cloth's real scale (a tile is 30 cm). Written to &lt;id&gt;_layers.bytes beside the person (gzip: RbLayerSet reads it)
    /// with an RbLayerSet on the prefab; the cloths are SecondFace/Cloth materials over tools/unity/people/rb_fabrics.py's
    /// textures. Also measures whether the body's own legs and arms are bare.
    /// </summary>
    public static class RocketboxLayers
    {
        public const string Fabrics = "Assets/SecondFace/People/Rocketbox/Layers/Fabrics";

        private enum Fam { None, Torso, Neck, Head, Shoulder, UpperArm, Forearm, Hand, Finger, Thigh, Shin, Foot }

        private struct V
        {
            public Vector3 P;      // in the body's frame at rest (x right, y up, z forward), m
            public Vector3 N;
            public Fam F;
            public int Side;       // -1 left, +1 right, 0 middle
            public bool Skin;
        }

        /// <summary>The body's own joints at rest, in its frame.</summary>
        private sealed class Joints
        {
            public float Hips, Waist, Chest, ChestTop, Neck, NeckTop, Knee, Ankle;
            public Vector3 ShoulderL, ShoulderR, WristL, WristR, HandL, HandR, KneeL, KneeR, AnkleL, AnkleR;
            public float NeckZ, HeadZ;   // the neck's axis, at its foot and at its top
            public bool Hood;            // a hood or a thick collar lies on the shoulders behind the neck
            public float WrapL = 0.14f, WrapR = 0.14f;   // how far up from the wrist each arm is wrapped (WrapCut)
        }

        /// <summary>How far up from its wrist an arm's wraps end (m), 10 to 19 cm as the body has it: where the cut lies on what the arm feels with. A forearm's vertices may stand 8 cm apart, and the
        /// arm is held clear of the body by them (<see cref="BodySkin"/>): cut half way between two, 14 cm up on everybody, the wraps' edge stood on the flat between them with nothing near that
        /// felt it, and one man's stood 0.7 cm in his belt (C1, Male_Adult_07, 2026-12-28, docs/qa/picks/edge3.txt). Taken is the length whose cut has no corner far from a vertex that is wrapped.</summary>
        private static float WrapCut(V[] v, List<int> tris, bool[] hair, Joints j, int side)
        {
            var wrist = side < 0 ? j.WristL : j.WristR; var best = 0.14f; var least = float.MaxValue;
            float Up(int i) => Vector3.Distance(v[i].P, wrist);
            var fore = Enumerable.Range(0, v.Length).Where(i => !hair[i] && v[i].F == Fam.Forearm && v[i].Side == side).ToArray();
            var pairs = new HashSet<(int, int)>();
            for (var t = 0; t < tris.Count; t++)
            {
                int a = tris[t], b = tris[t % 3 == 2 ? t - 2 : t + 1];
                if (v[a].F == Fam.Forearm && v[b].F == Fam.Forearm && v[a].Side == side && v[b].Side == side && !hair[a] && !hair[b]) pairs.Add(Up(a) <= Up(b) ? (a, b) : (b, a));
            }
            for (var k = 0; k <= 36; k++)
            {
                var up = 0.10f + 0.0025f * k; var far = 0f; var on = fore.Where(i => Up(i) < up && Up(i) > up - 0.06f).Select(i => v[i].P).ToArray(); if (on.Length == 0) continue;
                foreach (var (a, b) in pairs)
                {
                    if (Up(a) >= up || Up(b) < up) continue;
                    float lo = 0f, hi = 1f; for (var it = 0; it < 6; it++) { var m = 0.5f * (lo + hi); if (Vector3.Distance(Vector3.Lerp(v[a].P, v[b].P, m), wrist) < up) lo = m; else hi = m; }
                    var at = Vector3.Lerp(v[a].P, v[b].P, lo); var gap = float.MaxValue; foreach (var q in on) gap = Mathf.Min(gap, (q - at).sqrMagnitude);
                    far = Mathf.Max(far, gap);
                }
                if (far > 0f && (far < least - 1e-7f || (far < least + 1e-7f && Mathf.Abs(up - 0.14f) < Mathf.Abs(best - 0.14f)))) { least = far; best = up; }
            }
            return best;
        }

        /// <summary>How far a point of the forearm lies under the end of its wraps (m; negative: above it).</summary>
        private static float UnderWrap(V v, Joints j) => v.Side < 0 ? j.WrapL - Vector3.Distance(v.P, j.WristL) : j.WrapR - Vector3.Distance(v.P, j.WristR);

        // ---- a garment's opening round the neck (V98). It was drawn where one bone's share of the body gives way to the next, which is a
        // ragged line; now it is drawn by the body's shape. Only bare skin is cut by a slanting line: what the body wears there itself
        // (collars, lapels, a hood) is part of the garment made from it, and keeps its own edges.

        /// <summary>Of the neck: whatever the neck's bone moves, and of the head's what lies round the neck: skin, and a collar behind it (what
        /// hangs there in front of the neck's axis is an earring).</summary>
        private static bool OfTheNeck(V v, Joints j)
        {
            if (v.F != Fam.Head) return v.F == Fam.Neck;
            if (!v.Skin && v.P.z >= j.NeckZ) return false;
            var z = Mathf.LerpUnclamped(j.NeckZ, j.HeadZ, (v.P.y - j.Neck) / (j.NeckTop - j.Neck));
            return new Vector2(v.P.x, v.P.z - z).magnitude < 0.10f;
        }

        /// <summary>Under the scarf's edge: 4 cm under the head's joint at the throat, 1 cm under it at the nape.</summary>
        private static bool UnderTheJaw(V v, Joints j) =>
            v.P.y <= j.NeckTop - 0.042f + 0.03f * Mathf.Clamp((j.HeadZ + 0.07f - v.P.z) / 0.13f, -0.5f, 1.5f);

        /// <summary>Under a jacket's or a cape's edge: 2 cm under the neck's joint in front, 3 cm over it behind.</summary>
        private static bool UnderTheThroat(V v, Joints j) =>
            v.P.y <= j.Neck - 0.02f + 0.05f * Mathf.Clamp((j.NeckZ + 0.06f - v.P.z) / 0.12f, -0.3f, 1.3f);

        /// <summary>Inside a round neckline: half as wide as <paramref name="wide"/> 3 cm over the neck's joint and higher, closed at
        /// <paramref name="front"/> before the neck and at <paramref name="back"/> behind it.</summary>
        private static bool InTheNeckline(V v, Joints j, float wide, float front, float back)
        {
            var top = j.Neck + 0.03f; var low = v.P.z > j.NeckZ ? front : back;
            var u = Mathf.Clamp((top - v.P.y) / Mathf.Max(top - low, 0.001f), 0f, 1f);
            return Mathf.Abs(v.P.x) < wide * Mathf.Sqrt(1f - u * u);
        }

        private sealed class Def
        {
            public string Id;
            public RbLayerSet.Fabric Cloth;
            public RbLayerSet.Dye Colour;
            public float Thick;
            public Func<V, Joints, bool> Keep;
            public Func<V, Joints, float> ThickAt;   // optional per-vertex thickness (boots: thin at the foot, a shaft over the trousers)
            public bool ThinSides;   // thinner at the torso's sides, as BodySkin.SideThick (its side panels under the arms)
            public float Tile = 0.3f;
            /// <summary>Webbing and belts: where they run (instead of <see cref="Keep"/>, which then says only which of the body's points lie
            /// under them), over the triangles with a corner of <see cref="Of"/>, and how thick they are where the trunk's side faces the arm.
            /// They are narrower than the triangles they are cut from. Kept by corners, a triangle whose corners all lay beside the strap was
            /// left out whole: 183 of the 312 shoulder straps of 78 people had a hole of more than 2 cm, up to 36, and one had no belt (V187).</summary>
            public Func<Joints, Strip[]> Strips;
            public Fam[] Of;
            public float SideThick;
        }

        /// <summary>A strip of the body at rest: so far to either side of its middle, and so high (m).</summary>
        private readonly struct Strip
        {
            public readonly float X0, X1, Y0, Y1;
            public Strip(float x0, float x1, float y0, float y1) { X0 = x0; X1 = x1; Y0 = y0; Y1 = y1; }
            public Strip Wider(float by) => new(X0 - by, X1 + by, Y0 - by, Y1 + by);
        }
        private const float Everywhere = 10f;   // (a band all the way round: from -10 to 10 m of the middle)

        /// <summary>The part of a triangle that lies in a strip, on the body's one side (1 or -1; the middle's own band asks for 1 alone):
        /// its corners there and the cuts of its edges along the strip's own lines (<paramref name="cut"/>: from, to, how far, which line).</summary>
        private static List<int> Within(int a, int b, int c, Strip s, int side, Func<int, Vector3> at, Func<int, int, float, int, int> cut)
        {
            float To(int i, int line)
            {
                var p = at(i); var x = s.X0 <= -Everywhere ? 0f : side * p.x;
                return line switch { 0 => x - s.X0, 1 => s.X1 - x, 2 => p.y - s.Y0, _ => s.Y1 - p.y };
            }
            var poly = new List<int> { a, b, c };
            for (var line = 0; line < 4 && poly.Count >= 3; line++)
            {
                var next = new List<int>();
                for (var i = 0; i < poly.Count; i++)
                {
                    int p = poly[i], q = poly[(i + 1) % poly.Count];
                    float dp = To(p, line), dq = To(q, line);
                    if (dp >= 0f) next.Add(p);
                    if (dp >= 0f == dq >= 0f) continue;
                    // (the edge's two triangles cut it the same way round, at the same point)
                    int lo = Mathf.Min(p, q), hi = Mathf.Max(p, q);
                    float dl = To(lo, line), dh = To(hi, line);
                    next.Add(cut(lo, hi, dl / (dl - dh), (line << 1) | (side > 0 ? 1 : 0)));
                }
                poly = next;
            }
            return poly.Count >= 3 ? poly : null;
        }

        /// <summary>Which points are hair that hangs under the jaw, over the neck, the shoulders or the back. It is drawn on the head's own
        /// material beside the neck's skin and follows the trunk's bones, so no rule of place tells it from the neck; the head's texture does:
        /// the neck is the one patch of it (points joined without a seam) that holds the throat, and whatever else of the head's material lies
        /// under the jaw hangs over it. A garment cut from it was cloth on a woman's hair (V103; five women, 2026-12-27; read on all 79
        /// bodies: the throat's patch goes no further than 16 cm from the neck's axis, and neck or body lies behind the rest).</summary>
        private static bool[] HangingHair(List<int> tris, bool[] inHead, V[] v, Joints j)
        {
            var low = new bool[v.Length]; var patch = new int[v.Length];
            foreach (var i in tris) low[i] = inHead[i] && v[i].P.y < j.NeckTop + 0.02f;
            for (var i = 0; i < patch.Length; i++) patch[i] = i;
            int Of(int i) { while (patch[i] != i) i = patch[i] = patch[patch[i]]; return i; }
            void Join(int a, int b) { if (low[a] && low[b]) patch[Of(a)] = Of(b); }
            for (var t = 0; t + 2 < tris.Count; t += 3) { Join(tris[t], tris[t + 1]); Join(tris[t + 1], tris[t + 2]); Join(tris[t + 2], tris[t]); }
            var throat = new Dictionary<int, int>();   // each patch's points at the front of the throat
            for (var i = 0; i < low.Length; i++)
                if (low[i] && v[i].P.z > j.NeckZ && Mathf.Abs(v[i].P.x) < 0.03f && v[i].P.y > j.Neck - 0.02f && v[i].P.y < j.NeckTop
                    && new Vector2(v[i].P.x, v[i].P.z - j.NeckZ).magnitude < 0.085f) { throat.TryGetValue(Of(i), out var n); throat[Of(i)] = n + 1; }
            var hair = new bool[v.Length];
            if (throat.Count == 0) return hair;
            var neck = throat.OrderByDescending(x => x.Value).First().Key;
            for (var i = 0; i < hair.Length; i++) hair[i] = low[i] && Of(i) != neck;
            return hair;
        }

        private static readonly Def[] Defs =
        {
            // work trousers, from the hips to the top of the boot
            new() { Id = "cargo", Cloth = RbLayerSet.Fabric.Twill, Colour = RbLayerSet.Dye.Legs, Thick = 0.006f,
                Keep = (v, j) => ((v.F is Fam.Thigh or Fam.Shin) && v.P.y >= j.Ankle + 0.06f) || (v.F == Fam.Torso && v.P.y <= j.Hips + 0.07f) },
            // boots: the foot and a shaft to mid-shin, over the trousers' hem (the sole stays where it is: no foot through the ground)
            new() { Id = "boots", Cloth = RbLayerSet.Fabric.Leather, Colour = RbLayerSet.Dye.Leather, Thick = 0.004f, Tile = 0.2f,
                Keep = (v, j) => v.F == Fam.Foot || (v.F == Fam.Shin && v.P.y <= j.Ankle + 0.2f),
                ThickAt = (v, j) => v.N.y < -0.35f ? 0f : v.F == Fam.Foot ? (v.P.y < 0.03f ? 0.003f : 0.004f) : Mathf.Lerp(0.006f, 0.012f, Mathf.InverseLerp(j.Ankle + 0.02f, j.Ankle + 0.08f, v.P.y)) },
            // a neck gaiter worn down: the neck and a bib on the upper chest and back, its end 2 cm under the vest's neckline (at 2 cm
            // below the chest's top it ended 1 cm over it, and the shirt was a bright line between them on all 79: V94, 2026-12-27)
            new() { Id = "gaiter", Cloth = RbLayerSet.Fabric.Knit, Colour = RbLayerSet.Dye.Accent, Thick = 0.008f,
                Keep = (v, j) => (OfTheNeck(v, j) || ((v.F is Fam.Torso or Fam.Shoulder) && InTheNeckline(v, j, 0.115f, j.ChestTop - 0.05f, j.Neck - 0.045f)))
                                 && (!v.Skin || UnderTheJaw(v, j)) },
            // a work jacket: torso to the waist, sleeves to the wrist, a stand collar; its hem as low as the vest's, over the trousers'
            // top (at 4 cm below the waist it ended above it, and the shirt was a line all round on all 79: V94, 2026-12-27)
            new() { Id = "bomber", Cloth = RbLayerSet.Fabric.Twill, Colour = RbLayerSet.Dye.Shell, Thick = 0.009f, ThinSides = true,
                ThickAt = (v, j) => v.F == Fam.Torso ? Mathf.Lerp(0.009f, Mathf.Min(0.009f, BodySkin.SideThick), BodySkin.SideShare(v.N.x)) : 0.009f,
                Keep = (v, j) => (((v.F is Fam.Torso or Fam.Shoulder) || OfTheNeck(v, j)) && v.P.y >= j.Waist - 0.06f && (!v.Skin || UnderTheThroat(v, j)))
                                 || v.F == Fam.UpperArm || (v.F == Fam.Forearm && Vector3.Distance(v.P, v.Side < 0 ? j.WristL : j.WristR) > 0.025f) },
            // a harness vest: torso and shoulders, sleeveless, a round neck at the front, to the waist
            // (1 cm off the body, under the belt worn over it: at 1.3 cm the belt's 1.1 lay under it, G2; the belt made thicker
            // stood the hips' skin out under resting hands instead, A4 1 -> 6 on a man, 2026-11-16)
            new() { Id = "vest", Cloth = RbLayerSet.Fabric.Canvas, Colour = RbLayerSet.Dye.Shell, Thick = 0.010f, ThinSides = true,
                ThickAt = (v, j) => v.F == Fam.Torso ? Mathf.Lerp(0.010f, Mathf.Min(0.010f, BodySkin.SideThick), BodySkin.SideShare(v.N.x)) : 0.010f,
                // (a hood is not cut in two by the neckline: with one the vest's back goes up under the hair as the hood does)
                Keep = (v, j) => (v.F is Fam.Torso or Fam.Shoulder or Fam.Neck) && v.P.y >= j.Waist - 0.06f
                                 && (!InTheNeckline(v, j, 0.075f, j.ChestTop - 0.03f, j.Neck - 0.012f) || (j.Hood && !v.Skin && v.P.z < j.NeckZ))
                                 && Vector3.Distance(v.P, v.P.x < 0 ? j.ShoulderL : j.ShoulderR) > 0.05f },
            // its webbing: two shoulder straps front and back and a band at the waist
            new() { Id = "straps", Cloth = RbLayerSet.Fabric.Webbing, Colour = RbLayerSet.Dye.Dark, Thick = 0.017f, Tile = 0.15f, ThinSides = true,
                // (at the sides 1.5 mm over the vest: at the vest's own 4 the two were drawn in one place)
                SideThick = BodySkin.SideThick + 0.0015f, Of = new[] { Fam.Torso, Fam.Shoulder },
                // (from the band on: they began 3.5 to 7 cm over it and hung in the air there, strips pick 1)
                Strips = j => new[] { new Strip(0.075f, 0.115f, j.Waist + 0.02f, Everywhere), new Strip(-Everywhere, Everywhere, j.Waist - 0.025f, j.Waist + 0.025f) },
                ThickAt = (v, j) => v.F == Fam.Torso ? Mathf.Lerp(0.017f, BodySkin.SideThick + 0.0015f, BodySkin.SideShare(v.N.x)) : 0.017f,
                Keep = (v, j) => (v.F is Fam.Torso or Fam.Shoulder) && v.P.y >= j.Waist - 0.06f
                                 && ((Mathf.Abs(Mathf.Abs(v.P.x) - 0.095f) < 0.02f && v.P.y >= j.Waist) || Mathf.Abs(v.P.y - (j.Waist + 0.0f)) < 0.025f) },
            // a shoulder cape: the shoulders, the upper chest, the back to below the shoulder blades, the top of the arms
            new() { Id = "cape", Cloth = RbLayerSet.Fabric.Canvas, Colour = RbLayerSet.Dye.Accent, Thick = 0.019f,
                Keep = (v, j) => ((v.F == Fam.Shoulder || OfTheNeck(v, j) || (v.F == Fam.Torso && (v.P.y >= j.ChestTop - 0.06f || (v.P.z < -0.02f && v.P.y >= j.Chest - 0.08f)))) && (!v.Skin || UnderTheThroat(v, j)))
                                 || (v.F == Fam.UpperArm && Vector3.Distance(v.P, v.P.x < 0 ? j.ShoulderL : j.ShoulderR) < 0.13f) },
            // a belt at the hips, over the trousers (6 mm) and its own 5 mm of leather (at 1.7 cm off the skin it stood the
            // resting hand and the arm out where they hang past it, A1/A4, 2026-11-06)
            new() { Id = "belt", Cloth = RbLayerSet.Fabric.Leather, Colour = RbLayerSet.Dye.Leather, Thick = 0.011f, Tile = 0.2f,
                // (as wide round the front of the thighs' top, which the legs' bones move: it is the hips' height that says where a belt is)
                SideThick = 0.011f, Of = new[] { Fam.Torso, Fam.Thigh }, Strips = j => new[] { new Strip(-Everywhere, Everywhere, j.Hips + 0.007f, j.Hips + 0.063f) },
                Keep = (v, j) => v.F == Fam.Torso && Mathf.Abs(v.P.y - (j.Hips + 0.035f)) < 0.028f },
            // arm wraps: the forearm's lower half and the palm, the fingers bare; the last turn tucked flat (as a bandage's end is)
            new() { Id = "wraps", Cloth = RbLayerSet.Fabric.Canvas, Colour = RbLayerSet.Dye.Linen, Thick = 0.004f, Tile = 0.15f,
                Keep = (v, j) => (v.F == Fam.Forearm && UnderWrap(v, j) > 0f) || v.F == Fam.Hand,
                ThickAt = (v, j) => v.F == Fam.Forearm ? Mathf.Lerp(0.001f, 0.004f, Mathf.InverseLerp(0f, 0.02f, UnderWrap(v, j))) : 0.004f },
            // shin guards: the front of the shin, knee to boot, over the trousers and the boot's shaft
            new() { Id = "shins", Cloth = RbLayerSet.Fabric.Leather, Colour = RbLayerSet.Dye.Leather, Thick = 0.015f, Tile = 0.2f,
                Keep = (v, j) => (v.F is Fam.Shin or Fam.Thigh) && v.P.y >= j.Ankle + 0.1f && v.P.y <= j.Knee + 0.06f
                                 && v.P.z > Mathf.Lerp(v.Side < 0 ? j.AnkleL.z : j.AnkleR.z, v.Side < 0 ? j.KneeL.z : j.KneeR.z, Mathf.InverseLerp(j.Ankle, j.Knee, v.P.y)) },
        };

        /// <summary>The cloths (made once, from the fabric textures).</summary>
        public static Material[] Materials()
        {
            var shader = Shader.Find("SecondFace/Cloth");
            var names = Enum.GetNames(typeof(RbLayerSet.Fabric)).Select(n => n.ToLowerInvariant()).ToArray();
            var mats = new Material[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                var path = $"{Fabrics}/{names[i]}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                var fresh = m == null;
                if (fresh) m = new Material(shader);
                m.shader = shader;
                var col = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Fabrics}/{names[i]}_color.png");
                var nrmPath = $"{Fabrics}/{names[i]}_normal.png";
                if (AssetImporter.GetAtPath(nrmPath) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport();
                }
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
                if (col != null) m.SetTexture("_BaseMap", col);
                if (nrm != null) m.SetTexture("_BumpMap", nrm);
                m.SetFloat("_BumpScale", 1f);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Dyed", 1f);
                m.SetFloat("_Smoothness", names[i] == "leather" ? 0.38f : 0.18f);
                m.SetFloat("_Cull", 0f);
                m.SetFloat("_Cutoff", 0.01f);
                if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
                mats[i] = m;
            }
            return mats;
        }

        /// <summary>Cuts the layers from a person at rest (a prefab's contents being built), writes them beside it and puts an
        /// RbLayerSet on it. False when it is not a person.</summary>
        /// <summary>For SKIN_DIAG ("id:vertex,id:vertex,..."): the fate of the named vertices (as the gate names them in its clip
        /// lines) and how far the nearest kept skin point is; and, for the person, the body's vertices more than 3 cm from any
        /// kept point of their part, by fate.</summary>
        private static void SkinDiag(string spec, string id, Vector3[] lp, bool[] use, byte[] fate, SkinPart[] partOf, List<int>[] byPart, int cells)
        {
            var mine = spec.Split(',').Select(x => x.Split(':')).Where(x => x.Length == 2 && x[0] == id).Select(x => int.Parse(x[1])).ToList();
            if (mine.Count == 0) return;
            float Near(Vector3 q, int part, out int at)
            {
                var b = float.MaxValue; at = -1;
                for (var p = 0; p < 9; p++)
                {
                    if (part >= 0 && p != part) continue;
                    foreach (var k in byPart[p]) { var d = (lp[k] - q).sqrMagnitude; if (d < b) { b = d; at = k; } }
                }
                return Mathf.Sqrt(b);
            }
            var sb = new System.Text.StringBuilder($"SKIN_DIAG {id}: {cells} points;");
            foreach (var v in mine)
            {
                if (v < 0 || v >= lp.Length) { sb.Append($" v{v} out of range;"); continue; }
                var same = Near(lp[v], (int)partOf[v], out var ks); var any = Near(lp[v], -1, out var ka);
                // the mesh's own density there: the nearest other body vertices
                var nb = new List<float>();
                for (var k = 0; k < lp.Length; k++) if (k != v && use[k]) nb.Add((lp[k] - lp[v]).magnitude);
                nb.Sort();
                sb.Append($" v{v} fate {fate[v]} part {partOf[v]}: nearest kept of its part {same * 100f:0.0} cm (v{ks}), of any {any * 100f:0.0} cm (v{ka} {(ka >= 0 ? partOf[ka] : SkinPart.None)}); mesh neighbours {string.Join("/", nb.Take(4).Select(x => (x * 100f).ToString("0.0")))} cm;");
            }
            var holes = new int[6]; var holesFar = new int[6];
            for (var i = 0; i < lp.Length; i++)
            {
                if (!use[i] || !(partOf[i] is SkinPart.Torso or SkinPart.ThighL or SkinPart.ThighR)) continue;
                var d = Near(lp[i], (int)partOf[i], out _);
                if (d > 0.03f) holes[fate[i]]++;
                if (d > 0.045f) holesFar[fate[i]]++;
            }
            sb.Append($" torso/thigh vertices over 3 cm from a kept point, by fate (2 inside, 4 candidate): {string.Join("/", holes)}; over 4.5 cm: {string.Join("/", holesFar)}");
            Debug.Log(sb.ToString());
        }

        public static bool Build(GameObject go, string dir, string id, Material[] cloths)
        {
            var anim = go.GetComponentInChildren<Animator>();
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
            if (anim == null || !anim.isHuman || smr == null) return false;
            var mesh = smr.sharedMesh;
            var root = anim.transform;
            Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
            Vector3 Local(Vector3 world) => root.InverseTransformPoint(world);
            var j = new Joints
            {
                Hips = Local(B(HumanBodyBones.Hips).position).y,
                Waist = Local(B(HumanBodyBones.Spine).position).y,
                Chest = Local((B(HumanBodyBones.Chest) ?? B(HumanBodyBones.Spine)).position).y,
                ChestTop = Local((B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest)).position).y,
                Neck = Local(B(HumanBodyBones.Neck).position).y,
                NeckTop = Local(B(HumanBodyBones.Head).position).y,
                ShoulderL = Local(B(HumanBodyBones.LeftUpperArm).position), ShoulderR = Local(B(HumanBodyBones.RightUpperArm).position),
                WristL = Local(B(HumanBodyBones.LeftHand).position), WristR = Local(B(HumanBodyBones.RightHand).position),
                NeckZ = Local(B(HumanBodyBones.Neck).position).z, HeadZ = Local(B(HumanBodyBones.Head).position).z,
                KneeL = Local(B(HumanBodyBones.LeftLowerLeg).position), KneeR = Local(B(HumanBodyBones.RightLowerLeg).position),
                AnkleL = Local(B(HumanBodyBones.LeftFoot).position), AnkleR = Local(B(HumanBodyBones.RightFoot).position),
            };
            j.Knee = (j.KneeL.y + j.KneeR.y) * 0.5f; j.Ankle = (j.AnkleL.y + j.AnkleR.y) * 0.5f;
            // the upper chest sits high on some rigs: the chest's top is a little under the neck
            j.ChestTop = Mathf.Min(j.ChestTop, j.Neck - 0.06f);

            // each bone's family: the nearest humanoid bone up its chain
            var fam = new Dictionary<Transform, (Fam, int)>();
            void Mark(HumanBodyBones b, Fam f, int side) { var t = B(b); if (t != null) fam[t] = (f, side); }
            Mark(HumanBodyBones.Hips, Fam.Torso, 0); Mark(HumanBodyBones.Spine, Fam.Torso, 0); Mark(HumanBodyBones.Chest, Fam.Torso, 0); Mark(HumanBodyBones.UpperChest, Fam.Torso, 0);
            Mark(HumanBodyBones.Neck, Fam.Neck, 0); Mark(HumanBodyBones.Head, Fam.Head, 0);
            foreach (var (s, side) in new[] { ("Left", -1), ("Right", 1) })
            {
                Mark(Parse(s + "Shoulder"), Fam.Shoulder, side); Mark(Parse(s + "UpperArm"), Fam.UpperArm, side); Mark(Parse(s + "LowerArm"), Fam.Forearm, side);
                Mark(Parse(s + "Hand"), Fam.Hand, side); Mark(Parse(s + "UpperLeg"), Fam.Thigh, side); Mark(Parse(s + "LowerLeg"), Fam.Shin, side);
                Mark(Parse(s + "Foot"), Fam.Foot, side); Mark(Parse(s + "Toes"), Fam.Foot, side);
                foreach (var f in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
                    foreach (var p in new[] { "Proximal", "Intermediate", "Distal" }) Mark(Parse(s + f + p), Fam.Finger, side);
            }
            (Fam, int) FamOf(Transform t)
            {
                for (var c = t; c != null; c = c.parent) if (fam.TryGetValue(c, out var f)) return f;
                return (Fam.None, 0);
            }
            var bones = smr.bones;
            var boneFam = bones.Select(b => b != null ? FamOf(b) : (Fam.None, 0)).ToArray();

            // the vertices at rest, in the body's frame; which are skin (no dye group in the body's mask)
            var pos = mesh.vertices; var nor = mesh.normals; var uv = mesh.uv; var bw = mesh.boneWeights;
            var toWorld = smr.transform.localToWorldMatrix;
            var dye = DyeMask(dir, smr);
            var bodySub = BodySubmesh(smr);
            var inBody = new bool[pos.Length];
            if (bodySub >= 0) foreach (var i in mesh.GetTriangles(bodySub)) inBody[i] = true;
            var V = new V[pos.Length];
            for (var i = 0; i < pos.Length; i++)
            {
                var (f, side) = i < bw.Length ? boneFam[bw[i].boneIndex0] : (Fam.None, 0);
                var p = Local(toWorld.MultiplyPoint3x4(pos[i]));
                var n = root.InverseTransformDirection(toWorld.MultiplyVector(nor[i])).normalized;
                var skin = !inBody[i] || dye == null || i >= uv.Length || Sum(dye, uv[i]) < 0.15f;
                V[i] = new V { P = p, N = n, F = f, Side = side != 0 ? side : (p.x < 0 ? -1 : 1), Skin = skin };
            }
            // a hood or a thick collar behind the neck: cloth more than 9.5 cm behind its axis (eight of the 79 bodies)
            j.Hood = V.Any(v => !v.Skin && Mathf.Abs(v.P.x) < 0.06f && v.P.y > j.Neck - 0.02f && v.P.y < j.Neck + 0.08f && j.NeckZ - v.P.z > 0.095f);
            // bare legs and arms: most of the lower shin's or the forearm's surface is skin
            float Share(Func<V, bool> where) { var all = V.Where(where).ToList(); return all.Count == 0 ? 0f : all.Count(v => v.Skin) / (float)all.Count; }
            var bareLegs = Share(v => v.F == Fam.Shin && v.P.y > j.Ankle + 0.1f && v.P.y < j.Knee - 0.05f) > 0.5f;
            var bareArms = Share(v => v.F == Fam.Forearm) > 0.5f;

            // the triangles a layer may use: the body's and the head's (the neck), never the hair's or the lashes'
            // (the head's own material is marked by its name: tools, a stethoscope, a helmet and glasses are drawn with one of their own)
            var tris = new List<int>(); var inHead = new bool[pos.Length];
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var mats = smr.sharedMaterials;
                var name = sub < mats.Length && mats[sub] != null ? mats[sub].name.ToLowerInvariant() : "";
                if (name.Contains("opacity") || name.Contains("hair") || name.Contains("lash") || name.Contains("eye")) continue;
                var part = mesh.GetTriangles(sub); tris.AddRange(part);
                if (name.EndsWith("_head")) foreach (var i in part) inHead[i] = !inBody[i];
            }
            var hair = HangingHair(tris, inHead, V, j);
            for (var t = tris.Count - 3; t >= 0; t -= 3) if (hair[tris[t]] || hair[tris[t + 1]] || hair[tris[t + 2]]) tris.RemoveRange(t, 3);
            j.WrapL = WrapCut(V, tris, hair, j, -1); j.WrapR = WrapCut(V, tris, hair, j, 1);
            var meshScale = Mathf.Max(1e-4f, smr.transform.lossyScale.y);
            var invRoot = Quaternion.Inverse(root.rotation);

            var keeps = new List<bool[]>();
            // the flank correctives (BodyCorrectives) the body's mesh has: the shells cut from it take them too
            var (flL, flR) = BodyCorrectives.ReadFor(AssetDatabase.GetAssetPath(mesh), pos.Length);
            using var ms = new MemoryStream();
            using (var gz = new GZipStream(ms, System.IO.Compression.CompressionLevel.Optimal, true))
            using (var w = new BinaryWriter(gz))
            {
                w.Write("RBL2".ToCharArray());
                var bp = mesh.bindposes;
                w.Write(bp.Length);
                foreach (var m in bp) for (var k = 0; k < 16; k++) w.Write(m[k]);
                w.Write(Defs.Length);
                var report = new List<string>(); var covers = new List<byte[]>(); var sources = new List<int[]>(); var sews = new List<(Vector2[] At, bool[] Own, float[] Rim)>();
                foreach (var def in Defs)
                {
                    var keep = new bool[pos.Length];
                    for (var i = 0; i < pos.Length; i++) keep[i] = !hair[i] && def.Keep(V[i], j);
                    keeps.Add(keep);
                    var kept = new List<int>();
                    // the border: a triangle the layer's line crosses is cut along it (each crossing edge halved against the layer's
                    // own rule), not dropped whole: whole triangles left necklines, cuffs and hems in stair-steps across the throat
                    // and the arms (T30, 2026-11-16)
                    var xPos = new List<Vector3>(pos); var xNor = new List<Vector3>(nor); var xBw = new List<BoneWeight>(bw); var xV = new List<V>(V); var xUv = new List<Vector2>(uv); var xOwn = new List<bool>(inBody);
                    var xL = flL != null ? new List<Vector3>(flL) : null; var xR = flR != null ? new List<Vector3>(flR) : null;
                    var cuts = new Dictionary<(int, int), int>();
                    int Cut(int a, int b)   // a kept, b not
                    {
                        if (cuts.TryGetValue((a, b), out var k)) return k;
                        float lo = 0f, hi = 1f;
                        for (var it = 0; it < 6; it++) { var m = 0.5f * (lo + hi); if (def.Keep(Mix(V[a], V[b], m), j)) lo = m; else hi = m; }
                        var t = lo;
                        k = xPos.Count;
                        xPos.Add(Vector3.Lerp(pos[a], pos[b], t)); xNor.Add(Vector3.Lerp(nor[a], nor[b], t).normalized); xBw.Add(MixWeights(bw[a], bw[b], t)); xV.Add(Mix(V[a], V[b], t)); xUv.Add(Vector2.Lerp(uv[a], uv[b], t)); xOwn.Add(inBody[a]);
                        if (xL != null && xR != null) { xL.Add(Vector3.Lerp(flL[a], flL[b], t)); xR.Add(Vector3.Lerp(flR[a], flR[b], t)); }
                        cuts[(a, b)] = k;
                        return k;
                    }
                    var lines = new Dictionary<(int, int, int, int), int>();
                    var strips = def.Strips?.Invoke(j) ?? Array.Empty<Strip>();
                    for (var e = 0; e < strips.Length; e++)
                    {
                        int CutAt(int a, int b, float t, int line)
                        {
                            if (lines.TryGetValue((a, b, line, e), out var k)) return k;
                            k = xPos.Count;
                            xPos.Add(Vector3.Lerp(xPos[a], xPos[b], t)); xNor.Add(Vector3.Lerp(xNor[a], xNor[b], t).normalized); xBw.Add(MixWeights(xBw[a], xBw[b], t)); xV.Add(Mix(xV[a], xV[b], t)); xUv.Add(Vector2.Lerp(xUv[a], xUv[b], t)); xOwn.Add(xOwn[a]);
                            if (xL != null && xR != null) { xL.Add(Vector3.Lerp(xL[a], xL[b], t)); xR.Add(Vector3.Lerp(xR[a], xR[b], t)); }
                            lines[(a, b, line, e)] = k;
                            return k;
                        }
                        for (var side = strips[e].X0 <= -Everywhere ? 1 : -1; side <= 1; side += 2)
                            for (var t = 0; t + 2 < tris.Count; t += 3)
                            {
                                if (!def.Of.Contains(V[tris[t]].F) && !def.Of.Contains(V[tris[t + 1]].F) && !def.Of.Contains(V[tris[t + 2]].F)) continue;
                                var part = Within(tris[t], tris[t + 1], tris[t + 2], strips[e], side, i => xV[i].P, CutAt);
                                if (part == null) continue;
                                for (var i = 1; i + 1 < part.Count; i++)
                                {
                                    var (p, q, r) = (xV[part[0]].P, xV[part[i]].P, xV[part[i + 1]].P);
                                    if (Vector3.Cross(q - p, r - p).magnitude < 1e-8f) continue;   // (a sliver of a corner on the line)
                                    kept.Add(part[0]); kept.Add(part[i]); kept.Add(part[i + 1]);
                                }
                            }
                    }
                    for (var t = 0; t + 2 < tris.Count && strips.Length == 0; t += 3)
                    {
                        int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                        var n = (keep[a] ? 1 : 0) + (keep[b] ? 1 : 0) + (keep[c] ? 1 : 0);
                        if (n == 3) { kept.Add(a); kept.Add(b); kept.Add(c); continue; }
                        if (n == 0) continue;
                        if (n == 1)
                        {
                            while (!keep[a]) (a, b, c) = (b, c, a);   // (turned, the winding kept)
                            var ab = Cut(a, b); var ac = Cut(a, c);
                            kept.Add(a); kept.Add(ab); kept.Add(ac);
                        }
                        else
                        {
                            while (keep[a]) (a, b, c) = (b, c, a);   // a is the one left out
                            var ba = Cut(b, a); var ca = Cut(c, a);
                            kept.Add(b); kept.Add(c); kept.Add(ca);
                            kept.Add(b); kept.Add(ca); kept.Add(ba);
                        }
                    }
                    WriteLayer(w, def, kept, xPos.ToArray(), xNor.ToArray(), xBw.ToArray(), xV.ToArray(), j, meshScale, xL?.ToArray(), xR?.ToArray(), out var nv, out var yMin, out var yMax, out var src, out var rim);
                    covers.Add(Cover(def, V, j, keep, tris, pos)); sources.Add(src); sews.Add((src.Select(i => xUv[i]).ToArray(), src.Select(i => xOwn[i]).ToArray(), rim));
                    report.Add($"{def.Id} {nv}");
                }
                // what each hides (after all that older readers read): of every point of the body its Cover, and of every point of the
                // layer the body's point it is a copy of (0xFFFF: one its border was cut at)
                w.Write("UND1".ToCharArray()); w.Write(pos.Length);
                for (var l = 0; l < Defs.Length; l++) { w.Write(covers[l]); w.Write(sources[l].Length); foreach (var i in sources[l]) w.Write((ushort)(i < pos.Length ? i : 0xFFFF)); }
                // what the cloth looks like (RbLayerSet.Sew, V214): the way from the mesh's rest to the body's frame in metres, and of every point of a layer where
                // it lies on the body's own photographed clothes, whether it does (the head has pictures of its own), and how far it is from the garment's edge
                w.Write("SEW1".ToCharArray());
                var o = Local(toWorld.MultiplyPoint3x4(Vector3.zero));
                foreach (var a in new[] { o, Local(toWorld.MultiplyPoint3x4(Vector3.right)) - o, Local(toWorld.MultiplyPoint3x4(Vector3.up)) - o, Local(toWorld.MultiplyPoint3x4(Vector3.forward)) - o }) { w.Write(a.x); w.Write(a.y); w.Write(a.z); }
                foreach (var (at, own, rim) in sews)
                {
                    w.Write(at.Length);
                    for (var i = 0; i < at.Length; i++)
                    {
                        w.Write((ushort)Mathf.Clamp(Mathf.RoundToInt((at[i].x + 1f) / 3f * 65535f), 0, 65535)); w.Write((ushort)Mathf.Clamp(Mathf.RoundToInt((at[i].y + 1f) / 3f * 65535f), 0, 65535));
                        w.Write((byte)(own[i] ? 1 : 0)); w.Write((byte)Mathf.Clamp(Mathf.RoundToInt(rim[i] / RbLayerSet.RimStep), 0, 255));
                    }
                }
                Debug.Log($"RocketboxLayers: {id}: {string.Join(", ", report)}; wraps {j.WrapL * 100f:0.0} and {j.WrapR * 100f:0.0} cm up; bare legs {bareLegs}, bare arms {bareArms}");
            }
            var outPath = $"{dir}/{id}_layers.bytes";
            File.WriteAllBytes(outPath, ms.ToArray());
            AssetDatabase.ImportAsset(outPath);
            var set = go.GetComponent<RbLayerSet>() ?? go.AddComponent<RbLayerSet>();
            set.Data = AssetDatabase.LoadAssetAtPath<TextAsset>(outPath);
            set.BareLegs = bareLegs; set.BareArms = bareArms;
            set.Fabrics = cloths;
            set.Built = RbLayerSet.Version;
            Skin(go, anim, smr, dir, id, keeps, flL, flR, V, j);
            return true;
        }

        private enum SkinPart : byte { None = 255, Torso = 0, ThighL, ThighR, UpperArmL, ForearmL, HandL, UpperArmR, ForearmR, HandR }

        /// <summary>The body's own skin where an arm meets it (<see cref="BodySkin"/>): the body's vertices told apart by
        /// the nearest bone (as the gate's MotionProbe tells them), one kept per cell (the torso and thighs every 2.5 cm,
        /// the hand every 2 cm, the forearm and the lower upper arm every 3 cm), each with its two strongest bones, the
        /// layers that cover it, and whether it is the hips' or thighs' side a resting hand hangs beside.</summary>
        /// <summary>The body's skin points filled in every this far (m) over its triangles, where no vertex stands within
        /// <see cref="FillGap"/>.</summary>
        private const float FillStep = 0.025f, FillGap = 0.02f;
        /// <summary>How far a forearm's or lower upper arm's vertex may stand from each point its cell keeps, and a hand's vertex out
        /// of its cell's point's tangent plane, before it is a skin point of its own (m): the resting give (ArmClearance.RestGive).
        /// (The drawn arm is flat between its vertices, so its deepest point in a body is one of them: where the arm meets the body
        /// obliquely the depth grows along the arm's own plane, and a vertex the cell's point stood for 0.35 cm off in that plane
        /// lay 0.32 cm deeper than it, C1, Business_Male_01, 2026-11-26.)</summary>
        private const float ArmStandOut = 0.0025f;
        /// <summary>The covered test's cell and reach (m): a surface over a point, facing its way, this near hides it.</summary>
        private const float CovCell = 0.04f, CovReach = 0.05f;

        /// <summary>A ray from <paramref name="o"/> along <paramref name="d"/> meets the triangle (either face), how far.</summary>
        private static bool RayHits(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float dist)
        {
            dist = 0f;
            var e1 = b - a; var e2 = c - a;
            var pv = Vector3.Cross(d, e2);
            var det = Vector3.Dot(e1, pv);
            if (Mathf.Abs(det) < 1e-10f) return false;
            var inv = 1f / det;
            var tv = o - a;
            var u = Vector3.Dot(tv, pv) * inv;
            if (u < 0f || u > 1f) return false;
            var qv = Vector3.Cross(tv, e1);
            var v = Vector3.Dot(d, qv) * inv;
            if (v < 0f || u + v > 1f) return false;
            dist = Vector3.Dot(e2, qv) * inv;
            return dist > 0f;
        }

        /// <summary>A triangle's own normal, turned to the side its corners' normals face (<paramref name="corners"/>, their sum):
        /// the face as it is drawn. A degenerate triangle takes its corners' normal.</summary>
        private static Vector3 FaceNormal(Vector3 a, Vector3 b, Vector3 c, Vector3 corners)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return corners.normalized;
            return (Vector3.Dot(n, corners) < 0f ? -n : n).normalized;
        }

        private static BoneWeight BlendWeights(BoneWeight a, float wa, BoneWeight b, float wb, BoneWeight c, float wc)
        {
            var acc = new Dictionary<int, float>();
            void Add(int i, float w) { if (w > 0f) acc[i] = (acc.TryGetValue(i, out var x) ? x : 0f) + w; }
            foreach (var (x, s) in new[] { (a, wa), (b, wb), (c, wc) })
            {
                Add(x.boneIndex0, x.weight0 * s); Add(x.boneIndex1, x.weight1 * s); Add(x.boneIndex2, x.weight2 * s); Add(x.boneIndex3, x.weight3 * s);
            }
            var top = acc.OrderByDescending(kv => kv.Value).Take(4).ToList();
            var sum = top.Sum(kv => kv.Value);
            if (sum <= 0f) return a;
            var r = new BoneWeight();
            if (top.Count > 0) { r.boneIndex0 = top[0].Key; r.weight0 = top[0].Value / sum; }
            if (top.Count > 1) { r.boneIndex1 = top[1].Key; r.weight1 = top[1].Value / sum; }
            if (top.Count > 2) { r.boneIndex2 = top[2].Key; r.weight2 = top[2].Value / sum; }
            if (top.Count > 3) { r.boneIndex3 = top[3].Key; r.weight3 = top[3].Value / sum; }
            return r;
        }

        private static void Skin(GameObject go, Animator anim, SkinnedMeshRenderer smr, string dir, string id, List<bool[]> keeps, Vector3[] flL, Vector3[] flR, V[] still, Joints joints)
        {
            var mesh = smr.sharedMesh;
            var root = anim.transform;
            var boneSrc = anim;   // whose bones the segments are taken from (a posed copy while the parts are told apart)
            Transform B(HumanBodyBones b) => boneSrc.GetBoneTransform(b);
            var pos = mesh.vertices; var nor = mesh.normals; var bw = mesh.boneWeights; var bp = mesh.bindposes;
            var bones = smr.bones;
            if (bw.Length != pos.Length || bones.Length > 255) { Debug.LogWarning($"RocketboxLayers: {id}: no skin points (weights {bw.Length}, bones {bones.Length})"); return; }
            // the vertices as posed now (the prefab at its bind pose), in the world
            var world = new Vector3[pos.Length];
            for (var i = 0; i < pos.Length; i++)
            {
                var b = bw[i];
                var m = bones[b.boneIndex0].localToWorldMatrix * bp[b.boneIndex0];
                world[i] = m.MultiplyPoint3x4(pos[i]);
            }
            // the body's big triangles filled in: a coarse body's vertices stand 3-6 cm apart on the hips, the thighs and the
            // torso's side, and a hand or a forearm resting over a triangle's middle lay 1.7-1.9 cm under its skin while the
            // game's nearest point, 4.4 cm off, read it outside (C1, 2026-11-08). Points every FillStep over each of the body's
            // triangles where no vertex stands within FillGap, skinned by its corners' weights (kept only on the torso and the
            // thighs, below)
            var n0 = pos.Length;
            var fillOf = new List<(int A, int B, int C, float U, float V, float W)>();
            {
                var matsF = smr.sharedMaterials;
                var vcell = new Dictionary<(int, int, int), List<int>>();
                (int, int, int) VC(Vector3 q) => (Mathf.FloorToInt(q.x / FillGap), Mathf.FloorToInt(q.y / FillGap), Mathf.FloorToInt(q.z / FillGap));
                for (var i = 0; i < n0; i++) { var k = VC(world[i]); if (!vcell.TryGetValue(k, out var l)) vcell[k] = l = new List<int>(); l.Add(i); }
                bool Near(Vector3 q)
                {
                    var c = VC(q);
                    for (var dx = -1; dx <= 1; dx++) for (var dy = -1; dy <= 1; dy++) for (var dz = -1; dz <= 1; dz++)
                        if (vcell.TryGetValue((c.Item1 + dx, c.Item2 + dy, c.Item3 + dz), out var l))
                            foreach (var v in l) if ((world[v] - q).sqrMagnitude < FillGap * FillGap) return true;
                    return false;
                }
                var made = new HashSet<(int, int, int)>();
                var fillAt = new List<Vector3>();
                for (var sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var name = sub < matsF.Length && matsF[sub] != null ? matsF[sub].name.ToLowerInvariant() : "";
                    if (name.Contains("opacity") || name.Contains("hair") || name.Contains("lash") || name.Contains("eye")) continue;
                    var tris = mesh.GetTriangles(sub);
                    for (var t = 0; t + 2 < tris.Length; t += 3)
                    {
                        int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                        var len = Mathf.Max((world[a] - world[b]).magnitude, Mathf.Max((world[b] - world[c]).magnitude, (world[c] - world[a]).magnitude));
                        if (len <= FillStep * 1.5f) continue;
                        var n = Mathf.CeilToInt(len / FillStep);
                        for (var iu = 0; iu <= n; iu++)
                            for (var iv = 0; iv <= n - iu; iv++)
                            {
                                var iw = n - iu - iv;
                                if ((iu == n) || (iv == n) || (iw == n)) continue;   // (the corners are the vertices)
                                float u = iu / (float)n, v = iv / (float)n, w = iw / (float)n;
                                var q = world[a] * u + world[b] * v + world[c] * w;
                                var key = (Mathf.RoundToInt(q.x * 1000f), Mathf.RoundToInt(q.y * 1000f), Mathf.RoundToInt(q.z * 1000f));
                                if (made.Contains(key) || Near(q)) continue;
                                made.Add(key);
                                fillOf.Add((a, b, c, u, v, w)); fillAt.Add(q);
                            }
                    }
                }
                if (fillOf.Count > 0)
                {
                    var n1 = n0 + fillOf.Count;
                    Array.Resize(ref pos, n1); Array.Resize(ref nor, n1); Array.Resize(ref bw, n1); Array.Resize(ref world, n1);
                    var keepsX = new List<bool[]>();
                    foreach (var kp in keeps) { var x = new bool[n1]; Array.Copy(kp, x, Mathf.Min(kp.Length, n0)); keepsX.Add(x); }
                    Vector3[] flLx = flL != null ? new Vector3[n1] : null, flRx = flR != null ? new Vector3[n1] : null;
                    if (flLx != null) Array.Copy(flL, flLx, Mathf.Min(flL.Length, n0));
                    if (flRx != null) Array.Copy(flR, flRx, Mathf.Min(flR.Length, n0));
                    for (var k = 0; k < fillOf.Count; k++)
                    {
                        var (a, b, c, u, v, w) = fillOf[k];
                        var i = n0 + k;
                        // on the triangle as it is drawn, facing as its face does: the gate's C1 and A4 read the drawn (flat)
                        // triangles since 2026-11-18. On the curved surface the corners' normals make (Phong, set for the gate's
                        // vertex planes on 2026-11-08) the filled points of the coarse hips and flanks stood 0.5-0.9 cm (p50) and
                        // up to 1.0-1.75 cm (p90) outside the drawn surface, and the arm clearance held forearms, hands and
                        // elbows off a surface that is not there (docs/MOTION_ROOT_CAUSE.md §12, 2026-11-26)
                        pos[i] = pos[a] * u + pos[b] * v + pos[c] * w;
                        nor[i] = FaceNormal(pos[a], pos[b], pos[c], nor[a] + nor[b] + nor[c]);
                        bw[i] = BlendWeights(bw[a], u, bw[b], v, bw[c], w);
                        world[i] = (bones[bw[i].boneIndex0].localToWorldMatrix * bp[bw[i].boneIndex0]).MultiplyPoint3x4(pos[i]);
                        foreach (var x in keepsX) x[i] = (x[a] ? 1 : 0) + (x[b] ? 1 : 0) + (x[c] ? 1 : 0) >= 2;
                        if (flLx != null) flLx[i] = flL[a] * u + flL[b] * v + flL[c] * w;
                        if (flRx != null) flRx[i] = flR[a] * u + flR[b] * v + flR[c] * w;
                    }
                    keeps = keepsX; flL = flLx; flR = flRx;
                }
            }
            // the parts told apart where the gate tells them apart (MotionProbe.Calibrate): in the Humanoid's neutral pose,
            // every muscle at 0, the arms down by the body. In the bind pose the arms stand out and the chest's side under
            // them lies nearer the upper arm's line than the spine's: it was left out with the upper arm's top, and arms
            // went 2-4 cm into it unseen, the game's nearest point 4-7 cm off (2026-11-06). The points keep their bind-pose
            // places (world); only which part each is comes from the neutral pose (lp, ln).
            var lp = world; Vector3[] ln = null;
            // (on a copy: posing the person itself and setting it back left float-noise overrides on 88 bones' rotations in
            // the prefabs, 2026-11-06)
            GameObject copy = null;
            if (anim.avatar != null && anim.avatar.isHuman)
            {
                copy = UnityEngine.Object.Instantiate(go);
                copy.hideFlags = HideFlags.HideAndDontSave;
                var cAnim = copy.GetComponentInChildren<Animator>();
                var cSmr = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.sharedMesh == mesh);
                if (cAnim != null && cSmr != null)
                {
                    var hp = new HumanPoseHandler(cAnim.avatar, cAnim.transform);
                    var hpose = new HumanPose();
                    hp.GetHumanPose(ref hpose);
                    for (var k = 0; k < hpose.muscles.Length; k++) hpose.muscles[k] = 0f;
                    hp.SetHumanPose(ref hpose);
                    var baked = new Mesh();
                    cSmr.BakeMesh(baked, true);
                    var l2w = Matrix4x4.TRS(cSmr.transform.position, cSmr.transform.rotation, Vector3.one);
                    lp = baked.vertices; ln = baked.normals;
                    for (var k = 0; k < lp.Length; k++) lp[k] = l2w.MultiplyPoint3x4(lp[k]);
                    if (ln != null && ln.Length == lp.Length) for (var k = 0; k < ln.Length; k++) ln[k] = cSmr.transform.rotation * ln[k]; else ln = null;
                    UnityEngine.Object.DestroyImmediate(baked);
                    hp.Dispose();
                    // (the filled points where their corners are, posed)
                    if (lp.Length == n0 && world.Length > n0)
                    {
                        var lpx = new Vector3[world.Length]; Array.Copy(lp, lpx, n0);
                        var lnx = ln != null ? new Vector3[world.Length] : null; if (lnx != null) Array.Copy(ln, lnx, n0);
                        for (var k = 0; k < fillOf.Count; k++)
                        {
                            var (a, b, c, u, v, w) = fillOf[k];
                            lpx[n0 + k] = lp[a] * u + lp[b] * v + lp[c] * w;
                            if (lnx != null) lnx[n0 + k] = FaceNormal(lp[a], lp[b], lp[c], ln[a] + ln[b] + ln[c]);
                        }
                        lp = lpx; ln = lnx;
                    }
                    if (lp.Length != world.Length) { lp = world; ln = null; }
                    else boneSrc = cAnim;
                }
            }
            // the segments the gate tells the parts apart by (MotionProbe.Segments)
            var segs = new List<(Vector3 A, Vector3 Bp, SkinPart P)>();
            void Seg(HumanBodyBones a, HumanBodyBones b, SkinPart p) { var ta = B(a); var tb = B(b); if (ta != null && tb != null) segs.Add((ta.position, tb.position, p)); }
            void Tip(HumanBodyBones a, HumanBodyBones from, float len, SkinPart p) { var ta = B(a); var tf = B(from); if (ta != null && tf != null) segs.Add((ta.position, ta.position + (ta.position - tf.position).normalized * len, p)); }
            Seg(HumanBodyBones.Hips, HumanBodyBones.Spine, SkinPart.Torso);
            Seg(HumanBodyBones.Spine, HumanBodyBones.Chest, SkinPart.Torso);
            if (B(HumanBodyBones.UpperChest) != null) { Seg(HumanBodyBones.Chest, HumanBodyBones.UpperChest, SkinPart.Torso); Seg(HumanBodyBones.UpperChest, HumanBodyBones.Neck, SkinPart.Torso); }
            else Seg(HumanBodyBones.Chest, HumanBodyBones.Neck, SkinPart.Torso);
            var spine = segs.Count;   // the segments before this are the spine's (the torso's own axis)
            Seg(HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, SkinPart.Torso);
            Seg(HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, SkinPart.Torso);
            Seg(HumanBodyBones.Neck, HumanBodyBones.Head, SkinPart.None);
            if (B(HumanBodyBones.Head) != null) segs.Add((B(HumanBodyBones.Head).position, B(HumanBodyBones.Head).position + Vector3.up * 0.18f, SkinPart.None));
            Seg(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, SkinPart.UpperArmL);
            Seg(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, SkinPart.UpperArmR);
            Seg(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, SkinPart.ForearmL);
            Seg(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, SkinPart.ForearmR);
            Tip(HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, 0.17f, SkinPart.HandL);
            Tip(HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, 0.17f, SkinPart.HandR);
            Seg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, SkinPart.ThighL);
            Seg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, SkinPart.ThighR);
            Seg(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, SkinPart.None);
            Seg(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, SkinPart.None);
            Seg(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, SkinPart.None);
            Seg(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, SkinPart.None);
            static float Along(Vector3 p, Vector3 a, Vector3 b, out float t)
            {
                var ab = b - a;
                t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
                return Vector3.Distance(p, a + ab * t);
            }
            // the triangles of the body (and head) only: never the hair's, the lashes', the eyes'
            var use = new bool[pos.Length];
            var mats = smr.sharedMaterials;
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var name = sub < mats.Length && mats[sub] != null ? mats[sub].name.ToLowerInvariant() : "";
                if (name.Contains("opacity") || name.Contains("hair") || name.Contains("lash") || name.Contains("eye")) continue;
                foreach (var i in mesh.GetTriangles(sub)) use[i] = true;
            }
            for (var i = n0; i < use.Length; i++) use[i] = true;   // (the filled points: of the body's triangles only)
            var hipsY = root.InverseTransformPoint(anim.GetBoneTransform(HumanBodyBones.Hips).position).y;   // (the bind pose's, not the copy's)
            // the body's triangles by cell, and its vertices' facings, for the covered test (below)
            var wnor = new Vector3[pos.Length];
            for (var i = 0; i < pos.Length; i++) { var b = bw[i]; wnor[i] = (bones[b.boneIndex0].localToWorldMatrix * bp[b.boneIndex0]).MultiplyVector(nor[i]).normalized; }
            var covTris = new List<int>();
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var name = sub < mats.Length && mats[sub] != null ? mats[sub].name.ToLowerInvariant() : "";
                if (name.Contains("opacity") || name.Contains("hair") || name.Contains("lash") || name.Contains("eye")) continue;
                covTris.AddRange(mesh.GetTriangles(sub));
            }
            var covGrid = new Dictionary<(int, int, int), List<int>>();
            (int, int, int) CovCellOf(Vector3 q) => (Mathf.FloorToInt(q.x / CovCell), Mathf.FloorToInt(q.y / CovCell), Mathf.FloorToInt(q.z / CovCell));
            for (var t = 0; t + 2 < covTris.Count; t += 3)
            {
                Vector3 a = world[covTris[t]], b = world[covTris[t + 1]], c = world[covTris[t + 2]];
                var lo = Vector3.Min(a, Vector3.Min(b, c)) - Vector3.one * 0.01f; var hi = Vector3.Max(a, Vector3.Max(b, c)) + Vector3.one * 0.01f;
                var cl = CovCellOf(lo); var ch = CovCellOf(hi);
                for (var x = cl.Item1; x <= ch.Item1; x++) for (var y = cl.Item2; y <= ch.Item2; y++) for (var z = cl.Item3; z <= ch.Item3; z++)
                {
                    if (!covGrid.TryGetValue((x, y, z), out var l)) covGrid[(x, y, z)] = l = new List<int>();
                    l.Add(t);
                }
            }
            var covSeen = new HashSet<int>();
            // a point of the torso or a thigh with another surface over it, facing the same way, within CovReach: the skin
            // under a garment of the body's own mesh (a skirt's, a coat's, trousers' over the legs). The game's skin is the
            // outer one, as the gate's is: kept, the hidden skin's points lay nearer a hand pressed 0.9-1.4 cm into the
            // garment than the garment's own, and read it outside (C1, 2026-11-08)
            bool Covered(int i)
            {
                var n = wnor[i];
                if (n.sqrMagnitude < 0.5f) return false;
                var o = world[i] + n * 0.003f;
                covSeen.Clear();
                for (var step = 0f; step <= CovReach + 1e-4f; step += CovCell * 0.5f)
                {
                    if (!covGrid.TryGetValue(CovCellOf(o + n * step), out var l)) continue;
                    foreach (var t in l)
                    {
                        if (!covSeen.Add(t)) continue;
                        int ia = covTris[t], ib = covTris[t + 1], ic = covTris[t + 2];
                        if (ia == i || ib == i || ic == i) continue;
                        var fn = wnor[ia] + wnor[ib] + wnor[ic];
                        if (Vector3.Dot(fn, n) < 0.5f * fn.magnitude) continue;   // (the other thigh, an arm: facing back)
                        if (RayHits(o, n, world[ia], world[ib], world[ic], out var dist) && dist <= CovReach) return true;
                    }
                }
                return false;
            }
            var cells = new Dictionary<(int, int, int, SkinPart), (int I, float D)>();
            var armCell = new List<(int I, (int, int, int, SkinPart) Key)>();
            var inner = 0;
            // the bones under each arm's upper arm, forearm and hand (the original's: the skin's weights name them)
            HashSet<Transform> Under(HumanBodyBones hb) { var set = new HashSet<Transform>(); var t = anim.GetBoneTransform(hb); if (t != null) foreach (var c in t.GetComponentsInChildren<Transform>(true)) set.Add(c); return set; }
            var armUL = Under(HumanBodyBones.LeftUpperArm); var armFL = Under(HumanBodyBones.LeftLowerArm); var armHL = Under(HumanBodyBones.LeftHand);
            var armUR = Under(HumanBodyBones.RightUpperArm); var armFR = Under(HumanBodyBones.RightLowerArm); var armHR = Under(HumanBodyBones.RightHand);
            float WeightUnder(int v, HashSet<Transform> set)
            {
                var b = bw[v]; var sum = 0f;
                if (b.boneIndex0 < bones.Length && set.Contains(bones[b.boneIndex0])) sum += b.weight0;
                if (b.boneIndex1 < bones.Length && set.Contains(bones[b.boneIndex1])) sum += b.weight1;
                if (b.boneIndex2 < bones.Length && set.Contains(bones[b.boneIndex2])) sum += b.weight2;
                if (b.boneIndex3 < bones.Length && set.Contains(bones[b.boneIndex3])) sum += b.weight3;
                return sum;
            }
            var relabelled = 0;
            // (for SKIN_DIAG only: each vertex's fate, 0 not the body's, 1 no part, 2 a garment's inside, 3 the upper arm's
            // high part, 4 a candidate; and its part)
            var fate = new byte[pos.Length]; var partOf = new SkinPart[pos.Length];
            for (var i = 0; i < partOf.Length; i++) partOf[i] = SkinPart.None;
            for (var i = 0; i < pos.Length; i++)
            {
                if (!use[i]) continue;
                fate[i] = 1;
                var best = float.MaxValue; var part = SkinPart.None; var along = 0f; var axis = Vector3.zero;
                foreach (var (a, b, p) in segs)
                {
                    var d = Along(lp[i], a, b, out var t);
                    if (d < best) { best = d; part = p; along = t; axis = a + (b - a) * t; }
                }
                if (part == SkinPart.None) continue;
                if (i >= n0 && !(part is SkinPart.Torso or SkinPart.ThighL or SkinPart.ThighR)) continue;   // (filled: the body's only)
                // an arm's point only if the arm moves it: by place alone, the jacket's side at the waist lay nearer the upper
                // arm's line than the spine's and was taken for the arm's inner side, though the spine moves it; the arm was
                // pushed out of the chest to clear it, and it stayed where it was (the broad men's arms held 21-25° off the
                // vertical, A1, 2026-11-08): a point whose arm bones weigh under half is the torso's
                if (i < n0 && part is SkinPart.UpperArmL or SkinPart.ForearmL or SkinPart.HandL or SkinPart.UpperArmR or SkinPart.ForearmR or SkinPart.HandR)
                {
                    var left = part is SkinPart.UpperArmL or SkinPart.ForearmL or SkinPart.HandL;
                    var wU = WeightUnder(i, left ? armUL : armUR); var wF = WeightUnder(i, left ? armFL : armFR); var wH = WeightUnder(i, left ? armHL : armHR);
                    var byWeight = wH >= 0.5f ? (left ? SkinPart.HandL : SkinPart.HandR) : wF >= 0.5f ? (left ? SkinPart.ForearmL : SkinPart.ForearmR) : wU >= 0.5f ? (left ? SkinPart.UpperArmL : SkinPart.UpperArmR) : SkinPart.Torso;
                    // (a deeper part by place than by weight is kept by place: the elbow's and wrist's seams; only a point the arm
                    // does not move at all is given back to the torso)
                    if (byWeight == SkinPart.Torso) { part = SkinPart.Torso; relabelled++; }
                    // (points far off the arm's bone were left out as webbing, 2026-11-09: they were the bulky sleeves' and elbows'
                    // own surface, fully the arm's, and the arms sank 2-4 cm into the chest, C1 0 -> 112 on seven men: kept)
                }
                partOf[i] = part; fate[i] = 2;
                // the body's surface faces away from its bones: a vertex whose normal faces its bone's axis is a garment's
                // inside (a jacket's lining at the hem, a turned-up cuff), and a hand by it read as outside the body while
                // 4-5 cm into the thigh (2026-11-06)
                if (part is SkinPart.Torso or SkinPart.ThighL or SkinPart.ThighR)
                {
                    var bw0 = bw[i];
                    var n = ln != null ? ln[i].normalized : (bones[bw0.boneIndex0].localToWorldMatrix * bp[bw0.boneIndex0]).MultiplyVector(nor[i]).normalized;
                    // the torso faces away from its spine (from the shoulder's segment, the chest's side under the arm read as
                    // facing in and was left out: arms went 2-3 cm into it unseen, 2026-11-06)
                    if (part == SkinPart.Torso)
                    {
                        var bd = float.MaxValue;
                        for (var k = 0; k < spine; k++)
                        {
                            var dd = Along(lp[i], segs[k].A, segs[k].Bp, out var tt);
                            if (dd < bd) { bd = dd; axis = segs[k].A + (segs[k].Bp - segs[k].A) * tt; }
                        }
                    }
                    var away = lp[i] - axis;
                    if (away.sqrMagnitude > 1e-6f && Vector3.Dot(n, away.normalized) < -0.2f) { inner++; continue; }
                }
                // the upper arm's third nearest the elbow (against the waist a gap shows; higher, the arm rests on the side of
                // the chest, a contact the soft tissue of both takes, hidden in the crease: docs/PEOPLE_MOTION.md C1)
                // (from 0.6, a little above the gate's 0.65: the game's sampled points missed the band's top edge, which the
                // gate saw 1.6-3 cm into the chest's side while walking and gesturing, 2026-11-06)
                if (part is SkinPart.Torso or SkinPart.ThighL or SkinPart.ThighR && Covered(i)) { fate[i] = 5; continue; }
                fate[i] = 3;
                if ((part == SkinPart.UpperArmL || part == SkinPart.UpperArmR) && along < 0.6f) continue;
                fate[i] = 4;
                // (the arms every 1.8 cm: at 3 cm a forearm's inner side between two points lay 1.7 cm into the hip while the
                // nearest point read 1.9 cm out of it, C1, 2026-11-07)
                // (the hands every 1.2 cm: at 2 cm, with the thighs' skin filled in, resting hands held 2 mm off it by their points
                // lay 0.8-1.1 cm into it at fingers between them, C1, 2026-11-08)
                var cell = part switch { SkinPart.HandL or SkinPart.HandR => 0.012f, SkinPart.Torso or SkinPart.ThighL or SkinPart.ThighR => 0.025f, _ => 0.018f };
                // the torso's and thighs' sides, where the arms and hands rest, every 1.5 cm (with the side panels thin under
                // the arms, arms rest on the body itself, and points 3-6 cm apart missed them 2 cm into it, C1, 2026-11-06)
                if (part is SkinPart.Torso or SkinPart.ThighL or SkinPart.ThighR)
                {
                    var nb = root.InverseTransformDirection((bones[bw[i].boneIndex0].localToWorldMatrix * bp[bw[i].boneIndex0]).MultiplyVector(nor[i])).normalized;
                    if (BodySkin.SideShare(nb.x) > 0.3f || Mathf.Abs(nb.x) > 0.45f) cell = 0.015f;
                    // and the tops of what the hips carry (a pouch's, a tool belt's, facing up under a hanging forearm): at 2.5 cm
                    // the game's points there missed a forearm 2 cm into a pouch's top, read from the thigh's side as outside, C1,
                    // 2026-11-07
                    var yLow = root.InverseTransformPoint(world[i]).y;
                    if (nb.y > 0.6f && yLow < hipsY + 0.3f && yLow > hipsY - 0.15f) cell = 0.015f;
                }
                var q = world[i] / cell;
                var key = (Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y), Mathf.FloorToInt(q.z), part);
                var centre = new Vector3(key.Item1 + 0.5f, key.Item2 + 0.5f, key.Item3 + 0.5f) * cell;
                var dc = (world[i] - centre).sqrMagnitude;
                if (!cells.TryGetValue(key, out var have) || dc < have.D) cells[key] = (i, dc);
                if (part is not (SkinPart.Torso or SkinPart.ThighL or SkinPart.ThighR)) armCell.Add((i, key));
            }
            // an arm's vertex that stands out of its cell's point's tangent plane by more than the resting give (a seam, a hem, a
            // fold of the sleeve) is a point of its own: it touches first. One point a cell, nearest the cell's centre, left them
            // out, and a resting arm held at contact by its points pressed them in (a sleeve's seam 0.65 cm from its cell's point
            // and 0.6 cm out of its plane lay 0.35-0.58 cm into the chest's side all through the talk, C1, Female_Adult_01,
            // 2026-11-26)
            // (and the forearm's and the lower upper arm's every vertex further than the resting give from each point its cell keeps,
            // in any direction: where the arm meets the hip obliquely the depth grows along the arm's own plane, 0.9 cm a centimetre
            // at 67°, and one point a cell, nearest its centre, read a forearm 0.31 cm in while its vertex 0.35 cm off in that plane
            // lay 0.63 cm in, C1, Business_Male_01, eleven resting states, 2026-11-26)
            var standOut = new List<(int I, SkinPart Part)>();
            var keptIn = new Dictionary<(int, int, int, SkinPart), List<int>>();
            foreach (var (i, key) in armCell)
            {
                var r0 = cells[key].I;
                if (r0 == i) continue;
                var hand = key.Item4 is SkinPart.HandL or SkinPart.HandR;
                if (hand ? Vector3.Dot(world[i] - world[r0], wnor[r0]) <= ArmStandOut : (world[i] - world[r0]).sqrMagnitude <= ArmStandOut * ArmStandOut) continue;
                if (!keptIn.TryGetValue(key, out var kept)) keptIn[key] = kept = new List<int> { r0 };
                var near = false;
                if (!hand) foreach (var j in kept) if ((world[j] - world[i]).sqrMagnitude <= ArmStandOut * ArmStandOut) { near = true; break; }
                // (a seam's split vertices once)
                if (!near) foreach (var (j, _) in standOut) if ((world[j] - world[i]).sqrMagnitude < 1e-6f) { near = true; break; }
                if (near) continue;
                kept.Add(i);
                standOut.Add((i, key.Item4));
            }
            // each vertex's foot as the gate tells it (MotionProbe: the nearest of its segments in the neutral pose, the foot's
            // being the foot to the toes and on 7 cm past them): the soles' points are chosen from these, as the gate's are
            // (by the vertex's own bone the right foot's ball stood 3-5 cm from the gate's along the ground, at the sole's
            // other edge, and was held while the gate's slid, W1/W2, 2026-11-06)
            var footOf = new byte[world.Length];
            {
                var footSegs = new List<(Vector3 A, Vector3 Bp, byte F)>();
                void FS(HumanBodyBones x, HumanBodyBones y, byte t) { var tx = B(x); var ty = B(y); if (tx != null && ty != null) footSegs.Add((tx.position, ty.position, t)); }
                void FT(HumanBodyBones x, HumanBodyBones from, float len, byte t) { var tx = B(x); var tf = B(from); if (tx != null && tf != null) footSegs.Add((tx.position, tx.position + (tx.position - tf.position).normalized * len, t)); }
                FS(HumanBodyBones.Hips, HumanBodyBones.Spine, 0); FS(HumanBodyBones.Spine, HumanBodyBones.Chest, 0);
                if (B(HumanBodyBones.UpperChest) != null) { FS(HumanBodyBones.Chest, HumanBodyBones.UpperChest, 0); FS(HumanBodyBones.UpperChest, HumanBodyBones.Neck, 0); }
                else FS(HumanBodyBones.Chest, HumanBodyBones.Neck, 0);
                FS(HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, 0); FS(HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, 0);
                FS(HumanBodyBones.Neck, HumanBodyBones.Head, 0);
                if (B(HumanBodyBones.Head) != null) footSegs.Add((B(HumanBodyBones.Head).position, B(HumanBodyBones.Head).position + Vector3.up * 0.18f, 0));
                FS(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 0); FS(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 0);
                FS(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0); FS(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0);
                FT(HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, 0.17f, 0); FT(HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, 0.17f, 0);
                FS(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0); FS(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0);
                FS(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0); FS(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0);
                FS(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, 1); FS(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 2);
                FT(HumanBodyBones.LeftToes, HumanBodyBones.LeftFoot, 0.07f, 1); FT(HumanBodyBones.RightToes, HumanBodyBones.RightFoot, 0.07f, 2);
                for (var i = 0; i < world.Length; i++)
                {
                    var fbd = float.MaxValue; byte fpart = 0;
                    foreach (var (sa, sb, sf) in footSegs) { var sd = Along(lp[i], sa, sb, out _); if (sd < fbd) { fbd = sd; fpart = sf; } }
                    footOf[i] = fpart;
                }
            }
            // the drawn body (RBS6): the torso's and thighs' own triangles. Each mesh vertex is filed by the bones its skin moves with:
            // its skin weights summed per part (the torso, each thigh, each upper arm, forearm and hand, the rest); it is the body's when
            // the torso or a thigh holds the most weight, and ties within 1e-6 that include a body part go to the body. A triangle is the
            // body's when its three corners are, so the runtime reads an arm's depth from the drawn surface, not from points sampled off it
            var gateBody = new bool[n0];
            int PartOf(string n) { n = n.Replace("Bip01 ", "");
                if (n is "Pelvis" or "Spine" or "Spine1" or "Spine2" or "L Clavicle" or "R Clavicle") return 0;
                if (n.StartsWith("L Thigh")) return 1; if (n.StartsWith("R Thigh")) return 2;
                if (n.StartsWith("L UpperArm")) return 3; if (n.StartsWith("L Forearm")) return 4; if (n.StartsWith("L Hand") || n.StartsWith("L Finger")) return 5;
                if (n.StartsWith("R UpperArm")) return 6; if (n.StartsWith("R Forearm")) return 7; if (n.StartsWith("R Hand") || n.StartsWith("R Finger")) return 8;
                return 9; }
            var bpart = bones.Select(t => t != null ? PartOf(t.name) : 9).ToArray();
            for (var i = 0; i < n0; i++)
            {
                var s = new float[10]; var x = bw[i];
                s[bpart[x.boneIndex0]] += x.weight0; s[bpart[x.boneIndex1]] += x.weight1; s[bpart[x.boneIndex2]] += x.weight2; s[bpart[x.boneIndex3]] += x.weight3;
                var best = 0; for (var k = 1; k < 10; k++) if (s[k] > s[best]) best = k;
                gateBody[i] = best <= 2 || s[best] - s[0] <= 1e-6f || s[best] - s[1] <= 1e-6f || s[best] - s[2] <= 1e-6f;
            }
            boneSrc = anim;
            if (copy != null) UnityEngine.Object.DestroyImmediate(copy);
            var byPart = new List<int>[9];
            for (var p = 0; p < 9; p++) byPart[p] = new List<int>();
            foreach (var (key, (i, _)) in cells) byPart[(int)key.Item4].Add(i);
            foreach (var (i, part) in standOut) byPart[(int)part].Add(i);
            if (System.Environment.GetEnvironmentVariable("SKIN_DIAG") is { Length: > 0 } diag) SkinDiag(diag, id, lp, use, fate, partOf, byPart, cells.Count);
            for (var p = 0; p < 9; p++) byPart[p].Sort();
            var female = mats.Any(m => m != null && m.name.ToLowerInvariant().TrimStart('s').StartsWith("f") && m.name.ToLowerInvariant().EndsWith("_body"));

            using var ms = new MemoryStream();
            var drawnLog = "";
            using (var gz = new GZipStream(ms, System.IO.Compression.CompressionLevel.Optimal, true))
            using (var w = new BinaryWriter(gz))
            {
                w.Write("RBS8".ToCharArray());
                w.Write(Defs.Length);
                foreach (var def in Defs) { w.Write(def.Id); w.Write((byte)(def.ThinSides ? 1 : 0)); }
                for (var p = 0; p < 9; p++) w.Write(byPart[p].Count);
                for (var p = 0; p < 9; p++)
                    foreach (var i in byPart[p])
                    {
                        var b = bw[i];
                        // every bone that moves it, as the GPU skins it (RBS4): the two strongest first, then the rest (with only
                        // the two, a hip's point weighted to the pelvis, a thigh and the spine stood 2.5 cm off the skin, and a
                        // forearm went 0.5-1 cm into the hip unseen, C1, 2026-11-07)
                        int b0 = b.boneIndex0, b1 = b.weight1 > 0f ? b.boneIndex1 : b.boneIndex0;
                        var sum = b.weight0 + b.weight1 + b.weight2 + b.weight3;
                        if (sum <= 0f) sum = 1f;
                        var w0 = b.weight0 / sum; var w1 = b.weight1 > 0f ? b.weight1 / sum : 0f;
                        w.Write((byte)b0); w.Write((byte)b1); w.Write(w0); w.Write(w1);
                        var extra = new System.Collections.Generic.List<(int B, float W)>();
                        if (b.weight2 > 0.001f) extra.Add((b.boneIndex2, b.weight2 / sum));
                        if (b.weight3 > 0.001f) extra.Add((b.boneIndex3, b.weight3 / sum));
                        void Put(Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
                        Put(bp[b0].MultiplyPoint3x4(pos[i])); Put(bp[b0].MultiplyVector(nor[i]).normalized);
                        Put(bp[b1].MultiplyPoint3x4(pos[i])); Put(bp[b1].MultiplyVector(nor[i]).normalized);
                        w.Write((byte)extra.Count);
                        foreach (var (xb, xw) in extra) { w.Write((byte)xb); w.Write(xw); Put(bp[xb].MultiplyPoint3x4(pos[i])); Put(bp[xb].MultiplyVector(nor[i]).normalized); }
                        // low: the hips' and thighs' side, from 25 cm under the hip joints to 15 cm over them
                        var y = root.InverseTransformPoint(world[i]).y;
                        var low = p <= (int)SkinPart.ThighR && y < hipsY + 0.15f && y > hipsY - 0.45f;
                        w.Write((byte)(low ? BodySkin.LowFlag : 0));
                        uint mask = 0;
                        for (var k = 0; k < keeps.Count && k < 32; k++) if (keeps[k][i]) mask |= 1u << k;
                        w.Write(mask);
                        // how far it faces sideways, in the body's frame (where layers thin under the arms)
                        var nw = (bones[b.boneIndex0].localToWorldMatrix * bp[b.boneIndex0]).MultiplyVector(nor[i]);
                        w.Write((byte)Mathf.RoundToInt(BodySkin.SideShare(root.InverseTransformDirection(nw).normalized.x) * 255f));
                        // the flank corrective that moves it (1 left, 2 right), in each of its two bones' frames
                        var fd = flL != null && flL[i] != Vector3.zero ? flL[i] : flR != null && flR[i] != Vector3.zero ? flR[i] : Vector3.zero;
                        var fs = fd == Vector3.zero ? 0 : flL != null && flL[i] != Vector3.zero ? 1 : 2;
                        w.Write((byte)fs);
                        if (fs != 0) { Put(bp[b0].MultiplyVector(fd)); Put(bp[b1].MultiplyVector(fd)); foreach (var (xb, _) in extra) Put(bp[xb].MultiplyVector(fd)); }
                    }
                // RBS6: the drawn body (gateBody, above). The bones that skin it with their bind poses; each corner vertex (its
                // index in the mesh, its place in the mesh as imported, its bones and weights as the mesh has them, strongest
                // first, the layers over it, how far it faces sideways, the flank corrective's delta in the mesh); each triangle
                // (its corners in that list, and whether its winding faces against its corners' normals, as the build's own
                // FaceNormal turns it)
                {
                    var tris = mesh.triangles;
                    var dIdx = new Dictionary<int, int>(); var dList = new List<int>(); var dTris = new List<(int A, int B, int C, bool Flip)>();
                    int Id(int v) { if (!dIdx.TryGetValue(v, out var k)) { k = dList.Count; dIdx[v] = k; dList.Add(v); } return k; }
                    for (var t = 0; t + 2 < tris.Length; t += 3)
                    {
                        int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                        if (a >= n0 || b >= n0 || c >= n0 || !gateBody[a] || !gateBody[b] || !gateBody[c]) continue;
                        var fn = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
                        dTris.Add((Id(a), Id(b), Id(c), Vector3.Dot(fn, nor[a] + nor[b] + nor[c]) < 0f));
                    }
                    (int B, float W)[] Weights(int v)
                    {
                        var b = bw[v];
                        var l = new List<(int B, float W)> { (b.boneIndex0, b.weight0), (b.boneIndex1, b.weight1), (b.boneIndex2, b.weight2), (b.boneIndex3, b.weight3) };
                        return l.Where(x => x.W > 0f).OrderByDescending(x => x.W).ToArray();
                    }
                    var usedBones = new SortedSet<int>();
                    foreach (var v in dList) foreach (var (b, _) in Weights(v)) usedBones.Add(b);
                    w.Write(usedBones.Count);
                    foreach (var b in usedBones) { w.Write((byte)b); for (var e = 0; e < 16; e++) w.Write(bp[b][e]); }
                    w.Write(dList.Count);
                    foreach (var v in dList)
                    {
                        w.Write(v);
                        w.Write(pos[v].x); w.Write(pos[v].y); w.Write(pos[v].z);
                        var ws = Weights(v);
                        w.Write((byte)ws.Length);
                        foreach (var (b, wt) in ws) { w.Write((byte)b); w.Write(wt); }
                        uint mask = 0;
                        for (var k = 0; k < keeps.Count && k < 32; k++) if (keeps[k][v] && Defs[k].Strips == null) mask |= 1u << k;
                        w.Write(mask);
                        var b0 = bw[v].boneIndex0;
                        var nw = (bones[b0].localToWorldMatrix * bp[b0]).MultiplyVector(nor[v]);
                        w.Write((byte)Mathf.RoundToInt(BodySkin.SideShare(root.InverseTransformDirection(nw).normalized.x) * 255f));
                        var fd = flL != null && flL[v] != Vector3.zero ? flL[v] : flR != null && flR[v] != Vector3.zero ? flR[v] : Vector3.zero;
                        var fs = fd == Vector3.zero ? 0 : flL != null && flL[v] != Vector3.zero ? 1 : 2;
                        w.Write((byte)fs);
                        if (fs != 0) { w.Write(fd.x); w.Write(fd.y); w.Write(fd.z); }
                    }
                    w.Write(dTris.Count);
                    foreach (var (a, b, c, flip) in dTris) { w.Write(a); w.Write(b); w.Write(c); w.Write((byte)(flip ? 1 : 0)); }
                    // RBS7: the strips (Def.Strips) that lie on it: each one's layer, its box and its thickness at the trunk's sides; each
                    // corner's place in the body's frame at rest (across, up), by which a place on a triangle is told to lie in a box; and
                    // which of them each triangle holds a part of (or has one within a centimetre: BodySkin.StripEdge)
                    var strips = new List<(int Layer, Strip Box)>();
                    for (var k = 0; k < Defs.Length; k++) if (Defs[k].Strips != null) foreach (var x in Defs[k].Strips(joints)) strips.Add((k, x));
                    w.Write((byte)strips.Count);
                    foreach (var (k, x) in strips) { w.Write((byte)k); w.Write(x.X0); w.Write(x.X1); w.Write(x.Y0); w.Write(x.Y1); w.Write(Defs[k].SideThick); }
                    foreach (var v in dList) { w.Write(still[v].P.x); w.Write(still[v].P.y); }
                    foreach (var (a, b, c, _) in dTris)
                    {
                        byte on = 0;
                        for (var e = 0; e < strips.Count; e++)
                        {
                            var (k, x) = strips[e];
                            if (!Defs[k].Of.Contains(still[dList[a]].F) && !Defs[k].Of.Contains(still[dList[b]].F) && !Defs[k].Of.Contains(still[dList[c]].F)) continue;
                            var cuts = new List<Vector3>();   // (asked only whether anything is left: its cuts are numbered from below)
                            Vector3 Where(int i) => i >= 0 ? still[i].P : cuts[-1 - i];
                            int New(int p, int q, float t, int line) { cuts.Add(Vector3.Lerp(Where(p), Where(q), t)); return -cuts.Count; }
                            for (var side = x.X0 <= -Everywhere ? 1 : -1; side <= 1; side += 2)
                                if (Within(dList[a], dList[b], dList[c], x.Wider(BodySkin.StripEdge), side, Where, New) != null) on |= (byte)(1 << e);
                        }
                        w.Write(on);
                    }
                    // RBS8: where the loose garment (BodySkin.LooseLayer) is cut across each triangle: which corner stands alone, kept (1 to 3) or left out
                    // (-1 to -3; 0: none does), and how far from it toward the next corner and the one after that the cut runs, found as the layer's own is
                    var loose = Array.FindIndex(Defs, d => d.Id == BodySkin.LooseLayer); var crossed = 0; var beyond = 0f;
                    float CutFrom(int kept, int leftOut)
                    {
                        float lo = 0f, hi = 1f;
                        for (var it = 0; it < 6; it++) { var m = 0.5f * (lo + hi); if (Defs[loose].Keep(Mix(still[kept], still[leftOut], m), joints)) lo = m; else hi = m; }
                        crossed++; beyond = Mathf.Max(beyond, (1f - lo) * (still[kept].P - still[leftOut].P).magnitude);
                        return lo;
                    }
                    foreach (var (a, b, c, _) in dTris)
                    {
                        var at = new[] { dList[a], dList[b], dList[c] }; var on = at.Select(v => keeps[loose][v]).ToArray(); var n = on.Count(x => x);
                        if (n == 0 || n == 3) { w.Write((sbyte)0); continue; }
                        var lone = Array.IndexOf(on, n == 1); int o = at[lone], p = at[(lone + 1) % 3], q = at[(lone + 2) % 3];
                        w.Write((sbyte)(n == 1 ? lone + 1 : -(lone + 1)));
                        w.Write(n == 1 ? CutFrom(o, p) : 1f - CutFrom(p, o)); w.Write(n == 1 ? CutFrom(o, q) : 1f - CutFrom(q, o));
                    }
                    drawnLog = $"; drawn body {dList.Count} vertices, {dTris.Count} triangles, {usedBones.Count} bones, the {BodySkin.LooseLayer} cut across {crossed / 2} of them, whose corners stand up to {beyond * 100f:0.0} cm past it";
                }
            }
            var outPath = $"{dir}/{id}_skin.bytes";
            File.WriteAllBytes(outPath, ms.ToArray());
            AssetDatabase.ImportAsset(outPath);
            var skin = go.GetComponent<BodySkin>() ?? go.AddComponent<BodySkin>();
            skin.Data = AssetDatabase.LoadAssetAtPath<TextAsset>(outPath);
            skin.Body = smr;
            skin.Carrying = female ? 14f : 10f;
            skin.SoleL = Sole(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, 1);
            skin.SoleR = Sole(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 2);
            // a foot's sole from its own vertices (those the foot or toes bone moves most): as the gate finds its heel and
            // ball (MotionProbe), and the back of the heel and the toe's tip at the sole
            Vector3[] Sole(HumanBodyBones footBone, HumanBodyBones toeBone, byte side)
            {
                var foot = B(footBone); var toe = B(toeBone);
                if (foot == null) return new Vector3[0];
                var ankle = foot.position;
                var ahead = (toe != null ? toe.position : ankle + root.forward * 0.12f) - ankle; ahead.y = 0f;
                var fwd = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : root.forward;
                var toesAlong = Vector3.Dot((toe != null ? toe.position : ankle + fwd * 0.12f) - ankle, fwd);
                var sole = float.MaxValue;
                bool Mine(int i) => footOf[i] == side;
                // (the mesh's own vertices only: the filled points on a foot's triangles moved its heel and ball, W1 0 -> 2,
                // W6 23 -> 36, 2026-11-08)
                for (var i = 0; i < n0; i++) if (Mine(i)) sole = Mathf.Min(sole, world[i].y);
                if (sole == float.MaxValue) return new Vector3[0];
                int heel = -1, back = -1, ball = -1, tip = -1;
                float hy = float.MaxValue, ba = float.MaxValue, by = float.MaxValue, ta = float.MinValue;
                for (var i = 0; i < n0; i++)
                {
                    if (!Mine(i)) continue;
                    var p = world[i]; var along = Vector3.Dot(p - ankle, fwd);
                    if (along < -0.01f && p.y < hy) { hy = p.y; heel = i; }
                    if (along > toesAlong - 0.04f && along < toesAlong + 0.02f && p.y < by) { by = p.y; ball = i; }
                    if (p.y > sole + 0.02f) continue;
                    if (along < ba) { ba = along; back = i; }
                    if (along > ta) { ta = along; tip = i; }
                }
                if (heel < 0 || back < 0 || ball < 0 || tip < 0) return new Vector3[0];
                return new[] { foot.InverseTransformPoint(world[heel]), foot.InverseTransformPoint(world[back]), foot.InverseTransformPoint(world[ball]), (toe != null ? toe : foot).InverseTransformPoint(world[tip]) };
            }
            skin.Built = BodySkin.Version;
            Debug.Log($"RocketboxLayers: {id}: skin points {string.Join("/", byPart.Select(l => l.Count))} ({(female ? "carrying 14°" : "carrying 10°")}; {inner} inside faces left out; {relabelled} points the arms do not move given to the torso; parts told apart in the neutral pose{drawnLog})");
        }

        private static HumanBodyBones Parse(string name) => (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), name);

        /// <summary>A point along a body edge from <paramref name="a"/> to <paramref name="b"/>, for a layer's rule: placed and
        /// faced between them, of the part and side of the nearer end.</summary>
        private static V Mix(V a, V b, float t) => new V
        {
            P = Vector3.Lerp(a.P, b.P, t), N = Vector3.Lerp(a.N, b.N, t).normalized,
            F = t < 0.5f ? a.F : b.F, Side = t < 0.5f ? a.Side : b.Side, Skin = t < 0.5f ? a.Skin : b.Skin,
        };

        /// <summary>Two vertices' skinning blended (the four strongest bones kept, renormalised).</summary>
        private static BoneWeight MixWeights(BoneWeight a, BoneWeight b, float t)
        {
            var d = new Dictionary<int, float>();
            void Add(int i, float wt) { if (wt <= 0f) return; d[i] = (d.TryGetValue(i, out var x) ? x : 0f) + wt; }
            Add(a.boneIndex0, a.weight0 * (1f - t)); Add(a.boneIndex1, a.weight1 * (1f - t)); Add(a.boneIndex2, a.weight2 * (1f - t)); Add(a.boneIndex3, a.weight3 * (1f - t));
            Add(b.boneIndex0, b.weight0 * t); Add(b.boneIndex1, b.weight1 * t); Add(b.boneIndex2, b.weight2 * t); Add(b.boneIndex3, b.weight3 * t);
            var top = d.OrderByDescending(x => x.Value).Take(4).ToList();
            var sum = top.Sum(x => x.Value);
            if (sum <= 0f) return a;
            var r = new BoneWeight();
            if (top.Count > 0) { r.boneIndex0 = top[0].Key; r.weight0 = top[0].Value / sum; }
            if (top.Count > 1) { r.boneIndex1 = top[1].Key; r.weight1 = top[1].Value / sum; }
            if (top.Count > 2) { r.boneIndex2 = top[2].Key; r.weight2 = top[2].Value / sum; }
            if (top.Count > 3) { r.boneIndex3 = top[3].Key; r.weight3 = top[3].Value / sum; }
            return r;
        }

        /// <summary>How a layer covers each of the body's points: its distance off the body there in fifths of a millimetre (1 at least
        /// where it is kept, 0 where not), and the top bit where every triangle round the point is kept whole, so that the layer has a
        /// copy of all of them and the body's own need not be drawn (<see cref="RbLayerSet.Cover"/>). Points of one place (a seam) are one.</summary>
        private static byte[] Cover(Def def, V[] v, Joints j, bool[] keep, List<int> tris, Vector3[] pos)
        {
            (int, int, int) At(int i) => (Mathf.RoundToInt(pos[i].x * 1e4f), Mathf.RoundToInt(pos[i].y * 1e4f), Mathf.RoundToInt(pos[i].z * 1e4f));
            var open = new HashSet<(int, int, int)>(); var used = new bool[pos.Length];
            for (var t = 0; t + 2 < tris.Count; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2]; used[a] = used[b] = used[c] = true;
                if (keep[a] && keep[b] && keep[c]) continue;
                open.Add(At(a)); open.Add(At(b)); open.Add(At(c));
            }
            var r = new byte[pos.Length];
            for (var i = 0; i < r.Length; i++)
                if (used[i] && keep[i])
                    r[i] = (byte)(Mathf.Clamp(Mathf.RoundToInt((def.ThickAt != null ? def.ThickAt(v[i], j) : def.Thick) / 0.0002f), 1, 127) | (open.Contains(At(i)) ? 0 : RbLayerSet.Whole));
            return r;
        }

        private static void WriteLayer(BinaryWriter w, Def def, List<int> kept, Vector3[] pos, Vector3[] nor, BoneWeight[] bw, V[] V, Joints j, float meshScale,
            Vector3[] flL, Vector3[] flR, out int count, out float yMin, out float yMax, out int[] from, out float[] rim)
        {
            // the layer's own vertices: each kept body vertex offset outward (in the mesh's own units), and a hem: every open
            // edge (by position: a UV seam is not an edge of the garment) turned back down to the body
            var map = new Dictionary<int, int>();
            var P = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var W = new List<BoneWeight>(); var T = new List<int>();
            var inner = new Dictionary<int, int>();
            var src = new List<int>();   // each layer vertex's body vertex (for the flank correctives)
            var lo = float.MaxValue; var hi = float.MinValue; var outermost = 0f;
            Vector2 Uv(V v, float tile)
            {
                var a = new Vector3(Mathf.Abs(v.N.x), Mathf.Abs(v.N.y), Mathf.Abs(v.N.z));
                var q = v.P / tile;
                return a.x >= a.y && a.x >= a.z ? new Vector2(q.z, q.y) : a.y >= a.z ? new Vector2(q.x, q.z) : new Vector2(q.x, q.y);
            }
            // the points of one place go out together, along the mean of their normals and by the mean of their thicknesses: each along its own,
            // the garment split at every hard edge of the body (a tab, a flap, a seam with two shadings) by up to a centimetre, and what is worn
            // under it showed there, or, once that was hidden, the ground (V94, LayersHideTests 2026-12-27: 252 points of holes on 30 people)
            float ThickOf(int i) => def.ThickAt != null ? def.ThickAt(V[i], j) : def.Thick;
            var way = new Dictionary<(int, int, int), (Vector3 Sum, float Thick, int Count)>();
            (int, int, int) At(int i) => (Mathf.RoundToInt(pos[i].x * 1e4f), Mathf.RoundToInt(pos[i].y * 1e4f), Mathf.RoundToInt(pos[i].z * 1e4f));
            foreach (var i in new HashSet<int>(kept)) { way.TryGetValue(At(i), out var x); way[At(i)] = (x.Sum + nor[i].normalized, x.Thick + ThickOf(i), x.Count + 1); }
            int Out(int i)
            {
                if (map.TryGetValue(i, out var k)) return k;
                var (sum, thicks, many) = way[At(i)]; var together = sum.magnitude > 0.3f * many;   // (a sheet's two faces look apart: each keeps its own way)
                var thick = together ? thicks / many : ThickOf(i);
                outermost = Mathf.Max(outermost, thick);
                k = P.Count;
                P.Add(pos[i] + (together ? sum : nor[i]).normalized * (thick / meshScale)); N.Add(nor[i]); U.Add(Uv(V[i], def.Tile)); W.Add(bw[i]); src.Add(i);
                map[i] = k;
                lo = Mathf.Min(lo, V[i].P.y); hi = Mathf.Max(hi, V[i].P.y);
                return k;
            }
            int In(int i)
            {
                if (inner.TryGetValue(i, out var k)) return k;
                k = P.Count;
                P.Add(pos[i] + nor[i].normalized * (0.0015f / meshScale)); N.Add(nor[i]); U.Add(Uv(V[i], def.Tile) + new Vector2(0.02f, 0f)); W.Add(bw[i]); src.Add(i);
                inner[i] = k;
                return k;
            }
            for (var t = 0; t < kept.Count; t += 3) { T.Add(Out(kept[t])); T.Add(Out(kept[t + 1])); T.Add(Out(kept[t + 2])); }
            // the open edges, welded by position
            string Key(int i) { var p = pos[i]; return $"{Mathf.RoundToInt(p.x * 1e4f)},{Mathf.RoundToInt(p.y * 1e4f)},{Mathf.RoundToInt(p.z * 1e4f)}"; }
            var edges = new Dictionary<(string, string), (int A, int B, int Count)>();
            for (var t = 0; t < kept.Count; t += 3)
                for (var e = 0; e < 3; e++)
                {
                    var a = kept[t + e]; var b = kept[t + (e + 1) % 3];
                    var ka = Key(a); var kb = Key(b);
                    var key = string.CompareOrdinal(ka, kb) < 0 ? (ka, kb) : (kb, ka);
                    edges[key] = edges.TryGetValue(key, out var x) ? (x.A, x.B, x.Count + 1) : (a, b, 1);
                }
            var open = new List<(Vector3 A, Vector3 B)>();
            foreach (var (_, (a, b, c)) in edges)
            {
                if (c != 1) continue;
                open.Add((V[a].P, V[b].P));
                var oa = Out(a); var ob = Out(b); var ia = In(a); var ib = In(b);
                T.Add(oa); T.Add(ib); T.Add(ob);
                T.Add(oa); T.Add(ia); T.Add(ib);
            }
            count = P.Count; from = src.ToArray();
            // (how far each point is from the garment's edge, as it lies on the body; the hem turned under is at it)
            var turned = new HashSet<int>(inner.Values); rim = new float[count];
            for (var k = 0; k < count; k++)
            {
                if (turned.Contains(k)) continue;
                var p = V[src[k]].P; var near = 1f;
                foreach (var (a, b) in open)
                {
                    var ab = b - a; var t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                    near = Mathf.Min(near, (a + ab * t - p).sqrMagnitude);
                }
                rim[k] = Mathf.Sqrt(near);
            }
            yMin = lo; yMax = hi;
            // (its thickness as built: the outermost offset of any of its vertices, what G1 holds it to)
            w.Write(def.Id); w.Write((byte)def.Cloth); w.Write((byte)def.Colour); w.Write(count > 0 ? outermost : def.Thick);
            w.Write(count > 0 ? yMin : 0f); w.Write(count > 0 ? yMax : 0f);
            w.Write(count);
            for (var i = 0; i < count; i++)
            {
                w.Write(P[i].x); w.Write(P[i].y); w.Write(P[i].z);
                w.Write(N[i].x); w.Write(N[i].y); w.Write(N[i].z);
                w.Write(U[i].x); w.Write(U[i].y);
                var b = W[i];
                w.Write((byte)b.boneIndex0); w.Write((byte)b.boneIndex1); w.Write((byte)b.boneIndex2); w.Write((byte)b.boneIndex3);
                var s = b.weight0 + b.weight1 + b.weight2 + b.weight3;
                if (s <= 0f) s = 1f;
                var q0 = Mathf.RoundToInt(b.weight0 / s * 255f); var q1 = Mathf.RoundToInt(b.weight1 / s * 255f); var q2 = Mathf.RoundToInt(b.weight2 / s * 255f);
                // (three rounded up can come to one too many: the largest gives it back, so that they are always the whole)
                var many = q0 + q1 + q2 - 255;
                if (many > 0) { if (q0 >= q1 && q0 >= q2) q0 -= many; else if (q1 >= q2) q1 -= many; else q2 -= many; }
                var q3 = 255 - q0 - q1 - q2;
                w.Write((byte)q0); w.Write((byte)q1); w.Write((byte)q2); w.Write((byte)q3);
            }
            w.Write(T.Count);
            foreach (var t in T) w.Write(t);
            // the flank correctives of the body's vertices it was cut from (RBL2): the shell gives with the skin under it
            var any = flL != null && flR != null && src.Any(i => flL[i] != Vector3.zero || flR[i] != Vector3.zero);
            w.Write((byte)(any ? 1 : 0));
            if (!any) return;
            foreach (var i in src)
            {
                var fs = flL[i] != Vector3.zero ? 1 : flR[i] != Vector3.zero ? 2 : 0;
                w.Write((byte)fs);
                if (fs == 0) continue;
                var d = fs == 1 ? flL[i] : flR[i];
                w.Write(d.x); w.Write(d.y); w.Write(d.z);
            }
        }

        /// <summary>The body material's dye mask (RGB: the garments' dye groups), read from its file (the imported texture is
        /// not readable).</summary>
        private static Texture2D DyeMask(string dir, SkinnedMeshRenderer smr)
        {
            foreach (var m in smr.sharedMaterials)
            {
                if (m == null || !m.name.ToLowerInvariant().EndsWith("_body")) continue;
                var path = $"{dir}/{m.name}_dye.png";
                if (!File.Exists(path)) continue;
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                t.LoadImage(File.ReadAllBytes(path));
                return t;
            }
            return null;
        }

        private static int BodySubmesh(SkinnedMeshRenderer smr)
        {
            var mats = smr.sharedMaterials;
            for (var i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.ToLowerInvariant().EndsWith("_body")) return i;
            return -1;
        }

        private static float Sum(Texture2D t, Vector2 uv)
        {
            var c = t.GetPixelBilinear(uv.x, uv.y);
            return c.r + c.g + c.b;
        }
    }
}
