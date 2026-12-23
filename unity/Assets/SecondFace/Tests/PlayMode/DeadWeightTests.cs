using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// The dead lie as a weight lies (2026-12-22, after a picture of a man on his back with his forearms held up in the air): six men and six
    /// women, armed as in a fight, fall twice each (shot from in front as they stand, from the side as they crouch) and lie where
    /// <see cref="LyingDead"/> leaves them. Of each limb the skin's lowest point over the ground is measured, and what is under it: the
    /// ground, the body itself or a thing lying there, within 3 cm. A limb that could still fall about its joint (over 5 cm in the air,
    /// nothing under its outer part, not hanging down) is held up by nothing but the ragdoll: a fault. So is an elbow or a knee bent the wrong
    /// way. All of it, with how far each elbow and knee was bent before and after, goes to <c>test-results/dead_weight.csv</c>; the picture
    /// is <c>dead_weight</c>.
    /// </summary>
    public class DeadWeightTests
    {
        /// <summary>Within this of what is under it a limb lies on it; a limb this far up with nothing under it is held up (m).</summary>
        private const float On = 0.03f, Air = 0.05f;
        /// <summary>What holds a limb holds it out here at the least, as a share of its reach from its joint (nearer in, it still falls).</summary>
        private const float Out = 0.35f;
        /// <summary>An elbow or a knee past straight by more than this bends the wrong way, past the other it is folded through (degrees).</summary>
        private const float Back = 10f, Folded = 160f;
        private const float Cell = 0.02f;

        private enum Part : byte { Trunk, Head, UpperArmL, ForearmL, HandL, UpperArmR, ForearmR, HandR, ThighL, ShinL, FootL, ThighR, ShinR, FootR }

        private static readonly (string Id, string Weapon)[] Who =
        {
            ("Male_Adult_08", "w_carbine556"), ("Male_Adult_12", "w_pistol9"), ("Business_Male_07", "w_machete"), ("Police_Male_07", null),
            ("Construction_Male_03", "w_sledge"), ("Male_Adult_10", "w_carbine556"),
            ("Female_Adult_01", "w_carbine556"), ("Business_Female_01", "w_pistol9"), ("Female_Adult_11", "w_machete"), ("Construction_Female_01", null),
            ("Female_Adult_03", "w_sledge"), ("Medical_Female_03", "w_carbine556"),
        };

        private readonly CombatMotionPlayTests _fight = new();

        [UnityTearDown] public IEnumerator CleanUp() => _fight.CleanUp();

        private sealed class Fallen
        {
            public string Id, Name, How;
            public AnimatedUnitView View;
            public Animator Animator;
            public SkinnedMeshRenderer Skin;
            public Part[] Parts;
            public Vector3[] Hinges;      // what each elbow and knee turns about as it bends, in the space of the bone above it (left, right, left, right)
            public Vector4 Bent;          // elbows and knees as they fell
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator NobodyDeadHoldsALimbInTheAir()
        {
            yield return _fight.Arena();
            var dead = _fight._root.AddComponent<LyingDead>();
            var all = new List<Fallen>();
            for (var fall = 0; fall < 2; fall++)
                for (var i = 0; i < Who.Length; i++)
                {
                    var (id, weapon) = Who[i];
                    var v = _fight.Person(id, new Vector3((i % 6 - 2.5f) * 4f, 0f, (fall * 2 + i / 6 - 1.5f) * 4f), weapon);
                    var a = v.Fighter.Animator;
                    all.Add(new Fallen { Id = id, Name = $"{id}_{fall}", How = fall == 0 ? "standing, from in front" : "crouched, from the side", View = v, Animator = a, Skin = Skin(v.Body.gameObject), Parts = Made(id).Parts, Hinges = Made(id).Hinges });
                    yield return null;
                }
            yield return Seconds(1f);
            foreach (var f in all.Skip(Who.Length)) f.View.OnStance("crouch");
            yield return Seconds(3f);
            for (var i = 0; i < all.Count; i++)
            {
                var f = all[i];
                f.Bent = Bent(f);
                f.View.Unit.C.Sheet.Hp = 0;
                f.View.OnFall(f.View.Body.position + (i < Who.Length ? f.View.Body.forward : f.View.Body.right) * 6f);
            }
            // (a fall waits for the body's own plays)
            for (var t = 0f; t < 6f && all.Any(f => f.Animator.GetComponent<Ragdoll>() is not { Fallen: true }); t += Time.deltaTime) yield return null;
            foreach (var f in all)
            {
                Assert.That(f.Animator.GetComponent<Ragdoll>() is { Fallen: true }, Is.True, f.Name + " fell");
                f.View.OnEnd();
                dead.Lay(f.Name, f.View.Body.gameObject, f.Animator, null, false);
            }
            for (var t = 0f; t < LyingDead.Bound + 4f && all.Any(f => !dead.Still(f.Name)); t += Time.deltaTime) yield return null;

            var rows = new List<string> { "who,how,rested,after_s,part,lowest_cm,under_it,gap_cm,held_up,bend_as_they_fell,bend_lying" };
            var faults = new List<string>(); var skins = new List<string>(); var turned = new List<string>(); var rested = 0;
            foreach (var f in all)
            {
                Assert.That(dead.Still(f.Name), Is.True, f.Name + "'s fall is over");
                var quiet = dead.Rested(f.Name, out var after); if (quiet) rested++;
                Measure(f, quiet, after, rows, faults);
                var bent = Bent(f);
                for (var k = 0; k < 4; k++) if (bent[k] < -Back || bent[k] > Folded) turned.Add($"{f.Name} ({f.How}): the {(k % 2 == 0 ? "left" : "right")} {(k < 2 ? "elbow" : "knee")} bent {bent[k]:0}°");
                // (a renderer's shadow is drawn or not by its bounds: the pose it lies in is within them)
                foreach (var r in f.Animator.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!r.enabled || r.sharedMesh == null) continue;
                    var off = OutOfBounds(r);
                    if (off > 0.01f) skins.Add($"{f.Name} {r.name}: {off * 100f:0.0} cm out of its bounds");
                }
                yield return null;
            }
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "dead_weight.csv"), string.Join("\n", rows) + "\n");
            Debug.Log($"dead weight: {all.Count} falls, {rested} came to rest themselves, {faults.Count} limbs held up by nothing, {turned.Count} elbows and knees the wrong way\n" + string.Join("\n", rows));

            var cam = new GameObject("camera").AddComponent<Camera>();
            cam.transform.SetParent(_fight._root.transform);
            cam.tag = "MainCamera"; cam.fieldOfView = 28f; cam.farClipPlane = 200f; cam.backgroundColor = new Color(0.32f, 0.33f, 0.35f); cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.SetPositionAndRotation(Quaternion.Euler(50f, 0f, 0f) * new Vector3(0f, 0f, -38f), Quaternion.Euler(50f, 0f, 0f));
            yield return ScreenshotTests.Capture("dead_weight", 2400, 1600);

            Assert.That(skins, Is.Empty, "skins that lie out of their bounds");
            Assert.That(turned, Is.Empty, "elbows and knees bend one way");
            Assert.That(faults, Is.Empty, "limbs held up by nothing (test-results/dead_weight.csv)");
        }

        private static IEnumerator Seconds(float s) { for (var t = 0f; t < s; t += Time.deltaTime) yield return null; }

        private static SkinnedMeshRenderer Skin(GameObject go) =>
            go.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name.StartsWith("Body_") && r.name.Contains("LOD0"))
            ?? go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null).OrderByDescending(r => r.sharedMesh.vertexCount).First();

        private static readonly (HumanBodyBones Up, HumanBodyBones At, HumanBodyBones End)[] Bends =
        {
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand),
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot),
        };

        /// <summary>How far each elbow and knee is bent (left elbow, right, left knee, right; 0: straight, less: the wrong way), degrees.</summary>
        private static Vector4 Bent(Fallen f)
        {
            var bent = Vector4.zero;
            for (var k = 0; k < 4; k++)
            {
                var up = f.Animator.GetBoneTransform(Bends[k].Up); var at = f.Animator.GetBoneTransform(Bends[k].At).position;
                bent[k] = Vector3.SignedAngle(at - up.position, f.Animator.GetBoneTransform(Bends[k].End).position - at, up.rotation * f.Hinges[k]);
            }
            return bent;
        }

        // ---- the skin, by limb

        private static readonly Dictionary<string, (Part[] Parts, Vector3[] Hinges)> Known = new();

        /// <summary>Which limb each point of the body's skin belongs to: the nearest bone's, less how thick the limb is, as the body is made
        /// (its limbs apart; the meshes themselves are not readable, what is baked from them is). And what its elbows and knees turn about:
        /// in the Humanoid's neutral pose they are bent.</summary>
        private (Part[] Parts, Vector3[] Hinges) Made(string id)
        {
            if (Known.TryGetValue(id, out var known)) return known;
            var go = Object.Instantiate(_fight._cat.Get(id), new Vector3(0f, 0f, 60f), Quaternion.identity, _fight._root.transform);
            var a = go.GetComponentInChildren<Animator>(); var bones = Bones(a);
            var parts = Baked(Skin(go), out _).Select(p => bones.OrderBy(b => FromLine(p, b.A, b.B) - b.Thick).First().Part).ToArray();
            using (var hp = new HumanPoseHandler(a.avatar, a.transform))
            {
                var pose = new HumanPose();
                hp.GetHumanPose(ref pose);
                for (var i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f;
                hp.SetHumanPose(ref pose);
            }
            var hinges = Bends.Select(b =>
            {
                var up = a.GetBoneTransform(b.Up); var at = a.GetBoneTransform(b.At).position; var u = at - up.position; var l = a.GetBoneTransform(b.End).position - at;
                Assert.That(Vector3.Angle(u, l), Is.InRange(40f, 120f), $"{id}: the {b.At} is bent in the neutral pose (else it tells of no hinge)");
                return Quaternion.Inverse(up.rotation) * Vector3.Cross(u, l).normalized;
            }).ToArray();
            Object.Destroy(go);
            return Known[id] = (parts, hinges);
        }

        private static List<(Part Part, Vector3 A, Vector3 B, float Thick)> Bones(Animator a)
        {
            var l = new List<(Part, Vector3, Vector3, float)>();
            Vector3? P(HumanBodyBones b) { var t = a.GetBoneTransform(b); return t != null ? t.position : null; }
            void Add(Part part, HumanBodyBones from, HumanBodyBones to, float thick) { if (P(from) is { } x && P(to) is { } y) l.Add((part, x, y, thick)); }
            Add(Part.Trunk, HumanBodyBones.Hips, HumanBodyBones.Spine, 0.14f); Add(Part.Trunk, HumanBodyBones.Spine, HumanBodyBones.Chest, 0.13f);
            Add(Part.Trunk, HumanBodyBones.Chest, HumanBodyBones.Neck, 0.13f);
            Add(Part.Trunk, HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, 0.05f); Add(Part.Trunk, HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, 0.05f);
            Add(Part.Trunk, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, 0.11f);
            if (P(HumanBodyBones.Head) is { } head) l.Add((Part.Head, head, head + Vector3.up * 0.15f, 0.09f));
            void Limb(Part arm, Part leg, bool left)
            {
                var (ua, la, h) = left ? (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand) : (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
                Add(arm, ua, la, 0.05f); Add(arm + 1, la, h, 0.04f);
                var first = left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal;
                for (var k = 0; k < 5; k++) { Add(arm + 2, h, first + 3 * k, 0.025f); Add(arm + 2, first + 3 * k, first + 3 * k + 2, 0.02f); }
                var (ul, ll, f, toes) = left ? (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes) : (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
                Add(leg, ul, ll, 0.075f); Add(leg + 1, ll, f, 0.05f); Add(leg + 2, f, toes, 0.05f);
                if (P(toes) is { } t && P(f) is { } an) { var on = t - an; on.y = 0f; l.Add((leg + 2, t, t + on.normalized * 0.05f, 0.04f)); l.Add((leg + 2, an, an + Vector3.down * 0.05f, 0.04f)); }
            }
            Limb(Part.UpperArmL, Part.ThighL, true); Limb(Part.UpperArmR, Part.ThighR, false);
            return l;
        }

        private static float FromLine(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a; var k = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * k).magnitude;
        }

        private static Vector3[] Baked(SkinnedMeshRenderer r, out int[] triangles)
        {
            var m = new Mesh();
            r.BakeMesh(m, true);
            var v = m.vertices; triangles = m.triangles;
            Object.Destroy(m);
            var l2w = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
            for (var i = 0; i < v.Length; i++) v[i] = l2w.MultiplyPoint3x4(v[i]);
            return v;
        }

        private static float OutOfBounds(SkinnedMeshRenderer r)
        {
            var b = r.bounds; var worst = 0f;
            foreach (var p in Baked(r, out _)) worst = Mathf.Max(worst, Mathf.Sqrt(b.SqrDistance(p)));
            return worst;
        }

        // ---- what is under it

        private static void Measure(Fallen f, bool quiet, float after, List<string> rows, List<string> faults)
        {
            var v = Baked(f.Skin, out var tris);
            Assert.That(f.Parts.Length, Is.EqualTo(v.Length), f.Name + "'s skin is the one it was made with");
            // the body's whole surface by its place from above
            var over = new Dictionary<(int, int), List<(float Y, Part Part)>>();
            (int, int) At(Vector3 p) => (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
            for (var t = 0; t < tris.Length; t += 3)
            {
                var a = v[tris[t]]; var b = v[tris[t + 1]]; var c = v[tris[t + 2]];
                var n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((a - b).magnitude, (b - c).magnitude, (c - a).magnitude) / (Cell * 0.7f)), 1, 40);
                for (var i = 0; i <= n; i++)
                    for (var j = 0; j <= n - i; j++)
                    {
                        var p = (a * (n - i - j) + b * i + c * j) / n; var k = At(p);
                        if (!over.TryGetValue(k, out var l)) over[k] = l = new List<(float, Part)>();
                        l.Add((p.y, f.Parts[tris[t]]));
                    }
            }
            Vector3 J(HumanBodyBones b) => f.Animator.GetBoneTransform(b).position;
            var bent = Bent(f);
            string One(Part part, float low, string under, float gap, bool? held, string was = "", string now = "") =>
                $"{f.Name},\"{f.How}\",{quiet},{after:0.0},{part},{low * 100f:0.0},{under},{(float.IsInfinity(gap) ? "" : (gap * 100f).ToString("0.0"))},{(held == null ? "" : held.Value ? "in the air" : "no")},{was},{now}";

            // what is under a limb's outer part, and how near: (own: the parts that are the limb's own)
            (float Low, string Under, float Gap) Look(Vector3 joint, float reach, params Part[] own)
            {
                var low = float.PositiveInfinity; var under = "nothing"; var gap = float.PositiveInfinity;
                for (var i = 0; i < v.Length; i++)
                {
                    if (!own.Contains(f.Parts[i]) || (v[i] - joint).magnitude < reach) continue;
                    low = Mathf.Min(low, v[i].y);
                    if (v[i].y < gap) { gap = v[i].y; under = "the ground"; }
                    if (!over.TryGetValue(At(v[i]), out var there)) continue;
                    foreach (var (y, part) in there)
                        if (!own.Contains(part) && v[i].y - y > -0.05f && v[i].y - y < gap) { gap = v[i].y - y; under = part.ToString(); }
                }
                if (gap > On)
                {
                    // (a thing lying there, their weapon)
                    foreach (var i in Enumerable.Range(0, v.Length).Where(i => own.Contains(f.Parts[i]) && (v[i] - joint).magnitude >= reach).OrderBy(i => v[i].y).Take(40))
                        if (Physics.Raycast(v[i] + Vector3.up * 0.03f, Vector3.down, out var hit, gap + 0.03f, ~0, QueryTriggerInteraction.Ignore) && hit.distance - 0.03f < gap) { gap = hit.distance - 0.03f; under = hit.collider.name; }
                }
                return (low, gap <= On ? under : "nothing", gap);
            }
            void Limb(HumanBodyBones joint, HumanBodyBones mid, HumanBodyBones end, float hangs, string was, string now, Part part, params Part[] beyond)
            {
                var own = new[] { part }.Concat(beyond).ToArray(); var from = J(joint); var to = J(end); var reach = (J(mid) - from).magnitude + (to - J(mid)).magnitude;
                var (low, under, gap) = Look(from, reach * Out, own);
                var alone = Look(from, 0f, part);
                var held = gap > On && low > Air && to.y > from.y - hangs * reach;
                rows.Add(One(part, alone.Low, under, gap, held, was, now));
                if (held) faults.Add($"{f.Name} ({f.How}): {part}{(beyond.Length > 0 ? " and what is beyond it" : "")}, its outer part {low * 100f:0.0} cm up, {gap * 100f:0.0} cm over what is under it");
            }
            var head = Look(J(HumanBodyBones.Head), 0f, Part.Head);
            rows.Add(One(Part.Head, head.Low, head.Under, head.Gap, null));
            // (a hand hangs once it is under its wrist; a forearm or a shin, or a whole limb, once it is a third of the way to straight down)
            Limb(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.35f, "", "", Part.UpperArmL, Part.ForearmL, Part.HandL);
            Limb(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.35f, $"{f.Bent.x:0}", $"{bent.x:0}", Part.ForearmL, Part.HandL);
            Limb(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleDistal, 0f, "", "", Part.HandL);
            Limb(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.35f, "", "", Part.UpperArmR, Part.ForearmR, Part.HandR);
            Limb(HumanBodyBones.RightLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.35f, $"{f.Bent.y:0}", $"{bent.y:0}", Part.ForearmR, Part.HandR);
            Limb(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleDistal, 0f, "", "", Part.HandR);
            Limb(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.35f, "", "", Part.ThighL, Part.ShinL, Part.FootL);
            Limb(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.35f, $"{f.Bent.z:0}", $"{bent.z:0}", Part.ShinL, Part.FootL);
            Limb(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.35f, "", "", Part.ThighR, Part.ShinR, Part.FootR);
            Limb(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.35f, $"{f.Bent.w:0}", $"{bent.w:0}", Part.ShinR, Part.FootR);
            // (a foot turns little about its ankle: it is held as its shin is; how high it is)
            foreach (var foot in new[] { Part.FootL, Part.FootR }) { var l = Look(J(foot == Part.FootL ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot), 0f, foot); rows.Add(One(foot, l.Low, l.Under, l.Gap, null)); }
        }
    }
}
