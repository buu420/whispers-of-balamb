using System;
using System.Linq;
using Ff8.Accessibility.Menus;
using Ff8.Accessibility.Navigation;

internal static class DelingMissionChecks
{
    internal static void Run(Action<bool, string> check)
    {
        check(BrothersNavigation.Encounter(788,0,0xd5,51,41,7) &&
            !BrothersNavigation.Encounter(788,0,0xd5,51,36,6) &&
            !BrothersNavigation.Encounter(788,2,0xd5,51,41,7), "Visible Sacred, excluding plinth and cleared room");
        check(BrothersNavigation.Encounter(791,14,0xd5,128,62,6) &&
            !BrothersNavigation.Encounter(791,14,0xd5,128,69,7) &&
            !BrothersNavigation.Encounter(791,14,0xd7,128,62,6) &&
            !BrothersNavigation.Encounter(791,30,0xd5,128,62,6), "Live central encounter, excluding hidden and cleared actors");
        foreach (var room in new[]{ new ushort[]{90,94,106,110}, new ushort[]{98,102}, new ushort[]{140,144}, new ushort[]{124,128} })
            check(room.Select(DelingMission.Grate).Distinct().Count() == room.Length, "Stable distinct grate labels");

        var f = new FieldSnapshot { StoryProgress = 388, Targets = new(), LadderFlags = 0, DelingFlags = 0 };
        FieldTarget Target(int id, string label = "Grate", int line = -1, int exit = -1) =>
            new(id,label,exit >= 0 ? CueKind.Exit : CueKind.Object,new MeshLocation(new FieldPoint(0,0,0),0),6)
            { Script = line, Destination = exit };
        FieldTarget Goal() => StoryNavigation.Targets(f).SingleOrDefault();
        void At(int field, int section, int x, int z = 58)
        {
            f.Id = field;
            f.SewerSection = section;
            f.Player = new MeshLocation(new FieldPoint(x,0,z),0);
            f.Targets.Clear();
        }
        void Step(int want)
        {
            // Present both directions, so a backwards route fails even when
            // the intended line exists. An absent step may never be guessed.
            f.Targets.Clear();
            foreach (int script in new[]{26,31,35,40,44,48,50,53,58,60,66,68,76,82,84,92,100})
                if (script != want) f.Targets.Add(Target(500+script,"Sewer passage",script));
            check(Goal() == null, $"Missing step {f.Id}/{f.SewerSection}/{want}");
            var t = want >= 650 ? Target(want) : want == 103 ? Target(103,"Folded ladder") :
                Target(500+want,"Sewer passage",want);
            f.Targets.Add(t);
            check(Goal()?.Id == t.Id, $"Story {f.Id}/{f.SewerSection}/{want}");
        }
        f.StoryProgress = 384;
        At(727,0,0); Step(31);
        At(764,0,144); Step(76);
        At(764,0,-341,293); Step(650); f.DelingFlags |= 4; Step(84);
        At(762,1,-256); Step(35);
        var trigger = Target(504,StoryNavigation.SceneCrossing(762,62,384),62);
        trigger.StoryOnly = true;
        f.Targets.Add(trigger);
        check(Goal()?.Id == 504 && GameNavigation.Browse(f,3).All(x => x.Id != 504), "Parade line before corridor end, only in Story");
        f.StoryProgress = 388; Step(35);
        At(765,2,-255); Step(651); f.DelingFlags |= 32; Step(652); f.DelingFlags |= 64; Step(50);
        At(763,16,-287); Step(40);
        At(764,3,941); Step(653); f.DelingFlags |= 128; Step(100);
        At(762,4,241); Step(44);
        At(765,5,262); Step(654); f.DelingFlags |= 256; Step(655); f.DelingFlags |= 512; Step(66);
        At(763,13,-287); Step(48);
        At(766,6,-1031); Step(60);
        At(766,6,-340,293); Step(68);
        At(766,6,270); Step(656); f.DelingFlags |= 1024; Step(84);
        At(766,7,270,294); Step(657); f.DelingFlags |= 2048; Step(68);
        At(766,7,270); Step(658); f.DelingFlags |= 4096; Step(84);
        At(765,2,269,294); Step(659); f.DelingFlags |= 16384; Step(82);
        At(765,2,269); Step(660); f.DelingFlags |= 8192; Step(58);
        At(762,1,255); Step(53);
        At(764,0,241,294); Step(661); f.DelingFlags |= 65536; Step(103);
        f.LadderFlags = 1; Step(662); f.DelingFlags |= 131072; Step(92);
        At(727,0,0); Step(31);
        At(764,0,144); Step(92);
        At(763,8,-287); Step(48);
        At(764,9,-978); Step(76);
        At(764,9,-290,293); Step(663); f.DelingFlags |= 262144; Step(84);
        At(762,10,-256); Step(35);
        f.SewerSection = -1;
        check(Goal() == null,"No fallback for unreadable section");
        foreach (int room in new[]{733,734})
        {
            At(room,10,0);
            f.Targets.Add(Target(400,"Ladder"));
            check(Goal()?.Id == 400,"Continue up the gateway ladder");
        }
        At(735,0,0);
        f.Targets.Add(Target(417,"Bring the team into the gatehouse").ForStory("Bring the team into the gatehouse"));
        f.Targets.Add(Target(500,"Gate control switch",40));
        check(Goal()?.Id == 417 && GameNavigation.Browse(f,3).Count == 1,"Lead the trailing party away from the ladder before offering the switch");
        f.StoryProgress = 390; Step(40);
        At(721,0,0); f.StoryProgress = 382; f.DelingFlags = 0;
        f.Targets.Add(Target(500,"Statue alcove",43));
        f.Targets.Add(Target(502,"Glass case",59));
        check(Goal()?.Script == 59, "Glass before statue");
        f.DelingFlags = 1;
        check(Goal()?.Script == 43, "Glass picked up");
        At(747,0,0); f.StoryProgress = 377;
        foreach (var (z, script) in new[] { (3,57), (218,73), (333,81), (509,89), (678,97), (939,-1) })
        {
            At(747,0,0,z);
            foreach (var line in new[]{57,73,81,89,97}) f.Targets.Add(Target(500+line,"Climb",line));
            f.Targets.Add(Target(300,"Roof access",-1,748));
            check(Goal()?.Script == script,"Parked car height " + z);
        }
        foreach (var (stage, z, script) in new[]{ (377,939,37), (377,1765,53), (385,1919,61), (385,2021,-1) })
        {
            At(748,0,0,z); f.StoryProgress = stage;
            foreach (var line in new[]{37,45,53,61}) f.Targets.Add(Target(500+line,"Climb",line));
            f.Targets.Add(Target(300,"Residence roof",-1,749));
            check(Goal()?.Script == script,"Ledge height " + z);
        }
        At(729,0,0); f.StoryProgress = 369;
        f.Targets.Add(Target(300,"Gateway plaza",-1,728));
        f.Targets.Add(Target(106,"General Caraway"));
        check(Goal()?.Id == 106,"Speak to Caraway at the arch");
        f.StoryProgress = 370;
        check(Goal()?.Id == 300,"Leave the arch after speaking");
        At(727,0,0);
        var crossing = new FieldTarget(500,"Ladder down to the sewer",CueKind.Object,f.Player,42,
            gateA:new FieldPoint(0,-60,58),gateB:new FieldPoint(0,-40,58)){Script=31};
        check(DelingMission.CrossingHint(f,crossing) == "Hold Confirm and move Up.","Climb line from the near side");
        f.FieldYaw = 128;
        check(DelingMission.CrossingHint(f,crossing) == "Hold Confirm and move Down.","Rotate the hint with the camera");
        At(746,0,0); f.StoryProgress = 385;
        f.Targets.Add(Target(416,"Floor hatch"));
        f.Targets.Add(Target(300,"Sorceress's room",-1,767));
        check(Goal()?.Id == 300,"Reach Rinoa first");
        f.StoryProgress = 387;
        check(Goal()?.Id == 416,"Hatch after the Iguions");
        check(BattleActionSpeech.LimitHelp(0,0,true).Contains("each high tone") &&
            BattleActionSpeech.LimitHelp(0,1,true).Contains("Auto Trigger") &&
            !BattleActionSpeech.LimitHelp(0,0,false).Contains("tone") &&
            !BattleActionSpeech.LimitHelp(0,0x8000,true).Contains("tone"),"Squall's timing and settings");
        check(BattleActionSpeech.LimitHelp(2,0,true).Contains("ammo") &&
            BattleActionSpeech.LimitHelp(2,0,true).Contains("repeatedly") &&
            BattleActionSpeech.LimitHelp(1,0,true).Length == 0,"Irvine's Shot and unaffected party members");
    }
}
