using System;
using Sillyeok;

internal static partial class NightChecks
{
    static void ReadoutChecks(int rounds)
    {
        int longTurns=0,most=0,details=0;
        int frames=0,contacts=0,turns=0,early=0,chains=0,recaps=0,aid=0,crates=0;
        for(int size=2;size<=4;size++) {
            var route=new NightRoutes((uint)(size+1948));
            for(int run=0;run<rounds;run++) {
                var seed=Seed(10582+run*4+size);
                var match=run%4==0?new Match(seed,Heroes(size)).WithTurns(true,run%6):
                    Match.ForNight(seed,Heroes(size),route.Next(),31).WithTurns(true,run%6,
                        party:run%9==3,waiver:run%9==4);
                var s=match.State;
                var t=s.Turn;
                var journal=new TurnJournal();
                var joined=new TurnJournal();
                var trace=new System.Collections.Generic.List<Impact>(20);
                int team=0,foe=0,owner=-2,prior=-2;
                for(int tick=0;s.Phase!=Phase.Result;tick++) {
                    Check(tick<100000,"readout run did not finish");
                    journal.Observe(s);
                    if(s.Picking) {
                        if(t.Number!=1) {
                            var last=new TurnReadout(s,new HitBeat(s,s.Now));
                            last.Totals(out int a,out int b,out int count);
                            Check(!last.Preparing && last.Actor==-2 && last.Receiver==-2,"no combat marker on the next hand");
                            Check(last.Position==-1 && a==s.Team-team && b==s.Enemy-foe && count>=size+1,"complete previous turn");
                            Check(count==trace.Count && journal.Count==count && journal.Known==count && journal.Ticket>0,"every contact survives");
                            joined.Reset(); joined.Observe(s);
                            Check(joined.Count==count && joined.Known==Math.Min(12,count) && joined.Ticket==0,"late join keeps original count");
                            int cut=journal.ColumnBreak();
                            Check(cut<=10 && count-cut<=10 && (count<=10?cut==count:Math.Abs(count-2*cut)<=4),"balanced receipt");
                            if(count>12) longTurns++;
                            most=Math.Max(most,count);
                            for(int i=0;i<count;i++) {
                                Check(journal[i]==trace[i] && joined[i]==(i<count-12?null:trace[i]),"no invented early contacts");
                                details++;
                            }
                            turns++;
                        }
                        trace.Clear();
                        team=s.Team; foe=s.Enemy;
                        owner=prior=-2;
                        for(int seat=0;seat<size;seat++) Check(match.Stamp(seat,t.Id,5+seat),"stamp");
                    }
                    int queued=t.Position;
                    if(s.Phase==Phase.Fight && t.Step==TurnStep.Acting && s.Streak==0)
                        owner=s.Cause==Technique.Overtime?-2:s.Actor;
                    var old=s.Latest;
                    match.Tick();
                    if((s.Phase!=Phase.Fight && s.Phase!=Phase.Replay) ||
                        t.Step!=TurnStep.Acting && t.Step!=TurnStep.Landing) continue;
                    var hit=s.Latest;
                    if(hit!=null && hit!=old) {
                        prior=owner;
                        trace.Add(hit);
                        contacts++;
                        if(queued!=t.Position) early++;
                        if(hit.Order>0) chains++;
                        if(hit.Aid>0) aid++;
                        if(s.Night?.OnDuty==true && s.Night.Band.Matches(hit)) crates++;
                    }
                    var beat=new HitBeat(s,s.Now);
                    var line=new TurnReadout(s,beat);
                    if(hit!=null && hit.At>=t.At && (!beat.Landed || beat.Caption || beat.Recap)) {
                        if(line.Owner!=prior) throw new Exception($"owner {seed}/{tick} {line.Owner} expected {prior} pos {t.Position} age {beat.Age}");
                        if(beat.Hit.Cause!=Technique.Overtime) {
                            Check(!line.Preparing && line.Actor==beat.Hit.From && line.Partner==beat.Hit.Partner,"visible actor");
                            Check(line.Receiver==(beat.Landed?beat.Hit.To:-2),"receiver only after contact");
                        }
                        if(beat.Recap) recaps++;
                    }
                    if(hit?.Cause==Technique.Overtime) continue;
                    line.Totals(out int us,out int them,out int hits);
                    // Escorts leave alive on objective maps. The scene closes but
                    // their remaining life must never score as damage.
                    int escorts=0;
                    if(s.Night!=null && !s.Night.Boss && s.Enemy==0)
                        foreach(int life in s.Night.Pack.Life) escorts+=life;
                    if(team+us!=beat.Team || foe+them!=beat.Enemy+escorts)
                        throw new Exception($"turn sums {seed}/{tick} {t.Id}/{t.Stub} {team}+{us} vs {beat.Team}, {foe}+{them} vs {beat.Enemy}");
                    if(hit!=null && hit.At>=t.At && line.Owner>=-1 && (!beat.Landed || beat.Recap))
                        Check(line.Hits(line.Owner)==beat.Hit.Order+(beat.Landed?1:0),"no future hits");
                    frames++;
                }
            }
        }
        Check(early>0 && turns>0 && recaps>0 && chains>0,"missing coverage");
        Console.WriteLine($"READOUT_OK games={3*rounds} frames={frames} completeTurns={turns} contacts={contacts} earlyAdvances={early} chains={chains} rewind={recaps} prepaid={aid} band={crates} entries={details} over12={longTurns} max={most}");
    }
}
