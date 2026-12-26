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
            public float Arm, Trunk, Torso;   // the share of its weights on the arms' bones, on the torso's, shoulders', neck's and head's, on the torso's alone
            public float Head, Hair;          // 1 on the head's own mesh (not the clothes'), and how far that is hair there (Resources/Ageing's mask)
        }

        /// <summary>The body's own joints at rest, in its frame.</summary>
        private sealed class Joints
        {
            public float Hips, Waist, Chest, ChestTop, Neck, NeckTop, Knee, Ankle;
            public Vector3 NeckP; public bool Hooded;
            public Vector3 ShoulderL, ShoulderR, ElbowL, ElbowR, WristL, WristR, HandL, HandR, KneeL, KneeR, AnkleL, AnkleR;
        }

        private sealed class Def
        {
            public string Id;
            public RbLayerSet.Fabric Cloth;
            public RbLayerSet.Dye Colour;
            public float Thick;
            public Func<V, Joints, bool> Keep;
            public Func<V, Joints, float>[][] Lines;   // or, in place of Keep, its parts, each within every one of its lines (kept where each is over 0)
            public Func<V, Joints, float> ThickAt;   // optional per-vertex thickness (boots: thin at the foot, a shaft over the trousers)
            public bool ThinSides;   // thinner at the torso's sides, as BodySkin.SideThick (its side panels under the arms)
            public float Tile = 0.3f;
        }

        // The garments about the neck, the shoulders and the chest are cut by lines, not by the bone that moves a point most: that
        // share jumps from one body point to the next, and an edge that followed it ran in steps over the throat and the shoulders,
        // with the gaiter and the jacket both on one patch of chest (V40, 2026-12-26). A line is a smooth field over the body, over
        // 0 where the garment is.

        /// <summary>The hooded bodies: the hood lies on the shoulders, and belongs to the outermost garment.</summary>
        private static readonly HashSet<string> HoodedBodies = new() { "Female_Adult_04", "Female_Adult_12", "Male_Adult_04", "Male_Adult_20", "cap_Fire_Male_07n" };

        private static float Smooth(float a, float b, float x) { var t = Mathf.InverseLerp(a, b, x); return t * t * (3f - 2f * t); }
        private static float Z(V v, Joints j) => v.P.z - j.NeckP.z;
        /// <summary>How far a point stands from the neck's axis.</summary>
        private static float Off(V v, Joints j) => new Vector2(v.P.x, Z(v, j) - 0.01f).magnitude;
        /// <summary>An edge about the neck: a plane that sits as a collar does, lower before than behind, <paramref name="h"/> over the neck's root.</summary>
        private static Func<V, Joints, float> Ring(float h) => (v, j) => j.Neck + h - 0.36f * Z(v, j) - v.P.y;
        private static float Hood(V v, Joints j) => !j.Hooded ? -1f
            : Mathf.Min(Mathf.Min(Off(v, j) - 0.1f - 0.1f * Smooth(-0.02f, 0.06f, Z(v, j)), j.Neck + 0.13f - v.P.y), (0.5f - v.Head) * 0.2f);
        private static Func<V, Joints, float> OuterRing(float h) { var ring = Ring(h); return (v, j) => Mathf.Max(ring(v, j), Hood(v, j)); }
        private static float NotHood(V v, Joints j) => -Hood(v, j);
        /// <summary>The clothes' own mesh, and of the head's only the neck: never hair that hangs beside it, or a jaw that juts over it.</summary>
        private static float NotHair(V v, Joints j) => Mathf.Max((0.5f - v.Head) * 0.2f, Mathf.Min(0.105f - Off(v, j), Mathf.Max(0.073f - Off(v, j), (0.3f - v.Hair) * 0.2f)));
        private static float OfTrunk(V v, Joints j) => v.Trunk - 0.5f;
        private static float NotArm(V v, Joints j) => 0.5f - v.Arm;
        private static float ShoulderOff(V v, Joints j) => Mathf.Min(Vector3.Distance(v.P, j.ShoulderL), Vector3.Distance(v.P, j.ShoulderR));
        /// <summary>A sleeveless garment's end: an upright plane just past the shoulder's joint (lower down the arm hangs clear of the side).</summary>
        private static float Armhole(V v, Joints j) => j.ShoulderR.x + 0.012f + Mathf.Lerp(0.3f, 0f, Smooth(j.ShoulderR.y - 0.17f, j.ShoulderR.y - 0.09f, v.P.y)) - Mathf.Abs(v.P.x);
        /// <summary>The gaiter's bib: a tongue on the chest, a hand's breadth behind.</summary>
        private static float Bib(V v, Joints j)
        {
            var low = Mathf.Lerp(j.Neck - 0.03f, j.ChestTop - 0.015f, Smooth(-0.02f, 0.09f, Z(v, j)));
            var x = v.P.x / 0.125f;
            return v.P.y - (low + x * x * Mathf.Max(j.Neck - 0.03f - low, 0.02f));
        }
        /// <summary>The vest's neckline: a scoop before.</summary>
        private static float Scoop(V v, Joints j)
        {
            var x = v.P.x / 0.085f;
            return Mathf.Max(j.ChestTop - 0.03f + x * x * 0.1f - v.P.y, Mathf.Lerp(0.05f, -0.2f, Smooth(0f, 0.05f, Z(v, j))));
        }
        private static float CapeHem(V v, Joints j) => v.P.y - Mathf.Lerp(j.Chest - 0.08f, j.ChestTop - 0.06f, Smooth(-0.07f, 0.05f, v.P.z));
        private static float CapeSleeve(V v, Joints j) => Mathf.Max((0.5f - v.Arm) * 0.2f, 0.13f - ShoulderOff(v, j));
        /// <summary>A cape hangs over the arm and is open on the side towards the body, from 3 cm below the shoulder's joint: cut right round the arm,
        /// its inner side stood up to 3.7 cm in the part over the chest whenever the arm hung or swung (C1, Female_Adult_15, 28 everyday states, 2026-12-26).</summary>
        private static float CapeOpen(V v, Joints j)
        {
            var left = v.P.x < 0f; var shoulder = left ? j.ShoulderL : j.ShoulderR; var along = ((left ? j.ElbowL : j.ElbowR) - shoulder).normalized;
            var r = v.P - shoulder; var down = Vector3.Dot(r, along); var off = r - along * down;
            var inward = Vector3.ProjectOnPlane(left ? Vector3.right : Vector3.left, along).normalized;
            return Mathf.Max(Mathf.Max((0.5f - v.Arm) * 0.2f, 0.03f - down), 0.42f * off.magnitude - Vector3.Dot(off, inward));
        }
        /// <summary>And on the body's side under the arm: nothing of a cape that hangs over the arm lies between it and the ribs (its 1.9 cm there held a
        /// hanging arm off, Female_Adult_02, or stood round it, Female_Adult_07, C1 and A1 idle1, 2026-12-26). Before and behind it comes down as it did.</summary>
        private static float CapeSide(V v, Joints j)
        {
            var shoulder = v.P.x < 0f ? j.ShoulderL : j.ShoulderR;
            return Mathf.Max(Mathf.Max((v.Arm - 0.5f) * 0.2f, v.P.y - shoulder.y + 0.05f), Mathf.Max((0.35f - Mathf.Abs(v.N.x)) * 0.1f, Mathf.Abs(shoulder.x) - 0.04f - Mathf.Abs(v.P.x)));
        }
        /// <summary>A sleeve's end: square across the forearm, 2.5 cm over the wrist.</summary>
        private static float Cuff(V v, Joints j)
        {
            var wrist = v.P.x < 0f ? j.WristL : j.WristR; var elbow = v.P.x < 0f ? j.ElbowL : j.ElbowR;
            return Mathf.Max((0.5f - v.Arm) * 0.2f, Vector3.Dot(v.P - wrist, (elbow - wrist).normalized) - 0.025f);
        }
        private static Func<V, Joints, float>[] Strap(int side) => new Func<V, Joints, float>[]
        {
            (v, j) => side * v.P.x - 0.075f, (v, j) => 0.115f - side * v.P.x, (v, j) => v.P.y - j.Chest + 0.06f, Ring(-0.004f), NotHood, NotHair, OfTrunk,
        };
        /// <summary>A garment's thickness, thinner where the torso faces sideways (<see cref="BodySkin.SideThick"/>): wholly thin wherever the
        /// torso's bones move a point most, as the gate reads it, and eased out over the shoulder.</summary>
        private static float Thinned(V v, float thick) => Mathf.Lerp(thick, Mathf.Min(thick, BodySkin.SideThick), BodySkin.SideShare(v.N.x) * Mathf.Clamp01((v.Torso - 0.25f) * 4f));

        private static readonly Def[] Defs =
        {
            // work trousers, from the hips to the top of the boot
            new() { Id = "cargo", Cloth = RbLayerSet.Fabric.Twill, Colour = RbLayerSet.Dye.Legs, Thick = 0.006f,
                Keep = (v, j) => ((v.F is Fam.Thigh or Fam.Shin) && v.P.y >= j.Ankle + 0.06f) || (v.F == Fam.Torso && v.P.y <= j.Hips + 0.07f) },
            // boots: the foot and a shaft to mid-shin, over the trousers' hem (the sole stays where it is: no foot through the ground)
            new() { Id = "boots", Cloth = RbLayerSet.Fabric.Leather, Colour = RbLayerSet.Dye.Leather, Thick = 0.004f, Tile = 0.2f,
                Keep = (v, j) => v.F == Fam.Foot || (v.F == Fam.Shin && v.P.y <= j.Ankle + 0.2f),
                ThickAt = (v, j) => v.N.y < -0.35f ? 0f : v.F == Fam.Foot ? (v.P.y < 0.03f ? 0.003f : 0.004f) : Mathf.Lerp(0.006f, 0.012f, Mathf.InverseLerp(j.Ankle + 0.02f, j.Ankle + 0.08f, v.P.y)) },
            // a neck gaiter worn down: the neck and a bib on the upper chest (6 mm, under the jacket's thinned sides too: it showed
            // through them in patches at 8)
            new() { Id = "gaiter", Cloth = RbLayerSet.Fabric.Knit, Colour = RbLayerSet.Dye.Accent, Thick = 0.006f,
                ThickAt = (v, j) => Mathf.Lerp(0.006f, 0.0032f, BodySkin.SideShare(v.N.x) * Mathf.Clamp01(v.Torso * 4f)),
                Lines = new[] { new Func<V, Joints, float>[] { Bib, Ring(0.05f), NotHair, NotHood, OfTrunk } } },
            // a work jacket: torso to the waist, sleeves to the wrist, a stand collar
            new() { Id = "bomber", Cloth = RbLayerSet.Fabric.Twill, Colour = RbLayerSet.Dye.Shell, Thick = 0.009f, ThinSides = true,
                ThickAt = (v, j) => Thinned(v, 0.009f),
                Lines = new[] { new Func<V, Joints, float>[] { (v, j) => Mathf.Max(v.P.y - j.Waist + 0.04f, (v.Arm - 0.5f) * 0.2f), OuterRing(0.028f), Cuff, NotHair } } },
            // a harness vest: torso and shoulders, sleeveless, a round neck at the front, to the waist
            // (1 cm off the body, under the belt worn over it: at 1.3 cm the belt's 1.1 lay under it, G2; the belt made thicker
            // stood the hips' skin out under resting hands instead, A4 1 -> 6 on a man, 2026-11-16)
            new() { Id = "vest", Cloth = RbLayerSet.Fabric.Canvas, Colour = RbLayerSet.Dye.Shell, Thick = 0.010f, ThinSides = true,
                ThickAt = (v, j) => Thinned(v, 0.010f),
                Lines = new[] { new Func<V, Joints, float>[] { (v, j) => v.P.y - j.Waist + 0.06f, Scoop, OuterRing(-0.012f), Armhole, NotArm, NotHair } } },
            // its webbing: two shoulder straps front and back and a band at the waist
            new() { Id = "straps", Cloth = RbLayerSet.Fabric.Webbing, Colour = RbLayerSet.Dye.Dark, Thick = 0.017f, Tile = 0.15f, ThinSides = true,
                ThickAt = (v, j) => Thinned(v, 0.017f),
                Lines = new[] { Strap(1), Strap(-1), new Func<V, Joints, float>[] { (v, j) => 0.025f - Mathf.Abs(v.P.y - j.Waist), NotArm } } },
            // a shoulder cape: the shoulders, the upper chest, the back to below the shoulder blades, the top of the arms
            new() { Id = "cape", Cloth = RbLayerSet.Fabric.Canvas, Colour = RbLayerSet.Dye.Accent, Thick = 0.019f,
                Lines = new[] { new Func<V, Joints, float>[] { CapeHem, OuterRing(0.012f), CapeSleeve, CapeOpen, CapeSide, NotHair } } },
            // a belt at the hips, over the trousers (6 mm) and its own 5 mm of leather (at 1.7 cm off the skin it stood the
            // resting hand and the arm out where they hang past it, A1/A4, 2026-11-06)
            new() { Id = "belt", Cloth = RbLayerSet.Fabric.Leather, Colour = RbLayerSet.Dye.Leather, Thick = 0.011f, Tile = 0.2f,
                Keep = (v, j) => v.F == Fam.Torso && Mathf.Abs(v.P.y - (j.Hips + 0.035f)) < 0.028f },
            // arm wraps: the forearm's lower half and the palm, the fingers bare
            new() { Id = "wraps", Cloth = RbLayerSet.Fabric.Canvas, Colour = RbLayerSet.Dye.Linen, Thick = 0.004f, Tile = 0.15f,
                Keep = (v, j) => (v.F == Fam.Forearm && Vector3.Distance(v.P, v.Side < 0 ? j.WristL : j.WristR) < 0.14f) || v.F == Fam.Hand },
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
                NeckP = Local(B(HumanBodyBones.Neck).position), Hooded = HoodedBodies.Contains(id),
                ElbowL = Local(B(HumanBodyBones.LeftLowerArm).position), ElbowR = Local(B(HumanBodyBones.RightLowerArm).position),
                ShoulderL = Local(B(HumanBodyBones.LeftUpperArm).position), ShoulderR = Local(B(HumanBodyBones.RightUpperArm).position),
                WristL = Local(B(HumanBodyBones.LeftHand).position), WristR = Local(B(HumanBodyBones.RightHand).position),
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
            var (ofHead, ofHair) = HeadAndHair(smr, mesh, pos, uv, id);
            var V = new V[pos.Length];
            for (var i = 0; i < pos.Length; i++)
            {
                float Weight(Func<Fam, bool> of)
                {
                    if (i >= bw.Length) return 0f;
                    var b = bw[i];
                    return (of(boneFam[b.boneIndex0].Item1) ? b.weight0 : 0f) + (of(boneFam[b.boneIndex1].Item1) ? b.weight1 : 0f)
                           + (of(boneFam[b.boneIndex2].Item1) ? b.weight2 : 0f) + (of(boneFam[b.boneIndex3].Item1) ? b.weight3 : 0f);
                }
                var (f, side) = i < bw.Length ? boneFam[bw[i].boneIndex0] : (Fam.None, 0);
                var p = Local(toWorld.MultiplyPoint3x4(pos[i]));
                var n = root.InverseTransformDirection(toWorld.MultiplyVector(nor[i])).normalized;
                var skin = !inBody[i] || dye == null || i >= uv.Length || Sum(dye, uv[i]) < 0.15f;
                V[i] = new V { P = p, N = n, F = f, Side = side != 0 ? side : (p.x < 0 ? -1 : 1), Skin = skin,
                    Arm = Weight(x => x is Fam.UpperArm or Fam.Forearm or Fam.Hand or Fam.Finger), Torso = Weight(x => x == Fam.Torso),
                    Trunk = Weight(x => x is Fam.Torso or Fam.Shoulder or Fam.Neck or Fam.Head), Head = ofHead[i], Hair = ofHair[i] };
            }
            // bare legs and arms: most of the lower shin's or the forearm's surface is skin
            float Share(Func<V, bool> where) { var all = V.Where(where).ToList(); return all.Count == 0 ? 0f : all.Count(v => v.Skin) / (float)all.Count; }
            var bareLegs = Share(v => v.F == Fam.Shin && v.P.y > j.Ankle + 0.1f && v.P.y < j.Knee - 0.05f) > 0.5f;
            var bareArms = Share(v => v.F == Fam.Forearm) > 0.5f;

            // the triangles a layer may use: the body's and the head's (the neck), never the hair's or the lashes'
            var tris = new List<int>();
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var mats = smr.sharedMaterials;
                var name = sub < mats.Length && mats[sub] != null ? mats[sub].name.ToLowerInvariant() : "";
                if (name.Contains("opacity") || name.Contains("hair") || name.Contains("lash") || name.Contains("eye")) continue;
                tris.AddRange(mesh.GetTriangles(sub));
            }
            var meshScale = Mathf.Max(1e-4f, smr.transform.lossyScale.y);
            var invRoot = Quaternion.Inverse(root.rotation);

            var keeps = new List<bool[]>(); var covers = new List<bool[]>();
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
                var report = new List<string>();
                foreach (var def in Defs)
                {
                    var keep = new bool[pos.Length];
                    for (var i = 0; i < pos.Length; i++) keep[i] = def.Lines != null ? def.Lines.Any(part => part.All(line => line(V[i], j) > 0f)) : def.Keep(V[i], j);
                    keeps.Add(keep);
                    var kept = new List<int>(); var beyond = new List<(int Cut, int Out)>();   // (a cut past the middle of its edge, and the vertex left out behind it)
                    // the border: a triangle the layer's line crosses is cut along it (each crossing edge halved against the layer's
                    // own rule), not dropped whole: whole triangles left necklines, cuffs and hems in stair-steps across the throat
                    // and the arms (T30, 2026-11-16)
                    var xPos = new List<Vector3>(pos); var xNor = new List<Vector3>(nor); var xBw = new List<BoneWeight>(bw); var xV = new List<V>(V);
                    var xL = flL != null ? new List<Vector3>(flL) : null; var xR = flR != null ? new List<Vector3>(flR) : null;
                    var cuts = new Dictionary<(int, int), int>();
                    int Cut(int a, int b)   // a kept, b not
                    {
                        if (cuts.TryGetValue((a, b), out var k)) return k;
                        float lo = 0f, hi = 1f;
                        for (var it = 0; it < 6; it++) { var m = 0.5f * (lo + hi); if (def.Keep(Mix(V[a], V[b], m), j)) lo = m; else hi = m; }
                        var t = lo;
                        k = xPos.Count;
                        xPos.Add(Vector3.Lerp(pos[a], pos[b], t)); xNor.Add(Vector3.Lerp(nor[a], nor[b], t).normalized); xBw.Add(MixWeights(bw[a], bw[b], t)); xV.Add(Mix(V[a], V[b], t));
                        if (xL != null && xR != null) { xL.Add(Vector3.Lerp(flL[a], flL[b], t)); xR.Add(Vector3.Lerp(flR[a], flR[b], t)); }
                        cuts[(a, b)] = k; if (t > 0.5f) beyond.Add((k, b));
                        return k;
                    }
                    // a garment of lines: each part is the body's triangles cut by one line after another, so where two lines meet the
                    // edge turns a clean corner
                    foreach (var part in def.Lines ?? new Func<V, Joints, float>[0][])
                    {
                        var of = tris;
                        foreach (var line in part) of = CutAlong(of, line);
                        kept.AddRange(of);
                    }
                    List<int> CutAlong(List<int> of, Func<V, Joints, float> line)
                    {
                        var at = new Dictionary<int, bool>(); var made = new Dictionary<(int, int), int>(); var to = new List<int>(of.Count);
                        bool In(int i) { if (!at.TryGetValue(i, out var k)) at[i] = k = line(xV[i], j) > 0f; return k; }
                        int Edge(int a, int b)   // a kept, b not
                        {
                            if (made.TryGetValue((a, b), out var k)) return k;
                            float lo = 0f, hi = 1f;
                            for (var it = 0; it < 10; it++) { var m = 0.5f * (lo + hi); if (line(Mix(xV[a], xV[b], m), j) > 0f) lo = m; else hi = m; }
                            k = xPos.Count;
                            xPos.Add(Vector3.Lerp(xPos[a], xPos[b], lo)); xNor.Add(Vector3.Lerp(xNor[a], xNor[b], lo).normalized);
                            xBw.Add(MixWeights(xBw[a], xBw[b], lo)); xV.Add(Mix(xV[a], xV[b], lo));
                            if (xL != null && xR != null) { xL.Add(Vector3.Lerp(xL[a], xL[b], lo)); xR.Add(Vector3.Lerp(xR[a], xR[b], lo)); }
                            made[(a, b)] = k; if (lo > 0.5f && b < pos.Length) beyond.Add((k, b));
                            return k;
                        }
                        for (var t = 0; t + 2 < of.Count; t += 3)
                        {
                            int a = of[t], b = of[t + 1], c = of[t + 2];
                            var n = (In(a) ? 1 : 0) + (In(b) ? 1 : 0) + (In(c) ? 1 : 0);
                            if (n == 0) continue;
                            if (n == 3) { to.Add(a); to.Add(b); to.Add(c); continue; }
                            if (n == 1)
                            {
                                while (!In(a)) (a, b, c) = (b, c, a);
                                to.Add(a); to.Add(Edge(a, b)); to.Add(Edge(a, c));
                                continue;
                            }
                            while (In(a)) (a, b, c) = (b, c, a);
                            var ba = Edge(b, a); var ca = Edge(c, a);
                            to.Add(b); to.Add(c); to.Add(ca);
                            to.Add(b); to.Add(ca); to.Add(ba);
                        }
                        return to;
                    }
                    for (var t = 0; def.Lines == null && t + 2 < tris.Count; t += 3)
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
                    // where the arm rule reads this garment on the trunk and the thighs: a vertex the hem all but reaches counts as under it.
                    // The rule's surface runs straight from a covered vertex (the cloth's thickness out) to a bare one (the skin); with the hem
                    // cut close to the bare one, the hem stood 1.2 to 3 cm outside that surface, and arms and wrapped wrists rested in a
                    // jacket's or a belt's edge (C1, Male_Adult_04, 2026-12-26)
                    var used = new HashSet<int>(kept); var hem = new HashSet<(int, int, int)>();
                    (int, int, int) Spot(Vector3 q) => (Mathf.RoundToInt(q.x * 10000f), Mathf.RoundToInt(q.y * 10000f), Mathf.RoundToInt(q.z * 10000f));
                    foreach (var (cut, bare) in beyond) if (used.Contains(cut)) hem.Add(Spot(pos[bare]));
                    covers.Add(keep.Select((k, i) => k || hem.Contains(Spot(pos[i]))).ToArray());
                    WriteLayer(w, def, kept, xPos.ToArray(), xNor.ToArray(), xBw.ToArray(), xV.ToArray(), j, meshScale, xL?.ToArray(), xR?.ToArray(), out var nv, out var yMin, out var yMax);
                    report.Add($"{def.Id} {nv}");
                }
                Debug.Log($"RocketboxLayers: {id}: {string.Join(", ", report)}; bare legs {bareLegs}, bare arms {bareArms}");
            }
            var outPath = $"{dir}/{id}_layers.bytes";
            File.WriteAllBytes(outPath, ms.ToArray());
            AssetDatabase.ImportAsset(outPath);
            var set = go.GetComponent<RbLayerSet>() ?? go.AddComponent<RbLayerSet>();
            set.Data = AssetDatabase.LoadAssetAtPath<TextAsset>(outPath);
            set.BareLegs = bareLegs; set.BareArms = bareArms;
            set.Fabrics = cloths;
            set.Built = RbLayerSet.Version;
            Skin(go, anim, smr, dir, id, keeps, covers, flL, flR);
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

        private static void Skin(GameObject go, Animator anim, SkinnedMeshRenderer smr, string dir, string id, List<bool[]> keeps, List<bool[]> covers, Vector3[] flL, Vector3[] flR)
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
                    List<bool[]> Longer(List<bool[]> of) => of.Select(kp => { var x = new bool[n1]; Array.Copy(kp, x, Mathf.Min(kp.Length, n0)); return x; }).ToList();
                    var keepsX = Longer(keeps); var coversX = Longer(covers);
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
                        foreach (var x in keepsX.Concat(coversX)) x[i] = (x[a] ? 1 : 0) + (x[b] ? 1 : 0) + (x[c] ? 1 : 0) >= 2;
                        if (flLx != null) flLx[i] = flL[a] * u + flL[b] * v + flL[c] * w;
                        if (flRx != null) flRx[i] = flR[a] * u + flR[b] * v + flR[c] * w;
                    }
                    keeps = keepsX; covers = coversX; flL = flLx; flR = flRx;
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
                w.Write("RBS6".ToCharArray());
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
                        var over = p <= (int)SkinPart.ThighR ? covers : keeps;
                        for (var k = 0; k < over.Count && k < 32; k++) if (over[k][i]) mask |= 1u << k;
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
                        for (var k = 0; k < covers.Count && k < 32; k++) if (covers[k][v]) mask |= 1u << k;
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
                    drawnLog = $"; drawn body {dList.Count} vertices, {dTris.Count} triangles, {usedBones.Count} bones";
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
            Arm = Mathf.Lerp(a.Arm, b.Arm, t), Trunk = Mathf.Lerp(a.Trunk, b.Trunk, t), Torso = Mathf.Lerp(a.Torso, b.Torso, t),
            Head = Mathf.Lerp(a.Head, b.Head, t), Hair = Mathf.Lerp(a.Hair, b.Hair, t),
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

        private static void WriteLayer(BinaryWriter w, Def def, List<int> kept, Vector3[] pos, Vector3[] nor, BoneWeight[] bw, V[] V, Joints j, float meshScale,
            Vector3[] flL, Vector3[] flR, out int count, out float yMin, out float yMax)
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
            int Out(int i)
            {
                if (map.TryGetValue(i, out var k)) return k;
                var thick = def.ThickAt != null ? def.ThickAt(V[i], j) : def.Thick;
                outermost = Mathf.Max(outermost, thick);
                k = P.Count;
                P.Add(pos[i] + nor[i].normalized * (thick / meshScale)); N.Add(nor[i]); U.Add(Uv(V[i], def.Tile)); W.Add(bw[i]); src.Add(i);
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
            foreach (var (_, (a, b, c)) in edges)
            {
                if (c != 1) continue;
                var oa = Out(a); var ob = Out(b); var ia = In(a); var ib = In(b);
                T.Add(oa); T.Add(ib); T.Add(ob);
                T.Add(oa); T.Add(ia); T.Add(ib);
            }
            count = P.Count;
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

        /// <summary>Which vertices are the head mesh's own, and how far each is hair there (the hair's mask, Resources/Ageing). Points that
        /// lie on one another (the seam of the neck, a seam of the texture) are read alike, so no garment opens along a seam.</summary>
        private static (float[] Head, float[] Hair) HeadAndHair(SkinnedMeshRenderer smr, Mesh mesh, Vector3[] pos, Vector2[] uv, string id)
        {
            var head = new float[pos.Length]; var hair = new float[pos.Length];
            var mats = smr.sharedMaterials;
            var used = new bool[pos.Length];
            for (var sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
            {
                if (mats[sub] == null) continue;
                var name = mats[sub].name.ToLowerInvariant();
                if (!name.EndsWith("_head") && !name.EndsWith("_body")) continue;
                foreach (var i in mesh.GetTriangles(sub)) { used[i] = true; head[i] = name.EndsWith("_head") ? 1f : 0f; }
            }
            var path = $"Assets/SecondFace/Game/Resources/Ageing/{id}.png";
            if (!File.Exists(path)) throw new FileNotFoundException("the garments' cut needs the mask of the hair", path);
            var mask = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            mask.LoadImage(File.ReadAllBytes(path));
            var at = new Dictionary<Vector3Int, List<int>>();
            for (var i = 0; i < pos.Length; i++)
            {
                if (!used[i]) continue;
                if (head[i] > 0.5f && i < uv.Length) hair[i] = mask.GetPixelBilinear(uv[i].x, uv[i].y).r;
                var key = Vector3Int.RoundToInt(pos[i] * 1e4f);
                if (!at.TryGetValue(key, out var l)) at[key] = l = new List<int>(2);
                l.Add(i);
            }
            foreach (var l in at.Values)
            {
                if (l.Count < 2) continue;
                var h = l.Min(i => head[i]); var r = l.Average(i => hair[i]);
                foreach (var i in l) { head[i] = h; hair[i] = r; }
            }
            UnityEngine.Object.DestroyImmediate(mask);
            return (head, hair);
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
