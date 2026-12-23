using System.Collections.Generic;
using SecondFace.Core.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.World
{
    /// <summary>
    /// A chunk's water where it is too deep to walk in (<see cref="WorldWater.Deep"/>), kept on its sheet: the walkable ground round the
    /// walker (<see cref="WorldNav"/>) is built without what lies in it. The sheet itself is no ground, and without this whoever walked on
    /// from a shore went down along the sea's bed and out of sight under the water.
    /// </summary>
    public sealed class DeepWater : MonoBehaviour
    {
        /// <summary>NavMesh's own area for ground nobody walks on.</summary>
        public const int NotWalkable = 1;

        public List<WorldWater.Box> Boxes = new();
        private static readonly List<DeepWater> Live = new();

        private void OnEnable() => Live.Add(this);
        private void OnDisable() => Live.Remove(this);

        /// <summary>Whether a point lies in water too deep to walk in (<paramref name="under"/>: or stands over it, on a deck or on nothing).</summary>
        public static bool At(Vector3 p, bool under = false)
        {
            foreach (var w in Live)
            {
                if (w == null || w.Boxes == null) continue;
                var q = p - w.transform.position;
                foreach (var b in w.Boxes) if (q.x >= b.X0 && q.x <= b.X1 && q.z >= b.Z0 && q.z <= b.Z1 && (under || q.y <= b.Top)) return true;
            }
            return false;
        }

        /// <summary>Whether it is deep water that keeps somebody from a point: it lies in it, or the way there ends with deep water between.</summary>
        public static bool Stops(Vector3 from, Vector3 to)
        {
            if (At(to)) return true;
            if (!NavMesh.SamplePosition(from, out var a, 4f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var b, 4f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            if (NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) return false;
            var end = path.corners.Length > 0 ? path.corners[^1] : a.position;
            for (float d = 0f, l = Vector3.Distance(end, b.position); d < l; d += 2f) if (At(Vector3.MoveTowards(end, b.position, d), true)) return true;
            return false;
        }

        /// <summary>Adds the deep water that meets a volume to a build's sources.</summary>
        public static void AddTo(List<NavMeshBuildSource> sources, Bounds world)
        {
            foreach (var w in Live)
            {
                if (w == null || w.Boxes == null) continue;
                var at = w.transform.position;
                foreach (var b in w.Boxes)
                {
                    var box = new Bounds(at + new Vector3((b.X0 + b.X1) * 0.5f, (b.Top + b.Bottom) * 0.5f, (b.Z0 + b.Z1) * 0.5f), new Vector3(b.X1 - b.X0, b.Top - b.Bottom, b.Z1 - b.Z0));
                    if (!world.Intersects(box)) continue;
                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, transform = Matrix4x4.Translate(box.center), size = box.size, area = NotWalkable });
                }
            }
        }
    }
}
