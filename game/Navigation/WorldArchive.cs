using System;
using System.IO;
using System.Text;

namespace Ff8.Accessibility.Navigation;

// The native streamer discards sectors behind the party. Resolve only static
// collision in sectors it has evicted. All bytes stay in this game session.
internal sealed partial class WorldArchive
{
    internal const int SectorSize = 0x9000;
    private const int MeshLength = 835 * SectorSize;
    private readonly byte[] mesh;
    private WorldArchive(byte[] data) => mesh = data;

    internal static WorldArchive Open(string root, Action<string> log)
    {
        if (root == null) return null;
        try
        {
            using var file = new FileStream(Path.Combine(root, "main.zzz"), FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, 65536);
            using var reader = new BinaryReader(file, Encoding.ASCII);
            int count = reader.ReadInt32();
            if (count is < 3 or > 100000) throw new InvalidDataException();
            (long Start, int Size) fi = default, fl = default, fs = default;
            for (int i = 0; i < count; i++)
            {
                int length = reader.ReadInt32();
                if (length is < 1 or > 1024) throw new InvalidDataException();
                string name = Encoding.ASCII.GetString(reader.ReadBytes(length)).Replace('/', '\\').ToLowerInvariant();
                long start = reader.ReadInt64();
                int size = reader.ReadInt32();
                if (start < 0 || size < 0 || start > file.Length - size) throw new InvalidDataException();
                switch (name)
                {
                    case @"data\world.fi": fi = (start, size); break;
                    case @"data\world.fl": fl = (start, size); break;
                    case @"data\world.fs": fs = (start, size); break;
                }
                if (fi.Size > 0 && fl.Size > 0 && fs.Size > 0) break;
            }
            if (fl.Size is <= 0 or > 65536 || fi.Size is <= 0 or > 65536 || fs.Size < MeshLength)
                throw new InvalidDataException();
            file.Position = fl.Start;
            string[] names = Encoding.ASCII.GetString(reader.ReadBytes(fl.Size)).Split('\n');
            int index = Array.FindIndex(names, name => name.TrimEnd().Replace('/', '\\')
                .EndsWith(@"\world\dat\wmx.obj", StringComparison.OrdinalIgnoreCase));
            if (index < 0 || (index + 1) * 12 > fi.Size) throw new InvalidDataException();
            file.Position = fi.Start + index * 12;
            int bytes = reader.ReadInt32(), offset = reader.ReadInt32(), compression = reader.ReadInt32();
            if (bytes != MeshLength || offset < 0 || offset > fs.Size - bytes || compression != 0)
                throw new InvalidDataException();
            file.Position = fs.Start + offset;
            var data = new byte[bytes];
            file.ReadExactly(data);
            return new WorldArchive(data);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            log?.Invoke("World terrain archive unavailable. Using loaded sectors only. " + e.GetType().Name);
            return null;
        }
    }

    // The seven native replacement rectangles are selected by the current
    // world event flags. Their sector runs are row-major in WMX, starting at 768.
    private static readonly (int First, int Last, int Alternate)[] Changes =
    {
        (373, 572, 768), (149, 150, 824), (267, 267, 826), (274, 275, 827),
        (327, 327, 829), (214, 247, 830), (361, 361, 834)
    };

    internal static int Sector(int number, byte flags)
    {
        int x = number % 32, y = number / 32;
        for (int bit = 0; bit < Changes.Length; bit++)
        {
            if ((flags & (1 << bit)) == 0) continue;
            var (first, last, alternate) = Changes[bit];
            if (x >= first % 32 && x <= last % 32 && y >= first / 32 && y <= last / 32)
                return alternate + (y - first / 32) * (1 + last % 32 - first % 32) + x - first % 32;
        }
        return number;
    }

    // Zero marks impassable samples. -1 is passable but unvisited.
    // Positive values hold the preceding cell index plus one.
    private int[] regions;
    private byte movement, state;

    private const int Width = 1024, Height = 768;
    private static int Cell(FieldPoint point) =>
        ((int)Math.Round(point.Y / 256) + Height * 3 / 2) % Height * Width +
        (((int)Math.Round(point.X / 256) + Width / 2) & (Width - 1));

    private bool skipEntrances;
    private byte[] cliffs;

    internal bool NearCliff(FieldPoint point, byte flags) =>
        movement == 0x20 && state == flags && cliffs != null && cliffs[Cell(point)] != 0;

    private void Raster(int column, int row, ReadOnlySpan<byte> block, byte mask, ushort[] coverage)
    {
        int faces = block[0], vertices = block[1];
        int vertexStart = 4 + faces * 16;
        if (vertexStart + vertices * 8 > block.Length) return;
        Span<int> xs = stackalloc int[3], ys = stackalloc int[3];
        for (int i = 0; i < faces; i++)
        {
            int face = 4 + i * 16;
            if (skipEntrances && (block[face + 14] & 8) != 0) continue;
            // Garden movement bit 0x20 is set even on cliff walls. They
            // can deflect the hull back out to sea. Route via a beach.
            bool cliff = mask == 0x20 && block[face + 13] == 29;
            // Mask zero indexes only the Ragnarok landing surfaces.
            if (mask == 0 ? (block[face + 14] & 0x80) == 0 : (block[face + 15] & mask) == 0) continue;
            for (int v = 0; v < 3; v++)
            {
                int index = block[face + v];
                if (index >= vertices) return;
                int at = vertexStart + index * 8;
                xs[v] = BitConverter.ToInt16(block[at..]);
                ys[v] = -BitConverter.ToInt16(block[(at + 4)..]);
            }
            int x0 = Math.Max(0, (Math.Min(xs[0], Math.Min(xs[1], xs[2])) + 63) / 64);
            int x1 = Math.Min(31, Math.Max(xs[0], Math.Max(xs[1], xs[2])) / 64);
            int y0 = Math.Max(0, (Math.Min(ys[0], Math.Min(ys[1], ys[2])) + 63) / 64);
            int y1 = Math.Min(31, Math.Max(ys[0], Math.Max(ys[1], ys[2])) / 64);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int at = (row * 8 + y / 4) * Width + column * 8 + x / 4;
                ushort sample = (ushort)(1 << ((y % 4) * 4 + x % 4));
                if (!cliff && (coverage[at] & sample) != 0) continue;
                int a = (xs[1] - xs[0]) * (64 * y - ys[0]) - (ys[1] - ys[0]) * (64 * x - xs[0]);
                int b = (xs[2] - xs[1]) * (64 * y - ys[1]) - (ys[2] - ys[1]) * (64 * x - xs[1]);
                int c = (xs[0] - xs[2]) * (64 * y - ys[2]) - (ys[0] - ys[2]) * (64 * x - xs[2]);
                if (a >= 0 && b >= 0 && c >= 0 || a <= 0 && b <= 0 && c <= 0)
                {
                    if (cliff)
                    {
                        // Give a turning hull space beside the cliff. Only
                        // open water is padded, never the adjacent land.
                        int center = ((row * 8 + (y + 2) / 4) % Height) * Width +
                            (column * 8 + (x + 2) / 4) % Width;
                        cliffs[center] = 1;
                        for (int d = 0; d < Steps.Length; d++) cliffs[Neighbor(center, d)] = 1;
                        continue;
                    }
                    coverage[at] |= sample;
                    if (sample == 1 && (block[face + 14] & 8) == 0)
                        kinds[at] = WorldRegions.Kind(block[face + 13]);
                }
            }
        }
    }

    private static readonly (int X, int Y)[] Steps =
        { (0,-1), (0,1), (-1,0), (1,0), (-1,-1), (1,-1), (-1,1), (1,1) };

    private int Neighbor(int at, int d)
    {
        var (dx, dy) = Steps[d];
        int x = at % Width + dx, y = at / Width + dy;
        if ((uint)x < Width && (uint)y < Height) return y * Width + x;
        if (movement != 0x20) return -1;
        return ((y + Height) % Height) * Width + ((x + Width) % Width);
    }
    private readonly int[] queue = new int[Width * Height];
    private readonly byte[] rejected = new byte[Width * Height];
    private int source = -1, visited;

    // Build the coast mask before snapping the start and destination
    // to grid cells, including on the first press after boarding.
    internal void Prepare(byte mask, byte flags, bool avoidEntrances)
    {
        if (regions == null || movement != mask || state != flags || skipEntrances != avoidEntrances)
        {
            skipEntrances = avoidEntrances;
            movement = mask;
            state = flags;
            source = -1;
            visited = 0;
            Array.Clear(rejected);
            Array.Clear(kinds);
            regions = new int[Width * Height];
            cliffs = mask == 0x20 ? new byte[regions.Length] : null;
            var coverage = new ushort[regions.Length];
            for (int n = 0; n < 768; n++)
            {
                var sector = Get(n, flags);
                for (int b = 0; b < 16; b++)
                {
                    int at = BitConverter.ToInt32(sector[(4 + b * 4)..]) & ~3;
                    if (at is < 68 or > SectorSize - 4) continue;
                    Raster(n % 32 * 4 + b % 4, n / 32 * 4 + b / 4, sector[at..], mask, coverage);
                }
            }
            if (mask == 0) return;
            if (cliffs != null)
                for (int i = 0; i < regions.Length; i++)
                    if (cliffs[i] != 0 && kinds[i] == 10) coverage[i] = 0;
            // Each 256-unit cell stores a 4-by-4 mask at the native route
            // sample spacing. Reject shortcuts across a narrow river or cliff.
            for (int at = 0; at < regions.Length; at++)
            {
                if ((coverage[at] & 1) == 0) continue;
                regions[at] = -1;
                for (int d = 0; d < Steps.Length; d++)
                {
                    int next = Neighbor(at, d);
                    if (next < 0 || (coverage[next] & 1) == 0)
                    {
                        rejected[at] |= (byte)(1 << d);
                        continue;
                    }
                    // At a wrap the intermediate samples belong to the
                    // last row or column, not the numerically smaller cell.
                    int corner = (Steps[d].Y < 0 ? next : at) / Width * Width +
                        (Steps[d].X < 0 ? next : at) % Width;
                    int samples = d switch
                    {
                        0 or 1 => 0x1110, 2 or 3 => 0x000e, 4 or 7 => 0x8420, _ => 0x2480
                    };
                    if ((coverage[corner] & samples) != samples) rejected[at] |= (byte)(1 << d);
                }
            }
        }

    }

    // Build one tree for the party's grid position, shared by all destinations.
    // The raster is optimistic. WorldTerrain still checks every leg and height.
    internal bool TryPath(FieldPoint origin, FieldPoint finish, byte mask, byte flags,
        out System.Collections.Generic.List<FieldPoint> path, bool avoidEntrances = false)
    {
        path = null;
        Prepare(mask, flags, avoidEntrances);
        if (mask == 0) return false;
        int start = Cell(origin), end = Cell(finish);
        if (regions[start] == 0 || regions[end] == 0) return false;
        if (start != source)
        {
            for (int i = 0; i < visited; i++) regions[queue[i]] = -1;
            source = start;
            queue[0] = start;
            visited = 1;
            regions[start] = start + 1;
            for (int i = 0; i < visited; i++)
            {
                int current = queue[i];
                for (int d = 0; d < Steps.Length; d++)
                {
                    if ((rejected[current] & (1 << d)) != 0) continue;
                    int next = Neighbor(current, d);
                    if (next < 0 || regions[next] != -1) continue;
                    regions[next] = current + 1;
                    queue[visited++] = next;
                }
            }
        }
        if (regions[end] < 0) return true;
        path = new();
        for (int at = end; at != start; at = regions[at] - 1)
            path.Add(new FieldPoint((at % Width - Width / 2) * 256, (at / Width - Height / 2) * 256, 0));
        path.Reverse();
        return true;
    }

    internal void ExcludeEdge(FieldPoint from, FieldPoint to)
    {
        int point = Cell(from);
        int next = Cell(to);
        for (int d = 0; d < Steps.Length; d++)
        {
            if (Neighbor(point, d) != next) continue;
            rejected[point] |= (byte)(1 << d);
            source = -1;
            break;
        }
    }

    internal ReadOnlySpan<byte> Get(int number, byte flags) =>
        mesh.AsSpan(Sector(number, flags) * SectorSize, SectorSize);
}
