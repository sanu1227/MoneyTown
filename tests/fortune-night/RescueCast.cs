using System;
using System.Linq;
using Sillyeok;
using R=Sillyeok.NightRescue;

internal static partial class NightChecks
{
    // The cast uses only real four-player starts. A seed has to earn the
    // uniform and land both contacts in the regular fifth district.
    static void CastRescues()
    {
        var scenes=new string[24];
        var scores=new int[scenes.Length];
        var kit=new int[scenes.Length]; var staff=new int[scenes.Length];
        int attempts=0;
        void Consider(uint seed)
        {
            int zone=20+(int)(seed%5);
            attempts++;
            // Only keep seeds with a naturally ordinary first street.
            // RegularStreet also accepts parade seeds for free practice.
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[4]=zone;
            var run=Match.ForNight(seed,Heroes(4),route,1,spread:false).WithTurns();
            while(run.State.Night.Key<16) run.NextNightBeat();
            if(run.State.Night.Parade>0 || run.State.Night.Responders()==0) return;
            var p=PracticeRound.RegularStreet(seed,0,zone);
            var s=p.State; var n=s.Night; var t=s.Turn;
            Check(n.Responders()==run.State.Night.Responders() && n.Setup==run.State.Night.Setup,"natural dispatch");
            int guard=8000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"rescue stamp");
                p.Tick();
                if(n.RescueLog.Length==0) continue;
                var a=n.RescueAt(4);
                Check(n.Valid(s) && a.Matches(s.Latest),"rescue scene");
                int index=a.Result==R.Regular?R.Suit(a.Id):a.Result==R.Weapon?16+R.Dept(a.Id):
                    a.Result==R.Again?(a.Anchor<0?21:20):22+a.Result-R.Approved;
                if(a.Delta==0 || a.Result>=R.Approved && (a.To!=a.Starter || Math.Abs(a.Delta)<10)) break;
                int points=1+Math.Abs(a.Delta)+(a.To==a.Original?8:0)+(a.To==a.Original && a.Delta==a.Raw?20:0)
                    +(a.Anchor!=a.Starter?3:0)+(a.Change+a.Delta==0?2:0);
                if(points>scores[index]) {
                    scores[index]=points; kit[index]=a.Id; staff[index]=a.Starter;
                    scenes[index]=$"new Stop({seed},{n.Zone},{t.Id},{a.Owner}), // {R.Result(a.Id,a.Result)} · {a.Change} → {a.Delta}";
                }
                break;
            }
            Check(guard>0,"rescue rehearsal duration");
        }
        for(uint seed=5100000;seed<5140000 && (seed<5105000 || scores.Take(22).Any(x=>x==0));seed++) Consider(seed);
        // At key 16 no earlier street had shoes. The first dispatch draw
        // selects a responder, the second selects the face at impact.
        for(uint seed=5110000;seed<30000000 && (scores[22]<30 || scores[23]<75);seed++) {
            var bag=new DrawBag(seed^0x83712561u);
            bag.Pick(1);
            if(R.Draw(bag.Pick(R.Faces))>=R.Approved) Consider(seed);
        }
        Console.WriteLine("RESCUE SEEDS "+attempts);
        Console.WriteLine("Outfits "+string.Join(",",kit));
        Console.WriteLine("Partners "+string.Join(",",staff));
        foreach(var item in scenes) Console.WriteLine(item??"MISSING");
        Check(scenes.All(item=>item!=null),"all rescue scenes");
    }
}
