using System;
using System.Collections.Generic;
using System.Linq;

namespace Ff8.Accessibility.Navigation;

// A projection of this frame, not a second list of people or proximity cues.
// Goals are private routing keys. Only the local target's label is spoken.
internal static class StoryNavigation
{
    [ThreadStatic] private static Dictionary<int, int> distances;
    [ThreadStatic] private static int lastGoal;

    internal static string SceneCrossing(int field, int script, int stage) => (field, script, stage) switch
    {
        // The return from the platform uses a touch script (+3), not the
        // ordinary doorway script (+5) read by TryReadScriptedExit.
        (474, 96, 1750) => "Laboratory entrance",
        (669, 28, 395) => "Follow Ellone to the pub",
        (669, 36, 395) => "Start the patrol",
        (665, 30, 395) => "Patrol to the end of the street",
        (667, 25, 395) => "Return along the village trail",
        (644, 17, 395) => "Continue across the crossroads",
        (107, 114, 750) => "Approach the gas pump",
        (107, 106, 750) => "Pass the guard",
        (104, 81, 205) => "Board the Timber train",
        (264, 115, 205) => "Approach Zell",
        (265, 118, 348) => "Join the group to start the train",
        (717, 170, 224) => "Approach the piano",
        (762, 62, 384) => "Walk toward the parade",
        (926, 108, 270) => "Stairs to the outdoor TV",
        (269, 73, 290) => "Excavation site",
        (354, 38, 290) or (355, 21, 290) => "Old key",
        (330, 69, 81) => "Scout behind the cars",
        (139, 112, 16 or 17 or 19) => "Continue along the hallway",
        (159, 81, >= 16 and <= 30) => "Meet Quistis at the gate",
        (159, 89, 135) => "Continue through the gate",
        (165, 155, 135) => "Garden Hall",
        (136, 37, >= 16 and < 20) => "Follow the path up to the cavern",
        (135, 36, 22 or 23) => "Continue along the cavern trail",
        (130, 44, >= 23 and < 28) => "Approach the center of the chamber",
        _ => null
    };

    internal static List<FieldTarget> Targets(FieldSnapshot frame, int preferred = -1)
    {
        var result = new List<FieldTarget>();
        int field = frame.Id, story = frame.StoryProgress;
        if (story < 0) return result;
        if (LagunaStory.TryStory(frame, preferred, result)) return result;
        if (GardenTravel.TryStory(frame, preferred, result)) return result;
        if (GardenNavigation.TryStory(frame, result)) return result;
        if (DelingMission.TryStory(frame, preferred, result)) return result;
        if (DelingNavigation.TryStory(frame, preferred, result)) return result;
        if (field == -2)
        {
            string goal = WorldGoal(story);
            if (goal == null) return result;
            var entrance = frame.Targets.Find(t => t.Label == goal);
            if (entrance == null && preferred >= 0 && frame.ContinuedBeacon?.Id == preferred &&
                frame.ContinuedBeacon.Label == goal) entrance = frame.ContinuedBeacon;
            if (entrance != null) result.Add(entrance);
            return result;
        }

        if (story == 290 && IsExcavation(field))
            return ExcavationTargets(frame, preferred);

        if (TimberStep(frame, preferred, out FieldTarget stepToTimber))
        {
            if (stepToTimber != null) result.Add(stepToTimber);
            return result;
        }

        if (story == 145 && field is 241 or 242 or 243)
        {
            // The normal route to the hall loops back to the common room
            // here. Only offer the next active step of the uniform scene.
            bool dressed = frame.DormitoryCostume == 2;
            if (frame.DormitoryCostume < 0) return result;
            FieldTarget step = field switch
            {
                241 when !dressed => frame.Targets.Find(t => t.Kind == CueKind.Object && t.Label == "Bed"),
                241 or 242 => frame.Targets.Find(t => t.Kind == CueKind.Exit && t.Destination == 243),
                243 when !dressed => frame.Targets.Find(t => t.Kind == CueKind.Exit && t.Destination == 241),
                _ => frame.Targets.Find(t => t.Kind == CueKind.Person && t.Script == 30 && t.Label == "Selphie")
                    ?? frame.Targets.Find(t => t.Kind == CueKind.Exit && t.Script == 56)
            };
            if (step != null) result.Add(step);
            return result;
        }

        int room = Goal(field, story);
        if (room > 0 && room != field && (lastGoal != room || distances == null))
        {
            distances = StoryRoutes.HopsTo(room);
            lastGoal = room;
        }
        FieldTarget exit = null;
        double best = double.MaxValue;
        foreach (var t in frame.Targets)
        {
            if (t.StoryOnly && t.Kind == CueKind.Exit && SceneCrossing(field, t.Script, story) is string crossing)
            {
                // Script 155 is the south edge of the directory scene.
                // After leaving through the east side it is behind us.
                if (field == 165 && story == 135 && frame.Player.Position.Y > -9000) continue;
                if (crossing == t.Label) result.Add(t);
                continue;
            }
            if (Interaction(field, story, t) && !(field == 251 && story == 145 && frame.CidGiftReceived))
            {
                result.Add(t);
                continue;
            }
            if (t.Kind != CueKind.Exit || !(SpecialExit(field, story, t) ??
                (room > 0 && room != field && StoryRoutes.LeadsToward(distances, field, t)))) continue;
            // Multiple adjacent gate segments may lead to the very same room.
            // Keep a selected segment stable during a walk.
            double distance = t.Id == preferred ? -1 : frame.Player.Position.Distance(t.Location.Position);
            if (distance < best) { best = distance; exit = t; }
        }
        if (result.Count > 1)
            result.Sort((a, b) => frame.Player.Position.Distance(a.Location.Position)
                .CompareTo(frame.Player.Position.Distance(b.Location.Position)));
        // The Dollet stair trigger is on the way to the street. It disappears
        // on the landing, before the encounter advances the story counter.
        if (exit != null)
        {
            if (story == 135 && field is 159 or 165 && result.Exists(t => t.StoryOnly)) return result;
            if (field == 315 && story == 65) result.RemoveAll(t => t.Label == "Stairway");
            result.Add(exit);
        }
        return result;
    }

    // On the first forest path and at the brook, the party talks while
    // walking. Only these two counters can advance with the same active exit.
    internal static bool SameForestExit(FieldSnapshot frame, int previous, int id, int script)
    {
        int destination = (frame.Id, previous, frame.StoryProgress) switch
        {
            (819, 22, 216) => 817,
            (817, 216, 217) => 820,
            _ => -1
        };
        return destination > 0 && frame.Targets.Exists(t => t.Id == id && t.Script == script &&
            t.Kind == CueKind.Exit && t.Destination == destination);
    }

    // Several consecutive scenes use the same story number. Use the
    // current room and its live exits, push lines and local script flags.
    // An inactive trigger must not fall back to the route we just came in.
    private static bool TimberStep(FieldSnapshot frame, int preferred, out FieldTarget step)
    {
        FieldTarget Through(int destination) => Door(frame, destination, preferred);
        FieldTarget Trigger(int script) => frame.Targets.Find(t => t.StoryOnly &&
            t.Script == script && SceneCrossing(frame.Id, script, frame.StoryProgress) == t.Label);
        FieldTarget Find(string name) => frame.Targets.Find(t => t.Label == name);
        FieldTarget WalkUp(string label, int script, string action)
        {
            var actor = frame.Targets.Find(t => t.Script == script && t.Kind == CueKind.Person &&
                t.Label == label && t.InteractionActor == -1);
            // Walk into the activated contact radius, without offering a
            // second NPC or asking the player to press Confirm on approach.
            return actor == null ? null : new FieldTarget(actor.Id, action, CueKind.Exit, actor.Location, 6)
                { Script = actor.Script, StoryOnly = true };
        }
        switch (frame.Id, frame.StoryProgress)
        {
            case (127, 205):
                step = frame.TicketBought switch
                {
                    false => Find("Train platform ticket check"),
                    true => Through(104),
                    _ => null
                };
                break;
            case (104, 205): step = Trigger(81); break;
            case (265, 205): step = Find("Train corridor") ?? Through(263); break;
            case (263, 205): step = Through(264); break;
            case (264, 205): step = Trigger(115); break;
            // bvtr_2 script 94 sets W256 to 22 before the dream. The
            // forest updates it as Laguna crosses each conversation line.
            case (818, 22 or 216): step = Through(819); break;
            case (819, 22 or 216 or 217 or 218): step = Through(817); break;
            case (817, 216 or 217 or 218): step = Through(820); break;
            case (820, 217 or 218): step = Through(821); break;
            case (821, 218): step = Find("Van"); break;
            case (757, 222): step = Through(759); break;
            case (759, 222): step = Through(741); break;
            case (741, 222): step = Through(736); break;
            case (736, 222 or 223 or 224 or 226): step = Through(717); break;
            case (717, 223): step = Find("Waitress"); break;
            case (717, 224): step = Trigger(170); break;
            case (717, 226): step = WalkUp("Kiros", 67, "Return to the table"); break;
            case (717, 228): step = Through(736); break;
            case (736, 228): step = Find("Receptionist"); break;
            case (738, 228): step = frame.JuliaStep is 0 or 2 ? Find("Julia") : null; break;
            case (919, 235):
                step = frame.ContactMet switch
                {
                    false => WalkUp("Man at the station", 81, "Approach the man at the station"),
                    true => Through(918),
                    _ => null
                };
                break;
            case (892, 235): step = Through(894); break;
            case (894, 235): step = Through(895); break;
            // The third car introduces her by appearance. Keep that same
            // label after the cutscene until the player learns her name.
            case (895, 235):
                step = Find("Woman on the bed") ?? Find("Woman") ?? Find("Rinoa");
                break;
            case (895, 245 or 255): step = Through(894); break;
            case (894, 245 or 255): step = Through(892); break;
            case (892, 245): step = Through(893); break;
            // At 112 only Watts in the front car offers to start the mission.
            // On the return trip the same story progress has a different objective.
            case (892, 255):
                step = frame.TrainStep switch
                {
                    112 => Find("Watts"),
                    154 => Find("Rinoa"),
                    _ => null
                };
                break;
            case (893, 245 or 255):
                step = frame.TrainStep is 112 or 154 ? Through(892) : Find("Aisle beside the table");
                break;
            case (893, 265): step = frame.TrainStep == 170 ? Find("Rinoa") : null; break;
            // The briefing sets W528 to 174 after party selection. Only
            // Watts in the front car has the dialogue to leave the train.
            case (893 or 894, 270): step = frame.TrainStep == 174 ? Through(892) : null; break;
            case (895, 270): step = frame.TrainStep == 174 ? Through(894) : null; break;
            case (892, 270): step = frame.TrainStep == 174 ? Find("Watts") : null; break;
            // The upstairs residence has a scripted connection to the
            // alley, but it cannot take the party there before the broadcast.
            // Use only the forward exit that's actually present in each room.
            case (899 or 900, 270 or 285): step = Through(916); break;
            case (901, 270 or 285): step = Through(900); break;
            case (916, 270 or 285): step = Through(917); break;
            case (917 or 919, 270 or 285): step = Through(918); break;
            case (910, 270):
            case (918 or 908, 270 or 285): step = Through(920); break;
            case (904 or 907, 270 or 285): step = Through(908); break;
            case (911, 270): step = Through(910); break;
            case (909 or 924, 270): step = Through(923); break;
            case (920 or 923, 270): step = Through(921); break;
            case (921, 270): step = Through(922); break;
            case (922, 270): step = Through(912); break;
            case (912, 270):
                // Both the card and the drink branch set W528 to 184.
                // Until then the back door is listed but physically blocked.
                step = frame.TrainStep switch
                {
                    182 => frame.Targets.Find(t => t.Kind == CueKind.Person && t.Script == 74 && t.Label == "Drifter"),
                    184 => Through(897),
                    _ => null
                };
                break;
            case (897, 270): step = Through(898); break;
            case (898, 270): step = Through(926); break;
            case (926, 270): step = Trigger(108); break;
            case (927, 280): step = Through(913); break;
            case (913, 280): step = Through(914); break;
            // The broadcast, refuge, party selection and tickets all use 285.
            // The two residences are different. Going to 909 bypasses the
            // upstairs conversation and leaves the platform trigger disabled.
            case (927, 285): step = Through(926); break;
            case (926, 285): step = Through(898); break;
            case (898, 285): step = Through(897); break;
            case (897, 285): step = Through(912); break;
            case (912, 285): step = Through(922); break;
            case (922, 285): step = Through(921); break;
            case (911, 285):
                step = frame.TrainStep switch
                {
                    198 when frame.ResidenceTalk == 1 => Find("Quistis")?.ForStory("Talk to Quistis again"),
                    198 => Find("Quistis"),
                    >= 200 => Through(910),
                    _ => null
                };
                break;
            case (910, 285):
                // The first approach to the door starts party selection.
                step = frame.TrainStep switch
                {
                    198 => Through(911),
                    >= 200 => Through(920),
                    _ => null
                };
                break;
            case (920, 285):
                step = frame.TrainStep switch
                {
                    >= 184 and < 202 => Through(910),
                    >= 202 => Through(921),
                    _ => null
                };
                break;
            case (921, 285):
                step = frame.TrainStep switch
                {
                    >= 184 and < 204 => Through(920),
                    206 => Through(923),
                    _ => null
                };
                break;
            case (923, 285):
                step = frame.TrainStep switch
                {
                    >= 184 and < 206 => Through(921),
                    206 => Through(924),
                    _ => null
                };
                break;
            case (924, 285):
                step = frame.TrainStep switch
                {
                    >= 184 and < 206 => Through(923),
                    206 => Find("Train boarding"),
                    _ => null
                };
                break;
            case (909, 285): step = Through(923); break;
            // Zell only offers the departure choice after corridor script
            // 31 runs. The passenger car can otherwise look identical.
            case (265, 290):
                step = frame.PassengerProgress switch
                {
                    >= 0 and < 100 => Find("Train corridor") ?? Through(263),
                    >= 100 => Find("Zell"),
                    _ => null
                };
                break;
            case (263, 290): step = Find("Passenger car") ?? Through(265); break;
            case (264, 290): step = Through(263); break;
            case (930, 255):
                step = WalkUp("Rinoa", 15, "Approach Rinoa") ?? Find("Next train car");
                break;
            case (902 or 903 or 931 or 932, 255):
                step = Find("Next train car");
                break;
            default: step = null; return false;
        }
        return true;
    }

    private static FieldTarget Door(FieldSnapshot frame, int destination, int preferred) =>
        frame.Targets.Where(t => t.Kind == CueKind.Exit && t.Destination == destination)
            .MinBy(t => t.Id == preferred ? -1 : frame.Player.Position.Distance(t.Location.Position));

    internal static bool IsExcavation(int field) => field is
        268 or 269 or 270 or 271 or 272 or 274 or 275 or 354 or 355 or 356 or 357 or 358 or
        381 or 384 or 387 or 390 or 393;

    // Both the passenger car and Laguna's excavation use 290. The primary
    // path always leads out. Detours are offered separately, using only
    // reachable targets in the current room. Choices stay with the player.
    private static List<FieldTarget> ExcavationTargets(FieldSnapshot frame, int preferred)
    {
        var result = new List<FieldTarget>();
        FieldTarget Exit(int destination) => Door(frame, destination, preferred);
        FieldTarget Find(string label) => frame.Targets.Find(t => t.Label == label);
        void Offer(FieldTarget target, string option = null)
        {
            if (target == null || result.Exists(t => t.Id == target.Id)) return;
            result.Add(option == null ? target : target.ForStory("Optional. " + option));
        }

        int flags = frame.Excavation;
        bool middleOpen = flags >= 0 && (flags & 4) != 0;
        bool leftSide = middleOpen && ((flags & 1) == 0 ||
            frame.LeftHatch >= 0 && (frame.LeftHatch & 24) == 0);
        bool rightSide = flags >= 0 && (!middleOpen ||
            frame.RightHatch >= 0 && (frame.RightHatch & 24) == 0);
        switch (frame.Id)
        {
            case 268: Offer(Exit(269)); break;
            case 269:
                // The soldiers intercept either branch before the ladders.
                if (frame.TrainStep == 500)
                {
                    Offer(frame.Targets.Find(t => t.StoryOnly && t.Script == 73) ?? Find("Ladder down"));
                    break;
                }
                Offer(Find("Ladder down") ?? Exit(271));
                if (flags >= 0 && ((flags & 1) == 0 || leftSide))
                    Offer(Exit(271), "Upper path");
                break;
            case 270:
                Offer(Exit(272));
                if (leftSide) Offer(Find("Ladder up"), "Ladder up");
                break;
            case 271:
                Offer(middleOpen ? Exit(269) : Find("Ladder down"));
                if (leftSide) Offer(Find("Ladder down"), "Ladder down");
                break;
            case 272:
                Offer(Exit(355));
                if (leftSide) Offer(Exit(270), "Lower path");
                break;
            case 354:
                Offer(middleOpen ? Find("Ladder up") : Exit(381));
                if ((flags & 1) == 0) Offer(Find("Old key"), "Old key");
                if (leftSide) Offer(Exit(381), "Hatch room");
                break;
            case 381:
                // Once the middle hatch opens, the two sides no longer
                // connect. Take the reachable side back to the main path.
                Offer(Exit(384) ?? Exit(354));
                if (flags < 0) break;
                if (!middleOpen) Offer(Find("Middle hatch lever"), "Middle hatch lever");
                else
                {
                    if (frame.LeftHatch >= 0 && (frame.LeftHatch & 24) == 0)
                        Offer(Find("Left hatch lever"), "Left hatch lever");
                    if (frame.RightHatch >= 0 && (frame.RightHatch & 24) == 0)
                        Offer(Find("Right hatch lever"), "Right hatch lever");
                }
                break;
            case 384:
                Offer(Exit(355));
                if (rightSide) Offer(Exit(381), "Hatch room");
                break;
            case 355:
                Offer(Exit(356));
                if ((flags & 2) == 0) Offer(Find("Old key"), "Old key");
                if (leftSide) Offer(Exit(272), "Lower tunnel");
                if (rightSide) Offer(Exit(384), "Ramp");
                break;
            case 356:
                Offer(Exit(274) ?? Exit(387));
                if (flags >= 0 && (flags & 208) != 208) Offer(Exit(387), "Upper tunnel");
                break;
            case 274: Offer(Exit(275)); break;
            case 275: Offer(Exit(357)); break;
            case 387:
                Offer(Exit(393));
                // Both switches share one interaction. A choice can return
                // the player here, in either order, after a cutscene.
                if ((flags & 16) == 0) Offer(Find("Detonator"), "Red switch");
                else if ((flags & 64) == 0) Offer(Find("Detonator"), "Blue switch");
                break;
            case 393: Offer(Exit(390)); break;
            case 390:
                Offer(Exit(357));
                if ((flags & 128) == 0) Offer(Find("Boulder"), "Boulder");
                break;
            case 357: Offer(Exit(358)); break;
            case 358: Offer(Find("Cliff path") ?? Exit(273)); break;
        }
        return result;
    }

    private static string WorldGoal(int story) => story switch
    {
        >= 16 and < 28 => "Fire Cavern",
        30 or 33 or 34 or 135 or 482 or 483 => "Balamb Garden",
        38 or 40 or 205 or 750 => "Balamb",
        290 => "Yaulny Canyon forest",
        315 => "Galbadia Garden",
        345 => "Galbadia Garden Station",
        348 => "Deling City",
        455 => "Missile Base",
        760 or 765 => "Trabia Garden",
        800 => "Galbadia Garden",
        910 or 912 or 1310 or 3400 or 3410 => "Edea's House",
        1350 => "White SeeD ship",
        1600 => "Great Salt Lake",
        2000 => "Lunar Gate",
        2145 => "Esthar City",
        3167 => "Sorceress Memorial",
        3500 or 3600 => "Esthar City",
        3700 or 3790 => "Lunatic Pandora",
        _ => null
    };

    private static int Goal(int f, int s)
    {
        // The same progress word can persist on both sides of the world map.
        if (f is >= 129 and <= 136) return s switch
        {
            >= 16 and < 21 => 129,
            >= 21 and < 28 => 130,
            30 => 136,
            _ => 0
        };
        if (f is >= 102 and <= 128) return s switch
        {
            38 or 40 => 123, 135 => 106, 205 => 104, _ => 0
        };
        if (f is >= 137 and <= 259) return s switch
        {
            14 => 232, >= 16 and <= 30 => 159,
            33 => f is 231 or 241 or 242 or 243 ? 241 : 240,
            34 => f is 237 or 240 or 238 ? 228 : f is 241 or 242 or 243 ? 231 : 175,
            36 or 38 => 220,
            // The 2F classroom crossing goes to bg2f_4 instead of the
            // ordinary classroom corridor while results are pending and after dismissal.
            135 => 170, 140 or 142 or 145 => 141,
            150 => 221, 170 => 214, 175 => 231, 177 => 246, 180 => 245,
            195 => 162, 205 => 159,
            482 or 483 or 490 => 162, 494 or 498 => 176,
            502 or 506 => 172, 510 => 249, 514 => 249, 518 => 251, 522 => 211,
            525 => 213, 530 => 197, 531 or 532 => 199, 533 => 200, 534 => 201,
            536 => 202, 537 => 203, 538 or 539 => 204, 540 or 541 => 205,
            550 => 209, 555 => 252, 556 => 254, 571 or 575 => 172, 600 => 189,
            610 => 179, 612 => 176, 614 => 143, 616 => 150, 636 => 176, 637 => 258, 638 => 254,
            655 => 184, 710 => 231, 850 => 138, 852 or 854 => 188, 862 => 188,
            864 or 866 => 187, 868 => 188, 872 => 164, 874 or 876 => 166, 878 => 233,
            882 => 140, 888 => 138, 890 => 140, 892 => 144, _ => 0
        };
        return s switch
        {
            65 => 315, 70 => 342, 75 => 344, >= 80 and <= 83 => 330, 84 => 332, 92 => 322,
            95 => 323, 100 or 105 => 307, 110 => 309, 122 or 125 => 340,
            216 => 817, 217 => 820, 218 => 821, 220 => 757, 222 => 736,
            223 or 226 => 717, 224 => 719, 235 => 895, 245 => 893,
            320 => 679, 321 => 702, 322 => 691, 323 => 685, 324 => 679, 328 => 677,
            330 => 712, 333 => 713, 348 => 753, 350 => 761, 353 => 726, 354 => 724,
            356 => 722, 357 => 726, 358 => 761, 359 => 716, 360 => 743, 361 => 728,
            362 => 739, 363 => 729, 364 => 723, 365 => 726, 366 => 761, 367 => 751,
            368 => 728, 369 => 729, 370 => 728, 371 => 744, 372 => 729, 373 => 751,
            374 => 761, 375 => 726, 376 => 747, 377 => 754, 379 => 749, 380 => 746,
            381 => 724, 382 => 721, 383 => 725, 384 => 762, 385 => 767, 387 => 716, 390 => 768,
            420 => 804, 421 => 799, 423 => 810, 424 => 802, 426 => 810, 427 => 794, 429 => 800,
            430 => 812, 433 => 811, 434 => 805, 436 => 795, 438 => 795, 440 => 808, 442 => 815, 445 => 808,
            454 => 642, 456 => 778, 457 => 779, 458 => 772, 459 => 777, 460 => 772, 461 => 779,
            462 => 771, 463 => 779, 464 => 781, 465 or 466 => 782, 467 => 777, 468 => 782,
            469 => 779, 470 => 772, 471 or 472 or 473 or 474 => 769, 475 => 769, 477 => 770, 478 => 775, 479 => 776,
            640 => 637, 641 => 632, 642 => 619, 643 or 644 => 632, 645 => 610, 646 or 647 or 648 => 629,
            651 => 625, 690 => 635, 692 => 633, 721 => 611, 722 => 634, 723 => 618,
            765 or 772 => 880, 780 => 882, 786 => 880, 790 => 881,
            893 => 682, 894 => 715, 895 => 689, 1200 => 946, 1205 => 947, 1210 => 948, 1215 or 1220 => 950,
            1225 => 947, 1570 => 602, 1575 => 624, 1700 => 512, 1715 => 514, 1725 => 518, 1730 or 1740 => 555,
            1745 => 549, 1900 => 534, 2102 => 541, 2105 or 2110 or 2115 or 2120 => 544, 2125 => 540, 2130 => 541,
            2502 => 861, 2504 => 873, 2506 => 867, 2508 => 868, 2512 => 873, 2514 or 2516 => 874,
            2520 or 2522 or 2524 or 2525 => 873, 2528 => 874, 2532 => 862, 2534 or 2535 => 875, 2536 or 2538 or 2540 => 866,
            2542 => 864, 2544 => 875, 2546 => 860, 2548 => 862, 2550 => 863, 2551 => 862, 2552 or 2554 or 2556 or 2558 => 871,
            3000 or 3002 => 825, 3003 => 823, 3005 => 844, 3007 => 828, 3160 => 831, 3161 or 3162 => 834, 3165 => 827,
            3200 or 3220 => 491, 3250 => 489, 3494 or 3496 or 3498 => 506, 3500 => 505,
            3600 => 537, 3601 or 3602 or 3604 => 539, 3800 => 378, 3802 => 369, 3810 => 353, 3850 => 352,
            4000 => 597, 4005 => 596, 4020 => 569, 4050 => 573,
            _ => 0
        };
    }

    // Use only currently active talk, touch and object targets. Script IDs are
    // local to the room. Story numbers are W256 from the Remastered field VM.
    private static bool Interaction(int f, int s, FieldTarget t) => (f, s) switch
    {
        (232, 14) => t.Script == 89 && t.Label == "Quistis",
        (165 or 167, >= 16 and <= 30) => t.Id == 410,
        (159, >= 16 and <= 30) => t.Script == 43 && t.Label == "Quistis",
        (129, >= 16 and < 21) => t.Script is 46 or 54,
        (240 or 241, 33) => t.Label == "Bed",
        (175, 34) => t.Label == "Quistis",
        (330, 82) => t.Script == 29,
        (332, 84) => t.Script == 42,
        (315, 65) => t.Label == "Stairway",
        (312, 122) => t.Label == "Lift down",
        (339, >= 122 and < 135) => t.Script == 22,
        (170, 135) => t.Label == "Seifer",
        (251, 142 or 518) => t.Label == "Headmaster Cid",
        (251, 145) => t.Script == 76 && t.Label == "Headmaster Cid",
        (162, 195) => t.Label == "Headmaster Cid",
        (679, 320) => t.Id is >= 420 and <= 424,
        (761, >= 350 and < 354) => t.Label.Contains("Guard", StringComparison.OrdinalIgnoreCase),
        (812, 430) => t.Label is "Zell" or "Moomba",
        (805, 434) => t.Label == "Central platform",
        (777, 458 or 468) => t.Label.Contains("Maintenance soldier", StringComparison.OrdinalIgnoreCase),
        (210, 522 or 525) => t.Script is 48 or 57 or 66,
        (213, 525) => t.Script == 39,
        (197, 530) => t.Script is 73 or 82,
        (195 or 196 or 198 or 200 or 206 or 207, >= 530 and <= 549) => t.Label.StartsWith("Ladder", StringComparison.Ordinal),
        (202, 536 or 537) => t.Script is 66 or 74,
        (204, 538 or 539) => t.Script is 64 or 72,
        (205, 540 or 541) => t.Script is 74 or 82,
        (209, 550 or 552 or 553) => t.Script is 72 or 80 or 88,
        (179, 610) => t.Label == "Dr. Kadowaki",
        (611, 721) => t.Label == "Irvine",
        (501 or 504 or 508 or 510, >= 776 and <= 780) => t.Label.EndsWith("Walk closer.", StringComparison.Ordinal),
        (253, 800) => t.Label == "Bridge lift",
        (233, 880) => t.Label == "SeeD student",
        (144, 892) => t.Label.StartsWith("Mark,", StringComparison.Ordinal),
        (700, 894) => t.Script == 52,
        (518, 1725) => t.Script == 60,
        (555, 1730 or 1740) => t.Script == 73,
        (534, 1900) => t.Label == "Dr. Odine",
        (862, 2514 or 2532) => t.Script == 114,
        (866, 2538 or 2540) => t.Label == "Spacesuit cabinets",
        (871, 2556) => t.Script == 52,
        (825, 3002) => t.Script == 27,
        (491, 3220) => t.Script == 51,
        (505, 3500) => t.Script == 54,
        _ => false
    };

    // Scripted doors may be exposed as a hand-measured approach instead of
    // an INF gateway. Null lets the normal room graph decide.
    private static bool? SpecialExit(int f, int s, FieldTarget t) => (f, s) switch
    {
        (232, 14) => t.Script is 155 or 164,
        (232, >= 16 and <= 30) => t.Destination == 139 || t.Script is 155 or 164 or 200,
        (139, >= 16 and <= 30) => t.Destination == 137,
        (137, >= 16 and <= 30) => t.Script == 89,
        (172, >= 16 and <= 30) => t.Script is 100 or 108 or 116,
        (165 or 167, >= 16 and <= 30) => t.Destination == 163,
        (163, >= 16 and <= 30) => t.Script is 95 or 103 || t.Label == "Front gate",
        (159, >= 16 and < 28) or (136, 30) or (106, 135) or (159, 205) => t.Label == "World map",
        (129, >= 16 and < 21) => false,
        (159, 30) => t.Destination == 160,
        // The static shortcut through the parking lot is vehicle-only.
        // On foot both returns go through reception. During the exam return
        // the gate scene takes precedence until its trigger disappears.
        (>= 159 and <= 162, 33 or 34 or 135) => t.Destination == f + 1,
        (163, 33 or 34 or 135) => t.Destination is 165 or 167 || t.Script == 87,
        (165 or 167, 33) => t.Destination is 168 or 170 or 171,
        (174, 33) => t.Script == 124 || t.Destination is 228 or 231 || t.Label == "Dormitory corridor",
        (228 or 231, 33) => t.Label is "Dormitory entrance" or "Dormitory" || t.Destination is 237 or 243,
        (237 or 243, 34) => t.Label == "Dormitory exit" || t.Destination is 228 or 231,
        // In uniform, the north hall script takes over from the ordinary
        // return gateway and leads directly to the first-floor assembly.
        (228 or 231, 34) => t.Script is 89 or 55 || t.Destination is 174 or 175,
        // All three lead to 165. Script 101 returns to the south side
        // and loops back into the briefing. Script 109 exits by the library.
        (175, 135) => t.Script == 109,
        (170, 140 or 142) => t.Script == 147 || t.Destination == 165 || t.Id == 400 && t.Label == "Garden Hall",
        (165, 140 or 142) => t.Destination == 172,
        (137, 142 or 145) => t.Script == 97 || t.Destination == 141 || t.Id == 400 && t.Label == "Second-floor hallway",
        (251, 145) => t.Script == 103 || t.Destination == 137,
        (175, 36) => t.Label == "Parking lot" || t.Destination == 220,
        (123, 40) => t.Label == "Board the vessel",
        (120, 40) => t.Label == "Pier",
        (104, 205) => t.Label == "Train door",
        (172, 140 or 142 or 506 or 575) => t.Label.StartsWith("Elevator", StringComparison.Ordinal),
        (214, 170) => t.Label == "Training area path" || t.Destination is 215 or 217,
        (215 or 217, 170) => t.Label == "Training Center clearing",
        (218, 170) => t.Label == "Back path",
        (222, 155) => t.Label == "Ballroom exit",
        (260, 50 or 55 or 60) => t.Label == "Deck door",
        // The approach to Central Square crosses the event lines on foot.
        // Keep the actual forward gateway selected until the game takes over.
        (315, 65 or 70) => t.Destination == 340,
        (340, 70) => t.Destination == 342,
        (342, 70 or 75) => t.Destination == 344,
        (344, 75 or >= 80 and <= 83) => t.Destination == 330,
        (332, 92) => t.Id == 400 && t.Label == "Bridge" || t.Script == 101 || t.Destination == 321,
        (307, 105 or 110) => t.Label == "Tower entrance",
        (310, 122 or 125) => t.Label == "Tower exit",
        (308, 125) => t.Destination == 326,
        (326, 125) => t.Destination == 327 || t.Id == 400 && t.Label == "Mountain path",
        (327, 125) => t.Destination is 323 or 324,
        (323 or 324, 125) => t.Destination == 328,
        (328, 125) => t.Destination == 322,
        (322, 125) => t.Destination == 321,
        (321, 125) => DolletChase.TownExit(t.Destination),
        (333, 125) => t.Destination == 344 || t.Id == 400 && t.Label == "Town street",
        (330 or 332, 125) => t.Destination == 344,
        (344, 125) => t.Destination == 342,
        (342, 125) => t.Destination == 340,
        (340, 125) => t.Destination == 315,
        (315, 125) => t.Destination == 339,
        (327, 100 or 105) => t.Label == "Path to the tower",
        (188, 856 or 862) => t.Script == 70, (188, 864) => t.Script == 86, (188, 866) => t.Script == 78,
        (166, 874) => t.Script == 70, (166, 876) => t.Script == 78,
        (687, 895) => t.Script == 27,
        (502, 912) => t.Script == 42, (499, 1091 or 1092 or 1095) => t.Script == 135,
        (602, 1570) => t.Script == 81, (514, 1715) => t.Script == 37,
        (550, 1745) => t.Script == 45, (553, 1745) => t.Script == 68,
        (544, 2120) => t.Script == 91, (861, 2502 or 2503) => t.Script == 59,
        (346, 3150) => t.Script == 112, (831, 3160) => t.Script == 83,
        (537, >= 3600 and < 3606) => t.Script == 77,
        (597, 4000) => t.Script == 37,
        _ => null
    };
}
