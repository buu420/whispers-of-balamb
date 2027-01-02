using System.Collections.Generic;

namespace Ff8.Accessibility.Navigation;

// Laguna can finish several objectives without advancing the main story word.
// The substeps choose among this frame's live actors, entrances and crossings.
internal static class LagunaStory
{
    internal static bool Bed(FieldSnapshot frame, FieldTarget target) =>
        frame.Id == 648 && frame.StoryProgress == 395 && frame.LagunaStep == 26 &&
        target.Id == 418 && target.Kind == CueKind.Object;

    internal static bool Winhill(int field) => field is 644 or 646 or 648 or 650 or 652 or 654 or 657
        or 659 or 661 or 663 or 665 or 667 or 669 or 673;

    // The pub threshold is above the square. From the south, line up
    // with the middle of the steps before turning toward the raised door.
    internal static FieldPoint[] PubSteps(FieldPoint player)
    {
        if (player.X <= -3130 || player.Y > 2140) return null;
        var landing = new FieldPoint(-3210, 1980, 89);
        return player.Y < 1860 && player.X > -3020
            ? new[] { new FieldPoint(-2820, 1980, 1), landing }
            : new[] { landing };
    }

    internal static bool TryStory(FieldSnapshot frame, int preferred, List<FieldTarget> result)
    {
        int field = frame.Id;
        FieldTarget next;
        if (frame.StoryProgress == 395 && Winhill(field))
            next = Patrol(frame, preferred);
        else if (frame.StoryProgress == 1220 && field is 949 or 950)
            next = field == 949 ? Door(frame, 950, preferred) : Actor(frame, 52);
        else if (frame.StoryProgress == 1750 && field is 470 or 473 or 474 or 526 or 529 or 531)
            next = Laboratory(frame, preferred);
        else return false;

        if (next != null) result.Add(next);
        return true;
    }

    private static FieldTarget Actor(FieldSnapshot frame, int script) =>
        frame.Targets.Find(t => t.Kind == CueKind.Person && t.Script == script);

    private static FieldTarget Line(FieldSnapshot frame, int script, CueKind kind = CueKind.Exit) =>
        frame.Targets.Find(t => t.Kind == kind && t.Script == script);

    private static FieldTarget Door(FieldSnapshot frame, int room, int preferred)
    {
        FieldTarget nearest = null;
        double distance = double.MaxValue;
        foreach (var t in frame.Targets)
        {
            if (t.Kind != CueKind.Exit || t.Destination != room) continue;
            if (t.Id == preferred) return t;
            double gap = frame.Player.Position.Distance(t.Location.Position);
            if (gap < distance) { nearest = t; distance = gap; }
        }
        return nearest;
    }

    private static FieldTarget Patrol(FieldSnapshot frame, int preferred)
    {
        int step = frame.LagunaStep;
        if (step is not (2 or 4 or 6 or 8 or 12 or 16 or 18 or 20 or 23 or 24 or 26)) return null;
        // Route detours back through the village. After the far checkpoint
        // the game turns Laguna around on the road through field 673.
        FieldTarget To(int room) => Door(frame, room, preferred);
        return (frame.Id, step) switch
        {
            (646, 2) => Actor(frame, 13),
            (669, 4) => Line(frame, 28),
            (654, 8) => Actor(frame, 14),
            (669, 12) => Line(frame, 36),
            (665, 16) => Line(frame, 30),
            (667, 18) => Line(frame, 25),
            (644, 20) => Line(frame, 17),
            (657, 24) => Actor(frame, 57),
            (648, 26) => frame.Targets.Find(t => t.Id == 418 && t.Kind == CueKind.Object),
            (648, _) => To(646),
            (646, 26) => To(648),
            (646 or 663, _) => To(669),
            (669, 2 or 26) => To(646),
            (669, 6 or 8 or 23 or 24) => To(654),
            (669, _) => To(644),
            (654, 23 or 24) => To(657),
            (654, _) => To(669),
            (657, _) => To(654),
            (644, 16 or 18) => To(667),
            (644, _) => To(669),
            (667 or 673, 16) => To(665),
            (667 or 673 or 661, _) => To(644),
            (665, _) => To(667),
            (650 or 659, _) => To(665),
            (652, _) => To(650),
            _ => null
        };
    }

    // W528 tracks the prison and Odine's lab. B684 takes over after
    // the transfer to the second laboratory, still at main progress 1750.
    private static FieldTarget Laboratory(FieldSnapshot frame, int preferred) =>
        (frame.Id, frame.LagunaStep) switch
        {
            (473, 1000) => Actor(frame, 133),
            (473, 1001) => Actor(frame, 152),
            (473, 1004 or 1012) => Actor(frame, 105),
            (473, 1010) => Actor(frame, 83),
            (473, 1020 or 1100) => Line(frame, 171),
            (470, 1030) => Line(frame, 88),
            (474, 1050 or 1060) => Line(frame, 96),
            (470, 1050 or 1060) => Line(frame, 72),
            (473, 1060) => Line(frame, 179),
            (470, 1120) => Line(frame, 80),
            (529, 0 or 1 or 3) => Line(frame, 79, CueKind.Object),
            (531, 0 or 1 or 3) => Door(frame, 526, preferred),
            (526, 1) => Line(frame, 46, CueKind.Object),
            (526, 3) => Line(frame, 38, CueKind.Object),
            (526, 2) => Line(frame, 62),
            (531, 2) => Line(frame, 60, CueKind.Object),
            (529, 2) => Line(frame, 129),
            _ => null
        };
}
