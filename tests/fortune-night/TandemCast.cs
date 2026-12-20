using System;
using System.Linq;
using Sillyeok;
using T=Sillyeok.NightTandem;

internal static partial class NightChecks
{
    // Select scenes from normal street practice. The acting pair comes
    // from the roll, including both of the one-in-ten-thousand accidents.
    static void CastTandems()
    {
        var scenes=new string[24];
        var scores=new int[scenes.Length];
        var partners=new int[scenes.Length];
        int attempts=0;
        void Consider(uint seed,int zone)
        {
            attempts++;
            var p=PracticeRound.StreetTrial(seed,0,zone,1,true);
            var s=p.State; var n=s.Night; var t=s.Turn;
            int limit=10000;
            while(s.Phase!=Phase.Result && --limit>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"pair sample");
                p.Tick();
                var a=n.TandemAt(n.Leg);
                if(!a.Seen) continue;
                Check(n.Valid(s) && a.Matches(s.Latest),"pair rehearsal "+seed);
                if(a.Delta==0 || a.Original!=a.To || a.Result==T.Swap && a.Roles==a.Id) return;
                int index=a.Result==T.Script?a.Id:a.Result>=T.Payday?22+a.Result-T.Payday:
                    16+2*(a.Result-1)+(a.Delta<0?1:0);
                int score=Math.Abs(a.Delta)+(a.To<0?6:0)+(a.Spill>0?3:0)+(t.Id<9?9:0)+
                    (a.Lead==2?1:0)+(a.Key%4==1?1:0);
                if(score<=scores[index]) return;
                scores[index]=score;
                partners[index]=a.Mate;
                scenes[index]=$"new Stop({seed},{zone},{t.Id},{a.Lead}), // {T.Names[a.Id]} · {T.Outcomes[a.Result]} {a.Delta}";
                return;
            }
            Check(limit>0,"pair rehearsal duration");
        }
        for(uint seed=4714000;seed<4717000;seed++) Consider(seed,5+(int)(seed%25));
        // The first casting roll is in district two. Scan just that
        // independent bag to avoid playing a large number of empty trials.
        for(uint seed=4800000;seed<17800000 && (scores[22]<22 || scores[23]<70);seed++) {
            var bag=new DrawBag(seed^0x79b83e4du);
            if(T.Pick(bag.Pick(T.Faces))>=T.Payday) Consider(seed,5+(int)(seed%5));
        }
        Console.WriteLine("TANDEM SEEDS "+attempts);
        foreach(var line in scenes) Console.WriteLine(line??"MISSING");
        Console.WriteLine("Partners "+string.Join(",",partners));
        Check(scenes.All(a=>a!=null),"all pair samples");
    }
}
