using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    // Fresh local books. Fixed standard difficulty. A replay, a failed
    // save and a room refresh never add a second copy of the same receipt.
    static void JournalCurve(int samples)
    {
        if(samples<1 || samples>5000) throw new ArgumentOutOfRangeException(nameof(samples));
        int[] milestones={1,5,10,25,50,100,200};
        static int outcomes(NightFindings d) => d.FitCount+
            d.Ribbons.Sum(x=>NightCatalog.Bits(x.Outcomes))-d.CostumeCount-d.RibbonCount+
            d.Duets.Sum(x=>NightCatalog.Bits(x.Outcomes))+d.Parcels.Sum(x=>NightCatalog.Bits(x.Outcomes))+
            d.Rescues.Sum(x=>NightCatalog.Bits(x.Outcomes))-d.CrewTotal+
            d.Refills.Sum(x=>NightCatalog.Bits(x.Outcomes))+d.Charms.Sum(x=>NightCatalog.Bits(x.Outcomes))+
            d.Dodges.Sum(x=>NightCatalog.Bits(x.Outcomes))-d.ExtraTotal+
            d.Kicks.Sum(x=>NightCatalog.Bits(x.Outcomes))+d.Tunes.Sum(x=>NightCatalog.Bits(x.Outcomes))-d.LateTotal;
        static int median(List<int> row) => row.OrderBy(x=>x).ElementAt((row.Count-1)/2);
        for(int people=2;people<=4;people++) {
            var crew=Heroes(people);
            var counts=milestones.Select(_=>new List<int>()).ToArray();
            var duets=milestones.Select(_=>new List<int>()).ToArray();
            var parcels=milestones.Select(_=>new List<int>()).ToArray();
            var rescues=milestones.Select(_=>new List<int>()).ToArray();
            var refills=milestones.Select(_=>new List<int>()).ToArray();
            var charms=milestones.Select(_=>new List<int>()).ToArray();
            var dodges=milestones.Select(_=>new List<int>()).ToArray();
            var clasps=milestones.Select(_=>new List<int>()).ToArray();
            var kicks=milestones.Select(_=>new List<int>()).ToArray();
            var repairs=milestones.Select(_=>new List<int>()).ToArray();
            var departments=milestones.Select(_=>new List<int>()).ToArray();
            var awards=milestones.Select(_=>new List<int>()).ToArray();
            const int First=72;
            var missing=new int[NightStamps.Titles-First];
            var justDepartment=new int[milestones.Length];
            int[] active=new int[milestones.Length],extra=new int[milestones.Length],rolls=new int[milestones.Length];
            int[] firstAid=new int[milestones.Length],done=new int[milestones.Length],allAwards=new int[milestones.Length];
            for(int k=0;k<samples;k++) {
                int first=10000000+people*2000000+k*256;
                var route=new NightRoutes(Seed(first));
                var book=NightBook.Blank();
                var d=book.Stamps.Discoveries;
                int pit=0;
                for(int run=1;run<=milestones[^1];run++) {
                    int size=d.Count,previous=outcomes(d),combinations=d.RepairTeams;
                    uint seed=Seed(first+run);
                    var m=Match.ForNight(seed,crew,route.Next(),book.Shelf).WithTurns(false);
                    var s=m.State;
                    while(s.Phase!=Phase.Result) m.NextNightBeat();
                    Check(book.Record(s,k%people,seed^0xf012fba1u) && book.Valid(),"journal settlement");
                    int now=d.Count;
                    if(now>size) active[pit]++;
                    else if(outcomes(d)>previous) extra[pit]++;
                    else if(d.RepairTeams>combinations) justDepartment[pit]++;
                    rolls[pit]++;
                    if(run==milestones[pit]) {
                        counts[pit].Add(now);
                        duets[pit].Add(d.CrewCount(CrewMemory.Pair));
                        parcels[pit].Add(d.CrewCount(CrewMemory.Parcel));
                        int responseCount=d.CrewCount(CrewMemory.Rescue);
                        rescues[pit].Add(responseCount);
                        if(responseCount>0) firstAid[pit]++;
                        if(responseCount==CrewMemory.Slots(CrewMemory.Rescue)) done[pit]++;
                        refills[pit].Add(d.CrewCount(CrewMemory.Refill));
                        charms[pit].Add(d.CrewCount(CrewMemory.Charm));
                        dodges[pit].Add(d.CrewCount(CrewMemory.Dodge));
                        clasps[pit].Add(d.Clasps);
                        kicks[pit].Add(d.CrewCount(CrewMemory.Kick));
                        repairs[pit].Add(d.CrewCount(CrewMemory.Tune));
                        departments[pit].Add(d.RepairTeams);
                        int earned=Enumerable.Range(First,missing.Length).Count(book.Stamps.Unlocked);
                        awards[pit].Add(earned);
                        if(earned==missing.Length) allAwards[pit]++;
                        else if(run==milestones[^1])
                            for(int j=0;j<missing.Length;j++)
                                if(!book.Stamps.Unlocked(First+j)) missing[j]++;
                        pit++;
                    }
                }
            }
            for(int i=0;i<milestones.Length;i++)
                Console.WriteLine($"{people}P × {samples} | run {milestones[i],3} median {median(counts[i]),3} / {NightFindings.Total} J {median(duets[i]),2} D {median(parcels[i]),2} X {median(rescues[i]),2} I {median(refills[i]),2} Q {median(charms[i]),2} rings {median(clasps[i]),3} Z {median(dodges[i]),2} E {median(kicks[i]),2} F {median(repairs[i]),2} teams {median(departments[i]),3} titles {median(awards[i]),2} all {allAwards[i]*100.0/samples:0.0}% | X first {firstAid[i]*100.0/samples:0.0}% all {done[i]*100.0/samples:0.0}% | new {active[i]*100.0/rolls[i]:0.0}% + extra endings {extra[i]*100.0/rolls[i]:0.0}% + departments {justDepartment[i]*100.0/rolls[i]:0.0}%");
            Console.WriteLine($"{people}P missing titles {First+1}..{NightStamps.Titles} at {milestones[^1]} runs | {string.Join(" ",missing)}");
        }
    }
}
