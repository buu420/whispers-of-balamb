using System;
using System.Collections.Generic;
using System.Linq;

namespace Ff8.Accessibility.Navigation;

// The gate team returns to the same backgrounds on different banks.
// Follow each active line using B340, the deck and the permanent puzzle bits.
// A missing target must never imply that its door has already opened.
internal static class DelingMission
{
    internal static string Grate(ushort owner) => owner switch
    {
        90 => "Grated door, lower left",
        94 => "Grated door, far left",
        98 or 110 or 124 => "Grated door, lower right",
        102 or 144 => "Grated door, far right",
        106 or 128 or 136 or 140 => "Grated door, upper right",
        132 => "Grated door, upper left",
        _ => "Grated door"
    };

    // These lines use KEYSCAN on crossing. A stationary button tap
    // beside the line can do nothing. Keep the actual crossing manual.
    internal static bool PushLine(int field, int script) => (field, script) is
        (721, 59) or (725, 29) or (727, 31) or (735, 40) or
        (747, 57 or 65 or 73 or 81 or 89 or 97) or (748, 37 or 45 or 53 or 61) or
        (763, 64) or (764, 68 or 76) or (765, 82) or (766, 60 or 68);

    internal static string CrossingHint(FieldSnapshot frame, FieldTarget target)
    {
        if (target.Kind != CueKind.Object) return null;
        FieldPoint mid;
        if (PushLine(frame.Id, target.Script) && target.GateA is FieldPoint a && target.GateB is FieldPoint b)
            mid = FieldPoint.Between(a, b, 0.5);
        else if (frame.Id == 733 && target.Label == "Ladder") mid = new FieldPoint(-1302, 650, 58);
        else if (frame.Id == 734 && target.Label == "Ladder") mid = new FieldPoint(-407, 526, 0);
        else return null;
        if (frame.Player.Position.PlanarDistance(mid) < 6) return "Press Confirm.";
        int sector = (int)Math.Round(frame.Azimuth(mid) / 45, MidpointRounding.AwayFromZero);
        string direction = (sector & 7) switch
        {
            0 => "Up", 1 => "Up right", 2 => "Right", 3 => "Down right",
            4 => "Down", 5 => "Down left", 6 => "Left", _ => "Up left"
        };
        return "Hold Confirm and move " + direction + ".";
    }

    internal static bool TryStory(FieldSnapshot frame, int preferred, List<FieldTarget> result)
    {
        int field = frame.Id, story = frame.StoryProgress;
        if (story is < 354 or > 390 || field is < 716 or > 767) return false;
        var p = frame.Player.Position;
        FieldTarget Find(Func<FieldTarget, bool> matches) => frame.Targets
            .Where(t => !t.StoryOnly && matches(t))
            .MinBy(t => t.Id == preferred ? -1 : t.Location.Position.Distance(p));
        FieldTarget Named(string label) => Find(t => t.Label == label);
        FieldTarget Exit(int dest) => Find(t => t.Kind == CueKind.Exit && t.Destination == dest);
        FieldTarget Line(int script) => Find(t => t.Script == script && t.Kind != CueKind.Person);
        FieldTarget target;
        switch (field, story)
        {
            case (726, 354 or 364 or 376): target = Exit(721) ?? Line(53); break;
            case (723, 364): target = Line(98); break;
            case (726, 358 or 366): target = Exit(761); break;
            case (761, 359): target = Exit(743); break;
            case (728, 362 or 369): target = Exit(729); break;
            case (729, 363 or 369): target = Named("General Caraway"); break;
            case (729, 364 or 370): target = Exit(728); break;
            case (728, 364 or 373): target = Exit(751); break;
            case (751, 364 or 374): target = Exit(761); break;
            case (761, 364 or 375): target = Exit(726); break;
            case (761, 367): target = Exit(751); break;
            case (751, 368): target = Exit(728); break;
            case (728, 371): target = Line(47) ?? Find(t => t.Id == 302 && t.Destination == 743); break;
            case (745, 385): target = Line(48); break;
            case (747, 377 or 385):
                target = p.Z switch
                {
                    < 125 => Find(t => t.Script is 57 or 65 && t.Kind == CueKind.Object),
                    < 290 => Line(73), < 460 => Line(81), < 630 => Line(89), < 910 => Line(97),
                    _ => Exit(748)
                };
                break;
            case (748, 377 or 385):
                target = p.Z < 1660 ? Line(37) : story == 377 || p.Z < 1890 ? Line(53) :
                    p.Z < 2000 ? Line(61) : Exit(749);
                break;
            case (767, 377): target = Named("Edea"); break;
            case (721, 382 or 383):
                target = frame.DelingFlags < 0 ? null : (frame.DelingFlags & 1) == 0 ? Line(59) : Line(43);
                break;
            case (725, 382 or 383):
                target = frame.DelingFlags < 0 ? null : (frame.DelingFlags & 1) == 0 ? Exit(721) : Line(29);
                break;
            case (721, 384 or 388): target = Line(43); break;
            case (725, 384 or 388): target = Exit(727); break;
            case (727, 384 or 388): target = Line(31); break;
            case (754, 385): target = Exit(749); break;
            case (749, 385): target = Exit(746); break;
            case (746, 385): target = Exit(767); break;
            case (767, 387): target = Line(54) ?? Exit(746); break;
            case (746, 387): target = Named("Floor hatch"); break;
            case (716, 387): target = Named("Rifle"); break;
            case (>= 762 and <= 766, 377 or 385):
                // Return from the optional magazine detour to the parked car.
                target = (field, frame.SewerSection) switch
                {
                    (763, 20) => Line(64), (763, 24 or 25) => Line(48), (764, 9) => Line(116), _ => null
                };
                break;
            case (>= 762 and <= 766, 384 or 388):
                target = Sewer(frame);
                break;
            case (733 or 734, 388): target = Named("Ladder"); break;
            case (735, 388): target = frame.Targets.Find(t => t.Id == 417 && t.StoryOnly); break;
            case (735, 390): target = Line(40); break;
            default: return false;
        }
        if (target != null) result.Add(target);
        return true;
    }

    private static FieldTarget Sewer(FieldSnapshot frame)
    {
        int flags = frame.DelingFlags;
        var p = frame.Player.Position;
        bool upper = p.Z >= 235;
        FieldTarget Line(int script) => frame.Targets.Find(t => !t.StoryOnly && t.Script == script &&
            t.Kind is CueKind.Object or CueKind.Exit);
        FieldTarget Grating(int index) => frame.Targets.Find(t => t.Id == 650 + index && t.Kind == CueKind.Object);
        FieldTarget Ladder() => frame.Targets.Find(t => t.Label == "Folded ladder");
        if (frame.StoryProgress == 384)
            return (frame.Id, frame.SewerSection) switch
            {
                (764, 0) when !upper => Line(76),
                (764, 0) when flags >= 0 => (flags & 4) == 0 ? Grating(0) : Line(84),
                (762, 1) => frame.Targets.Find(t => t.StoryOnly && t.Script == 62) ?? Line(35),
                _ => null
            };
        if (flags < 0) return null;
        // Indices match the same rendered grates checked by FieldReader.
        // Bits 0..7, 8..15 and 16..23 come from B337, B338 and B339.
        switch (frame.Id, frame.SewerSection)
        {
            case (762, 1): return Line(p.X < 0 ? 35 : 53);
            case (765, 2) when p.X < 0:
                if ((flags & 32) == 0) return Grating(1);
                return (flags & 64) == 0 ? Grating(2) : Line(50);
            case (763, 16): return Line(40);
            case (764, 3): return (flags & 128) == 0 ? Grating(3) : Line(100);
            case (762, 4): return Line(44);
            case (765, 5):
                if ((flags & 256) == 0) return Grating(4);
                return (flags & 512) == 0 ? Grating(5) : Line(66);
            case (763, 13): return Line(48);
            case (766, 6):
                if (upper) return Line(68);
                if (p.X < 0) return Line(60);
                return (flags & 1024) == 0 ? Grating(6) : Line(84);
            case (766, 7):
                if (upper) return (flags & 2048) == 0 ? Grating(7) : Line(68);
                return (flags & 4096) == 0 ? Grating(8) : Line(84);
            case (765, 2):
                if (upper) return (flags & 16384) == 0 ? Grating(9) : Line(82);
                return (flags & 8192) == 0 ? Grating(10) : Line(58);
            case (764, 0):
                // From the mansion, take the wheel back to the circuit
                // until the ladder on the opposite bank has been lowered.
                if (frame.LadderFlags < 0) return null;
                bool shortcut = (frame.LadderFlags & 1) != 0;
                if (upper && p.X < 0) return Line(84);
                if (upper && (flags & 65536) == 0) return Grating(11);
                if (!shortcut) return Ladder() ?? (!upper ? Line(76) : null);
                return (flags & 131072) == 0 ? Grating(12) : Line(92);
            case (763, 8): return Line(48);
            case (764, 9):
                if (!upper) return Line(76);
                return (flags & 262144) == 0 ? Grating(13) : Line(84);
            case (762, 10): return Line(35);
            default: return null;
        }
    }
}
