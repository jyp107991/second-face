using System;
using System.Collections.Generic;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>What the story brings to a place and takes away again (<see cref="MapDef.Stands"/>), where it stands, in metres of the
    /// map: rolling stock in the line of the track it is on. The plan knows nothing of them: whoever is there when one comes is walked round
    /// it by the ground itself.</summary>
    public static class PlaceStands
    {
        public sealed class Stand
        {
            public StandDef Def;
            public PlaceKinds.Model Model;
            public float X, Y, Z, Yaw;
        }

        public static List<Stand> Of(MapDef map, PlacePlan plan, RegionKit.Region region)
        {
            var list = new List<Stand>();
            foreach (var d in map.Stands ?? new List<StandDef>())
            {
                var model = PlaceKinds.For(map.Id, null, d.Id);
                if (model == null) throw new ArgumentException($"{map.Id}: nothing is drawn for {d.Id}");
                var (x, z) = plan.Centre(d.X, d.Y);
                var room = plan.RoomOf(d.X, d.Y);
                var s = new Stand { Def = d, Model = model, X = x, Y = room >= 0 ? CityKit.FloorTop(plan.Rooms[room]) : 0f, Z = z, Yaw = -90f * (((d.Rot % 4) + 4) % 4) };
                if (model.Rail)
                {
                    if (plan.Line(x, z) is { } line) s.Z = line.Z;
                    else if (region != null)
                        foreach (var t in region.Tracks)
                            if (t.AlongX && x > Math.Min(t.Ax, t.Bx) && x < Math.Max(t.Ax, t.Bx) && Math.Abs(t.Az - z) < 3.2f) { s.Z = t.Az; s.Y = RegionKit.RailTop; break; }
                }
                list.Add(s);
            }
            return list;
        }
    }
}
