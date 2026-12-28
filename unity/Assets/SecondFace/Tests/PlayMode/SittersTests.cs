using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Npc;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>The people of a place sit where their hours have them sit (<see cref="Sitters"/>, V197), in the town of the first act as it is played: put there by the
    /// clock they sit at once; coming from elsewhere they walk to the seat, turn and sit, without a jump; they stay down while their hours last, nobody else takes the
    /// seat; they are on their feet before a fight, and stand again when their hours send them on. Pictures at the game's own camera.</summary>
    public class SittersTests : IPrebuildSetup
    {
        /// <summary>The town stands as the app has it, with its seats.</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp() { yield return BootTests.Clear(); }

        private static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }
        /// <summary>Waits, and has the game's camera draw as it goes: the runner shows no window, and whoever no camera draws is not posed (their animators are
        /// let rest while unseen, as on the phone).</summary>
        /// <summary>Has its say once every rule of a frame has had its own: what a frame shows is known only then.</summary>
        [DefaultExecutionOrder(200)]
        private sealed class Late : MonoBehaviour { public System.Action Do; private void LateUpdate() => Do?.Invoke(); }

        private static void Draw() { if (Camera.main != null) { var rt = CameraPicture.Take(Camera.main, 160, 90); if (rt != null) { rt.Release(); Object.Destroy(rt); } } }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            var t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < seconds && !done())
            {
                Draw();
                yield return null;
            }
        }
        private static bool Due(Townsperson p) => p != null && !p.Inside && p.gameObject.activeInHierarchy && p.Entry != null && Sitting.Is(p.Entry.Spot) && !Routine.Hidden(p.Entry);
        private static bool Seated(Townsperson p)
        {
            var a = p.Animator; if (a == null || !Sitters.Sits(p)) return false;
            return a.GetCurrentAnimatorStateInfo(0).IsTag(SeatTurn.Tag) && !a.IsInTransition(0);
        }

#if UNITY_EDITOR
        /// <summary>One sits at the height the chair's own mesh has its seat (the maps have one kind of chair).</summary>
        [Test]
        public void AChairIsSatOnAtItsOwnHeight()
        {
            var chair = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlaceKinds.Furnish + "chair.fbx"); Assert.That(chair, Is.Not.Null);
            var filter = chair.GetComponentInChildren<MeshFilter>(); var mesh = filter.sharedMesh; var v = mesh.vertices; var t = mesh.triangles; var at = filter.transform.localToWorldMatrix;
            var wide = new Dictionary<int, float>();   // (level, facing up: how much of it at each centimetre)
            for (var i = 0; i < t.Length; i += 3)
            {
                Vector3 a = at.MultiplyPoint3x4(v[t[i]]), b = at.MultiplyPoint3x4(v[t[i + 1]]), c = at.MultiplyPoint3x4(v[t[i + 2]]); var n = Vector3.Cross(b - a, c - a);
                if (n.y < 0.95f * n.magnitude || n.magnitude < 1e-8f) continue;
                var h = Mathf.RoundToInt(a.y * 100f); wide.TryGetValue(h, out var w); wide[h] = w + n.magnitude * 0.5f;
            }
            Assert.That(wide.OrderByDescending(p => p.Value).First().Key / 100f, Is.EqualTo(Sitting.ChairTop).Within(0.011f));
        }
#endif

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheySitWhereTheirHoursHaveThemSit()
        {
            Bootstrap boot = null;
            yield return ContentEventsTests.BootAtShale(b => boot = b);
            var walk = boot.Walkabout;
            for (var i = 0; i < 3; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; }
            Assert.That(walk.Sitters, Is.Not.Null);
            var seats = Object.FindObjectsByType<PlaceMarker>(FindObjectsSortMode.None).Where(m => m.Kind == "sit").ToList();
            Assert.That(seats, Is.Not.Empty, "the place was built with its seats");
            // the hours in which somebody of the town is due at a seat, and nobody
            var clock = boot.Stage.Clock; var due = new Dictionary<int, List<string>>();
            for (var h = 6; h < 24; h++)
                due[h] = walk.People.Residents.Where(r => { var e = Routine.Now(r.Placement, r.Def, h + 0.2); return e != null && Sitting.Is(e.Spot) && !Routine.Hidden(e) && seats.Any(m => m.Id == e.Spot && m.Map == r.Map.Id); }).Select(r => r.Id).ToList();
            Debug.Log("sitters|seats " + seats.Count + "|due by hour " + string.Join(" ", due.Select(d => $"{d.Key}:{d.Value.Count}")));
            Assert.That(due.Values.Any(d => d.Count > 0), Is.True, "somebody is due at a seat in some hour of the day");
            var hour = due.OrderByDescending(d => d.Value.Count).ThenBy(d => d.Key).First().Key;
            // (the seat of somebody due then, the nearest: the engine gives the markers in no order, and the first of them can stand in a place whose ground is not made yet)
            var here = walk.Walker.transform.position;
            var seat0 = due[hour].Select(id => walk.People.Resident(id)).Select(r => (R: r, Spot: Routine.Now(r.Placement, r.Def, hour + 0.2).Spot)).Select(x => seats.First(m => m.Id == x.Spot && m.Map == x.R.Map.Id).transform.position)
                .OrderBy(at => Flat(at, here)).First();
            IEnumerator By(Vector3 at)
            {
                // (in the seat's own room: a point two and a half metres off may lie behind a wall, and then whoever sits there is not seen, and nobody unseen is posed)
                Assert.That(NavMesh.SamplePosition(at, out var by, 2f, NavMesh.AllAreas), Is.True, "ground by the seat");
                Vector3? stand = null; var way = new NavMeshPath();
                foreach (var far in new[] { 2.5f, 1.8f, 3.5f })
                    for (var k = 0; k < 12 && stand == null; k++)
                    {
                        if (!NavMesh.SamplePosition(at + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * far, out var q, 0.5f, NavMesh.AllAreas) || Flat(q.position, at) < 1.2f) continue;
                        if (!NavMesh.CalculatePath(q.position, by.position, NavMesh.AllAreas, way) || way.status != NavMeshPathStatus.PathComplete) continue;
                        var long_ = 0f; for (var c = 1; c < way.corners.Length; c++) long_ += Vector3.Distance(way.corners[c - 1], way.corners[c]);
                        if (long_ < far + 1.5f) stand = q.position;
                    }
                Assert.That(stand, Is.Not.Null, "a place to look at the seat from");
                var h = stand.Value;
                walk.Walker.Agent.Warp(h); walk.Rig.Follow(walk.Walker.transform);
                walk.Rig.View(Mathf.Atan2(at.x - h.x, at.z - h.z) * Mathf.Rad2Deg, 50f, 8f);
                yield return Until(() => false, 2f);
                Debug.Log($"sitters|looked at from {Flat(h, at):0.0} m, the seat at {Camera.main.WorldToViewportPoint(at + Vector3.up)} of the picture; {walk.People.StandingPeople.Count(p => p.GetComponentsInChildren<Renderer>().Any(r => r.isVisible))} people seen");
            }
            clock.SetHour(hour + 0.2);
            yield return By(seat0);
            Townsperson one = null;
            yield return Until(() => (one = walk.People.StandingPeople.FirstOrDefault(p => Due(p) && Sitters.Sits(p))) != null, 120f);
            var about = string.Join("; ", walk.People.StandingPeople.Where(Due).Select(p => $"{p.Id} for {p.Entry.Spot}, held {p.Held}, {Flat(p.transform.position, seat0):0.0} m off, on ground {p.Agent != null && p.Agent.enabled && p.Agent.isOnNavMesh}"));
            Assert.That(one, Is.Not.Null, $"at {hour}:12 one of those due sits ({about})");
            yield return Until(() => Seated(one), 10f);
            var seat = seats.First(m => m.Id == one.Entry.Spot && m.Map == one.Map.Id);

            void Sat(string when)
            {
                Assert.That(Seated(one), Is.True, $"{when}: {one.Id} sits (down {Sitters.Sits(one)}, in the sit {one.Animator.GetCurrentAnimatorStateInfo(0).IsTag(SeatTurn.Tag)}, changing {one.Animator.IsInTransition(0)}, near {one.Full}, seen {one.GetComponentsInChildren<Renderer>().Any(r => r.isVisible)})");
                var hips = one.Animator.GetBoneTransform(HumanBodyBones.Hips).position;
                Debug.Log($"sitters|{when}|{one.Id}|{seat.Id} on {seat.Ref}|hips {Flat(hips, seat.transform.position) * 100f:0} cm from its middle, {(hips.y - one.transform.position.y) * 100f:0} cm up|turned {Quaternion.Angle(one.transform.rotation, seat.transform.rotation):0.0}°");
                Assert.That(Flat(hips, seat.transform.position), Is.LessThan(0.35f), $"{when}: the hips are over the seat");
                // (V199) the pelvis at the height of its own seat, and what rests of the soles on the floor
                var fit = one.Animator.GetComponent<SeatFit>(); Assert.That(fit, Is.Not.Null, $"{when}: fitted to the seat");
                var top = seat.Ref == "stool" ? Sitting.StoolTop : Sitting.ChairTop; var (l, r) = fit.Soles();
                var under = one.Animator.transform.position; var ray = Physics.Raycast(under + one.Animator.transform.forward * 0.32f + Vector3.up * 0.45f, Vector3.down, out var floor, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Debug.Log($"sitters|{when}|the floor before the seat {(ray ? ((floor.point.y - under.y) * 100f).ToString("0.0") + " cm from the body's zero, " + floor.collider.name : "not found")}|the walkable ground {(NavMesh.SamplePosition(under, out var mesh, 1f, NavMesh.AllAreas) ? ((mesh.position.y - under.y) * 100f).ToString("0.0") : "none")} cm");
                Debug.Log($"sitters|{when}|soles {l * 100f:0.0} and {r * 100f:0.0} cm over the floor|pelvis {(hips.y - one.Animator.transform.position.y - top) * 100f:0.0} cm over the seat");
                Assert.That(hips.y - one.Animator.transform.position.y - top, Is.EqualTo(fit.Pelvis).Within(0.015f), $"{when}: at its seat's height");
                Assert.That(Mathf.Min(l, r), Is.InRange(-0.01f, 0.01f), $"{when}: a sole on the floor");
                Assert.That(Quaternion.Angle(one.transform.rotation, seat.transform.rotation), Is.LessThan(5f), $"{when}: facing as the seat does");
            }
            yield return By(seat.transform.position); yield return Until(() => Seated(one), 10f);
            if (!Seated(one))
                Debug.Log($"sitters|not seated|{one.Id} at {Camera.main.WorldToViewportPoint(one.transform.position + Vector3.up)} of the picture, {Flat(one.transform.position, seat.transform.position):0.00} m from the seat|" +
                          string.Join(", ", one.GetComponentsInChildren<Renderer>(true).Take(6).Select(x => $"{x.name} on {x.enabled && x.gameObject.activeInHierarchy} seen {x.isVisible} layer {x.gameObject.layer}")));
            Sat("put there by the clock"); PlacesPlayTests.Shot(Camera.main, "sit_by_the_clock", 1600, 900);
            Assert.That(walk.Sitters.Taken(seat.transform.position), Is.True, "the seat is taken");
            var still = one.transform.position; yield return Until(() => false, 5f);
            Assert.That(Flat(still, one.transform.position), Is.LessThan(0.01f), "and stays"); Sat("five seconds on");

            // from elsewhere they walk to it, and nothing of it is a jump
            walk.Sitters.UpNow(one);
            Assert.That(Sitters.Sits(one), Is.False, "up");
            var off = Vector3.zero; var path = new NavMeshPath();
            for (var k = 0; k < 24 && off == Vector3.zero; k++)
            {
                var q = seat.transform.position + Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward * (k % 2 == 0 ? 7f : 5.5f);
                if (NavMesh.SamplePosition(q, out var hit, 1f, NavMesh.AllAreas) && NavMesh.CalculatePath(hit.position, one.transform.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) off = hit.position;
            }
            Assert.That(off, Is.Not.EqualTo(Vector3.zero), "somewhere to come from");
            one.Agent.Warp(off);
            var last = one.transform.position; float most = 0f, t0 = Time.realtimeSinceStartup; var walked = 0f; var shown = false; var half = false;
            Transform Foot(bool left) => one.Animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            (Vector3 L, Vector3 R)? feet = null; float slid = 0f, early = 0f; int ways = 0, unposed = 0;
            // (V208: on the way down and up the feet stay where they stand; read when the frame is done. Between frames, where the test's own loop runs, the body
            // has its new place and still the last pose, and the feet read there are off by the way it went in the frame: kept beside it, in the log)
            void Mid() { if (feet is { } f && one.Animator.GetComponent<SeatFit>().At is SeatFit.Stage.Down or SeatFit.Stage.Up) early = Mathf.Max(early, Vector3.Distance(f.L, Foot(true).position), Vector3.Distance(f.R, Foot(false).position)); }
            void Feet()
            {
                var f = one.Animator.GetComponent<SeatFit>();
                if (f == null || f.At is not (SeatFit.Stage.Down or SeatFit.Stage.Up)) { feet = null; return; }
                if (!Drawn.Written(one.Animator)) { unposed++; return; }   // (out of sight: no pose of its own this frame)
                ways++; feet ??= (Foot(true).position, Foot(false).position);
                slid = Mathf.Max(slid, Vector3.Distance(feet.Value.L, Foot(true).position), Vector3.Distance(feet.Value.R, Foot(false).position));
            }
            var late = new GameObject("late").AddComponent<Late>(); late.Do = Feet;
            while (Time.realtimeSinceStartup - t0 < 180f && !Seated(one))
            {
                yield return null; Draw();   // (nobody counts as seen between shots, and who is out of sight takes no new pose)
                var step = Flat(last, one.transform.position); last = one.transform.position; walked += step;
                most = Mathf.Max(most, step / Mathf.Max(Time.deltaTime, 1e-3f));
                if (!shown && Sitters.Sits(one)) { shown = true; PlacesPlayTests.Shot(Camera.main, "sit_sitting_down", 1600, 900); }
                Mid();
                if (!half && one.Animator.TryGetComponent<SeatFit>(out var way) && way.At == SeatFit.Stage.Down && way.In > 0.45f) { half = true; PlacesPlayTests.Shot(Camera.main, "sit_half_way_down", 1600, 900); }
            }
            Debug.Log($"sitters|walked {walked:0.0} m, at most {most:0.0} m/s, seated after {Time.realtimeSinceStartup - t0:0} s");
            Sat("after a walk"); PlacesPlayTests.Shot(Camera.main, "sit_after_a_walk", 1600, 900);
            Assert.That(walked, Is.GreaterThan(3f), "they walked there"); Assert.That(most, Is.LessThan(4f), "at a person's pace, without a jump");
            Assert.That(half, Is.True, "seen on the way down");

            // asked over, they get up as people do, and sit down again when nobody wants them
            var up = one.Animator.GetComponent<SeatFit>(); walk.Sitters.StartCoroutine(walk.Sitters.Rise(one)); var risen = false; t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && !(risen && up.At == SeatFit.Stage.None))
            {
                yield return null; Draw(); Mid();
                if (!risen && up.At == SeatFit.Stage.Up && up.In < 0.55f) { risen = true; PlacesPlayTests.Shot(Camera.main, "sit_half_way_up", 1600, 900); }
            }
            Assert.That(risen && up.At == SeatFit.Stage.None, Is.True, "on their feet, having got up"); PlacesPlayTests.Shot(Camera.main, "sit_got_up", 1600, 900);
            Object.Destroy(late.gameObject);
            Debug.Log($"sitters|down and up in {ways} frames, a foot moved {slid * 100f:0.0} cm at most; {unposed} frames without a pose; read between frames {early * 100f:0.0} cm");
            Assert.That(ways, Is.GreaterThan(4), "the ways down and up were seen"); Assert.That(slid, Is.LessThan(0.02f), "the feet stay where they stand");
            yield return Until(() => Seated(one), 60f); Sat("and down again");

            // before a fight everybody is on their feet, and back once it is over (nobody fights here: only the call is made)
            walk.Sitters.AllUp();
            Assert.That(Sitters.Sits(one), Is.False, "on their feet at once");
            Assert.That(one.Agent.updatePosition && one.Agent.updateRotation, Is.True, "their own legs again");
            yield return Until(() => Seated(one), 30f); Sat("after the call");

            // sent on by their hours
            var next = due.Where(d => d.Key != hour && !d.Value.Contains(one.Id)).Select(d => (int?)d.Key).FirstOrDefault();
            if (next is { } n)
            {
                clock.SetHour(n + 0.2);
                yield return Until(() => !Sitters.Sits(one), 10f);
                Assert.That(Sitters.Sits(one), Is.False, "their hours have them elsewhere");
                Assert.That(one.Inside || one.Agent.updatePosition, Is.True, "on their own legs, or gone in");
            }
        }
    }
}
