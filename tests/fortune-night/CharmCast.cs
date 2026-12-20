using System;
using System.Linq;
using Sillyeok;
using Ch=Sillyeok.NightCharm;

internal static partial class NightChecks
{
    // Keep only actual boss turns, including the route through the
    // preceding district. The first roll can be filtered for the two
    // tails when the preceding district is the first one.
    static void CastCharms()
    {
        const int total=32;
        var scenes=new string[total];
        var scores=new int[total];
        int attempts=0;
        void Consider(uint seed,int previous)
        {
            attempts++;
            var p=PracticeRound.CharmTrial(seed,0,previous);
            if(p==null) return;
            var s=p.State; var n=s.Night; var t=s.Turn;
            int guard=5000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"keyring stamp");
                p.Tick();
                if(n.CharmLog.Length==0) continue;
                var a=n.CharmAt(n.Leg);
                bool won=n.WinnerAt(n.Leg*4-1)==1;
                Check(n.Valid(s) && a.Matches(s.Latest) && a.Zone==previous && a.Key==n.Key,"keyring scene "+seed+"/"+previous);
                int index=a.Result==Ch.Forward?previous:a.Result==Ch.Reverse?(a.Raw>0?25:26):
                    a.Result==Ch.Refund?27:a.Result==Ch.Giant?(won?28:29):a.Result==Ch.Dismiss?30:31;
                if(a.To!=a.Original || a.Delta==0 || index>=30 && (a.Raw!=-99 || a.Delta>0)) break;
                if(index==25 && a.To!=-1 || index==26 && a.To==-1 || a.Result==Ch.Reverse && a.Ring==8) break;
                int score=1+Math.Abs(a.Delta)+(a.Raw==a.Delta?40:0)+(a.Left>0?18:0)
                    +(a.Order==2?6:0)+(a.Ring==previous%Ch.Rings?300:0)+(won?3:0);
                if(score>scores[index]) {
                    scores[index]=score;
                    scenes[index]=$"new Stop({seed},{n.Zone},{t.Id},{a.Owner},true), // {a.Zone},{a.Ring},{a.Result},{(won?1:0)} · {Ch.Names[a.Zone]} · {Ch.FacesText[a.Result]} · {a.Fee} → {a.Delta}";
                }
                break;
            }
            Check(guard>0,"keyring duration");
        }
        for(uint seed=5400000;seed<5460000 && (seed<5410000 || scores.Take(25).Any(x=>x<300) || scores.Take(30).Any(x=>x==0));seed++) Consider(seed,(int)(seed%25));
        for(uint seed=5500000;seed<400000000 && (scores[30]==0 || scores[31]==0);seed++) {
            if(new DrawBag(seed^0x868af32du).Pick(Ch.Faces)<Ch.Faces-2) continue;
            for(int zone=0;zone<5;zone++) Consider(seed,zone);
        }
        Console.WriteLine("CHARM SEEDS "+attempts);
        foreach(var item in scenes) Console.WriteLine(item??"MISSING");
        Check(scenes.All(item=>item!=null),"all keyring scenes");
    }
}
