using System;
using System.IO;
using System.Linq;
using System.Text;
using Ff8.Accessibility.Navigation;

internal static class WorldChecks
{
    internal static void Run(Action<bool,string> check)
    {
        string root = Directory.CreateTempSubdirectory("Whispers-terrain-").FullName;
        string file = Path.Combine(root, "main.zzz");
        try
        {
            check(WorldArchive.Open(root, null) == null, "Unavailable archive falls back to resident terrain");
            // A synthetic U-shaped footpath with a gap in the middle and an
            // island beyond it. No installed files are needed for these tests.
            const int mesh = 1024, size = 835 * WorldArchive.SectorSize;
            using (var writer = new BinaryWriter(File.Create(file)))
            {
                void Entry(string name, long offset, int bytes)
                {
                    writer.Write(name.Length);
                    writer.Write(Encoding.ASCII.GetBytes(name));
                    writer.Write(offset);
                    writer.Write(bytes);
                }
                const string name = @"c:\field\world\dat\wmx.obj";
                writer.Write(3);
                Entry(@"data\world.fi", 512, 12);
                Entry(@"data\world.fl", 524, name.Length);
                Entry(@"data\world.fs", mesh, size);
                writer.BaseStream.Position = 512;
                writer.Write(size);
                writer.Write(0L);
                writer.Write(Encoding.ASCII.GetBytes(name));
                writer.BaseStream.SetLength(mesh + size);
                foreach (int sector in new[] { 400, 401 })
                {
                    long start = mesh + sector * WorldArchive.SectorSize;
                    foreach (int block in sector == 400 ? new[] { 0,2,4,5,6 } : new[] { 0 })
                    {
                        writer.BaseStream.Position = start + 4 + block * 4;
                        writer.Write(68);
                    }
                    writer.BaseStream.Position = start + 68;
                    writer.Write(new byte[] { 2,4,0,0 });
                    foreach (int i in new[] { 0,1 })
                    {
                        var face = new byte[16];
                        face[0] = 0;
                        face[1] = (byte)(1 + i);
                        face[2] = (byte)(2 + i);
                        face[14] = 8;
                        face[15] = 128;
                        writer.Write(face);
                    }
                    foreach (var (x,y) in new[] { (0,0), (2048,0), (2048,-2048), (0,-2048) })
                    {
                        writer.Write((short)x);
                        writer.Write((short)0);
                        writer.Write((short)y);
                        writer.Write((short)0);
                    }
                }
            }
            var archive = WorldArchive.Open(root, null);
            var foot = new WorldTerrain(null, new(), 128, archive, 0);
            var startPoint = new FieldPoint(1000, 1000, 0);
            var gate = new FieldPoint(5100, 1000, 0);
            check(!foot.IsResident(gate) && foot.TryGround(gate, out _, out bool warp) && warp &&
                !foot.Traversable(startPoint,gate), "Unloaded gate is real but a straight walk across the gap is unsafe");
            var path = foot.FindRoute(startPoint,gate);
            bool clear = path is { Count: > 1 };
            if (clear)
            {
                var at = startPoint;
                foreach (var next in path)
                {
                    clear &= foot.Traversable(at, next);
                    at = next;
                }
                clear &= at == gate;
            }
            check(clear && foot.FindRoute(gate,startPoint) != null, "Off-screen route detours in both directions");
            var island = new FieldPoint(9200, 1000, 0);
            check(foot.TryGround(island,out _,out _) && foot.FindRoute(startPoint,island) == null,
                "Disconnected entrance is excluded");
            check(!new WorldTerrain(null,new(),32,archive,0).TryGround(gate,out _,out _),
                "A car cannot take the pedestrian route");
            check(GameNavigation.NextGroup(0,true,true)==4 &&
                GameNavigation.NextGroup(4,true,true)==GameNavigation.RegionGroup &&
                GameNavigation.NextGroup(3,false,true)==GameNavigation.PlacesGroup &&
                GameNavigation.NextGroup(GameNavigation.PlacesGroup,true,true)==3 &&
                GameNavigation.NextGroup(GameNavigation.PlacesGroup,false,true)==GameNavigation.VehicleGroup &&
                GameNavigation.NextGroup(GameNavigation.VehicleGroup,false,true)==GameNavigation.RegionGroup &&
                GameNavigation.NextGroup(GameNavigation.RegionGroup,true,true)==GameNavigation.VehicleGroup &&
                GameNavigation.NextGroup(GameNavigation.VehicleGroup,true,true)==GameNavigation.PlacesGroup &&
                GameNavigation.NextGroup(3,false,false)==4 && GameNavigation.NextGroup(4,true,false)==3,
                "Regions is world-only and preserves the Story shortcut");
            FieldTarget Parked(FieldPoint p) => new(GardenTravel.Parked, "Balamb Garden", CueKind.Object,
                new MeshLocation(p, -1), 150);
            var mapFrame = new FieldSnapshot { Id = -2, StoryProgress = 765, Terrain = foot,
                Player = new MeshLocation(startPoint, -1), Targets = new() { Parked(gate) } };
            check(GameNavigation.Browse(mapFrame, GameNavigation.VehicleGroup).Single().Location.Position == gate &&
                GameNavigation.Browse(mapFrame, 4).Single().Id == GardenTravel.Parked,
                "Off-screen Garden remains reachable on the archived footpath");
            mapFrame.Targets.Clear();
            mapFrame.Targets.Add(Parked(island));
            check(GameNavigation.Browse(mapFrame, GameNavigation.VehicleGroup).Count == 0 &&
                GameNavigation.Browse(mapFrame, 4).Count == 0, "Garden across open water is excluded");
            var ruins = new FieldTarget(613, "Centra Ruins", CueKind.Exit, new MeshLocation(gate,-1), 96);
            mapFrame.Targets.Add(ruins);
            mapFrame.Targets.Add(new FieldTarget(603, "Timber", CueKind.Exit, new MeshLocation(island,-1), 96));
            var place = GameNavigation.Browse(mapFrame, GameNavigation.PlacesGroup).Single();
            check(place.Label == "Centra. Centra Ruins" && place.Id == ruins.Id && place.Location.Equals(ruins.Location) &&
                ruins.Label == "Centra Ruins", "Places uses the actual unloaded gate, excludes disconnected land and keeps Exits intact");
            check(GardenTravel.ParkedPair(800,gate,gate) && GardenTravel.ParkedPair(765,gate,gate) &&
                !GardenTravel.ParkedPair(800,gate,island) && !GardenTravel.ParkedPair(800,default,default) &&
                !GardenTravel.ParkedPair(300,gate,gate) && !GardenTravel.ParkedPair(850,gate,gate),
                "Remote Garden requires matching parked halves and a controllable chapter");
            var encounter = new FieldTarget(721, "Galbadia Garden", CueKind.Exit, new MeshLocation(gate,-1),
                3000, stopAtInteractionRange: true);
            FieldTarget Site(int id, string name) => new(id, name, CueKind.Object, new MeshLocation(gate,-1), 48);
            var pilot = new FieldSnapshot { Id = -2, StoryProgress = 800, PilotingGarden = true, OnFoot = false,
                Player = mapFrame.Player, Targets = new() { Site(732,"Trabia Garden landing"), Site(742,"Centra Ruins landing"),
                    Site(730,"Balamb shore"), encounter, Site(740,"Edea's House landing").ForStory("Hidden") } };
            var ordered = WorldPlaces.Choices(pilot).ToArray();
            check(ordered.Select(t => t.Id).SequenceEqual(new[] {730,742,721,732}) &&
                ordered[1].Label == "Centra. Centra Ruins landing" && ordered[2].Label == WorldPlaces.Encounter &&
                ordered[2].StopAtInteractionRange && ordered[2].InteractionDistance == 3000, "Continent groups retain trigger and landing identities");
            check(WorldPlaces.Choices(pilot,730,-1).First().Id == 732 && WorldPlaces.Choices(pilot,732,1).First().Id == 730 &&
                WorldPlaces.Choices(pilot,742,0).Single().Id == 742 && !WorldPlaces.Choices(pilot,747,0).Any(),
                "Places wraps both ways and a missing selection never starts a different beacon");
            check(GameNavigation.Browse(pilot,4).Single().Label == WorldPlaces.Encounter &&
                WorldPlaces.AtOrphanage(new(-23410,63204,-1090)) && !WorldPlaces.AtOrphanage(new(49054,-58558,0)),
                "After Trabia, point to the encounter, not the later disembarkation");
            check(WorldPlaces.Place(Site(739,"Enclosed Forest landing")).Label == "Esthar. Enclosed Forest landing" &&
                WorldPlaces.Place(Site(713,"Cactuar Island")).Label == "Esthar. Cactuar Island" &&
                WorldPlaces.Place(Site(772,"Forest of Solitude landing")).Label == "Centra. Forest of Solitude landing" &&
                WorldPlaces.Place(Site(771,"Basics Forest landing")).Label == "Trabia. Basics Forest landing",
                "Garden and Ragnarok agree with the regional names and keep aircraft landings separate from encounters");
            pilot.StoryProgress = 765;
            check(GameNavigation.Browse(pilot,4).Single().Id == 732 && GardenTravel.Landing(742) &&
                !GardenTravel.Landing(721) && !GardenTravel.Landing(771), "No early encounter or ship landing prompt");
            check(WorldTerrain.NearestCopy(new(131000,-98300,0),new(-131000,98200,8)) == new FieldPoint(131144,-98408,8) &&
                WorldTerrain.NearestCopy(new(-131000,98200,0),new(131000,-98300,1)) == new FieldPoint(-131144,98308,1),
                "Crossing an ocean seam keeps the short bearing in both directions");
            var areas = new byte[768];
            areas[400] = 1;
            areas[401] = 2;
            check(foot.ForRegions().Regions(startPoint,areas, _ => "Coast").Count()==0,
                "Entrances never become region destinations");
            using (var update = new BinaryWriter(File.OpenWrite(file)))
            {
                foreach (int sector in new[]{400,401})
                for(int i=0;i<2;++i)
                {
                    update.BaseStream.Position=mesh+sector*WorldArchive.SectorSize+72+16*i+13;
                    update.Write(new byte[]{(byte)(i==0?6:4),128,128});
                }
            }
            // Give only the connecting block an automatic transfer. Other
            // blocks share their face data, so first copy it to a new offset.
            using (var world = File.Open(file, FileMode.Open, FileAccess.ReadWrite))
            {
                int sector = mesh+400*WorldArchive.SectorSize;
                world.Position = sector + 68;
                var bridge = new byte[68];
                world.ReadExactly(bridge);
                bridge[4+14] = bridge[4+16+14] = 8;
                world.Position = sector + 160;
                world.Write(bridge);
                world.Position = sector + 4 + 5*4;
                world.Write(BitConverter.GetBytes(160));
            }
            var land = WorldArchive.Open(root,null);
            var terrain = new WorldTerrain(null,new(),128,land,0);
            var pairs = terrain.ForRegions().Regions(new FieldPoint(1280,512,0),areas, id => id==1 ? "Coast" : "Island").ToList();
            check(pairs.Count==2 && pairs[0].Label=="Plains, Coast" && pairs[1].Label=="Forest, Coast" &&
                pairs[0].Id!=pairs[1].Id, "Merge repeated terrain by named area, nearest first, with no route across water");
            var plan = terrain.ForRegions();
            var point = new FieldPoint(1280,512,0);
            check(plan.Regions(point, areas, _ => "Coast", pairs[0].Id, 1).First().Id == pairs[1].Id &&
                plan.Regions(point, areas, _ => "Coast", pairs[0].Id, -1).First().Id == pairs[1].Id &&
                plan.Regions(point, areas, _ => "Coast", pairs[1].Id, 0).Single().Id == pairs[1].Id &&
                !plan.Regions(point, areas, _ => "Coast", 12345, 0).Any(),
                "Cycle pairs in either direction and never replace a missing beacon selection");
            check(plan.FindRoute(point, gate) == null && terrain.FindRoute(point, gate) != null,
                "Region routing avoids automatic entrances and never blocks normal exit navigation");
            check(terrain.ForRegions().Regions(startPoint,areas,_ => null).Count()==0 &&
                terrain.ForRegions().Regions(startPoint,new byte[2],_ => "Coast").Count()==0, "No ambiguous area names");
            var air = new WorldTerrain(null,new(),50,land,0);
            check(air.ForRegions().Regions(startPoint,areas,id=>id==1?"Coast":"Island").Count()==4 &&
                terrain.ForRegions().Regions(startPoint,areas,id=>id==1?"Coast":"Island").Count()==2,
                "Airship landing sites and walking components stay separate");
            check(WorldRegions.Sector(new FieldPoint(27204,-27363,-454))==275 &&
                WorldRegions.Key(0,3)==-1 && WorldRegions.Kind(34)==10 && WorldRegions.Kind(29)==0,
                "Current sector wraps with the world and unlabelled terrain stays hidden");
            // Two open-water blocks facing each other over the map
            // boundary. Copy the flat test geometry, never game assets.
            using (var update = new BinaryWriter(File.OpenWrite(file)))
            {
                var sector = land.Get(400, 0).ToArray();
                for (int i = 0; i < 2; i++)
                {
                    sector[68 + 4 + i * 16 + 13] = 33;
                    sector[68 + 4 + i * 16 + 14] = 0;
                    sector[68 + 4 + i * 16 + 15] = 32;
                }
                foreach (int number in new[] { 384,415 })
                {
                    Array.Clear(sector, 4, 64);
                    sector[number == 384 ? 4 : 16] = 68;
                    update.BaseStream.Position = mesh + number * WorldArchive.SectorSize;
                    update.Write(sector);
                }
            }
            var ocean = WorldArchive.Open(root, null);
            var east = new FieldPoint(130048,1024,0);
            var west = new FieldPoint(-130048,1024,0);
            check(ocean.TryPath(east,west,32,0,out var crossing) && crossing?.Count == 8 &&
                ocean.TryPath(west,east,32,0,out var opposite) && opposite?.Count == 8 &&
                !ocean.TryPath(west,east,128,0,out _), "Ocean grid wraps in both directions and excludes foot travel");
            var ship = new WorldTerrain(null,new(),48,ocean,0);
            check(ship.FindRoute(east,west)?.Single().X == 132096 &&
                ship.FindRoute(west,east)?.Single().X == -132096, "The first beacon points across the nearby seam");
            using (var update = new BinaryWriter(File.OpenWrite(file)))
                for (int i = 0; i < 2; i++)
                {
                    update.BaseStream.Position = mesh + 384 * WorldArchive.SectorSize + 68 + 4 + i * 16 + 13;
                    update.Write((byte)29);
                }
            var cliff = WorldArchive.Open(root,null);
            check(!cliff.TryPath(east,west,32,0,out _) &&
                !new WorldTerrain(null,new(),48,cliff,0).Traversable(east,WorldTerrain.NearestCopy(east,west)),
                "Garden permission alone cannot turn a cliff into a beach");
            using (var truncated = File.OpenWrite(file)) truncated.SetLength(256);
            check(WorldArchive.Open(root,null) == null, "Truncated world data fails closed");
        }
        finally
        {
            File.Delete(file);
            Directory.Delete(root);
        }
    }
}
