using System;
using Sillyeok;

internal static partial class NightChecks
{
    static void CheckTimeLimit(int rounds)
    {
        int alerts=0,pauses=0,warning=0,bridge=0,after=0,wins=0,losses=0,pre=0,regular=0;
        int arrive=0,quick=0,streets=0,held=0,still=0,early=0;
        for(int size=2;size<=4;size++) {
            var routes=new NightRoutes((uint)(1715+size));
            for(int run=0;run<rounds;run++) {
                uint seed=Seed(60220+run*4+size);
                var match=(run%6==4?new Match(seed,Heroes(size)):
                    Match.ForNight(seed,Heroes(size),routes.Next(),31)).WithTurns(true,run%6);
                var s=match.State;
                int at=0;
                bool stop=false,last=false;
                for(int frame=0;s.Phase!=Phase.Result;frame++) {
                    Check(frame<100000,"timeout probe completed");
                    var beat=new HitBeat(s,s.Now);
                    var line=new TurnLimit(s,beat);
                    bool paused=s.Phase==Phase.Fight && s.Turn.Paused;
                    if(s.Phase!=Phase.Fight) {
                        Check(!line.Warning && !line.Drawing && !line.Pending,"clock hidden off stage");
                        last=stop=false;
                        match.Tick();
                        continue;
                    }
                    if(s.Picking) {
                        if(line.Warning) {
                            pauses++;
                            int ticks=s.PhaseTicks;
                            int waited=s.Turn.Waited;
                            for(int i=0;i<5;i++) {
                                match.Tick();
                                var hold=new TurnLimit(s,new HitBeat(s,s.Now));
                                Check(hold.Seconds==line.Seconds && s.Turn.Waited==waited+i+1 &&
                                    s.PhaseTicks==ticks,"only network choice timer moves");
                            }
                            held+=5;
                        }
                        for(int i=0;i<size;i++) Check(match.Stamp(i,s.Turn.Id,5+i),"last hand");
                    }
                    if(s.PhaseTicks<Frame.Limit-200) Check(!line.Warning,"ordinary chip before warning");
                    if(line.Warning) {
                        Check(line.Seconds==Math.Max(0,(Frame.Limit-s.PhaseTicks+19)/20) &&
                            !line.Locked && !line.Drawing,"warning clock");
                        if(!last) alerts++;
                        last=true;
                        warning|=1<<line.Seconds;
                        if(s.PhaseTicks>=Frame.Limit && s.Cause!=Technique.Overtime) {
                            Check(s.Streak>0 || s.PhaseTicks<s.TargetAt,"finish current action");
                            after++;
                        }
                        if(paused) still++;
                    } else if(s.Cause!=Technique.Overtime && !line.Locked) {
                        Check(s.PhaseTicks<Frame.Limit-200,"clock never vanishes with time running down");
                    }
                    if(line.Pending) {
                        Check(s.Cause==Technique.Overtime && !line.Drawing && (!beat.Landed || beat.Caption),"previous blow lands first");
                        bridge++;
                    }
                    if(line.Drawing) {
                        Check(!line.Warning && !line.Pending && !paused && s.Cause==Technique.Overtime &&
                            s.Turn.Step==TurnStep.Acting && (line.Locked || s.PhaseTicks>=Frame.Limit),"ruling replaces order");
                        Check(line.Toss!=line.Locked && BattlePace.Extra(s,2)==0,"one slow decision");
                        if(!stop) {
                            if(line.Locked) early++;
                            else {
                                Check(last,"saw countdown before coin");
                                regular++;
                                if(s.Night==null) quick++;
                                else if(!s.Night.Boss) streets++;
                            }
                            at=s.Now;
                            stop=true;
                        }
                    }
                    int previous=s.PhaseTicks;
                    match.Tick();
                    if(paused) Check(s.PhaseTicks==previous,"ticket clock holds");
                    if(s.Phase!=Phase.Replay || s.Latest?.Cause!=Technique.Overtime) continue;
                    Check(stop && s.Now-at>=Technique.Windup(Technique.Overtime,true)-HitBeat.Flight-HitBeat.CaptionTicks,"visible after the last strike");
                    Check((s.Team==0)!=(s.Enemy==0),"one side out");
                    if(line.Locked) Check(line.Award==(s.Enemy==0),"predetermined ticket");
                    else if(s.Enemy==0) wins++;
                    else losses++;
                    arrive++;
                    stop=false;
                }
            }
        }
        foreach(int code in new[]{BlackTicket.Finish,BlackTicket.Fired}) for(int seat=0;seat<4;seat++) {
            var clip=new TurnSample(TurnSample.BlackStart+code-BlackTicket.First,seat);
            var s=clip.State;
            Check(clip.Round.Stamp(s.Turn.Id,5+seat),"black verdict ticket");
            int count=0;
            for(int guard=0;s.Phase==Phase.Fight && guard<600;guard++) {
                var face=new TurnLimit(s,new HitBeat(s,s.Now));
                if(face.Drawing) {
                    Check(face.Locked && face.Ticket==code && !face.Toss && face.Award==(code==BlackTicket.Finish),
                        "no toss on guaranteed result");
                    count++;
                }
                clip.Round.Tick();
            }
            Check(count==Technique.Windup(Technique.Overtime,true) && s.Phase==Phase.Replay &&
                (s.Enemy==0)==(code==BlackTicket.Finish),"guaranteed replay matched the name");
            pre++;
        }
        if(rounds>=60) Check(warning==2047 && pauses>0 && after>0 && bridge>0 &&
            arrive==regular+early && wins>0 && losses>0 && regular==wins+losses,"overtime coverage");
        Console.WriteLine($"Last call {3*rounds} games: warnings {alerts}/{warning}, choice {pauses}/{held}, paused {still}, followups past zero {after}, pending {bridge}, coin {regular} wins {wins} losses {losses}, instant {early} + {pre} samples, quick {quick}, street {streets}.");
    }
}
