using System;
using Sillyeok;

internal static partial class NightChecks
{
    static void CheckZeroTurns(int rounds)
    {
        int roots=0,paired=0,multi=0,stopped=0,waste=0,cancelled=0,prepaid=0,zero=0,other=0;
        int byEnemy=0,missing=0,hidden=0,both=0,together=0,delayed=0;
        for(int size=2;size<=4;size++) {
            var routes=new NightRoutes((uint)(741+size));
            for(int run=0;run<rounds;run++) {
                uint seed=Seed(45365+run*4+size);
                var match=(run%5==4?new Match(seed,Heroes(size)):
                    Match.ForNight(seed,Heroes(size),routes.Next(),31)).WithTurns(true,run%6);
                var s=match.State;
                var book=new TurnJournal();
                var lag=new TurnJournal();
                var first=new int[size+1];
                var seen=new int[size+1];
                int count=0;
                // Compare the local journal to the seat acting before the tick.
                // A newly joined client never received the old schedule.
                while(s.Phase!=Phase.Result) {
                    book.Observe(s);
                    var t=s.Turn;
                    if(s.Picking) {
                        if(t.Number>1) {
                            var late=new TurnJournal();
                            late.Observe(s);
                            lag.Observe(s);
                            for(int seat=0;seat<size;seat++) {
                                int shown=t.Hits[seat+1];
                                Check(shown==seen[seat+1] && shown>0 && book.StartOf(s,seat,shown)==first[seat+1],
                                    "last hand belongs to original seat");
                                Check(late.StartOf(s,seat,shown)<0,"late join cannot infer order");
                                if(t.Team[seat+1]!=0 || t.Foe[seat+1]!=0) continue;
                                missing++;
                                Check(TurnBalance.Read(late,s,seat,shown).Label=="체력 합계 0","late neutral fallback");
                                int start=first[seat+1];
                                if(lag.StartOf(s,seat,shown)<0) {
                                    Check(TurnBalance.Read(lag,s,seat,shown).Label=="체력 합계 0","incomplete chain");
                                    delayed++;
                                } else {
                                    var a=TurnBalance.Read(lag,s,seat,shown);
                                    var b=TurnBalance.Read(book,s,seat,shown);
                                    Check(a.First==b.First && a.Label==b.Label,"delayed balance");
                                    together++;
                                }
                            }
                        }
                        Array.Clear(seen,0,seen.Length);
                        count=0;
                    }
                    if(s.Phase==Phase.Fight && t.Paused) {
                        if(t.Step==TurnStep.Landing) {
                            for(int i=0;i<12 && !s.Picking;i++) match.Tick();
                            continue;
                        }
                        match.SkipToAction();
                        book.Observe(s);
                        lag.Observe(s);
                    }
                    int actor=s.Actor,hp=s.Team,foe=s.Enemy;
                    int owner=t.Position<0?-2:t.Order[t.Position];
                    var prev=s.Latest;
                    if(s.Night!=null) match.NextNightBeat();
                    else do match.Tick();while(s.Phase!=Phase.Result && prev==s.Latest && !t.Paused);
                    var h=s.Latest;
                    if(h==null || h==prev || h.Cause==Technique.Overtime || s.Phase!=Phase.Fight) continue;
                    if(h.Order==0) {
                        roots++;
                        first[owner+1]=count;
                        Check(actor==owner,"opening actor");
                        if(h.From!=owner) byEnemy++;
                    }
                    count++;
                    seen[owner+1]++;
                    book.Observe(s);
                    if(count==1) lag.Observe(s);
                    if(owner<0) continue;
                    int index=first[owner+1];
                    int n=h.Order+1;
                    Check(book.StartOf(s,owner,n)==index,"seat owns chain at impact");
                    Check(book.StartOf(s,owner,n+1)<0,"unseen suffix");
                    var mid=new TurnReadout(s,new HitBeat(s,s.Now));
                    if(mid.Hits(owner)>0 && mid.Team(owner)==0 && mid.Foe(owner)==0) {
                        Check(mid.Hits(owner)==h.Order,"no early score");
                        var before=TurnBalance.Read(book,s,owner,h.Order);
                        Check(!before.Paired || before.First==-before.Second,"paired prefix");
                        var last=book.Health(count-1);
                        Check(last.TeamBefore==hp && last.FoeBefore==foe,"flight boundary");
                        hidden++;
                    }
                    if(t.Team[owner+1]!=0 || t.Foe[owner+1]!=0) continue;
                    zero++;
                    if(n>1) multi++;
                    var line=TurnBalance.Read(book,s,owner,n);
                    int up=0,down=0,firstSign=0,sides=0,guard=0,excess=0;
                    bool crossed=false;
                    for(int i=index;i<count;i++) {
                        var c=book[i];
                        var mark=book.Health(i);
                        if(c.Aid>0) prepaid++;
                        Add(c.Aid,1);
                        Add(mark.FoeAfter-mark.FoeBefore,2);
                        Add(mark.TeamAfter-mark.TeamBefore-c.Aid,1);
                        guard+=c.Blocked;
                        excess+=c.Overflow;
                        crossed|=TurnBalance.RibbonOff(s.Night,c) || TurnBalance.TapeOff(c);
                    }
                    void Add(int change,int side) {
                        if(change==0) return;
                        if(firstSign==0) firstSign=Math.Sign(change);
                        if(change>0) up+=change;
                        else down-=change;
                        sides|=side;
                    }
                    Check(up==down && up==Math.Abs(line.First) && line.Second==-line.First &&
                        Math.Sign(line.First)==firstSign && line.Sides==sides,"heal and damage cancel");
                    if(line.Paired) {
                        paired++;
                        if(sides==3) both++;
                    } else if(guard>0) { Check(line.Label.Contains("방어"),"protected hit"); stopped++; }
                    else if(excess>0 || s.Night==null) {
                        Check(line.Label.Contains(s.Night==null?"가득":"초과"),"wasted healing"); waste++;
                    } else if(crossed) { Check(line.Label.Contains("상쇄"),"cancelled hit"); cancelled++; }
                    else other++;
                }
            }
        }
        if(rounds>=100) Check(roots>10000 && stopped>0 && waste>0 && cancelled>0 && paired>0 &&
            multi>0 && byEnemy>0 && hidden>0 && together>0 && delayed>0 && prepaid>0,"zero coverage");
        Console.WriteLine($"Balance {rounds*3} games, roots {roots} neutral {zero} paired {paired} (both {both}) guard {stopped} full {waste} cancel {cancelled} other {other} multi {multi} aid {prepaid} changed actor {byEnemy} hidden {hidden} late {missing} delayed {together}/{delayed}.");
    }
}
