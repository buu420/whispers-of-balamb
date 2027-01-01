using System;
using System.Collections.Generic;
using System.Linq;

namespace Ff8.Accessibility.Navigation;

// Only project a live, reachable step. In particular, several places can
// use the very same doorway without becoming the same selection.
internal static class DelingNavigation
{
    private const string Tomb = "Tomb of the Unknown King";
    private const string Guard = "Mansion guard";
    private const string Out = "World map";
    private static readonly Dictionary<string, int> Destinations = new()
    {
        ["Junk shop"] = 742, ["Item shop"] = 742, ["Galbadia Hotel"] = 736,
        ["Car rental"] = 750, [Guard] = 761, ["Mansion gate"] = 761,
        ["Train platforms"] = 720, ["Station square"] = 756,
        ["Presidential Residence"] = 743, ["Gateway plaza"] = 728,
        ["Hotel bar"] = 717, [Out] = 750
    };
    private static readonly Dictionary<int, Dictionary<int, int>> Distances =
        Destinations.Values.Distinct().ToDictionary(id => id, StoryRoutes.HopsTo);

    private static bool Street(int field) => field is 717 or 720 or 728 or 729 or 731 or 736 or 737
        or 741 or 742 or 743 or 750 or 751 or 752 or 753 or 756 or 758 or 760 or 761;

    // The flashback and the parade reuse some of these maps but their
    // traffic, doors and scripts are different from the open city.
    internal static bool InCity(FieldSnapshot frame) => Street(frame.Id) &&
        frame.StoryProgress is >= 350 and <= 353 or >= 392 and < 3900;

    internal static bool HasPlaces(FieldSnapshot frame) => InCity(frame) || BrothersNavigation.Available(frame);

    internal static List<FieldTarget> Places(FieldSnapshot frame)
    {
        var list = new List<FieldTarget>();
        if (BrothersNavigation.Step(frame) is FieldTarget next) list.Add(next);
        if (InCity(frame))
            foreach (var destination in Destinations.Keys)
                if (Place(frame, destination) is FieldTarget t) list.Add(t);
        return list;
    }

    internal static FieldTarget Place(FieldSnapshot frame, string name, int preferred = -1)
    {
        if (name == BrothersNavigation.Name) return BrothersNavigation.Step(frame);
        if (name == null || !InCity(frame) || !Destinations.TryGetValue(name, out int goal)) return null;
        if (name == Guard && frame.StoryProgress >= 353 || name == "Mansion gate" && frame.StoryProgress != 353)
            return null;
        FieldTarget step;
        if (goal == frame.Id)
        {
            string local = name switch
            {
                "Galbadia Hotel" => "Receptionist",
                "Car rental" => "Car rental attendant",
                _ => name
            };
            step = Closest(frame, preferred, t => t.Label == local);
        }
        else step = Toward(frame, goal, preferred);
        if (step == null) return null;
        var copy = Describe(frame, name, step);
        copy.Place = name;
        return copy;
    }

    private static FieldTarget Describe(FieldSnapshot frame, string goal, FieldTarget step)
    {
        string label = frame.SpokenLabel(step);
        return step.ForStory(step.Label == goal ? label : goal +
            (step.Kind == CueKind.Exit ? ". Next exit. " : ". ") + label);
    }

    private static FieldTarget Closest(FieldSnapshot frame, int preferred, Func<FieldTarget, bool> match) =>
        frame.Targets.Where(t => !t.StoryOnly && match(t))
            .MinBy(t => t.Id == preferred ? -1 : frame.Player.Position.Distance(t.Location.Position));

    // The arcade has raised medians, passengers and bus stops. Align
    // with a clear strip of pavement before turning into either doorway.
    internal static FieldPoint[] StreetTurns(int field, int dest, int index, FieldPoint p)
    {
        if (field == 720 && dest == 752)
        {
            // glform1 has two islands before the outbound turnstile. The
            // shortest line grazes the second island at (-84, 391) where
            // Squall cannot get past it. Stay inside the left-hand aisle.
            var first = new FieldPoint(-228, 2210, 0);
            var lane = new FieldPoint(-213, 1440, 0);
            var turn = new FieldPoint(-167, 545, 0);
            var clear = new FieldPoint(-164, -93, 0);
            var gate = new FieldPoint(-335, -735, 0);
            if (p.Y > 2240 || p.Y > 2070 && p.X > -170)
                return new[] { first, lane, turn, clear, gate };
            if (p.Y > 1480 && p.X < 0) return new[] { lane, turn, clear, gate };
            if (p.Y > 581 || p.Y > 345 && p.X > -120)
                return new[] { turn, clear, gate };
            if (p.Y > -57 && p.X < 0) return new[] { clear, gate };
            if (p.Y > -700 || p.Y > -925 && p.X > -263) return new[] { gate };
        }
        if (field == 741 && dest == 742 && index == 3)
        {
            if (p.Y > 2170) return new[] { new FieldPoint(-1440, 2130, 0), new FieldPoint(-1400, 1660, 0) };
            if (p.Y > 1710) return new[] { new FieldPoint(-1400, 1660, 0) };
        }
        if (field == 741 && dest == 736 && p.X > 230 && p.Y < 2440)
            return new[] { new FieldPoint(537, 2450, 0), new FieldPoint(412, 2660, 0) };
        if (field == 742 && dest == 741) return ShopTurns(147, p);
        return null;
    }

    internal static FieldPoint[] ShopTurns(int line, FieldPoint p)
    {
        var clear = new FieldPoint(630, -6250, -10);
        var door = new FieldPoint(1280, -6220, -10);
        if (line == 139)
        {
            if (p.X > 1250 && p.Y < -5950) return null;
            if (p.Y > -6060)
                return p.X > 832 && p.Y < -5700
                    ? new[] { new FieldPoint(630, -5690, -10), clear, door }
                    : new[] { clear, door };
            if (p.Y > -6190 && p.X < 1050) return new[] { clear, door };
            if (p.X < 1220) return new[] { door };
        }
        if (line == 147 && p.Y < -5560)
        {
            var north = new FieldPoint(636, -5470, -10);
            if (p.X > 1190 && p.Y > -6200 && p.Y < -5940)
                return new[] { door, clear, north };
            if (p.X > 760 && p.Y < -5900) return new[] { clear, north };
            if (p.Y < -5850) return new[] { north };
        }
        return null;
    }

    private static FieldTarget Toward(FieldSnapshot frame, int goal, int preferred)
    {
        // glsta1's two floors share a field ID. The far landing is not
        // connected to the player until the escalator runs.
        if (frame.Id == 752)
        {
            bool inbound = goal == 720;
            if (!inbound && frame.Player.Position.Z < -900 || inbound && frame.Player.Position.Z > 300)
                return Closest(frame, preferred, t => t.Label == (inbound ? "Escalator down" : "Escalator up"));
        }
        // From the hotel's sidewalk, the centre lane looks closer but
        // it is on the far side of the attendant and a raised curb.
        if (frame.Id == 741 && goal == 742 && preferred < 0 && frame.Player.Position.X < -1100)
        {
            var sidewalk = frame.Targets.Find(t => t.Id == 303 && t.Destination == 742);
            if (sidewalk != null) return sidewalk;
        }
        var hops = Distances[goal];
        if (!hops.TryGetValue(frame.Id, out int current)) return null;
        return Closest(frame, preferred, t => t.Kind == CueKind.Exit && Street(t.Destination) &&
            hops.TryGetValue(t.Destination, out int remaining) && remaining < current);
    }

    // On the Deling train W592 advances at departure (102), after the
    // corridor scene (104) and when the trip ends (106).
    internal static bool TrainLine(int script, int progress) => script switch
    {
        118 => progress is >= 0 and < 102,
        110 => progress is >= 102 and < 104,
        _ => false
    };

    internal static bool TryStory(FieldSnapshot frame, int preferred, List<FieldTarget> result)
    {
        int field = frame.Id, stage = frame.StoryProgress;
        void Offer(FieldTarget t, string goal = null)
        {
            if (t == null || result.Exists(x => x.Id == t.Id)) return;
            result.Add(goal == null ? t : Describe(frame, goal, t));
        }
        FieldTarget Find(string label) => Closest(frame, preferred, t => t.Label == label);
        if (field == -2 && stage == 352)
        {
            // Reading the sword doesn't advance story 352. Keep both legs
            // available across a save reload, prioritizing the witnessed one.
            FieldTarget Entrance(string label) => Find(label) ??
                (preferred >= 0 && frame.ContinuedBeacon?.Id == preferred && frame.ContinuedBeacon.Label == label
                    ? frame.ContinuedBeacon : null);
            Offer(Entrance(frame.SwordRead ? "Deling City" : Tomb));
            Offer(Entrance(frame.SwordRead ? Tomb : "Deling City"));
            return true;
        }
        if (field is 788 or 791 && BrothersNavigation.Available(frame))
        {
            // Optional only inside an active encounter room. Preserve the
            // regular way back to the student ID alongside the encounter.
            var fight = frame.Targets.Find(t => t.Id == 425 && t.Kind == CueKind.Object);
            if (fight != null && (field != 788 || (frame.TombFlags & 2) == 0))
                Offer(fight, field == 788 ? "Optional battle. Sacred" : "Optional battle. Brothers");
        }
        if (stage == 352 && field is >= 783 and <= 792)
        {
            if (field == 792)
            {
                var enter = Find("Tomb entrance");
                var leave = Find(Out);
                if (!frame.SwordRead) Offer(enter, "Find the student ID");
                Offer(leave, "Return to Deling City");
                if (frame.SwordRead) Offer(enter, "Find the student ID");
            }
            else if (field is >= 788 and <= 791)
                Offer(Find(field == 791 ? "Chamber exit" : "Room exit"), "Return to the entrance");
            else
            {
                int state = frame.TombPassage;
                bool sword = field == 784 && state is 1 or 18;
                if (sword && !frame.SwordRead) Offer(Find("Sword"), "Read the student ID");
                int line = Passage(field, state, frame.SwordRead);
                if (line >= 0)
                    Offer(Closest(frame, preferred, t => t.Kind == CueKind.Exit && t.Id == 500 + line),
                        sword || frame.SwordRead || field == 783 && state == 6
                            ? "Return to the entrance" : "Find the student ID");
                if (sword && frame.SwordRead) Offer(Find("Sword"), "Read the student ID");
                if (field == 783 && state == 6 && !frame.SwordRead)
                    Offer(Find("Passage back"), "Find the student ID");
            }
            return true;
        }
        if (field is 788 or 791 && result.Count > 0) return true;
        if (field == 708 && stage == 345)
        {
            Offer(Closest(frame, preferred, t => t.Kind == CueKind.Person && t.Script == 30 &&
                t.ActorModel == 6), "Ticket to Deling City");
            return true;
        }
        if (stage == 348 && field is 265 or 263 or 267)
        {
            int ride = frame.PassengerProgress;
            if (field == 265)
                Offer(frame.Targets.Find(t => t.Kind == CueKind.Exit && TrainLine(t.Script, ride) &&
                    (t.Script == 110 || t.StoryOnly)));
            // The corridor scene runs automatically. The same door now
            // leads to car 267 instead of back to the starting car.
            else if (field == 263 && ride == 104)
                Offer(Closest(frame, preferred, t => t.Kind == CueKind.Exit && t.Script == 39));
            return true;
        }
        if (!Street(field)) return false;
        if (stage == 348 && field is 720 or 752 or 753)
        {
            if (field == 753)
            {
                // The party member depends on the current lineup.
                Offer(Closest(frame, preferred, t => t.Kind == CueKind.Person &&
                    t.Label is "Quistis" or "Irvine" or "Zell" or "Selphie" or "Rinoa"));
            }
            else Offer(Toward(frame, 756, preferred), "Station square");
            return true;
        }
        if (stage is not (350 or 351 or 352 or 353)) return false;
        if (stage != 352)
            Offer(Place(frame, stage == 353 ? "Mansion gate" : Guard, preferred));
        else
        {
            var toGuard = Place(frame, Guard, preferred);
            var toTomb = field == 750 ? Find(Out) : Toward(frame, 750, preferred);
            if (frame.SwordRead) Offer(toGuard);
            Offer(toTomb, Tomb);
            if (!frame.SwordRead) Offer(toGuard);
        }
        return true;
    }

    // B486 identifies a corridor and facing, not a compass direction.
    // These are the shortest turns back to the first junction, derived
    // from the gnroad MAPJUMPs. A wrong turn never starts a new quest.
    internal static int Passage(int field, int state, bool read) => (field, state) switch
    {
        (783, 0) => read ? 1 : 0,
        (783, 6 or 73 or 74 or 75) => 0,
        (783, 16 or 30 or 32 or 38 or 40 or 52 or 62) => 1,
        (784, 1) => 3,
        (784, 18) => 0,
        (784, 11 or 25 or 26 or 43 or 45 or 47 or 48 or 56 or 57 or 58 or 60 or 61 or 66 or 67 or 68 or 72) => 0,
        (784, 2 or 3 or 10 or 13 or 28 or 36 or 37 or 44 or 50 or 51 or 64 or 70 or 71) => 1,
        (784, 8 or 9 or 23 or 24 or 33 or 34 or 42 or 53 or 59 or 69) => 2,
        (784, 4 or 12 or 17 or 19 or 20 or 31 or 35) => 3,
        (785, 22 or 27 or 41 or 55 or 63) or (786, 14 or 29 or 39 or 49 or 65) => 0,
        (785, 7 or 15 or 46) or (786, 5 or 21 or 54) or (787, 16 or 32 or 38 or 52 or 76) => 1,
        _ => -1
    };
}
