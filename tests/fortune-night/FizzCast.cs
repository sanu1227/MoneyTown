using System;
using System.Linq;
using Sillyeok;
using F=Sillyeok.NightFizz;

internal static partial class NightChecks
{
    // Use the same natural setup and turn as the public expedition.
    // Only the one-in-a-million faces get a preliminary draw filter.
    static void CastDrinks()
    {
        var scenes=new string[24];
        var scores=new int[scenes.Length];
        var kit=new int[scenes.Length];
        int attempts=0;
        void Consider(uint seed,int zone)
        {
            attempts++;
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[0]=zone;
            var run=Match.ForNight(seed,Heroes(4),route,1,spread:false).WithTurns();
            if(run.State.Night.Parade>0) return;
            var p=PracticeRound.RegularStreet(seed,0,zone);
            var s=p.State; var n=s.Night; var t=s.Turn;
            if(n.Setup!=run.State.Night.Setup) return;
            int guard=4000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"refill stamp");
                p.Tick();
                if(n.FizzLog.Length==0) continue;
                var a=n.DrinkAt(0);
                Check(n.Valid(s) && a.Matches(s.Latest) && a.Key==0,"refill scene");
                int index=a.Result==F.Regular?F.Flavor(a.Id):a.Result==F.Lid?16+F.Cup(a.Id):
                    a.Result==F.Ice?(a.Blocked==0?20:21):22+a.Result-F.Fountain;
                if(a.Result>=F.Fountain && (a.To!=a.Owner || a.Delta==0)) break;
                if(index==21 && a.Delta!=0) break;
                if(a.Result==F.Lid) {
                    F.Serve(a.Id,F.Regular,a.Owner,s.Count,a.Anchor,a.Waste,out int to,out int raw);
                    if(to==a.Original && raw==a.Raw) break;
                }
                int score=1+Math.Abs(a.Delta)+(a.To==a.Original?8:0)+(a.To==a.Original && a.Delta==a.Raw?20:0)
                    +(a.Delta!=0?5:0)+Math.Abs(a.Gain)*2+(a.Spill>0?3:0);
                if(score>scores[index]) {
                    scores[index]=score; kit[index]=a.Id;
                    scenes[index]=$"new Stop({seed},{n.Zone},{t.Id},{a.Owner}), // {F.Label(a.Id)} · {F.Names[a.Result]} · {a.Waste} → {a.Delta}, 합동기 {a.Gain}";
                }
                break;
            }
            Check(guard>0,"refill duration");
        }
        for(uint seed=5300000;seed<5360000 && (seed<5320000 || scores.Take(22).Any(x=>x==0));seed++) Consider(seed,(int)(seed%5));
        for(uint seed=5500000;seed<400000000 && (scores[22]<49 || scores[23]<88);seed++) {
            if(new DrawBag(seed^0xa395f641u).Pick(F.Faces)<F.Faces-2) continue;
            for(int zone=0;zone<5;zone++) Consider(seed,zone);
        }
        Console.WriteLine("DRINK SEEDS "+attempts);
        Console.WriteLine("Menu "+string.Join(",",kit));
        foreach(var item in scenes) Console.WriteLine(item??"MISSING");
        Check(scenes.All(item=>item!=null),"all refill scenes");
    }
}
