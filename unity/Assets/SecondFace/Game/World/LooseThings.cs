using System.Collections.Generic;
using SecondFace.Core.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The things that stand about on the ground, in the walkable mesh: furniture, crates, stools, planters, bushes, boulders, fallen trunks.
    /// The engine takes whatever is drawn for ground, and a person steps up 0.75 m (a quay's wall down to the bed of what is waded is 0.65),
    /// so people were walked up over cots, planters and rubble, in the air over the floor their feet look for (V93, 2026-12-27: of 4,086 bad
    /// metres in 55 maps 1,885 lay by a map's own furniture, most of the others by a yard's or the open land's things). A lower step does not
    /// cure it: it leaves the tops of things lower still, and cuts off the waded water of two maps whole and of four in part.
    /// So a thing that is no higher than a person is walked round, by the box it stands in; what lies flat is walked over; and what is taller
    /// (a tree, a tram, a gate) stays what it was, for one may pass under it or go into it.
    /// </summary>
    public static class LooseThings
    {
        /// <summary>What is taller than this may be passed under or gone into (m).</summary>
        public const float Tall = 2.2f;
        /// <summary>How far a box goes on below a thing's foot and over its top (m): the ground is not level, and nobody stands on it.</summary>
        private const float Past = 0.5f;

        /// <summary>The holders things hang under, and how many steps down the things themselves are: a map's props, the region's trees and
        /// wrecks, a city's bushes and bags, the yards' small scenes (a scene holds its things), and what is scattered over the open land.</summary>
        private static int Steps(string holder) => holder switch { "props" or "about" or "dressing" or "Props" => 1, "yards" => 2, _ => 0 };

        private static readonly Dictionary<int, int> Known = new();
        private static readonly Dictionary<Transform, Bounds> Boxes = new();
        private static readonly List<Transform> Of = new();

        /// <summary>The thing a piece belongs to (null: it is no loose thing).</summary>
        private static Transform Thing(Transform piece)
        {
            Transform one = piece, two = null;   // (the one above, and the one below it on the way up)
            for (var up = piece.parent; up != null; two = one, one = up, up = up.parent)
            {
                // (a name is a new string each time it is asked for: once for each holder)
                if (!Known.TryGetValue(up.GetInstanceID(), out var steps)) Known[up.GetInstanceID()] = steps = Steps(up.name);
                if (steps == 1) return one;
                if (steps == 2) return two;
            }
            return null;
        }

        /// <summary>A mesh the player cannot read goes in as its bounding box. After <see cref="AddTo"/>: a box no longer says whose it is, and a yard's
        /// stools and the land's bushes, scanned and not readable, stayed ground while they came in so (V93, 2026-12-27).</summary>
        public static void UnreadAsBoxes(List<NavMeshBuildSource> sources)
        {
            for (var i = 0; i < sources.Count; i++)
            {
                var s = sources[i];
                if (s.shape != NavMeshBuildSourceShape.Mesh || s.sourceObject is not Mesh mesh || mesh.isReadable) continue;
                var b = mesh.bounds;
                sources[i] = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = s.transform * Matrix4x4.Translate(b.center), size = b.size, area = s.area };
            }
        }

        /// <summary>Puts them into a build's sources: each thing's meshes out, its box in as ground nobody walks on.</summary>
        public static void AddTo(List<NavMeshBuildSource> sources)
        {
            if (Known.Count > 20000) Known.Clear();
            Boxes.Clear(); Of.Clear();
            foreach (var s in sources)
            {
                var thing = s.shape == NavMeshBuildSourceShape.Mesh && s.component != null && s.sourceObject is Mesh ? Thing(s.component.transform) : null;
                Of.Add(thing);
                if (thing == null) continue;
                // its box as it is turned, its own size: the corners of every piece of it
                var b = ((Mesh)s.sourceObject).bounds; var to = Matrix4x4.TRS(thing.position, thing.rotation, Vector3.one).inverse * s.transform;
                var had = Boxes.TryGetValue(thing, out var box);
                for (var q = 0; q < 8; q++)
                {
                    var p = to.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((q & 1) == 0 ? -1 : 1, (q & 2) == 0 ? -1 : 1, (q & 4) == 0 ? -1 : 1)));
                    if (!had) { box = new Bounds(p, Vector3.zero); had = true; } else box.Encapsulate(p);
                }
                Boxes[thing] = box;
            }
            var kept = 0;
            for (var k = 0; k < sources.Count; k++)
                if (Of[k] == null || Boxes[Of[k]].size.y > Tall) sources[kept++] = sources[k];
            sources.RemoveRange(kept, sources.Count - kept);
            // goods laid out on a blanket (a part of the place's one mesh, a foot high: people walked over them, 2026-12-27)
            foreach (var place in PlaceFloors.Live)
                if (place != null && place.isActiveAndEnabled)
                {
                    foreach (var b in place.Spread) Round(sources, place.transform.localToWorldMatrix * Matrix4x4.TRS(b.At, Quaternion.Euler(0f, b.Yaw, 0f), Vector3.one), b.Size);
                    // (their faces keep a person's middle off them already: the box is no wider than the wall)
                    foreach (var b in place.Blocks) Round(sources, place.transform.localToWorldMatrix * Matrix4x4.Translate(b.At), b.Size, 0f);
                }
            foreach (var (thing, box) in Boxes)
                if (box.size.y <= Tall && Stands(thing, box) > PlaceReach.Over) Round(sources, Matrix4x4.TRS(thing.position + thing.rotation * box.center, thing.rotation, Vector3.one), box.size);
        }

        /// <summary>The boxes nobody's middle comes into about a spot, as the walked ground there will be cut by them once it is made: for whoever must know before it is. Most
        /// furniture is drawn only and has no collider, so asking the physics finds none of it (V198: somebody stood between a bench and a planter, 2026-12-28).</summary>
        public static List<(Matrix4x4 Into, Vector3 Half)> About(Vector3 at, float reach)
        {
            var sources = PlaceNav.WorldSources(new Bounds(at, new Vector3(2 * reach, 8f, 2 * reach)));
            AddTo(sources);
            var boxes = new List<(Matrix4x4, Vector3)>();
            foreach (var s in sources)
                if (s.shape == NavMeshBuildSourceShape.ModifierBox && s.area == DeepWater.NotWalkable) boxes.Add((s.transform.inverse, s.size / 2));
            return boxes;
        }

        /// <summary>Whether a point on the ground lies in one of them, or within <paramref name="more"/> of one (m).</summary>
        public static bool In(List<(Matrix4x4 Into, Vector3 Half)> boxes, Vector3 p, float more = 0f)
        {
            foreach (var (into, half) in boxes)
            {
                var q = into.MultiplyPoint3x4(p);
                if (Mathf.Abs(q.x) < half.x + more && Mathf.Abs(q.y) < half.y && Mathf.Abs(q.z) < half.z + more) return true;
            }
            return false;
        }

        /// <summary>How high a thing stands over what it is put down on: what lies under its foot is in the ground. Pipes let half into the floor stand 19 cm and were
        /// taken for 38: six in a row shut a room of the first place, the quiet way out of it with it (2026-12-27).</summary>
        private static float Stands(Transform thing, in Bounds box) => thing.up.y > 0.98f && box.min.y < 0f ? Mathf.Min(box.size.y, box.max.y) : box.size.y;

        /// <summary>A box nobody walks on: a person's middle keeps their own half width off it, as off a wall.</summary>
        private static void Round(List<NavMeshBuildSource> sources, Matrix4x4 at, Vector3 size, float off = PlaceNav.AgentRadius) =>
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox, area = DeepWater.NotWalkable, transform = at,
                size = size + new Vector3(2 * off, 2 * Past, 2 * off),
            });
    }
}
