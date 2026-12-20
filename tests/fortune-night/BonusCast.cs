using System;
using System.Linq;
using Sillyeok;
using B=Sillyeok.NightBonus;

internal static partial class NightChecks
{
    // A table of genuine final-boss scenes. Use the same opening as solo
    // rehearsal. No enemy, equipment, hand, target or face is injected.
    static void CastBonuses()
    {
        var scenes=new string[B.Count+8];
        var scores=new int[scenes.Length];
        int attempts=0;
        void Consider(uint seed)
        {
            var p=PracticeRound.BossTrial(seed,0,new NightRoutes(seed^0x1a67e6d3u).Next(),1,true);
            var s=p.State; var n=s.Night; var t=s.Turn;
            attempts++;
            int guard=8000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"2+1 stamp");
                p.Tick();
                if(n.BonusLog.Length==0) continue;
                var a=n.BonusAt(5);
                Check(n.Valid(s) && a.Matches(s.Latest),"2+1 scene");
                int slot=B.Place(a.Id);
                int points=1+Math.Min(100,Math.Abs(a.Delta))+(a.To==a.Original?8:0)+
                    (a.To==a.Original && a.Delta==a.Raw?20:0)+(a.Blocked>0?1:0);
                int index=a.Result==B.Plain?a.Id:a.Result==B.Exchange?B.Count+slot:
                    a.Result==B.Wholesale?B.Count+3+slot:B.Count+6+a.Result-B.Sellout;
                if(a.Result>=B.Sellout && (a.To!=-1 || Math.Abs(a.Delta)<12)) break;
                if(points>scores[index]) {
                    scores[index]=points;
                    scenes[index]=$"new Stop({seed},{n.Zone},{t.Id},{a.Owner},true), // {B.Label(a.Id)} · {B.Places[slot]} · {B.Result(a.Id,a.Result)} {a.Delta}";
                }
                break;
            }
            Check(guard>0,"2+1 rehearsal duration");
        }
        for(uint seed=5010000;seed<5012200;seed++) Consider(seed);
        // Screen only for a rare face in the three possible boss fights.
        // The candidate still has to earn the proper gear and draw its weapon.
        for(uint seed=5020000;seed<17500000 && (scores[B.Count+6]<49 || scores[B.Count+7]<44);seed++) {
            var bag=new DrawBag(seed^0x591c95e3u);
            for(int j=0;j<3;j++) if(B.Draw(bag.Pick(B.Faces))>=B.Sellout) { Consider(seed); break; }
        }
        Console.WriteLine("BONUS SEEDS "+attempts);
        foreach(var item in scenes) Console.WriteLine(item??"MISSING");
        Check(scenes.All(item=>item!=null),"all 2+1 scenes");
    }
}
