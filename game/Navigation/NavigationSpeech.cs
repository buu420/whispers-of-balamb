namespace Ff8.Accessibility.Navigation;

internal static class NavigationSpeech
{
    // After a focus change the tutorial may already be gone. Actual movement
    // also establishes control without a timer that could interrupt the help.
    internal static bool ReadyToDrive(bool helpSeen, FieldPoint start, FieldPoint now) =>
        helpSeen || start.PlanarDistance(now) > 128;

    // Use the car's heading, independent of the chase camera and its lag.
    internal static string Steer(double angle) => angle switch
    {
        < -12 => "Steer left.",
        > 12 => "Steer right.",
        _ => "Straight ahead."
    };

    internal static string Start(FieldSnapshot frame, FieldTarget target, bool controller = false)
    {
        // These Story labels are instructions, not destination names.
        if (frame.Id == 735 && target.Id == 417 || frame.Id == 762 && target.Script == 62 ||
            frame.Id is 686 or 702 && target.Id == GardenNavigation.Floor)
            return "Auto-walk. " + target.Label + ".";
        if (frame.Id == 950 && frame.StoryProgress == 1220 && target.Script == 52)
            return "Auto-walk. " + target.Label + ".";
        if (target.StoryOnly && (LagunaStory.Winhill(frame.Id) || frame.Id == 473 ||
            target.ArrivalLabel != null || frame.Id is 104 or 264 or 265 or 717 or 919))
            return "Auto-walk. " + target.Label + ".";
        string action = (frame.Id, frame.StoryProgress, target.Label) switch
        {
            (-2, _, _) when target.Id == GardenTravel.Parked => "Stopping within boarding range.",
            (-2, _, _) when target.Id >= 10000 => "Stopping on arrival.",
            _ when ActorFollow.CardRunner(frame.Id, target.Script, target.ActorModel) =>
                controller ? "Release the trigger. Get ready to press the card button." : "Get ready to press the card button.",
            (738, 228, "Julia") when frame.JuliaStep == 0 => "Move south toward Julia.",
            (738, 228, "Julia") when frame.JuliaStep == 2 => "Talk to Julia again.",
            (137, 142, "Second-floor hallway" or "Classroom hallway") => "Wait there for the SeeD exam results.",
            (137, 145, "Second-floor hallway" or "Classroom hallway") => "Return to the classroom hallway.",
            (251, 145, "Headmaster Cid") => "You can speak to Cid before leaving.",
            (243, 145, _) when target.Destination == 241 && frame.DormitoryCostume is 0 or 1 =>
                "Change into your SeeD uniform at the bed.",
            (330, 81, "Scout behind the cars") => "Check the upper right of Central Square.",
            (175, 36, "Parking lot") => "Meet your squad at the car.",
            (120, 40, "Pier") => "Head for the vessel.",
            (260, _, "Deck door") => "Go outside to the deck.",
            (315, _, "Save point" or "Street above the stairs") when frame.Player.Position.Z < 480 => "Taking the stairs.",
            (_, >= 65 and <= 80, _) when (frame.Id, target.Destination) is
                (315, 340) or (340, 342) or (342, 344) or (344, 330) => "Head toward Central Square.",
            (_, _, "Save point") => "Open the menu there to save.",
            _ when target.Kind == CueKind.Person => "Stopping within talking distance.",
            _ when target.Kind == CueKind.Exit && !target.StoryOnly => "Stopping after the crossing.",
            _ when target.StoryOnly => "Approaching the story event.",
            _ => "Stopping at the object."
        };
        return "Auto-walk to " + frame.SpokenLabel(target) + ". " + action;
    }

    internal static string Arrival(FieldSnapshot frame, FieldTarget target, bool walked = false)
    {
        // A Story instruction can be a sentence. On arrival, use the
        // actual person's or object's name for the interaction prompt.
        string text = "Reached " + (target.ArrivalLabel ?? frame.SpokenLabel(target)) + ".";
        if (LagunaStory.Bed(frame, target))
            return text + (walked ? " Press Confirm." : " Face up, then press Confirm.");
        if (frame.Id == 950 && frame.StoryProgress == 1220 && target.Script == 52 ||
            frame.Id == 473 && frame.StoryProgress == 1750 && target.Script is 133 or 152)
            return target.Label.TrimEnd('.') + ".";
        if (frame.Id == -2 && target.Id == GardenTravel.Parked && target.CanConfirm)
            return text + " Press Confirm to board.";
        if (DelingMission.CrossingHint(frame, target) is string hint)
            return text + " " + hint;
        if (frame.Id is 788 or 791 && target.Id == 425)
            return text + " Walk forward to start the battle.";
        // Both mechanisms are active push lines, not cast members.
        if (frame.Id is 789 or 790 && target.Id == 400)
            return text + " Press Confirm.";
        // The bed uses a KEYON field line instead of an actor talk radius.
        if (frame.Id == 241 && frame.StoryProgress == 145 && frame.DormitoryCostume is 0 or 1 &&
            target.Label == "Bed" && target.Kind == CueKind.Object)
            return text + " Press Confirm and choose Get changed.";
        if (!target.CanConfirm || target.Kind == CueKind.Exit || target.Label == "Save point" ||
            (frame.Id == 330 && target.Script == 48) ||
            target.Label.Contains("Confirm", System.StringComparison.OrdinalIgnoreCase)) return text;
        if (target.Kind == CueKind.Person && ActorFollow.CardRunner(frame.Id, target.Script, target.ActorModel))
            return "Card now. " + frame.SpokenLabel(target) + ".";
        return text + (target.Kind == CueKind.Person ? " Press Confirm to talk." : " Press Confirm.");
    }
}
