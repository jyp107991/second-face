using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Combat;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The step before a blow, walked (Core <see cref="Battle.StepIn"/>: whoever strikes comes up to contact first; COMBAT.md C11). It is a
    /// walk like any other of the fight's, on the mesh to the battle's place, its MoveBegun and MoveEnded raised, ending turned as the blow
    /// begins; one whose body is still walking its last move walks on into it through that move's goal. A fighter who is not the turn's (a
    /// guard, an answer to a miss) stands carved: the carve is cleared for the step and cut again where the blow leaves them.
    /// </summary>
    public sealed partial class Combat
    {
        /// <summary>Metres off its place under which a body has no step to walk.</summary>
        private const float StepLeast = 0.03f;

        private IEnumerator StepUp(BattleUnit u, BlowStep s, double facing)
        {
            var v = ViewOf(u);
            if (s == null || !s.Taken || v?.Body == null) yield break;
            // (a clip that applies its root still moves the body: its end first, the step sets off from there)
            var until = Time.time + StandBound;
            while ((Applying(u) || EndPending(u)) && Time.time < until) yield return null;
            var body = v.Body;
            if (u != _turnUnit)
            {
                Uncarve(u);
                if (_pending.Count > 0) yield return CarvesSettled();
                var ag = AgentOf(u);
                if (ag != null && HeldAgents.Remove(ag)) { ag.enabled = true; ag.Warp(body.position); }
            }
            var joins = v.Walking && _ends.ContainsKey(u);
            var from = !joins ? body.position : _queuedTo.TryGetValue(u, out var q) ? q : _ends[u].Goal;
            var to = WorldOrigin.ToUnity(s.X, from.y, s.Z);
            if (NavMesh.SamplePosition(from, out var fh, 1f, NavMesh.AllAreas)) from = fh.position;
            if (NavMesh.SamplePosition(to, out var th, 1f, NavMesh.AllAreas)) to = new Vector3(to.x, th.position.y, to.z);
            PlaceY(u, s.X, s.Z, to.y);
            if (Flat(from, to) < StepLeast) { yield return Arrive(u); yield break; }
            var path = new NavMeshPath();
            var corners = NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete && path.corners.Length > 1
                ? new List<Vector3>(path.corners) : new List<Vector3> { from, to };
            corners[corners.Count - 1] = to;
            var metres = 0f;
            for (var i = 1; i < corners.Count; i++) metres += Vector3.Distance(corners[i - 1], corners[i]);
            var move = ++_moveIds;
            Debug.Log($"Combat STEP IN: {s}{(joins ? ", walked on into" : "")}");
            if (joins && WalkOn(u, from, to, corners, metres, move, facing)) { yield return Arrive(u); yield break; }
            yield return Arrive(u);
            MoveBegun?.Invoke(u, body, from, to, metres, corners, move);
            _walkingNow = u;
            v.FaceWalk(facing);
            try { yield return v.OnMove(to, corners, true); }
            finally { _walkingNow = null; }
            MoveEnded?.Invoke(u, body, to, move);
        }

        /// <summary>A blow the battle ordered outside its striker's own attack, shown: an answer to a miss, one carried on, a guard's. Its step,
        /// then the blow up to where it lands; whoever is not the turn's stands again.</summary>
        private IEnumerator ShowBlow(BattleHit f)
        {
            var u = f.Attacker;
            var fv = ViewOf(u); var at = BodyOf(f.Defender);
            if (fv?.Body == null || at == null) yield break;
            var p = f.Strikes.Count > 0 ? f.Strikes[0] : null;
            if (p != null) yield return StepUp(u, _battle.StepsIn.LastOrDefault(s => s.Unit == u && s.X == p.FromX && s.Z == p.FromZ), p.FromFacing);
            fv.FaceNext(f.Facing);
            yield return fv.OnAim(at.position);
            yield return Caught(ViewOf(f.Defender));   // (as every blow: none is swung at a body that has yet to begin its last dodge)
            Heard?.Swing(u, fv.Body.position + Vector3.up * 1.2f);
            yield return fv.OnStrike(at.position, f.Result != null && f.Result.Hits.Any(h => h.Hit), p);
            if (u != _turnUnit) Stand(u);
        }
    }
}
