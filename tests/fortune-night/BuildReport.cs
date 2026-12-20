using System;
using System.Linq;
using System.Threading.Tasks;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    // Snapshot after each boss, before any loot from the next leg. Fired is the
    // cumulative per-player mask. Do not count a passive just because it exists.
    sealed class KitSample
    {
        public int Seats, Eligible, Forms, Sets, Pairs, Triples, Mixes, Mixed, BothSkills, NoCombo, Teams, NoComboTeam, Tape, OrdinaryOnly, AllOrdinary;
        public readonly int[] Seen=new int[C.Slots], Active=new int[C.Slots];
        public void Observe(NightState n)
        {
            int before=NoCombo,ordinary=OrdinaryOnly;
            foreach(var k in n.Kits) {
                Seats++;
                bool FiredFlag(int flag)=>(k.Fired&flag)!=0;
                if(k.FormSlot>=0) Eligible++;
                if(k.Suit>=0) Sets++;
                if(NightMix.Is(NightMix.Code(k))) Mixes++;
                if(FiredFlag(NightKit.FormFlag)) Forms++;
                if(FiredFlag(NightKit.PairFlag)) Pairs++;
                if(FiredFlag(NightKit.TripleFlag)) Triples++;
                if(FiredFlag(NightMix.Flag)) Mixed++;
                if(k.TapeLog!=0) Tape++;
                if(!FiredFlag(NightKit.FormFlag|NightKit.PairFlag|NightKit.TripleFlag|NightMix.Flag)) {
                    NoCombo++;
                    if(k.TapeLog==0) OrdinaryOnly++;
                }
                if(k.FiredSlot(2) && k.FiredSlot(3)) BothSkills++;
                for(int slot=0;slot<C.Slots;slot++) {
                    if(k.Items[slot]>=0) Seen[slot]++;
                    if(k.FiredSlot(slot)) Active[slot]++;
                }
            }
            if(NoCombo-before==n.Kits.Length) NoComboTeam++;
            if(OrdinaryOnly-ordinary==n.Kits.Length) AllOrdinary++;
            Teams++;
        }
        public string Report(int leg)
        {
            Check(Forms<=Eligible && Pairs<=Sets && Triples<=Sets && Mixed<=Mixes &&
                  Seen.Zip(Active,(a,b)=>b<=a).All(v=>v),"trigger without matching equipment");
            if(leg>=4) Check(Sets+Mixes==Seats,"missing outfit");
            string Ratio(int v,int total=-1)=>(100.0*v/(total<0?Seats:total)).ToString("0.00");
            return $"  leg {leg}: form={Ratio(Eligible)}/{Ratio(Forms)} set={Ratio(Sets)}/{Ratio(Pairs)}/{Ratio(Triples)} "+
                $"mix={Ratio(Mixes)}/{Ratio(Mixed)} bothRawSkills={Ratio(BothSkills)} noCombo={Ratio(NoCombo)} teamNone={Ratio(NoComboTeam,Teams)} "+
                $"tape={Ratio(Tape)} noneWithTape={Ratio(OrdinaryOnly)} teamNoneWithTape={Ratio(AllOrdinary,Teams)}";
        }
    }
    static void BuildReport(int runs,bool tape=true)
    {
        if(runs<1 || runs>100000) throw new ArgumentOutOfRangeException(nameof(runs));
        var rows=new string[3];
        Parallel.For(2,5,count=>{
            var kits=Enumerable.Range(0,6).Select(_=>new KitSample()).ToArray();
            var routes=new NightRoutes((uint)(30854+count));
            var hero=Heroes(count);
            int wins=0;
            long turns=0,battles=0;
            for(int i=0;i<runs;i++) {
                var m=Match.ForNight(Seed(i+137813),hero,routes.Next(),31).WithTurns(tape:tape);
                var s=m.State;
                int steps=0,bosses=0;
                while(s.Phase!=Phase.Result) {
                    if(++steps>12000) throw new Exception("build sample did not settle");
                    m.NextNightBeat();
                    if(s.Phase!=Phase.Replay || !s.Night.Boss) continue;
                    var n=s.Night;
                    Check(bosses==n.Leg && n.Settled==bosses+1 && n.Kits.Length==count,"boss replay order");
                    kits[bosses++].Observe(n);
                }
                Check(bosses==6 && s.Night.Valid(s),"incomplete build sample");
                if(s.Won) wins++;
                turns+=s.Turn.Id;
                battles+=s.Night.Played;
            }
            var last=kits[5];
            Check(last.Seats==count*runs,"lost seat");
            string rate=string.Join(" ",Enumerable.Range(0,C.Slots).Select(i=>C.SlotName[i]+"="+
                (100.0*last.Active[i]/last.Seen[i]).ToString("0.00")));
            rows[count-2]=$"{count}p n={runs} seats={last.Seats} wins={wins} battles={battles} turns={turns}\n"+
                string.Join("\n",kits.Select((k,i)=>k.Report(i+1)))+"\n  "+rate;
        });
        Console.WriteLine("Normal | cumulative % | eligible/fired | set eligible/pair/triple | combo = weapon form, set, or mix");
        foreach(var row in rows) Console.WriteLine(row);
    }
}
