using System;
using System.Collections.Generic;

namespace Ff8.Accessibility.Navigation;

internal sealed partial class WorldTerrain
{
    private const uint ResidentSectors = 0x02040340;
    private const uint TerrainBuffer = 0x00C75D04;
    private const int SectorBytes = WorldArchive.SectorSize;
    private const int BlockUnits = 2048;
    private const int Grid = 256;
    private const int XSpan = 0x40000;
    private const int YSpan = 0x30000;
    private const int SampleStep = 64;
    private const int ForestHeightOffset = 320;
    private const int LandStepLimit = 200;
    private readonly GuestMemory memory;
    private readonly Dictionary<int, uint> sectors;
    private readonly uint vehicle;
    private readonly Dictionary<(int Column, int Row), List<Face>> blocks = new();

    private readonly WorldArchive archive;
    private readonly byte events;

    internal WorldTerrain(GuestMemory memory, Dictionary<int, uint> sectors, uint vehicle,
        WorldArchive archive, byte events)
    {
        this.archive = archive;
        this.events = events;
        this.memory = memory;
        this.sectors = sectors;
        this.vehicle = vehicle;
    }

    internal static WorldTerrain Read(GuestMemory memory, uint vehicle = 128, WorldArchive archive = null)
    {
        if (!memory.Dword(TerrainBuffer, out uint storage) || storage is < 0x00400000 or > 0x7F000000 ||
            !memory.Dword(ResidentSectors, out uint pointer) || pointer == 0) return null;

        var sectors = new Dictionary<int, uint>();
        var visited = new HashSet<uint>();
        var node = new byte[12];
        while (pointer != 0)
        {
            if (visited.Count >= 64 || !visited.Add(pointer) || !memory.Read(pointer, node, node.Length)) return null;
            int number = BitConverter.ToInt16(node, 4);
            int slot = node[10];
            if (number is >= 0 and < 768 && slot < 64)
                sectors[number] = checked(storage + (uint)(slot * SectorBytes));
            pointer = BitConverter.ToUInt32(node, 0);
        }

        if (!memory.Byte(0x02036bb6, out byte events)) archive = null;
        return sectors.Count == 0 ? null : new WorldTerrain(memory, sectors, vehicle, archive, events);
    }

    internal bool TryGround(FieldPoint point, out FieldPoint ground, out bool entrance)
    {
        bool found = TrySurface(point, out ground, out Face surface);
        entrance = surface.Entrance;
        return found;
    }

    // Flying actors can be over water with no landing surface.
    internal bool IsResident(FieldPoint point)
    {
        int column = (int)Wrap(point.X + 0x60000, XSpan) / BlockUnits;
        int row = (int)Wrap(point.Y + 0x48000, YSpan) / BlockUnits;
        return sectors.ContainsKey(row / 4 * 32 + column / 4);
    }

    internal bool TryGardenLanding(FieldPoint point, out FieldPoint ground)
    {
        return TrySurface(point, out ground, out Face surface) && (surface.Permissions & 0x82) == 0x82 &&
            Math.Abs(ground.Z - point.Z) <= 32;
    }

    // The native Garden exit test checks the hull and tries the party at
    // eight headings, 700 units away. Both footprints include four edges.
    // Require resident terrain here. The archive is for planning only.
    internal bool CanLeaveGarden(FieldPoint origin, int yaw, Func<FieldPoint, bool> clear)
    {
        if (vehicle != 48 || !Fits(origin, 64, false) || !clear(origin)) return false;
        for (int turn = 0; turn < 8; turn++)
        {
            double angle = (yaw + turn * 512) * Math.PI / 2048;
            var spot = new FieldPoint(origin.X + Math.Floor(700 * Math.Cos(angle)),
                origin.Y + Math.Floor(700 * Math.Sin(angle)), origin.Z);
            if (Fits(spot, 32, true) && clear(spot)) return true;
        }
        return false;

        bool Fits(FieldPoint center, int radius, bool walking)
        {
            return FitsAt(0, 0) && FitsAt(radius, 0) && FitsAt(-radius, 0) &&
                FitsAt(0, radius) && FitsAt(0, -radius);

            bool FitsAt(int dx, int dy)
            {
                var sample = new FieldPoint(center.X + dx, center.Y + dy, center.Z);
                return IsResident(sample) &&
                    TrySurface(sample, out var floor, out var face, walking: walking) &&
                    (face.Permissions & 2) != 0 && Math.Abs(floor.Z - origin.Z) < 200;
            }
        }
    }

    internal bool TryPlayerGround(FieldPoint player, out FieldPoint ground)
    {
        if (vehicle == 50)
        {
            ground = player;
            return true;
        }
        return TrySurface(player, out ground, out _, playerHeight: vehicle != 48);
    }

    private bool TrySurface(FieldPoint point, out FieldPoint ground, out Face surface, bool playerHeight = false, bool walking = false)
    {
        ground = default;
        surface = default;
        double x = Wrap(point.X + 0x60000, XSpan);
        double y = Wrap(point.Y + 0x48000, YSpan);
        int column = (int)x / BlockUnits;
        int row = (int)y / BlockUnits;
        var key = (column, row);
        if (!blocks.TryGetValue(key, out List<Face> faces))
        {
            faces = ReadBlock(column, row);
            blocks.Add(key, faces);
        }
        if (faces == null) return false;

        var local = new FieldPoint(x - column * BlockUnits, -(y - row * BlockUnits), point.Z);
        double distance = double.PositiveInfinity;
        foreach (Face face in faces)
        {
            if (vehicle == 48 && (face.Permissions & (walking ? 0x80 : 0x20)) == 0) continue;
            if (!face.TryHeight(local, out double height)) continue;
            // The walking model draws below the treetop mesh. The route still
            // uses the mesh height that the native terrain collision follows.
            double displayedHeight = playerHeight && face.Forest ? height + ForestHeightOffset : height;
            double difference = Math.Abs(displayedHeight - point.Z);
            if (difference >= distance) continue;
            distance = difference;
            ground = new FieldPoint(point.X, point.Y, height);
            surface = face;
        }
        return distance <= (playerHeight ? 16 : double.MaxValue);
    }

    private byte Mask => vehicle switch { 32 or 33 or 132 => 0x40, 48 => 0x20, 49 => 0x10, _ => 0x80 };
    internal bool Traversable(FieldPoint start, FieldPoint end)
    {
        if (vehicle == 50) return true;
        if (!TrySurface(start, out _, out Face previousFace)) return false;
        int samples = Math.Max(1, (int)Math.Ceiling(start.PlanarDistance(end) / SampleStep));
        double previous = start.Z;
        bool leavingCliff = vehicle == 48 && archive?.NearCliff(start, events) == true;
        for (int sample = 1; sample <= samples; sample++)
        {
            FieldPoint point = FieldPoint.Between(start, end, sample / (double)samples);
            if (!TrySurface(new FieldPoint(point.X, point.Y, previous), out FieldPoint next, out Face nextFace) ||
                vehicle == 48 && nextFace.GroundId == 29 && previousFace.GroundId != 29 ||
                regionRoute && nextFace.Entrance && !previousFace.Entrance ||
                !previousFace.Forest && !nextFace.Forest && Math.Abs(next.Z - previous) >= LandStepLimit) return false;
            if (vehicle == 48 && archive != null && nextFace.GroundId is >= 31 and <= 34)
            {
                if (!archive.NearCliff(point, events)) leavingCliff = false;
                else if (!leavingCliff || sample == samples) return false;
            }
            previous = next.Z;
            previousFace = nextFace;
        }
        return Math.Abs(previous - end.Z) <= 32;
    }

    internal List<FieldPoint> FindRoute(FieldPoint start, FieldTarget target)
    {
        var end = target.Location.Position;
        if (target.Id == GardenTravel.Parked && vehicle is < 10 or 128)
        {
            if (target.CanConfirm) return new List<FieldPoint> { start };
            if (start.PlanarDistance(end) <= 1500 && BoardingRoute(start, end) is { } path)
                return path;
        }
        return FindRoute(start, end, target.Approach,
            target.StopAtInteractionRange ? target.InteractionDistance : 0, target.Waypoints);
    }

    // Contact with the hull can occur on a walkable triangle that forbids
    // boarding. For example the southwest approach from Shumi is 0xf5,
    // whereas the southeast side is 0xf7. Stay outside the hull until
    // there is a clear approach with the transfer bit on both sides of
    // the contact distance. The native contact slot still decides arrival.
    private List<FieldPoint> BoardingRoute(FieldPoint start, FieldPoint hull)
    {
        double bearing = Math.Atan2(start.Y - hull.Y, start.X - hull.X);
        bool Surface(double angle, int radius, out FieldPoint point, bool transfer)
        {
            var sample = new FieldPoint(hull.X + radius * Math.Cos(angle),
                hull.Y + radius * Math.Sin(angle), hull.Z);
            return TrySurface(sample, out point, out var face) && !face.Entrance &&
                (!transfer || (face.Permissions & 2) != 0 && Math.Abs(point.Z - hull.Z) < 200);
        }
        bool Boardable(double angle) => Surface(angle, 560, out _, true) &&
            Surface(angle, 640, out _, true) && Surface(angle, 720, out _, true);
        if (Boardable(bearing)) return null;

        var path = new List<FieldPoint>();
        int best = 9;
        List<FieldPoint> route = null;
        foreach (int side in new[] { 1, -1 })
        {
            path.Clear();
            var from = start;
            for (int i = 1; i < best; i++)
            {
                double angle = bearing + side * i * Math.PI / 8;
                if (!Surface(angle, 824, out var next, false) || !Traversable(from, next)) break;
                // Avoid stepping back through a town gate while circling.
                if (!TrySurface(FieldPoint.Between(from, next, .5), out _, out var middle) ||
                    middle.Entrance) break;
                path.Add(next);
                from = next;
                if (!Boardable(angle) || !Traversable(next, hull)) continue;
                best = i;
                route = new List<FieldPoint>(path) { hull };
            }
        }
        return route;
    }

    // The sea continues across both edges. Keep every waypoint in the
    // same local coordinates as the previous one, including for azimuth.
    internal static FieldPoint NearestCopy(FieldPoint origin, FieldPoint point) =>
        new(origin.X + Math.IEEERemainder(point.X - origin.X, XSpan),
            origin.Y + Math.IEEERemainder(point.Y - origin.Y, YSpan), point.Z);

    internal List<FieldPoint> FindRoute(FieldPoint start, FieldPoint end, FieldPoint? approach = null,
        double stopWithin = 0, FieldPoint[] waypoints = null)
    {
        if (vehicle == 48) archive?.Prepare(Mask, events, regionRoute);
        if (vehicle is 48 or 50) end = NearestCopy(start, end);
        if (vehicle == 50) return new List<FieldPoint> { end };
        if (waypoints == null && approach is FieldPoint via) waypoints = new[] { via };
        if (waypoints is { Length: > 0 })
        {
            var path = new List<FieldPoint>();
            foreach (FieldPoint waypoint in waypoints)
            {
                List<FieldPoint> leg = FindRoute(start, waypoint);
                if (leg == null) return null;
                path.AddRange(leg);
                start = waypoint;
            }
            List<FieldPoint> last = FindRoute(start, end, stopWithin: stopWithin);
            if (last == null) return null;
            path.AddRange(last);
            return path;
        }

        FieldPoint finish = end;
        bool useRange = stopWithin > SampleStep;
        // Keep a step of margin so the beacon does not stop just outside the native trigger.
        double contact = useRange ? stopWithin - SampleStep : 0;
        if (useRange)
        {
            double distance = start.PlanarDistance(end);
            if (distance <= contact) return new List<FieldPoint> { start };
            FieldPoint edge = FieldPoint.Between(end, start, contact / distance);
            if (TryGround(edge, out FieldPoint surface, out _) && Traversable(start, surface))
                return new List<FieldPoint> { surface };
        }
        else if (Traversable(start, end)) return new List<FieldPoint> { end };

        // The local radius search has a small exploration budget. For a
        // far encounter, plan to its terrain with the full world graph,
        // then trim the final leg where it enters the trigger radius.
        if (vehicle == 48 && useRange && start.PlanarDistance(end) > contact + BlockUnits &&
            archive != null && FindRoute(start, end) is { Count: > 0 } voyage)
        {
            var goal = voyage[^1];
            int i = voyage.FindIndex(p => p.PlanarDistance(goal) <= contact);
            var from = i == 0 ? start : voyage[i - 1];
            var to = voyage[i];
            for (int j = 0; j < 14; j++)
            {
                var mid = FieldPoint.Between(from, to, 0.5);
                if (mid.PlanarDistance(goal) > contact) from = mid;
                else to = mid;
            }
            voyage.RemoveRange(i, voyage.Count - i);
            if (TryGround(to, out var stop, out _)) voyage.Add(stop);
            else return null;
            return voyage;
        }

        if (!TryGridPoint(start, out FieldPoint origin) || !useRange && !TryGridPoint(end, out finish)) return null;

        if (archive != null && !useRange && start.PlanarDistance(end) > BlockUnits)
        {
            for (int attempt = 0; attempt < 48; attempt++)
            {
                if (!archive.TryPath(origin, finish, Mask, events, out var steps, regionRoute)) break;
                if (steps == null) return null;
                var leg = new List<FieldPoint> { origin };
                FieldPoint at = origin;
                bool blocked = false;
                foreach (var sample in steps)
                {
                    var step = vehicle == 48 ? NearestCopy(at, sample) : sample;
                    if (!TryGround(new FieldPoint(step.X, step.Y, at.Z), out var next, out _))
                    {
                        blocked = true;
                        break;
                    }
                    if (!Traversable(at, next))
                    {
                        archive.ExcludeEdge(at, step);
                        // A cliff often runs along many adjacent grid edges.
                        // Check its neighbours now instead of rediscovering
                        // the same obstruction one full ocean search at a time.
                        if (vehicle == 48 && !regionRoute) CheckCoast(at);
                        blocked = true;
                    }
                    leg.Add(next);
                    at = next;
                }
                if (leg.Count != steps.Count + 1) break;
                if (blocked) continue;
                var last = vehicle == 48 ? NearestCopy(at, end) : end;
                if (!Traversable(at, last)) break;
                leg.Add(last);
                return Shorten(start, leg);
            }
        }

        var previous = new Dictionary<FieldPoint, FieldPoint>();
        var costs = new Dictionary<FieldPoint, double> { [origin] = 0 };
        var pending = new PriorityQueue<(FieldPoint Point, double Cost), double>();
        pending.Enqueue((origin, 0), Math.Max(0, origin.PlanarDistance(finish) - contact));
        while (pending.TryDequeue(out var candidate, out _) && costs.Count < 2400)
        {
            FieldPoint point = candidate.Point;
            if (candidate.Cost > costs[point]) continue;
            if (useRange ? point.PlanarDistance(end) <= contact : point.PlanarDistance(finish) <= Grid && Traversable(point, end))
            {
                var path = new List<FieldPoint>();
                if (!useRange) path.Add(end);
                for (; point.PlanarDistance(origin) != 0; point = previous[point]) path.Add(point);
                path.Add(origin);
                path.Reverse();
                return Shorten(start, path);
            }

            foreach (var (dx, dy) in Moves)
            {
                var step = new FieldPoint(point.X + dx * Grid, point.Y + dy * Grid, point.Z);
                if (!TryGround(step, out FieldPoint neighbor, out _) || !Traversable(point, neighbor)) continue;
                double cost = candidate.Cost + point.Distance(neighbor);
                if (costs.TryGetValue(neighbor, out double old) && cost >= old) continue;
                costs[neighbor] = cost;
                previous[neighbor] = point;
                pending.Enqueue((neighbor, cost), cost + Math.Max(0, neighbor.PlanarDistance(finish) - contact));
            }
        }
        return null;
    }

    private void CheckCoast(FieldPoint center)
    {
        for (int y = -2; y <= 2; y++)
        for (int x = -2; x <= 2; x++)
        {
            var p = new FieldPoint(center.X + Grid * x, center.Y + Grid * y, center.Z);
            if (!TryGround(p, out var from, out _)) continue;
            foreach (var (dx, dy) in Moves)
            {
                var q = new FieldPoint(p.X + Grid * dx, p.Y + Grid * dy, from.Z);
                if (TryGround(q, out var to, out _) && !Traversable(from, to))
                    archive.ExcludeEdge(from, to);
            }
        }
    }

    private static readonly (int X, int Y)[] Moves =
        { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

    private bool TryGridPoint(FieldPoint point, out FieldPoint result)
    {
        result = default;
        double distance = double.PositiveInfinity;
        double x = Math.Round(point.X / Grid) * Grid, y = Math.Round(point.Y / Grid) * Grid;
        int radius = vehicle == 48 && archive?.NearCliff(point, events) == true ? 3 : 1;
        for (int row = -radius; row <= radius; row++)
        for (int column = -radius; column <= radius; column++)
        {
            var candidate = new FieldPoint(x + column * Grid, y + row * Grid, point.Z);
            double remaining = point.PlanarDistance(candidate);
            if (remaining >= distance || !TryGround(candidate, out FieldPoint ground, out _) ||
                !Traversable(point, ground)) continue;
            distance = remaining;
            result = ground;
        }
        return !double.IsPositiveInfinity(distance);
    }

    private List<FieldPoint> Shorten(FieldPoint start, List<FieldPoint> path)
    {
        var result = new List<FieldPoint>();
        for (int index = 0; index < path.Count;)
        {
            int next = path.Count - 1;
            if (path.Count > 48)
            {
                // Long paths can contain hundreds of samples. Grow a clear
                // segment geometrically instead of testing every distant point.
                next = index;
                for (int span = 1; next + 1 < path.Count; span *= 2)
                {
                    int limit = Math.Min(index + span, path.Count - 1);
                    if (!Traversable(start, path[limit])) break;
                    next = limit;
                }
            }
            else while (next > index && !Traversable(start, path[next])) next--;
            start = path[next];
            result.Add(start);
            index = next + 1;
        }
        return result;
    }

    private List<Face> ReadBlock(int column, int row)
    {
        int number = row / 4 * 32 + column / 4;
        int block = 4 + 4 * (row % 4 * 4 + column % 4);
        if (!sectors.TryGetValue(number, out uint sector))
        {
            if (archive == null) return null;
            ReadOnlySpan<byte> bytes = archive.Get(number, events);
            int at = BitConverter.ToInt32(bytes[block..]) & ~3;
            if (at is < 68 or > SectorBytes - 4) return null;
            return Decode(bytes[at], bytes[at + 1], bytes[(at + 4)..]);
        }
        // A failed live read is never replaced with archival data.
        if (!memory.Dword(sector + (uint)block, out uint offset)) return null;
        offset &= ~3u;
        if (offset is < 68 or > SectorBytes - 4) return null;

        var header = new byte[4];
        if (!memory.Read(sector + offset, header, header.Length)) return null;
        int faces = header[0], vertices = header[1];
        int length = 16 * faces + 8 * vertices;
        if (faces == 0 || vertices < 3 || offset + 4 + length > SectorBytes) return null;
        var data = new byte[length];
        if (!memory.Read(sector + offset + 4, data, data.Length)) return null;

        return Decode(faces, vertices, data);
    }

    private List<Face> Decode(int faces, int vertices, ReadOnlySpan<byte> data)
    {
        if (faces == 0 || vertices < 3 || 16 * faces + 8 * vertices > data.Length) return null;
        var points = new FieldPoint[vertices];
        for (int index = 0; index < vertices; index++)
        {
            int at = 16 * faces + 8 * index;
            points[index] = new FieldPoint(BitConverter.ToInt16(data[at..]), BitConverter.ToInt16(data[(at + 4)..]),
                BitConverter.ToInt16(data[(at + 2)..]));
        }
        var ground = new List<Face>();
        int flagOffset = vehicle == 50 ? 14 : 15;
        // Garden pilots also need the walking layer at the disembark point.
        byte passableMask = vehicle == 48 ? (byte)0xa0 : Mask;
        for (int index = 0; index < faces; index++)
        {
            int at = 16 * index;
            // Airship destinations use the landing flag. Other vehicles use
            // their movement bit in the separate passability byte.
            if ((data[at + flagOffset] & passableMask) == 0 || data[at] >= vertices ||
                data[at + 1] >= vertices || data[at + 2] >= vertices) continue;
            ground.Add(new Face(points[data[at]], points[data[at + 1]], points[data[at + 2]],
                (data[at + 14] & 8) != 0, data[at + 13] < 6, data[at + 15], data[at + 13]));
        }
        return ground;
    }

    private static double Wrap(double value, int span) => (value % span + span) % span;

    private readonly record struct Face(FieldPoint A, FieldPoint B, FieldPoint C, bool Entrance, bool Forest,
        byte Permissions, byte GroundId)
    {
        internal bool TryHeight(FieldPoint point, out double height)
        {
            height = 0;
            double area = FieldPoint.Side(A, B, C);
            if (Math.Abs(area) < 0.01) return false;
            double a = FieldPoint.Side(B, C, point) / area;
            double b = FieldPoint.Side(C, A, point) / area;
            double c = 1 - a - b;
            if (a < -1e-7 || b < -1e-7 || c < -1e-7) return false;
            height = a * A.Z + b * B.Z + c * C.Z;
            return true;
        }
    }
}
