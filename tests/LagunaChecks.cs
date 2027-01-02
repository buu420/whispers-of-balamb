using System;
using System.Linq;
using Ff8.Accessibility.Navigation;

internal static class LagunaChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var pos = new MeshLocation(new FieldPoint(0, 0, 0), -1);
        FieldTarget Door(int destination, int id = 300) =>
            new(id, "Gate", CueKind.Exit, pos, 6) { Destination = destination };
        FieldTarget Point(int script, CueKind kind = CueKind.Person) =>
            new(101, "Local target", kind, pos, 30) { Script = script };
        FieldSnapshot Scene(int room, int story, int step, params FieldTarget[] choices) =>
            new() { Id = room, StoryProgress = story, LagunaStep = step, Player = pos, Targets = choices.ToList() };
        FieldTarget Next(FieldSnapshot frame) => GameNavigation.Browse(frame, 4).SingleOrDefault();

        foreach (var (field, step, to) in new[] {
            (648,2,646), (646,4,669), (669,6,654), (654,12,669), (669,16,644),
            (644,16,667), (667,16,665), (665,18,667), (667,20,644), (669,23,654),
            (654,23,657), (657,26,654), (654,26,669), (669,26,646), (646,26,648),
            (652,18,650), (650,18,665), (659,18,665), (663,12,669), (661,20,644), (673,16,665)
        })
        {
            var exit = Door(to);
            var frame = Scene(field, 395, step, Door(673, 301), exit);
            check(Next(frame) == exit, $"Winhill {field} step {step} to {to}");
            frame.Targets.Remove(exit);
            check(Next(frame) == null, $"Winhill {field} excludes missing door at {step}");
        }

        foreach (var (field, step, script) in new[] { (669,4,28), (669,12,36), (665,16,30), (667,18,25), (644,20,17) })
        {
            var cue = StoryNavigation.SceneCrossing(field, script, 395);
            var crossing = new FieldTarget(503, cue, CueKind.Exit, pos, 6) { Script = script, StoryOnly = true };
            var frame = Scene(field, 395, step, Door(673), crossing);
            check(cue != null && Next(frame) == crossing && !frame.CanPlayProximity(crossing) &&
                !GameNavigation.Browse(frame, 0).Contains(crossing), $"Patrol only, line {script}");
            frame.LagunaStep = -1;
            check(Next(frame) == null && StoryNavigation.SceneCrossing(field, script, 396) == null,
                $"No crossing for unknown patrol state {script}");
        }

        foreach (var (field, step, script) in new[] { (646,2,13), (654,8,14), (657,24,57) })
        {
            var actor = Point(script);
            var frame = Scene(field, 395, step, Point(27), Door(669), actor);
            check(Next(frame) == actor, $"Winhill live actor {script}");
            frame.Targets.Remove(actor);
            check(Next(frame) == null, $"No hidden Winhill actor {script}");
        }
        var steps = LagunaStory.PubSteps(new FieldPoint(-979,-2912,0));
        check(steps.Length == 2 && steps[0].X > -3004 && steps[0].Y > 1851 &&
            steps[1].X < -3149 && steps[1].Z == 89, "Line up with the steps on return from patrol");
        check(LagunaStory.PubSteps(new FieldPoint(-2986,1543,0)).Length == 2 &&
            LagunaStory.PubSteps(new FieldPoint(-2950,2093,1)).Length == 1 &&
            LagunaStory.PubSteps(new FieldPoint(-3180,1980,89)) == null, "Do not double back on the pub landing");
        var bed = new FieldTarget(418, "Bed", CueKind.Object, pos, 24);
        check(Next(Scene(648,395,26,bed,Door(646))) == bed &&
            Next(Scene(648,395,2,bed)) == null && Next(Scene(648,395,26,Point(4))) == null,
            "Rest requires the native bed after speaking to Raine");
        check(Next(Scene(655,395,8,Point(14))) == null && Next(Scene(654,400,8,Point(14))) == null,
            "No Winhill dream during Squall's visit or after waking");
        var dragon = new FieldTarget(102,"Ruby Dragon. Walk closer",CueKind.Person,pos,12) { Script = 52 };
        check(NavigationSpeech.Start(Scene(950,1220,-1),dragon) == "Auto-walk. Ruby Dragon. Walk closer.",
            "Walk into the dragon without a talk prompt or duplicated punctuation");
        check(Next(Scene(949,1220,-1,Door(948),Door(950)))?.Destination == 950 &&
            Next(Scene(950,1220,-1,dragon)) == dragon && Next(Scene(950,1215,-1,dragon)) == null,
            "Only the playable return from the save point uses Ruby Dragon contact");

        foreach (var (field, step, script, kind) in new[] {
            (473,1000,133,CueKind.Person), (473,1001,152,CueKind.Person),
            (473,1004,105,CueKind.Person), (473,1010,83,CueKind.Person), (473,1012,105,CueKind.Person),
            (473,1020,171,CueKind.Exit), (470,1030,88,CueKind.Exit), (474,1050,96,CueKind.Exit),
            (470,1060,72,CueKind.Exit), (473,1060,179,CueKind.Exit), (473,1100,171,CueKind.Exit),
            (470,1120,80,CueKind.Exit), (529,0,79,CueKind.Object), (526,1,46,CueKind.Object),
            (526,3,38,CueKind.Object), (526,2,62,CueKind.Exit), (531,2,60,CueKind.Object), (529,2,129,CueKind.Exit)
        })
        {
            var target = Point(script, kind);
            var frame = Scene(field, 1750, step, Point(script + 1, kind), target);
            check(Next(frame) == target, $"Esthar {field}, {step}, script {script}");
            frame.LagunaStep = -1;
            check(Next(frame) == null, $"No progress word in Esthar {field}, {step}");
        }
        check(StoryNavigation.SceneCrossing(474, 96, 1750) == "Laboratory entrance" &&
            StoryNavigation.SceneCrossing(474, 96, 1900) == null, "Platform touch line is restricted to Laguna");
        check(FieldReader.ExitName(531, 526) == "Laboratory entrance" &&
            FieldReader.ExitName(526, 531) == "Return lift" && FieldReader.ExitName(949, 950) == "Ruby Dragon",
            "Label both sides of the lab and the canyon return");
        var guard = Point(133);
        guard.StoryOnly = guard.CanConfirm = true;
        check(!NavigationSpeech.Start(Scene(473,1750,1000),guard).Contains("talking") &&
            !NavigationSpeech.Arrival(Scene(473,1750,1000),guard).Contains("Confirm"),
            "The guard triggers on contact");
        var rest = Scene(648,395,26,bed);
        var walk = new AutoWalk();
        check(walk.TurningToBed(rest,bed,1000) && walk.TurningToBed(rest,bed,1050) &&
            !walk.TurningToBed(rest,bed,1100) && !walk.TurningToBed(rest,bed,1210),
            "Finish one turn toward the active bed");
        check(!new AutoWalk().TurningToBed(Scene(648,395,2),bed,1000) &&
            !new AutoWalk().TurningToBed(rest,Door(646),1000), "No turn before the report or for a door");
        check(NavigationSpeech.Arrival(rest,bed,true).EndsWith("Press Confirm.") &&
            NavigationSpeech.Arrival(rest,bed).EndsWith("Face up, then press Confirm."),
            "Rest is a manual bed interaction");
        var entry = Door(526);
        check(Next(Scene(531,1750,0,entry)) == entry && Next(Scene(531,1750,2,entry)) == null,
            "After unlocking the door the lift goes back downstairs");
        check(Next(Scene(526,1750,1,Point(38,CueKind.Object))) == null &&
            Next(Scene(526,1750,3,Point(46,CueKind.Object))) == null,
            "Do not substitute the other panel, even when it is active");
    }
}
