using System;
using System.Linq;
using Sillyeok;
using H=Sillyeok.NightHabit;
using T=Sillyeok.NightTape;

internal static partial class NightChecks
{
    // Build an independent checklist from observed contacts. Never read a kit's
    // saved masks to decide which employee should have received the stamp.
    static void DiscoveryChecks()
    {
        var maps=new NightRoutes(18307);
        int tapes=0,habits=0,guards=0,empty=0,faces=0,knots=0;
        const int Runs=360; // Whole sets of 3 party sizes x 6 difficulties.
        for(int i=0;i<Runs;i++) {
            int count=2+i/6%3;
            var match=Match.ForNight(Seed(i+2957),Heroes(count),maps.Next(),31).WithTurns(false,i%6);
            var s=match.State;
            var n=s.Night;
            int[] mine=new int[count];
            ulong[] words=new ulong[count];
            ulong total=0;
            int seen=0,cases=0;
            int[] suits=new int[MaskTicket.Fits],owners=new int[NightRibbon.Count],results=new int[NightRibbon.Count];
            int previousTurn=0;
            var ledgers=Enumerable.Range(0,count).Select(_=>NightBook.Blank()).ToArray();
            while(s.Phase!=Phase.Result) {
                match.NextNightBeat();
                var h=s.Latest;
                var t=s.Turn;
                if(MaskTicket.Is(t.Stub) && t.Id!=previousTurn) {
                    suits[MaskTicket.Fit(t.Stub)]|=1<<MaskTicket.Suit(t.Stub);
                    previousTurn=t.Id;
                    faces++;
                }
                if(h!=null && h.At==s.Now) {
                    if(n.Tied(h)) {
                        int id=NightRibbon.Id(n.Kits[h.From]);
                        owners[id]|=1<<h.From;
                        results[id]|=1<<n.Tie(h.From).Result;
                        knots++;
                    }
                    if(h.Tape!=0) {
                        int id=T.Clip(T.Id(h.Tape),T.Outcome(T.Read(h.Tape)));
                        words[h.From]|=1UL<<id;
                        total|=1UL<<id;
                        tapes++;
                    }
                    if(H.Is(h.Source-1)) {
                        int mask=1<<(h.Source-1-H.Start);
                        mine[h.From]|=mask; seen|=mask; habits++;
                        if(h.Delta==0) empty++;
                    }
                }
                if(s.Phase!=Phase.Replay || !n.Boss) continue;
                cases=s.Turn.VisitorMask;
                for(int j=0;j<count;j++) {
                    var b=ledgers[j];
                    Check(b.Record(s,j,(uint)(i+3)) && b.Valid() && !b.Record(s,j,7),"single stamp per boss");
                    var d=b.Stamps.Discoveries;
                    Check(d.Costumes.SequenceEqual(suits),"mask contact log");
                    for(int k=0;k<NightRibbon.Count;k++) {
                        var actual=d.Ribbon(k);
                        Check(actual.Self==((owners[k]&(1<<j))!=0) && actual.Peer==((owners[k]&~(1<<j))!=0) &&
                            actual.Outcomes==results[k] && d.Saw(5,k)==(owners[k]!=0),"ribbon credit "+k);
                    }
                    int peerHabits=0;
                    ulong peer=0;
                    for(int p=0;p<count;p++) if(p!=j) {peer|=words[p];peerHabits|=mine[p];}
                    Check(d.Self==mine[j] && d.Peers==peerHabits && d.Visitors==cases &&
                        (d.Ordinary|d.Reversed|d.Burst)==seen,"employer/colleague attribution");
                    for(int q=0;q<T.Clips;q++) Check(
                        d.Taped(q,true)==((words[j]&(1UL<<q))!=0) &&
                        d.Taped(q,false)==((peer&(1UL<<q))!=0) &&
                        d.Saw(0,q)==((total&(1UL<<q))!=0),"tape receipt "+q);
                    guards++;
                }
            }
            // Old hosts do not send PaidVisitors, but their boss receipt is exact.
            int paid=n.PaidVisitors;
            n.PaidVisitors=0;
            var previous=NightBook.Blank();
            Check(n.Valid(s) && previous.Record(s,0,31) && previous.Stamps.Discoveries.Visitors==cases,"late 0.29/30 receipt");
            n.PaidVisitors=1<<24;
            Check(!n.Valid(s),"unissued visitor stamp");
            n.PaidVisitors=paid;
        }
        Check(faces>0 && knots>0,"verified both new types");
        Check(guards==Runs*3*6 && tapes>1000 && habits>1000 && empty>0,
            $"coverage: {guards} checks, {tapes} tape, {habits} habit, {empty} no change");
        foreach(Action<NightFindings> forge in new Action<NightFindings>[] {
            x=>x.SelfMenus[0]=1, x=>x.PeerMenus[7]=1, x=>x.Visitors=1, x=>x.SelfTape[0]=1, x=>x.PeerTape[2]=1, x=>x.Ordinary=x.Self=1
        }) {
            var b=NightBook.Blank();
            forge(b.Stamps.Discoveries);
            Check(!b.Valid(),"unearned stamp");
        }
        Console.WriteLine($"Discovery checks · {guards} personal receipts, {faces} suits, {knots} knots, {tapes} tape, {habits} habit, {empty} blocked or full");
    }
}
