using System;
using System.Linq;
using Ff8.Accessibility.Navigation;

internal static class GardenTravelChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var pos = new MeshLocation(new FieldPoint(0, 0, 0), -1);
        FieldTarget Object(int id, string label, int script = -1) =>
            new(id, label, CueKind.Object, pos, 24) { Script = script };
        FieldTarget Exit(int to) => new(300 + to, "Door", CueKind.Exit, pos, 6) { Destination = to };
        FieldSnapshot Room(int id, int stage, params FieldTarget[] targets) =>
            new() { Id = id, StoryProgress = stage, Player = pos, Targets = targets.ToList() };
        FieldTarget Story(FieldSnapshot frame) => GameNavigation.Browse(frame, 4).SingleOrDefault();

        var garden = Object(662, "Balamb Garden");
        var shore = Object(730, "Balamb shore");
        var beach = Object(731, "Trabia shore");
        var landing = Object(732, "Trabia Garden landing");
        var site = Object(734, "Shumi Village landing");
        var ragnarok = Object(661, "Ragnarok");
        var field = Room(-2, 765, garden, ragnarok, Object(601, "Balamb Garden"), site);
        check(GameNavigation.Browse(field, GameNavigation.VehicleGroup).Select(t => t.Id).SequenceEqual(new[] { 661, 662 }),
            "Vehicles uses the active map identities, excluding the school, landing points and landmarks");
        check(Story(field) == garden && Story(Room(-2, 765, site)) == null &&
            Story(Room(-2, 800, garden)) == garden, "Return to the active Garden on a side trip");
        field.Targets.Add(new FieldTarget(613, "Trabia Garden", CueKind.Exit, pos, 6));
        check(Story(field)?.Id == 613, "Reachable Trabia entrance wins over reboarding");
        check(GardenTravel.Contact(2, 2, 3) && GardenTravel.Contact(3, 2, 3) &&
            !GardenTravel.Contact(1, 2, 3) && !GardenTravel.Contact(uint.MaxValue, 2, uint.MaxValue) &&
            !GardenTravel.Contact(3, uint.MaxValue, 3), "Reject unrelated or absent collision owners");
        check(!NavigationSpeech.Arrival(field, garden).Contains("Confirm"), "Distance alone never promises boarding");
        garden.CanConfirm = true;
        check(NavigationSpeech.Arrival(field, garden) == "Reached Balamb Garden. Press Confirm to board.",
            "Native contact authorizes the boarding prompt");
        field = Room(-2, 750, site, shore, beach, landing);
        field.OnFoot = false;
        field.PilotingGarden = true;
        check(Story(field) == shore && !GameNavigation.Browse(field, GameNavigation.VehicleGroup).Any(),
            "Pilot heads to Balamb before liberation and cannot select their own vehicle");
        field.StoryProgress = 765;
        check(GameNavigation.Browse(field, 4).SequenceEqual(new[] { landing, beach }),
            "Pilot gets the Trabia landing and beach, excluding unrelated Shumi");
        check(GardenTravel.NearLanding(new FieldPoint(640, 0, 0), site) &&
            !GardenTravel.NearLanding(new FieldPoint(641, 0, 0), landing) &&
            !GardenTravel.NearLanding(pos.Position, garden) && !GardenTravel.NearLanding(pos.Position, Object(700, "Dock")),
            "Landing window excludes distant stops, automatic docks and parked vehicles");

        var magazine = Object(101, "Magazine", 36);
        var nida = new FieldTarget(105, "Nida", CueKind.Person, pos, 60) { Script = 82 };
        check(Story(Room(622, 723, magazine)) == magazine && Story(Room(622, 740, magazine)) == null &&
            Story(Room(257, 743, nida)) == nida && Story(Room(257, 765, nida)) == nida,
            "Concert magazine and bridge pilot stay in their own scenes");
        check(Story(Room(167, 743, Exit(171), Exit(172)))?.Destination == 172 &&
            Story(Room(936, 765, Exit(945)))?.Destination == 945 && Story(Room(936, 765, Exit(937))) == null &&
            Story(Room(945, 765, Exit(936), Exit(934)))?.Destination == 934,
            "Bridge elevator and outward Shumi lift use only their current exit");
        var lift = new FieldTarget(305, "Elevator", CueKind.Exit, new(new(270, -3741, 1323), 1), 6,
            gateA: new FieldPoint(-475, -3737, 1323), gateB: new FieldPoint(490, -3737, 1323)) { Destination = 172 };
        var hall = Room(167, 750, lift);
        hall.Player = lift.Location;
        var walk = new AutoWalk();
        int crossing = walk.Step(hall, lift, Array.Empty<FieldPoint>(), 0, 100);
        check(crossing == AutoWalk.Direction(hall.Azimuth(new FieldPoint(270, -3641, 1323))) &&
            walk.Step(hall, lift, Array.Empty<FieldPoint>(), 0, 620) == crossing &&
            walk.Step(hall, lift, Array.Empty<FieldPoint>(), 0, 1100) == 0,
            "Keep moving through the elevator line on the last step, with a bounded stop");
        byte[] bits = new byte[9];
        FieldTarget Town(int id, params FieldTarget[] targets)
        {
            var town = Room(id, 750, targets);
            town.Occupation = bits;
            return Story(town);
        }
        var gate = Room(107, 750, Object(100, "Guard", 95), Object(101, "Woman", 78),
            Object(102, "Man", 83), Object(501, "Pump", 114), Object(502, "Checkpoint", 106), Exit(103));
        gate.Occupation = bits;
        gate.GateTalk = new byte[2];
        gate.GateStep = 0;
        check(Story(gate)?.Script == 95, "Initial gate refusal comes from the soldier");
        bits[0] = 4;
        check(Story(gate)?.Script == 78, "Speak to the family before crossing the checkpoint");
        gate.GateTalk[0] = 1;
        check(Story(gate)?.Script == 83, "One remaining conversation");
        gate.GateTalk[1] = 1;
        check(Story(gate)?.Script == 114, "Walk to the pump before crossing the guard line");
        gate.GateStep = 1;
        check(Story(gate)?.Script == 106, "Checkpoint is ready");
        bits[0] |= 8;
        check(Story(gate)?.Destination == 103, "Do not send the player back after the party screen");
        var square = new[] { Exit(126), Exit(113), Exit(115), Exit(128) };
        check(Town(103, square)?.Destination == 126, "Go to the hotel first");
        bits[2] = 8;
        var fish = Object(131, "Soldier", 37);
        var dog = Object(132, "Dog", 29);
        check(Town(124, fish, dog) == fish, "The fishing clue precedes the dog");
        bits[3] = 128;
        check(Town(103, square)?.Destination == 115 && Town(115, Exit(119), Exit(103))?.Destination == 119,
            "Visit Ma in the back room");
        bits[1] = 64;
        check(Town(103, square)?.Destination == 113, "Visit the kitchen before returning upstairs");
        bits[5] = 64;
        check(Town(103, square)?.Destination == 115, "Return upstairs for the odor scene");
        bits[5] |= 1;
        bits[8] = 2;
        check(Town(124, fish, dog) == dog && Town(124, fish) == null, "A missing dog never becomes a Story target");
        bits[5] |= 128;
        check(Town(103, square)?.Destination == 128, "Follow the search dog to the station");
        bits[7] |= 1;
        check(Town(103, square)?.Destination == 126, "After catching the captain return to the hotel");
    }
}
