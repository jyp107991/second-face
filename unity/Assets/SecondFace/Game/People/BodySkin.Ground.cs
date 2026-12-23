using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>(TEMP lie, m3feet 2026-12-23, branch wip/pick-lie only: the ground rule of PREREG_PRONE_MOTION, amendments 4 and 5) The skin a lying
    /// body rests on, from its own points and its bones as they stand now, with the clothes worn over them.</summary>
    public sealed partial class BodySkin
    {
        private Matrix4x4[] _low;

        /// <summary>The lowest height (world) of the trunk's and the thighs' skin now.</summary>
        public bool LowestBody(out float y)
        {
            y = float.PositiveInfinity;
            if (!Ready) return false;
            ReadBones();
            for (int i = Begin(Part.Torso), n = End(Part.ThighR); i < n; i++) { var h = SkinNow(i).y; if (h < y) y = h; }
            return !float.IsInfinity(y);
        }

        /// <summary>A hand's points now (world), added to <paramref name="to"/>.</summary>
        public void HandPoints(bool left, List<Vector3> to)
        {
            if (!Ready) return;
            ReadBones();
            var p = left ? Part.HandL : Part.HandR;
            for (int i = Begin(p), n = End(p); i < n; i++) to.Add(SkinNow(i));
        }

        private void ReadBones()
        {
            if (_low == null || _low.Length != _bones.Length) _low = new Matrix4x4[_bones.Length];
            foreach (var b in _set.UsedBones) _low[b] = _bones[b].localToWorldMatrix;
        }

        // one point as PoseCore poses it (its two bones, and up to two more), out by its clothes; no flank corrective (a hanging arm's)
        private Vector3 SkinNow(int i)
        {
            float w = _set.W[i], w1 = _set.W1 != null ? _set.W1[i] : 1f - w;
            ref var m0 = ref _low[_set.B0[i]]; ref var m1 = ref _low[_set.B1[i]];
            var p = m0.MultiplyPoint3x4(_set.P0[i]) * w + m1.MultiplyPoint3x4(_set.P1[i]) * w1;
            var n = m0.MultiplyVector(_set.N0[i]) * w + m1.MultiplyVector(_set.N1[i]) * w1;
            var xn = _set.XN != null ? _set.XN[i] : 0;
            for (var x = 0; x < xn && x < 2; x++)
            {
                ref var mx = ref _low[_set.XB[i * 2 + x]]; var wx = _set.XW[i * 2 + x];
                p += mx.MultiplyPoint3x4(_set.XP[i * 2 + x]) * wx; n += mx.MultiplyVector(_set.XNo[i * 2 + x]) * wx;
            }
            return p + n.normalized * _off[i];
        }
    }
}
