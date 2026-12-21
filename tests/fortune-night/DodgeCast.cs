using System;
using System.Linq;
using Sillyeok;
using D=Sillyeok.NightDodge;

internal static partial class NightChecks
{
    // One natural first street per combination, four bank shots and four
    // unusual landings. Never inject a face or rewrite a hand in a film.
    static void CastDodges()
    {
        var scenes=new string[72];
        var scores=new int[scenes.Length];
        var ids=new int[scenes.Length];
        var from=new int[scenes.Length];
        var powers=new int[scenes.Length];
        int attempts=0;
        void Consider(uint seed,int zone)
        {
            attempts++;
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[zone/5]=zone;
            var run=Match.ForNight(seed,Heroes(4),route,1,spread:false).WithTurns();
            var live=run.State;
            int key=4*(zone/5);
            while(live.Night.Key<key) run.NextNightBeat();
            if(live.Night.Parade>0 || !live.Night.HasBall) return;
            var p=PracticeRound.RegularStreet(seed,0,zone);
            var s=p.State; var n=s.Night; var t=s.Turn;
            if(n.Setup!=live.Night.Setup) return;
            int guard=4000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"court stamp");
                p.Tick();
                if(n.DodgeLog.Length==0) continue;
                var a=n.DodgeAt(n.Leg);
                Check(n.Valid(s) && a.Matches(s.Latest) && a.Key==key,"court scene");
                int index=a.Result==D.Return?a.Id:a.Result==D.Bank?64+D.Coat(a.Id):68+a.Result-D.Ref;
                if(a.To!=a.Original || a.Delta==0 || a.Result>=D.Bench && a.ShieldGain==0) break;
                int score=1+Math.Abs(a.Delta)+(a.Delta==a.Raw?22:0)+(a.Change!=0?9:0)
                    +(a.Left>0?7:0)+(a.Spill>0?2:0)+a.ShieldGain;
                if(score>scores[index]) {
                    scores[index]=score; ids[index]=a.Id; from[index]=a.Pitcher;
                    powers[index]=a.Raw;
                    scenes[index]=$"new Stop({seed},{n.Zone},{t.Id},{a.Owner}), // {D.Label(a.Id)} · {D.Outcome(a.Id,a.Result)} · {a.Change} → {a.Delta}, 방어 {a.ShieldGain}";
                }
                break;
            }
            Check(guard>0,"court duration");
        }
        for(uint seed=5500000;seed<5550000 && (seed<5510000 || scores.Take(70).Any(x=>x==0));seed++)
            Consider(seed,10+(int)(seed%10));
        // In leg 3 this is the first draw on the isolated dodge stream.
        for(uint seed=5580000;seed<1000000000 && (scores[70]<47 || scores[71]<50);seed++) {
            if(new DrawBag(seed^0x622839a1u).Pick(D.Faces)<D.Faces-2) continue;
            for(int zone=10;zone<15;zone++) Consider(seed,zone);
        }
        Console.WriteLine("DODGE SEEDS "+attempts);
        Console.WriteLine("Line "+string.Join(",",ids.Skip(64)));
        Console.WriteLine("From "+string.Join("",from));
        Console.WriteLine("Raw "+string.Join(",",powers));
        foreach(var item in scenes) Console.WriteLine(item??"MISSING");
        Check(scenes.All(item=>item!=null),"all dodge scenes");
    }
}
