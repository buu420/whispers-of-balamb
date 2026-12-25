using System;
using System.Collections.Generic;
using System.Linq;
using Ff8.Accessibility.Menus;
using Ff8.Accessibility.Navigation;
using Ff8.Launcher.Accessibility;

internal static class TrainChecks
{
    private sealed class Output : ISpeechOutput
    {
        public readonly List<(string Text,bool Interrupt)> Lines = new();
        public bool Speak(string text, bool interrupt)
        {
            Lines.Add((text,interrupt));
            return true;
        }
    }

    internal static void Run(Action<bool,string> check)
    {
        var variables = new uint[] {3,1,2,4}.SelectMany(BitConverter.GetBytes).ToArray();
        string Read(string tokens) => TrainKeypad.Decode(Convert.FromHexString(tokens),variables);
        const string digits = "3, 1, 2, 4.";
        check(Read("062202200430200431200432200433062700")==digits &&
            Read("020622042004210422042307")==digits, "Read each of four visible substitutions in order");
        check(Read("04300431004302043300")==null && Read("043004310432043300")==digits &&
            Read("0430043104320432043300")==null && Read("0430043104320433")==null &&
            Read("04300431043201043300")==null, "Reject incomplete, reordered and cross-page codes");
        variables[8]=5;
        check(Read("043004310432043300")==null,"Do not announce an invalid keypad number");

        var sink=new Output();
        var keys=new TrainKeypad(new LauncherSpeech(sink,null));
        var code=new TrainWindows(digits,false,false,null,null,null);
        var entry=new TrainWindows(null,true,false,null,null,null);
        var warning=code with { Blue="Zell" };
        keys.Update(902,code,0);
        keys.Update(902,warning,61);
        keys.Update(902,warning,448);
        keys.Update(902,warning,490);
        keys.Update(902,warning with {Red="Selphie"},520);
        keys.Update(902,default,2100);
        keys.Update(902,entry with { Red="Selphie" },2204);
        keys.Update(902,entry,2331);
        check(sink.Lines.SequenceEqual(new[]{(digits,true),("Enter. "+digits,false)}),
            "Lookouts 61 ms after digits and at entry add no speech");
        var result=entry with { Enter=false, Result=true, Feedback="Code confirmed", Red="Selphie" };
        keys.Update(902,result,2500);
        keys.Update(902,result,2600);
        keys.Update(902,entry,2700);
        check(!keys.ReadingCode && sink.Lines.Count==3 && sink.Lines.Last()==("Code confirmed",false),
            "Read a result once even with a lookout, and invalidate the code");
        keys.Update(902,result with { Feedback="Code input error" },2750);
        check(sink.Lines.Last()==("Code input error",false),"Read the next distinct result");
        keys.Update(902,code,2800);
        keys.Update(902,entry,3800);
        check(sink.Lines.Count==6,"Identical successive codes still speak");
        keys.Update(903,entry,3900);
        check(!keys.ReadingCode && sink.Lines.Count==6,"Discard digits at a car change");
        keys.Update(903,code,4200);
        keys.Update(903,entry,9300);
        check(!keys.ReadingCode && sink.Lines.Count==7,"Discard an expired code after an interrupted round");
        keys.Update(896,code,9600);
        keys.Update(896,entry,10200);
        keys.Reset();
        keys.Update(896,entry,10300);
        check(sink.Lines.Count==9 && sink.Lines.Last()==("Enter. "+digits,false),
            "Rehearse the entry repeat and clear it on reset");
        keys.Update(903,code,12000);
        keys.Update(903,entry,14200);
        keys.Update(903,entry,20000);
        check(keys.ReadingCode && sink.Lines.Count==11,"A held entry panel does not restart the prompt");
        keys.Update(903,default,20050);
        check(!keys.ReadingCode,"Clear an expired entry panel after it closes");

        var cues=new List<TrainCue>();
        var patrol=new TrainGuardCues(cues.Add);
        patrol.Observe(0,0,0,true);
        patrol.Observe(61,8,8,true);
        patrol.Lookouts(100,true,true);
        patrol.Lookouts(200,true,true);
        for(int i=1;i<10;i++)
        {
            patrol.Observe(i*1000,null,null,true);
            patrol.Observe(i*1000+50,100*i,100*i,true);
            patrol.Observe(i*1000+100,100*i+10,100*i+10,true);
        }
        check(cues.SequenceEqual(new[]{TrainCue.Blue,TrainCue.Red}),"Pillars and party warnings do not repeat an approach");
        patrol.Lookouts(9150,false,false);
        patrol.Observe(9200,800,910,true);
        patrol.Observe(9400,null,null,true);
        patrol.Observe(10100,null,null,true);
        check(cues.Count==2,"Never signal a return from one retreat and an empty camera");
        patrol.Observe(10200,null,800,true);
        patrol.Observe(10300,null,750,true);
        patrol.Observe(10400,510,700,true);
        check(cues.Count==3 && cues.Last()==TrainCue.Return,"Signal a pair of witnessed departures exactly once");
        patrol.Observe(10500,530,720,true);
        check(cues.Count==5,"A new approach re-arms the warnings");
        patrol.Observe(10600,510,720,true);
        patrol.LoseView();
        patrol.Observe(10700,500,690,true);
        patrol.Observe(10800,500,650,true);
        check(cues.Count==5,"Camera changes, overlapping guards and still positions do not imply a turn");
        patrol.Observe(14500,400,650,true);
        patrol.Observe(14600,375,650,true);
        check(cues.Count==5,"A stale departure cannot complete a pair");
        patrol.Reset();
        patrol.Lookouts(14610,true,false);
        patrol.Lookouts(14620,true,true);
        patrol.Observe(14650,350,640,true);
        patrol.Observe(14700,380,680,true);
        check(cues.Count==7 && cues[^2]==TrainCue.Blue && cues.Last()==TrainCue.Red,
            "Lookouts work before any sighting and do not double the warning");
        patrol.Observe(14800,360,680,true);
        patrol.Observe(14900,380,660,true);
        check(cues.Count==8 && cues.Last()==TrainCue.Blue,"A reversal invalidates a potential return");
        patrol.LoseView();
        patrol.Lookouts(15200,false,false);
        patrol.Lookouts(31800,true,false);
        check(cues.Count==9 && cues.Last()==TrainCue.Blue,"Warn again on the next lookout call even when the view missed the retreat");
        patrol.Reset();
        patrol.Observe(33000,0,0,true);
        patrol.Observe(33033,5,7,true);
        patrol.Observe(33066,10,14,true);
        patrol.Observe(33099,5,7,true);
        patrol.Observe(33132,0,0,true);
        check(cues.Skip(9).SequenceEqual(new[]{TrainCue.Blue,TrainCue.Red,TrainCue.Return}),
            "Accumulate the small visible steps of both colors at high frame rates");
        patrol.Reset();
        patrol.Observe(33200,1662,1066,false);
        patrol.Observe(33260,1632,1006,false);
        patrol.Observe(33300,null,null,true);
        check(cues.Count==12,"A catch animation or lost roof prompt cannot produce a return, even on reacquiring the view");
        keys.Update(902,code,34000);
        keys.Update(902,entry,36200);
        keys.Update(902,entry,40500);
        keys.Update(902,default,40610);
        check(keys.DeferCountdown(40900),"Keep the countdown out of the gap before the result");
        keys.Update(902,result,40920);
        check(keys.DeferCountdown(41500) && !keys.DeferCountdown(41921),"Resume current time after the result, without a backlog");
        short[] low=FieldCueAudio.TrainTone(TrainCue.Blue), high=FieldCueAudio.TrainTone(TrainCue.Red);
        short[] both=FieldCueAudio.TrainTone(TrainCue.Return);
        check(low.Any(x=>x!=0) && high.Any(x=>x!=0) && !low.SequenceEqual(high) &&
            low.Zip(high,(l,h)=>Math.Abs(l+h)).Max()<32768, "Simultaneous approach tones are distinct and sum below clipping");
        check(both.Length>low.Length*2 && both.Take(low.Length).SequenceEqual(both.TakeLast(low.Length)) &&
            both.Skip(low.Length).Take(both.Length-low.Length*2).All(x=>x==0) && both.Any(x=>x!=0),
            "The return cue has two audible pulses separated by silence");
    }
}
