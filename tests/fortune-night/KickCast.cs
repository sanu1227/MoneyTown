using System;
using System.Linq;
using Sillyeok;
using B=Sillyeok.NightKick;

internal static partial class NightChecks
{
    // The seed and district are the entire cast. No forged hand, enemy,
    // hit points or face in the cinema, including both 1-in-100M scenes.
    static void CastKicks()
    {
        var scenes=new string[80];
        var scores=new int[80];
        var ids=new int[80];
        var falls=new int[80];
        var hits=new int[80];
        int attempts=0;
        void Consider(uint seed,int zone)
        {
            attempts++;
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[zone/5]=zone;
            var run=Match.ForNight(seed,Heroes(4),route,1,spread:false).WithTurns(tunes:false);
            var live=run.State;
            int key=4*(zone/5);
            while(live.Night.Key<key) run.NextNightBeat();
            if(live.Night.Parade>0 || !live.Night.HasKick) return;
            var p=PracticeRound.RegularStreet(seed,0,zone);
            var s=p.State;var n=s.Night;var t=s.Turn;
            if(n.Setup!=live.Night.Setup) return;
            int guard=6000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"kick cast stamp");
                p.Tick();
                if(n.KickLog.Length==0) continue;
                var a=n.KickAt(n.Leg);
                Check(n.Valid(s) && a.Matches(s.Latest) && a.Key==key,"kick scene");
                int index=a.Result switch {
                    B.Aisle=>a.Id, B.Toe=>64+B.Dept(a.Id), B.Store=>68+B.Dept(a.Id),
                    B.Office=>72+B.Dept(a.Id), B.Lost=>a.Delta>0?76:77, B.Orbit=>78, _=>79
                };
                if(a.To!=a.Original || (a.Delta==0 && index!=77)) break;
                int score=1+Math.Abs(a.Delta)+(a.Delta==a.Raw?18:0)+(a.Left>0?6:0)+
                    Math.Abs(a.Charge)*10+(a.Unit>0 && a.Spill>0?3:0)+(a.Result==B.Rider && a.Left==0?50:0);
                if(score>scores[index]) {
                    scores[index]=score; ids[index]=a.Id; falls[index]=a.Fallen; hits[index]=a.Hit;
                    scenes[index]=$"new Stop({seed},{zone},{t.Id},{a.Owner}), // {B.Label(a.Id)} · {B.Outcome(a.Id,a.Result)} · {a.Raw} → {a.Delta}, 합동기 {a.Charge}";
                }
                break;
            }
            Check(guard>0,"kick scene duration");
        }
        for(uint seed=5700000;seed<5800000 && (seed<5715000 || Array.IndexOf(scores,0,0,76)>=0);seed++)
            Consider(seed,20+(int)(seed%10));
        // The first four districts do not consume a shoe draw. Filter on
        // that stream only, then run the entire natural deal for each candidate.
        int rare=0;
        for(uint seed=1;seed!=0;seed++) {
            int f=new DrawBag(seed^0x52dc7f49u).Pick(B.Faces);
            if(f<B.Faces-10000) continue;
            if(f<B.Faces-2 && scores[76]>0 && scores[77]>0) continue;
            if(f>=B.Faces-2) rare++;
            for(int zone=20;zone<25;zone++) Consider(seed,zone);
            if(scores[78]>=48 && scores[79]>=70 && scores[76]>0 && scores[77]>0) break;
        }
        Console.WriteLine($"KICK SEEDS {attempts} rare candidates {rare}");
        Console.WriteLine("Line "+string.Join(",",ids.Skip(64)));
        Console.WriteLine("Down "+string.Join("",falls));
        Console.WriteLine("Loss "+string.Join(",",hits));
        foreach(var scene in scenes) Console.WriteLine(scene??"MISSING");
        Check(scenes.All(scene=>scene!=null),"all kick scenes");
    }
}
