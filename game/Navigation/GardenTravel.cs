using System;
using System.Collections.Generic;
using System.Linq;

namespace Ff8.Accessibility.Navigation;

// Project only live actors, doors and lines. Boarding, choosing the party,
// piloting and getting off remain native, manual actions.
internal static class GardenTravel
{
    internal const int Parked = 662;

    internal static bool Contact(uint slot, uint main, uint other) =>
        slot < 128 && main < 128 && (slot == main || slot == other);

    // A parked Garden can lose both visibility flags when facing away.
    // Require the matching hull pair for a remote fix. A lone inactive
    // model is not evidence that the Garden is parked here.
    internal static bool ParkedPair(int story, FieldPoint a, FieldPoint b) =>
        story is >= 750 and < 850 or >= 900 and < 1750 &&
        a == b && (a.X != 0 || a.Y != 0) && Math.Abs(a.X) <= 131072 && Math.Abs(a.Y) <= 98304;

    internal static bool Landing(int id) => id is >= 730 and <= 754;

    internal static bool NearLanding(FieldPoint player, FieldTarget destination) =>
        Landing(destination.Id) && player.PlanarDistance(destination.Location.Position) <= 640;

    internal static bool TryStory(FieldSnapshot frame, int preferred, List<FieldTarget> result)
    {
        int room = frame.Id, story = frame.StoryProgress;
        if (room == -2)
        {
            if (frame.PilotingGarden)
            {
                if (story == 750) AddLanding(730);
                else if (story is 760 or 765)
                {
                    // The beach is the approach from the sea. The inland
                    // landing is the closer stop for the walk into Trabia.
                    AddLanding(732);
                    AddLanding(731);
                }
                else if (story == 800)
                {
                    if (frame.Targets.Find(t => t.Id == 721) is FieldTarget encounter)
                        result.Add(encounter.ForStory(WorldPlaces.Encounter));
                }
                else if (story is 910 or 912 or 1310) AddLanding(740);
                else return false;
                return true;
            }
            if (!frame.OnFoot || story is not (750 or 760 or 765 or 800)) return false;
            string goal = story == 750 ? "Balamb" : story == 800 ? "Galbadia Garden" : "Trabia Garden";
            FieldTarget gate = frame.Targets.Find(t => t.Kind == CueKind.Exit && t.Label == goal);
            FieldTarget garden = frame.Targets.Find(t => t.Id == Parked);
            // Never make a long land-route search on every beacon tick.
            if (gate != null && (garden == null || preferred == gate.Id ||
                preferred != Parked && (frame.Terrain == null ||
                    frame.Terrain.FindRoute(frame.Player.Position, gate) != null)))
                result.Add(gate);
            else if (garden != null) result.Add(garden);
            return true;
        }

        FieldTarget Named(string label) => frame.Targets.Find(t => t.Label == label);
        FieldTarget Script(int id) => frame.Targets.Find(t => t.Script == id);
        FieldTarget Door(int to) => frame.Targets
            .Where(t => t.Kind == CueKind.Exit && t.Destination == to)
            .OrderBy(t => t.Id == preferred ? -1 : frame.Player.Position.Distance(t.Location.Position))
            .FirstOrDefault();
        void AddLanding(int id)
        {
            var landing = frame.Targets.Find(t => t.Id == id);
            if (landing != null) result.Add(landing);
        }

        FieldTarget step;
        if (story is 760 or 765 or 800 && room is >= 933 and <= 945)
        {
            // Shumi is a side trip. Only use the outward side of the lift.
            step = room switch
            {
                933 => Named("World map"),
                934 => Door(933),
                945 => Door(934),
                936 => Door(945),
                937 => Door(936) ?? Named("Elevator"),
                938 => Door(937),
                939 => Door(938),
                935 or 944 => Door(943),
                943 => Door(937),
                940 or 942 => Door(944),
                _ => null
            };
        }
        else if (story is >= 710 and <= 723 && room is 245 or 246 or 231 or 611 or 620 or 634 or 622)
        {
            step = room switch
            {
                245 or 246 when story <= 712 => Named("Dormitory exit") ?? Door(231),
                231 when story <= 712 => Script(36),
                611 when story is 720 or 721 => Script(14),
                611 when story == 722 => Door(620),
                620 when story == 722 => Door(634),
                634 when story == 723 => Door(622),
                622 when story == 723 => Script(36),
                _ => null
            };
        }
        else if (story is 740 or 743 or 748 or 750 or 760 or 765 or 800 &&
            room is 245 or 246 or 231 or 174 or 171 or 168 or 167 or 172 or 249 or 254 or 257)
        {
            step = room switch
            {
                245 or 246 => Named("Dormitory exit"),
                231 => Door(174),
                174 => Named("East hallway") ?? Door(168),
                171 or 168 => Named("Main hall") ?? Door(167),
                167 => Door(172),
                172 => Named("Elevator doors") ?? Named("Elevator"),
                249 => Named("Walkway ahead"),
                254 => Script(82),
                257 => Script(82),
                _ => null
            };
        }
        else if (story == 750 && room is 103 or 105 or 107 or 113 or 115 or 117 or 119 or 122 or 124 or 126 or 128)
        {
            if (frame.Occupation is not { Length: 9 } flags) return true;
            bool Flag(int address, int mask) => (flags[address - 641] & mask) != 0;
            bool found = Flag(648, 1) || Flag(649, 16) || flags[647 - 641] >= 8;
            bool chase = !found && Flag(646, 128);
            bool order = Flag(643, 8), fish = Flag(644, 128), metMa = Flag(642, 64);
            bool dog = order && Flag(646, 1) && Flag(649, 2);
            bool harbor = !found && !chase && order && (!fish || dog);
            step = room switch
            {
                107 when Flag(641, 8) => Door(103),
                107 when !Flag(641, 4) => Script(95),
                107 when frame.GateTalk is { Length: 2 } talk && talk[0] == 0 => Script(78),
                107 when frame.GateTalk is { Length: 2 } talk && talk[1] == 0 => Script(83),
                107 when frame.GateStep == 0 => Script(114),
                107 when frame.GateStep == 1 => Script(106),
                103 when chase => Door(128),
                103 when found || !order || harbor => Door(126),
                103 when !metMa || Flag(646, 64) => Door(115),
                103 => Door(113),
                113 => Door(103),
                115 when !metMa && fish && !chase && !found => Door(119),
                115 => Door(103),
                117 or 119 => Door(115),
                126 when found => Script(185) ?? Script(119),
                126 when !order => Script(147),
                126 => Door(harbor ? 122 : 103),
                122 => harbor ? Script(77) ?? Door(124) : Door(126),
                124 when harbor => Script(dog ? 29 : 37),
                124 => Script(56) ?? Door(122),
                128 => Door(chase ? 105 : 103),
                105 when !chase => Door(128),
                _ => null
            };
        }
        else return false;
        if (step != null) result.Add(step);
        return true;
    }
}
