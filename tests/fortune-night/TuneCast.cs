using System;
using System.Linq;
using Sillyeok;
using T=Sillyeok.NightTune;

internal static partial class NightChecks
{
    // Identify a real lead, technician and machine for every postcard.
    // Numbers below are ordinary route seeds whose independent first
    // repair draw lands in the last thousand slots. The fight can still
    // end before the machine fires or spend the duet on a special turn.
    static void CastTunes()
    {
        const int size=88;
        var seeds=new uint[]{1491451u,3608198u,5594881u,7639164u,8904327u,9567247u,9674359u,10883578u,11547506u,11686154u,12861565u,13631629u,13787893u,15044352u,15847408u,15969672u,495643981u,686854138u,842816478u,1953968225u,2260907336u,3230260983u,3661957843u,4013910116u};
        var scenes=new string[size]; var scores=new int[size]; var ids=new int[size];
        var mates=new int[size]; var inputs=new int[size]; var power=new int[size];
        void Consider(uint seed,int zone)
        {
            var p=PracticeRound.TuneTrial(seed,0,zone);
            var s=p.State;var n=s.Night;var t=s.Turn;
            int guard=6000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"tune cast stamp");
                p.Tick();
                if(n.TuneLog.Length==0) {
                    if(n.Dispensed && n.TuneRoll==0) break;
                    continue;
                }
                var a=n.TuneAt(n.Leg);
                Check(n.Valid(s) && a.Matches(s.Latest) && n.Zone==zone,"repair scene "+seed);
                int index=a.Result switch {
                    T.Hat=>a.Id%64, T.Crew=>64+T.Dept(a.Id)+(T.Aligned(a.Id)?4:0),
                    T.Stock=>72+n.Machine,T.Cross=>a.Input<0?77:a.Power<0?78:79,
                    T.Machine=>80+n.Machine,_=>85+a.Result-T.Warranty
                };
                if(a.To!=a.Original || a.Delta==0 && a.Charge==0) break;
                // Avoid picking only the strongest microwave pulse. Adjacent
                // comparisons should demonstrate more than one device.
                int variety=index<72 && n.Machine==(index*3+index/8)%5?140:0;
                int score=variety+1+Math.Abs(a.Delta)+(a.Delta==a.Raw?18:0)+Math.Abs(a.Charge)*5+
                    (a.Delta!=0?15:0)+(a.Input!=a.To?6:0)+(T.Aligned(a.Id)?4:0)+
                    (a.Result>=T.Evict && a.Left==0?80:0);
                if(scores[index]<score) {
                    scores[index]=score;ids[index]=a.Id;mates[index]=a.Mate;
                    inputs[index]=a.Input;power[index]=a.Power;
                    scenes[index]=$"new Stop({seed},{zone},{t.Id},{a.Owner},true), // {T.Cap(a.Id)} · {T.Outcome(a.Id,a.Result)} · {a.Power} → {a.Raw} → {a.Delta}, 합동기 {a.Charge}";
                }
                break;
            }
            Check(guard>0,"repair scene duration");
        }
        foreach(uint rare in seeds)
            for(int zone=15;zone<20;zone++) Consider(rare,zone);
        Check(scores[85]>0 && scores[86]>0 && scores[87]>0,"rare machines");
        for(uint seed=5800000;seed<5900000 && (seed<5810000 || Array.IndexOf(scores,0)>=0);seed++)
            Consider(seed,15+(int)(seed%15));
        Console.WriteLine("IDs "+string.Join(",",ids));
        Console.WriteLine("Mate "+string.Join(",",mates));
        Console.WriteLine("To "+string.Join(",",inputs));
        Console.WriteLine("Input "+string.Join(",",power));
        foreach(var scene in scenes) Console.WriteLine(scene??"MISSING");
        Check(scenes.All(scene=>scene!=null),"all repair scenes");
    }
}
