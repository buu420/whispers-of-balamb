using System;
using System.Linq;
using Ff8.Accessibility.Navigation;

internal static class GardenTombChecks
{
    internal static void Run(Action<bool, string> check)
    {
        MeshLocation pos = new(new FieldPoint(0, 0, 0), 0);
        FieldTarget Target(int id, string label, CueKind kind = CueKind.Person, int dest = -1) =>
            new(id, label, kind, pos, 6) { Destination = dest };
        FieldSnapshot Room(int id, int stage, params FieldTarget[] targets) =>
            new() { Id = id, StoryProgress = stage, Targets = targets.ToList(), Player = pos };
        FieldTarget Story(FieldSnapshot f) => GameNavigation.Browse(f, 4).FirstOrDefault();
        FieldTarget Places(FieldSnapshot f) => GameNavigation.Browse(f, GameNavigation.PlacesGroup).SingleOrDefault();
        var blocked = new FieldPoint(-201,318,0);
        var detour = GardenNavigation.ReceptionTurns(new FieldPoint(-112,150,0), blocked, false);
        check(detour?.Length == 2 && detour[0].X > 130 && detour[0].Y < 200 && detour[1].Y > 660,
            "Follow the open aisle after Rinoa moves into the other one");
        check(GardenNavigation.ReceptionTurns(new FieldPoint(181,434,0), blocked, false)?.Length == 1 &&
            GardenNavigation.ReceptionTurns(new FieldPoint(-129,667,0), blocked, false) == null,
            "Do not steer back to a cleared corner when approaching Quistis");
        check(GardenNavigation.ReceptionTurns(new FieldPoint(-112,150,0), new FieldPoint(-54,108,0), false) == null,
            "Avoid a fixed bypass before Rinoa moves");
        var zell = Target(103, "Zell");
        var rinoa = Target(104, "Rinoa");
        var selphie = Target(105, "Selphie");
        var quistis = Target(106, "Quistis");
        var floor = Target(GardenNavigation.Floor, "Step toward the door", CueKind.Object);
        var room = Room(702, 321, quistis, rinoa, zell, selphie, floor);
        check(Story(room) == null, "Unconfirmed reception state does not guess the next speaker");
        room.GardenTalk = new byte[] { 1, 1, 1, 0 };
        check(Story(room) == zell, "Speak to Zell before the other conversations");
        for (int bits = 0; bits < 16; bits++)
        {
            room.GardenTalk = Enumerable.Range(0,4).Select(i => (byte)(2 + ((bits >> i) & 1))).ToArray();
            var people = new[] { zell, selphie, rinoa, quistis };
            var choices = GameNavigation.Browse(room, 4);
            check(choices.Count == room.GardenTalk.Count(b => b == 2) &&
                choices.All(t => room.GardenTalk[Array.IndexOf(people, t)] == 2),
                "Reception only lists outstanding conversations " + bits);
        }
        room.GardenTalk = new byte[] { 10, 10, 10, 10 };
        check(Story(room) == floor, "Move toward the door after all four conversations");
        room = Room(686, 323, Target(GardenNavigation.Floor, "Continue down the hall", CueKind.Object));
        check(Story(room) == GameNavigation.Browse(room, 0).Single(), "Story and All include the encounter with exits disabled");
        room.Targets.Clear();
        check(Story(room) == null, "No hall crossing when the director no longer supplies one");
        var inner = Target(303, "Inner gate", CueKind.Exit, 679);
        check(Story(Room(685, 323, inner)) == inner && Story(Room(685, 324, inner)) == inner,
            "South gate is available both sides of the delayed announcement");
        var lane = Target(422, "Middle turnstile", CueKind.Object);
        check(Story(Room(679,321,lane))?.CrossOnContact == true && !lane.CrossOnContact,
            "Only the Story walk continues through the turnstile");
        check(Story(Room(679,321,lane,Target(300,"Main hall",CueKind.Exit,685)))?.Destination == 685,
            "Stop offering the turnstile once the hall is reachable");
        check(Story(Room(679,324,Target(423,"Right turnstile",CueKind.Object)))?.Id == 423,
            "Open the outward lane when returning to Quistis");
        var gate = Target(302, "Outer gate", CueKind.Exit, 677);
        room = Room(679, 324, gate, quistis, Target(301, "Outer gate", CueKind.Exit, 677));
        check(Story(room) == quistis, "Find Quistis at the inner gate");
        room.StoryProgress = 328;
        check(Story(room) == gate, "Leave by the same gate as Quistis");
        check(Story(Room(712, 330, zell, rinoa)) == rinoa, "Meet Rinoa on the front grounds");
        check(Story(Room(712, 333, Target(102,"Irvine"), zell)) == zell, "Choose a party member who advances the scene");

        var right = new FieldTarget(501, "Right passage", CueKind.Exit, pos, 6,
            gateA: new FieldPoint(577,956,-8), gateB: new FieldPoint(467,443,-8));
        var near = new FieldPoint(464,686,-8);
        room = Room(784,352,right);
        room.TombPassage = 4;
        room.Player = new MeshLocation(new(500,680,-8),1);
        check(!AutoWalk.CrossedLine(room,right,near), "A near miss is not a crossing");
        room.Player = new MeshLocation(new(562,669,-8),1);
        check(AutoWalk.CrossedLine(room,right,near), "Crossing before the passage byte changes is not a blocked walk");
        room.Player = new MeshLocation(new(440,180,-8),1);
        check(!AutoWalk.CrossedLine(room,right,new FieldPoint(382,180,-8)), "Do not project past the end of a gate");
        var sword = Target(106, "Sword", CueKind.Object);
        var doors = Enumerable.Range(0,4).Select(i => Target(500 + i, "Passage " + i, CueKind.Exit)).ToArray();
        room = Room(784, 352, doors.Append(sword).ToArray());
        room.TombFlags = 0;
        room.TombPassage = 1;
        check(Story(room)?.Id == 106 && Places(room)?.Place == "Brothers", "Separate the student ID from Brothers");
        room.SwordRead = true;
        check(Story(room)?.Id == 503 && Places(room)?.Id != 503, "Returning remains independent of the optional route");
        check(!doors.Any(t => t.StoryOnly || t.Place != null), "Do not rename shared exits");

        // Each row gives the passage and the native exit line expected on this trip.
        void Route(int flags, string label, params (int field, int state, int line)[] steps)
        {
            foreach (var (field, state, line) in steps)
            {
                var f = Room(field, 352, doors);
                f.TombFlags = flags;
                f.TombPassage = state;
                var t = Places(f);
                check(t?.Id == 500 + line && t.Label.Contains(label) &&
                    DelingNavigation.Place(f, t.Place)?.Id == t.Id, $"Brothers {label} in {field}, passage {state}");
                f.Targets.Remove(doors[line]);
                check(Places(f) == null, "Never use another direction when the right one is inactive");
            }
        }
        Route(0,"Sacred",(783,0,0),(784,1,0),(784,4,1),(784,17,0),(786,21,0),(784,24,1),(783,40,0));
        Route(2,"Water lever",(783,73,0),(784,43,0),(784,42,1),(784,35,0),(786,54,0),(784,67,1),(783,62,0));
        Route(6,"Gear wheel",(783,74,0),(784,68,0),(784,64,1),(784,53,0),(786,49,0),(784,45,1),(783,30,0));
        Route(14,"Central bridge",(783,75,0),(784,26,0),(784,28,1),(784,33,2),(784,13,2),(787,16,0));
        Route(10,"Water lever",(787,16,1),(785,15,0));
        Route(14,"Central bridge",(787,32,1),(787,38,1),(787,52,1));
        foreach (var (field, flags, step, name) in new[] { (788,0,2,"Statue"), (789,2,4,"Water lever"), (790,6,8,"Gear wheel"), (791,14,16,"Central platform") })
        {
            var local = Target(field is 789 or 790 ? 400 : 425, name, CueKind.Object);
            room = Room(field, 352, local, Target(300, field == 791 ? "Chamber exit" : "Room exit", CueKind.Exit));
            room.TombFlags = flags;
            var goals = GameNavigation.Browse(room, 4);
            check(Places(room)?.Id == local.Id && goals.Last().Id == 300, "Correct active step in " + field);
            check(field is 788 or 791
                ? goals.Count == 2 && goals[0].Id == 425 && goals[0].Label.StartsWith("Optional battle") &&
                  GameNavigation.Browse(room, 3).Single().Label == name
                : goals.Count == 1, "Only active encounters join Story in " + field);
            string prompt = NavigationSpeech.Arrival(room, Places(room));
            check(prompt.EndsWith(field is 789 or 790 ? "Press Confirm." : "Walk forward to start the battle."),
                "Distinguish a push line from an automatic encounter");
            room.TombFlags |= step;
            check(field == 791 ? !DelingNavigation.HasPlaces(room) : Places(room)?.Id == 300, "Cleared step in " + field);
        }
        room = Room(792, 352, Target(300,"Tomb entrance",CueKind.Exit));
        check(Places(room) == null, "Unreadable Brothers state gives no speculative guidance");
        room.TombFlags = 2;
        check(Places(room)?.Label.Contains("Water lever") == true, "Resume the optional route after a reload");
        room.TombFlags |= 16;
        check(Places(room) == null, "Brothers is no longer offered after the battle");
    }
}
