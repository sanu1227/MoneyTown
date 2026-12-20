using System;
using System.Collections.Generic;
using Sillyeok;

internal static partial class NightChecks
{
    sealed class PaceSamples
    {
        readonly List<int> ticks=new List<int>();
        public void Add(int length) { ticks.Add(length); }
        public string Timing() {
            if(ticks.Count==0) return "n=0";
            ticks.Sort();
            double P(double fraction) => ticks[(int)((ticks.Count-1)*fraction)]/(double)Frame.Rate;
            return $"n={ticks.Count} p50={P(.5):0.00}s p90={P(.9):0.00}s max={P(1):0.00}s";
        }
    }

    readonly record struct PaceHit(int Tick,int Turn,int Stub,int Root,int Index,int By,int Partner,int To,
        int Delta,int Cause,int Source,int Action,int Team,int Enemy,int Charge)
    {
        internal PaceHit(Frame s,Impact h):this(s.Now,s.Turn.Id,s.Turn.Stub,h.Root,h.Order,h.From,h.Partner,h.To,
            h.Delta,h.Cause,h.Source,h.Verb,s.Team,s.Enemy,s.Charge) { }
    }

    // Real practice input and room ticks, without menus, loading, human
    // decision time or skipped introductions. Compare relative playback time.
    static int TimedRun(int run,int[] route,int speed,Frame baseline,List<PaceHit> hits)
    {
        var play=new PracticeRound(Seed(1829+run),run%4,route,31,true);
        var s=play.State;
        float carry=0;
        int calls=0,contact=0;
        double total=0;
        while(s.Phase!=Phase.Result) {
            Check(++calls<200000,"clock stalled");
            float budget=calls%87==0?.25f:calls%5==0?1f/30:1f/60;
            total+=budget;
            while(budget>0 && TurnPace.Next(ref budget,ref carry,TurnPace.Rate(s,speed))) {
                if(s.Picking && !s.Turn.Chosen(run%4)) play.Stamp(s.Turn.Id,5+run%4);
                var previous=s.Latest;
                play.Tick();
                if(s.Latest!=null && previous!=s.Latest)
                    Check(contact<hits.Count && hits[contact++]==new PaceHit(s,s.Latest),"ordered strike parity");
                if(s.Phase==Phase.Result) break;
            }
            Check(carry>=0 && carry<=TurnPace.Tick,"interpolation bounded");
            total-=budget;
        }
        Check(contact==hits.Count,"no missing contacts");
        if(route!=null) s.Night.Id=baseline.Night.Id;
        Check(Wire.Encode(s)==Wire.Encode(baseline),"full game outcomes independent of playback rate");
        return (int)Math.Round(total*Frame.Rate);
    }

    static void PaceChecks(int rounds)
    {
        var frame=new Match(272,1,2,3).WithTurns(true).State;
        frame.Phase=Phase.Fight; frame.SlowAt=-1000;
        var turn=frame.Turn;
        turn.Step=TurnStep.Acting; turn.Stub=170;
        Check(TurnPace.Rate(frame,2)==1,"online clock protected");
        turn.Online=false;
        Check(TurnPace.Rate(frame,2)==2 && TurnPace.Rate(frame,1)==1.5f && TurnPace.Rate(frame,0)==1,"practice speed");
        foreach(int stub in new[]{1,5,10,BlackTicket.First,GoldTicket.First,SignalTicket.First,ClauseTicket.First}) {
            turn.Stub=stub;
            Check(TurnPace.Rate(frame,2)==1,"special event protected");
        }
        turn.Stub=165;
        foreach(var step in new[]{TurnStep.Picking,TurnStep.Spinning,TurnStep.Showing,TurnStep.Landing}) {
            turn.Step=step;
            Check(TurnPace.Rate(frame,2)==1,"non-action pace");
        }
        foreach(bool night in new[]{false,true}) {
            var routes=new NightRoutes(20871301);
            var full=new PaceSamples();
            var faster=new PaceSamples();
            var fastest=new PaceSamples();
            var picks=new PaceSamples();
            var normal=new PaceSamples();
            var boss=new PaceSamples();
            var longTurn=new PaceSamples();
            var opener=new PaceSamples();
            int longCount=0,turnCount=0,playing=0,choosing=0,reveal=0,replay=0;
            for(int run=0;run<rounds;run++) {
                int[] path=night?routes.Next():null;
                var play=new PracticeRound(Seed(1829+run),run%4,path,31,true);
                var s=play.State;
                var trace=new List<PaceHit>();
                int elapsed=0,settled=0,hand=0,hits=0;
                var t=s.Turn;
                while(s.Phase!=Phase.Result) {
                    Check(elapsed<100000,"pace timeout");
                    if(s.Picking) {
                        if(!t.Chosen(run%4)) {
                            hand=elapsed;
                            Check(play.Stamp(t.Id,5+run%4),"pace input");
                        }
                        choosing++;
                    } else if(s.Phase==Phase.Fight) {
                        if(t.Step==TurnStep.Showing || t.Step==TurnStep.Spinning) reveal++;
                        else playing++;
                    } else if(s.Phase==Phase.Replay) replay++;
                    bool picking=s.Picking,live=s.Phase==Phase.Fight;
                    var old=s.Latest;
                    play.Tick();
                    elapsed++;
                    if(picking && !s.Picking) {
                        settled=elapsed;
                        hits=0;
                        picks.Add(elapsed-hand);
                    }
                    if(live && s.Latest!=old && s.Latest!=null) {
                        trace.Add(new PaceHit(s,s.Latest));
                        if(hits++==0) opener.Add(elapsed-settled);
                    }
                    if(live && !picking && (s.Picking || s.Phase==Phase.Replay)) {
                        int time=elapsed-settled;
                        if(night && s.Night.Boss) boss.Add(time); else normal.Add(time);
                        if(hits>12) longTurn.Add(time);
                        if(time>10*Frame.Rate) longCount++;
                        turnCount++;
                    }
                }
                full.Add(elapsed);
                int normalDuration=TimedRun(run,path,0,s,trace);
                int quicker=TimedRun(run,path,1,s,trace);
                int quickest=TimedRun(run,path,2,s,trace);
                Check(normalDuration==elapsed && quicker<=elapsed && quickest<=quicker,"monotonic playback");
                faster.Add(quicker); fastest.Add(quickest);
            }
            Console.WriteLine($"{(night?"night":"quick")} {full.Timing()} choose={choosing/(double)rounds/Frame.Rate:0.0}s reveal={reveal/(double)rounds/Frame.Rate:0.0}s acts={playing/(double)rounds/Frame.Rate:0.0}s replay={replay/(double)rounds/Frame.Rate:0.0}s");
            Console.WriteLine($"1.5x {faster.Timing()} 2x {fastest.Timing()}");
            Console.WriteLine($"ready {picks.Timing()} first {opener.Timing()} play {normal.Timing()} >10s={longCount*100.0/turnCount:0.0}%");
            if(night) Console.WriteLine($"boss {boss.Timing()} 13+ hits {longTurn.Timing()}");
        }
    }
}
