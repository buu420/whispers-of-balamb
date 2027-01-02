using System;
using System.Collections.Generic;
using System.Linq;

namespace Ff8.Accessibility.Navigation;

// Reuse the target identities produced for this travel mode. Only the
// spoken label changes. Guidance follows the current frame's real target.
internal static class WorldPlaces
{
    internal const string Encounter = "Centra. Galbadia Garden near Edea's house";

    internal static bool AtOrphanage(FieldPoint actor) =>
        actor.PlanarDistance(new FieldPoint(-23410, 63204, 0)) < 3000;

    private static string Area(int id) => id switch
    {
        600 or 601 or 602 or 683 or 730 or 748 or 749 => "Balamb Island",
        >= 603 and <= 612 or >= 648 and <= 651 or 680 or 681 or 717 or
            741 or >= 743 and <= 747 or 750 or 752 or 753 or 754 or 770 or 776 or 777 => "Galbadia",
        615 or 616 or >= 622 and <= 624 or >= 731 and <= 736 or 751 or 771 or 775 => "Trabia",
        613 or 614 or 627 or 628 or 715 or 721 or 722 or 737 or 738 or 740 or
            742 or 772 or 773 => "Centra",
        >= 617 and <= 621 or 625 or 626 or 629 or 630 or >= 652 and <= 656 or 682 or
            712 or 713 or 714 or 716 or 718 or 719 or 720 or 739 or 774 => "Esthar",
        700 or 710 or 711 => "Ocean",
        _ => null
    };

    internal static FieldTarget Place(FieldTarget target)
    {
        if (target == null || target.StoryOnly || Area(target.Id) is not string area) return null;
        return target.ForStory(target.Id == 721 ? Encounter : area + ". " + target.Label);
    }

    // Stable grouping while travelling. Resolve only the next usable
    // destination so a button press doesn't plan every cross-ocean voyage.
    internal static IEnumerable<FieldTarget> Choices(FieldSnapshot frame, int selected = -1, int direction = 1)
    {
        var targets = frame.Targets.Where(t => !t.StoryOnly && Area(t.Id) != null)
            .OrderBy(t => Area(t.Id), StringComparer.Ordinal)
            .ThenBy(t => t.Label, StringComparer.Ordinal).ThenBy(t => t.Id).ToList();
        int current = targets.FindIndex(t => t.Id == selected);
        if (direction == 0 && selected >= 0 && current < 0) yield break;
        int step = direction < 0 ? -1 : 1;
        int index = current < 0 ? (step < 0 ? targets.Count - 1 : 0) :
            (current + direction + targets.Count) % targets.Count;
        int count = direction == 0 && current >= 0 ? 1 : targets.Count;
        for (int i = 0; i < count; i++, index = (index + step + targets.Count) % targets.Count)
        {
            var target = targets[index];
            if (frame.Terrain != null && frame.Terrain.FindRoute(frame.Player.Position, target) == null)
                continue;
            yield return Place(target);
        }
    }
}
