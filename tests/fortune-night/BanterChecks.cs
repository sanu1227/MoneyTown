using System;
using System.Collections.Generic;
using Sillyeok;

internal static partial class NightChecks
{
    static void BanterChecks()
    {
        int sets=0,same=0,auto=0;
        for(int size=2;size<=4;size++) {
            var t=new Match(46,Heroes(size)).WithTurns(true).State.Turn;
            t.Step=TurnStep.Spinning;
            for(int id=1;id<=3;id++)
            for(int k=0;k<1<<(2*size);k++) {
                t.Id=id;
                var lines=new HashSet<string>();
                for(int i=0;i<size;i++) {
                    t.Picks[i]=5+((k>>(2*i))&3);
                    string line=TurnBanter.Line(t,i);
                    Check(!string.IsNullOrEmpty(line) && lines.Add(line),"each seat has a distinct line");
                }
                int unison=Array.TrueForAll(t.Picks,x=>x==t.Picks[0])?t.Picks[0]:0;
                Check(TurnBanter.Together(t)==unison,"only matching cards get a group reply");
                sets++;
                if(unison!=0) same++;
                for(int mask=1;mask<1<<size;mask++) {
                    t.TimedOut=mask;
                    Check(TurnBanter.Together(t)==0,"timeout does not promise");
                    lines.Clear();
                    for(int i=0;i<size;i++) {
                        string line=TurnBanter.Line(t,i);
                        Check((mask&(1<<i))==0?line!=null && lines.Add(line):line==null,"automatic card reply");
                    }
                    auto++;
                }
                t.TimedOut=0;
            }
            t.Expanded=false;
            Check(TurnBanter.Line(t,0)==null && TurnBanter.Together(t)==0,"classic gestures");
        }

        var s=new Match(49,Heroes(4)).WithTurns(true).State;
        var turn=s.Turn;
        s.Phase=Phase.Fight;
        turn.Number=turn.Id=1;
        turn.Step=TurnStep.Acting;
        Array.Fill(turn.Picks,7);
        var book=new TurnJournal();
        void Hit(int actor,int target,int delta) {
            s.Hits.Add(new Impact { From=actor,To=target,Original=(target+1)%4,Delta=delta,
                Aid=2,Blocked=3,Overflow=5,Raw=delta<0?-50:50 });
            turn.Hits[actor+1]++;
            book.Observe(s);
            Check(book.Unison==7 && book.Reply==null,"no early verdict");
        }
        Hit(0,-1,4); Hit(1,-1,-1); Hit(2,1,0); Hit(-1,2,-9); Hit(-1,2,6);
        Check(TurnBanter.Result(book,7)=="적만 살렸어!   적 회복 +4","exclude enemy, blocked, aid, overflow");
        Check(TurnBanter.Result(book,8)=="딱 한 방. 피해도 딱 1.","one real strike");
        Hit(0,2,-4); Hit(3,3,-3); Hit(1,3,6); Hit(3,-1,-9);
        Check(TurnBanter.Result(book,5)=="동료 1번, 자기 자신 1번 명중","self vs ally");
        Check(TurnBanter.Result(book,6)=="2명이 받은 피해 16","final recipient and actual damage");
        Check(TurnBanter.Result(book,8)=="적한테 2방   합계 피해 10","exclude healing");
        turn.Begin(100);
        book.Observe(s);
        Check(book.Reply=="우리 회복 +6   적도 +4" && book.Ready(s),"keep actual care");
        var rival=s.Hits[0];
        rival.Delta=0;
        Check(TurnBanter.Result(book,7)=="회복 +6   우리끼리 -7","misfires alongside healing");
        rival.Delta=4;
        Array.Fill(turn.Picks,5);
        book.Observe(s);
        Check(book.Unison==7 && book.Reply=="우리 회복 +6   적도 +4","separate hands");
        book.Reset(); book.Observe(s);
        Check(book.Known==book.Count && book.Reply==null && book.Unison==0,"unknown claims after reconnect");
        turn.Step=TurnStep.Spinning; turn.ClearResults(); book.Observe(s);
        Check(book.Count==0 && book.Unison==5 && book.Reply==null,"start from empty");
        turn.Hits[0]=13; turn.Step=TurnStep.Landing;
        book.Observe(s); turn.Begin(110); book.Observe(s);
        Check(book.Unison==5 && book.Count>book.Known && book.Reply==null,"do not guess missing hits");
        Console.WriteLine($"Banter | cards {sets} unanimous {same} timed out {auto} | verified real targets, gaps, mixed receipts");
    }
}
