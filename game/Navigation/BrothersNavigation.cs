namespace Ff8.Accessibility.Navigation;

internal static class BrothersNavigation
{
    internal const string Name = "Brothers";
    // B491 is the persistent puzzle state. B486 changes at every turn,
    // including crossings that load the very same field again.
    private const int Sacred = 2, Lever = 4, Gear = 8, Bridge = 16;

    internal static bool Encounter(int field, int flags, int chamber, int line, int owner, int model) =>
        flags >= 0 && (flags & Bridge) == 0 && (field, line, owner, model) switch
        {
            (788, 51, 41, 7) => (flags & Sacred) == 0,
            (791, 128, 62, 6) => chamber >= 0 && (chamber & 2) == 0,
            _ => false
        };

    internal static bool Available(FieldSnapshot frame) =>
        frame.Id is >= 783 and <= 792 && frame.StoryProgress >= 0 &&
        frame.TombFlags >= 0 && (frame.TombFlags & Bridge) == 0;

    internal static FieldTarget Step(FieldSnapshot frame)
    {
        if (!Available(frame)) return null;
        int flags = frame.TombFlags;
        int goal = (flags & Sacred) == 0 ? Sacred : (flags & Lever) == 0 ? Lever :
            (flags & Gear) == 0 ? Gear : Bridge;
        string destination = goal switch
        {
            Sacred => "Sacred",
            Lever => "Water lever",
            Gear => "Gear wheel",
            _ => "Central bridge"
        };
        FieldTarget Find(string label) => frame.Targets.Find(t => !t.StoryOnly && t.Label == label);
        FieldTarget step;
        switch (frame.Id)
        {
            case 792: step = Find("Tomb entrance"); break;
            case 788: step = Find(goal == Sacred ? "Statue" : "Room exit"); break;
            case 789: step = Find(goal == Lever ? "Water lever" : "Room exit"); break;
            case 790: step = Find(goal == Gear ? "Gear wheel" : "Room exit"); break;
            case 791:
                step = Find("Central platform");
                destination = "Central platform";
                break;
            default:
                int line = Turn(goal, frame.Id, frame.TombPassage);
                if (line < 0) return null;
                step = frame.Targets.Find(t => !t.StoryOnly && t.Id == 500 + line && t.Kind == CueKind.Exit);
                break;
        }
        // Only expose a live crossing, mechanism or encounter. Never fall
        // back to some other exit if the requested one is absent or locked.
        if (step == null) return null;
        string label = Name + ". " + destination;
        if (step.Label != destination)
            label += (step.Kind == CueKind.Exit ? ". Next exit. " : ". ") + frame.SpokenLabel(step);
        var copy = step.ForStory(label);
        copy.Place = Name;
        return copy;
    }

    // At gnroad2 the doorways run diagonally along the side walls.
    // Approach via the open middle of the junction before turning.
    internal static FieldPoint[] Junction(int line, FieldPoint player)
    {
        bool turning = line is 46 or 54 ? player.Y is < 610 or > 790 : System.Math.Abs(player.X) > 220;
        return turning ? new[] { new FieldPoint(0, 700, -8) } : null;
    }

    // Shortest next active line by goal, corridor type and facing, from
    // the gnroad transitions. At a four-way junction lines 0..3 mean
    // ahead, right, left, back. On bends and straights line 1 is back.
    // Only facing 16 reaches the central bridge from the entrance side.
    internal static int Turn(int goal, int field, int passage) => (goal, field, passage) switch
    {
        (Sacred, 783, 0 or 40 or 74 or 75) => 0,
        (Sacred, 783, 6 or 16 or 30 or 32 or 38 or 52 or 62 or 73) => 1,
        (Sacred, 784, 1 or 3 or 8 or 10 or 11 or 12 or 13 or 17 or 26 or 36 or 44 or 45 or 47 or 48 or 51 or 60 or 66 or 68 or 71) => 0,
        (Sacred, 784, 2 or 4 or 9 or 20 or 24 or 25 or 28 or 31 or 34 or 35 or 50 or 69 or 70) => 1,
        (Sacred, 784, 18 or 33 or 37 or 56 or 58 or 59 or 61 or 64 or 67 or 72) => 2,
        (Sacred, 784, 19 or 23 or 42 or 43 or 53 or 57) => 3,
        (Sacred, 785, 7 or 27 or 46 or 55 or 63) => 0,
        (Sacred, 785, 15 or 22 or 41) => 1,
        (Sacred, 786, 5 or 14 or 21 or 29 or 65) => 0,
        (Sacred, 786, 39 or 49 or 54) => 1,
        (Sacred, 787, 16 or 32 or 38 or 52 or 76) => 1,

        (Lever, 783, 0 or 62 or 73 or 75) => 0,
        (Lever, 783, 6 or 16 or 30 or 32 or 38 or 40 or 52 or 74) => 1,
        (Lever, 784, 1 or 2 or 3 or 8 or 9 or 10 or 12 or 13 or 20 or 23 or 24 or 26 or 31 or 35 or 43 or 44 or 50 or 59 or 70) => 0,
        (Lever, 784, 4 or 18 or 19 or 25 or 34 or 42 or 53 or 57 or 58 or 66 or 67 or 69 or 72) => 1,
        (Lever, 784, 11 or 17 or 28 or 36 or 45 or 47 or 51 or 60 or 61 or 71) => 2,
        (Lever, 784, 33 or 37 or 48 or 56 or 64 or 68) => 3,
        (Lever, 785, 7 or 15 or 27 or 41 or 46) => 0,
        (Lever, 785, 22 or 55 or 63) => 1,
        (Lever, 786, 5 or 21 or 29 or 39 or 54) => 0,
        (Lever, 786, 14 or 49 or 65) => 1,
        (Lever, 787, 16 or 32 or 38 or 52 or 76) => 1,

        (Gear, 783, 0 or 30 or 73 or 74) => 0,
        (Gear, 783, 6 or 16 or 32 or 38 or 40 or 52 or 62 or 75) => 1,
        (Gear, 784, 1 or 2 or 9 or 19 or 20 or 23 or 24 or 25 or 34 or 43 or 53 or 56 or 57 or 58 or 59 or 61 or 67 or 68 or 69) => 0,
        (Gear, 784, 18 or 33 or 36 or 37 or 42 or 44 or 45 or 48 or 60 or 64 or 66 or 71 or 72) => 1,
        (Gear, 784, 3 or 4 or 8 or 10 or 11 or 12 or 31 or 35 or 50 or 70) => 2,
        (Gear, 784, 13 or 17 or 26 or 28 or 47 or 51) => 3,
        (Gear, 785, 7 or 15 or 22 or 41 or 63) => 0,
        (Gear, 785, 27 or 46 or 55) => 1,
        (Gear, 786, 5 or 39 or 49 or 54 or 65) => 0,
        (Gear, 786, 14 or 21 or 29) => 1,
        (Gear, 787, 16 or 32 or 38 or 52 or 76) => 1,

        (Bridge, 783, 0 or 73 or 74 or 75) => 0,
        (Bridge, 783, 6 or 16 or 30 or 32 or 38 or 40 or 52 or 62) => 1,
        (Bridge, 784, 1 or 4 or 11 or 25 or 26 or 43 or 45 or 47 or 48 or 56 or 57 or 58 or 60 or 61 or 66 or 67 or 68) => 0,
        (Bridge, 784, 2 or 9 or 10 or 23 or 28 or 36 or 37 or 44 or 50 or 51 or 64 or 70 or 71) => 1,
        (Bridge, 784, 3 or 8 or 13 or 24 or 33 or 34 or 42 or 53 or 59 or 69) => 2,
        (Bridge, 784, 12 or 17 or 18 or 19 or 20 or 31 or 35 or 72) => 3,
        (Bridge, 785, 7 or 22 or 27 or 41 or 55 or 63) => 0,
        (Bridge, 785, 15 or 46) => 1,
        (Bridge, 786, 5 or 14 or 29 or 39 or 49 or 65) => 0,
        (Bridge, 786, 21 or 54) => 1,
        (Bridge, 787, 16) => 0,
        (Bridge, 787, 32 or 38 or 52 or 76) => 1,

        _ => -1
    };
}
