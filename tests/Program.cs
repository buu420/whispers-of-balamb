using System;
int count = 0;
void Check(bool passed, string description)
{
    if (!passed) throw new InvalidOperationException(description);
    Console.WriteLine("PASS " + description);
    count++;
}
SelectionChecks.Run(Check);
GunbladeChecks.Run(Check);
RankChecks.Run(Check);
AutoWalkChecks.Run(Check);
StoryChecks.Run(Check);
LagunaChecks.Run(Check);
CeremonyChecks.Run(Check);
TimberChecks.Run(Check);
DelingChecks.Run(Check);
GardenTombChecks.Run(Check);
DelingMissionChecks.Run(Check);
DelingTrainChecks.Run(Check);
WorldChecks.Run(Check);
GardenTravelChecks.Run(Check);
LanguageChecks.Run(Check);
BattlePartyChecks.Run(Check);
ChaseChecks.Run(Check);
PrismSelectionChecks.Run(Check);
ProfileLocationChecks.Run(Check);
LauncherChoiceChecks.Run(Check);
Console.WriteLine($"{count} checks passed.");
