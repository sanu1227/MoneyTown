using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;
using M=Sillyeok.CrewMemory;

internal static partial class NightChecks
{
    // Build an independent list from live impacts before the 12-slot tail
    // expires. Compare every seat, including those sharing a duet.
    readonly record struct Act(int Tab,int Slot,int Leg,int Roles,int Outcome,int Weapon,
        int Stage,int Owner,int Other,int To,int Raw,int Delta,int Aid,int Spill,int Trigger,int Extra);

    static void CompareCrew(NightBook b,List<Act> all,int seat,int legs)
    {
        var page=b.Stamps.Discoveries;
        var groups=all.Where(x=>x.Leg<legs).GroupBy(x=>(x.Tab,x.Slot)).ToList();
        Check(b.Valid() && page.CrewTotal+page.ExtraTotal==groups.Count,"paid crew only "+legs);
        foreach(var g in groups) {
            (int tab,int id)=g.Key;
            var a=page.Crew(tab,id);
            var top=g.OrderBy(m=>Math.Min(m.Outcome,tab==6 || tab>=10?4:3)).ThenBy(m=>Math.Abs(m.Delta+m.Aid)).Last();
            Check(a.Seen && page.Saw(tab,id) && a.Self==g.Any(m=>(m.Roles&(1<<seat))!=0) &&
                a.Peer==g.Any(m=>(m.Roles&(1<<seat))==0) && a.Outcomes==g.Aggregate(0,(mask,m)=>mask|(1<<m.Outcome)) &&
                a.Weapons==(tab==8 || tab==10?g.Aggregate(0,(mask,m)=>mask|(1<<m.Weapon)):0),"cast "+tab+"/"+id);
            Check(a.Result==top.Outcome && a.Weapon==top.Weapon && a.Owner==top.Owner && a.Other==top.Other &&
                a.Stage==top.Stage && a.To==top.To && a.Raw==top.Raw && a.Delta==top.Delta &&
                a.Aid==top.Aid && a.Spill==top.Spill && a.Trigger==top.Trigger && a.Extra==top.Extra && a.Net==top.Aid+top.Delta && a.MainChange==top.Delta+top.Spill,
                "kept the actual contact "+tab+"/"+id);
        }
    }

    static void CrewChecks()
    {
        int[] counts=new int[6];
        int deferred=0,repeated=0,splash=0,paid=0,withAid=0,empty=0,old=0;
        var maps=new NightRoutes(51737);
        for(int i=0;i<360;i++) {
            int seats=2+i/6%3;
            var heroes=Enumerable.Range(0,seats).Select(j=>(i+3*j)%4).ToArray();
            var game=Match.ForNight(Seed(314117+i),heroes,maps.Next(),31)
                .WithTurns(false,i%6,tandems:i%30!=0,bonuses:i%30>1,rescues:i%30>2,
                    drinks:i%30>3,charms:i%30>4,dodges:i%30>5);
            var s=game.State; var n=s.Night;
            var books=Enumerable.Range(0,seats).Select(j=>NightBook.Blank()).ToArray();
            var list=new List<Act>();
            int last=0;
            int Hero(int j) => j<0?-1:heroes[j];
            while(s.Phase!=Phase.Result) {
                game.NextNightBeat();
                var h=s.Latest;
                if(h!=null && h.At==s.Now && h.At>last) {
                    last=h.At;
                    bool pair=n.TandemAt(n.Leg).Matches(h),parcel=NightBonus.Is(h.Source-1),rescue=NightRescue.Is(h.Source-1);
                    bool cup=NightFizz.Is(h.Source-1),charm=NightCharm.Is(h.Source-1),ball=NightDodge.Is(h.Source-1);
                    if(pair || parcel || rescue || cup || charm || ball) {
                        int tab=pair?6:parcel?7:rescue?8:cup?9:charm?10:11;
                        var fizz=n.DrinkAt(n.Leg); var q=n.CharmAt(n.Leg); var z=n.DodgeAt(n.Leg);
                        if(cup || charm || ball) Check(cup?fizz.Matches(h):charm?q.Matches(h):z.Matches(h),"same live impact "+tab);
                        int index=pair?NightTandem.Id(n.Kits[h.From],n.Kits[h.Partner],n.Leg):
                            parcel?h.Source-1-NightBonus.Start:rescue?h.Source-1-NightRescue.Start:
                            cup?NightFizz.Id(n.Kits[h.From]):charm?n.Zones[n.Leg-1]:NightDodge.Id(n.Kits[z.Pitcher],n.Kits[h.From]);
                        int id=rescue?index/4:index;
                        int outcome=pair?n.TandemAt(n.Leg).Result:parcel?n.BonusAt(n.Leg).Result:rescue?n.RescueAt(n.Leg).Result:
                            cup?fizz.Result:charm?q.Result:z.Result;
                        int other=pair?h.Partner:rescue?n.RescueAt(n.Leg).Starter:ball?z.Pitcher:-1;
                        int variant=rescue?index%4:charm?NightCharm.Ring(n.Kits[h.From]):0;
                        int trigger=cup?fizz.Waste:charm?q.Fee:ball?z.Change:0;
                        int extra=cup?fizz.Gain:charm?n.WinnerAt(n.Leg*4-1):ball?z.ShieldGain:0;
                        int mask=1<<h.From;
                        if(pair || ball) mask|=1<<other;
                        int stage=n.Enemy,spill=0;
                        if(!n.Boss && h.To<0) {
                            var trail=n.Pack.Trail[^1];
                            stage=n.UnitArt(trail.To); spill=NightCatalog.Bits(trail.Spill);
                        }
                        if(spill>0) splash++;
                        if(h.Aid>0) withAid++;
                        if(h.Delta==0) empty++;
                        if(list.Any(m=>m.Tab==tab && m.Slot==id)) repeated++;
                        list.Add(new Act(tab,id,n.Leg,mask,outcome,variant,
                            stage,Hero(h.From),Hero(other),Hero(h.To),h.Raw,h.Delta,h.Aid,spill,trigger,extra));
                        counts[tab-6]++;
                        if(n.Leg==n.Settled) {
                            var late=NightBook.Blank();
                            Check(late.Record(s,0,31)==(n.Settled>0),"only settled districts, including none in the first street");
                            CompareCrew(late,list,0,n.Settled);
                            deferred++;
                        }
                    }
                }
                if(s.Phase!=Phase.Replay || !n.Boss) continue;
                for(int j=0;j<seats;j++) {
                    var b=books[j];
                    Check(b.Record(s,j,47) && !b.Record(s,j,47),"one crew receipt per boss");
                    CompareCrew(b,list,j,n.Settled);
                    paid++;
                }
            }
            if(!n.Tandems) { Check(list.Count==0,"no crew in a legacy room"); old++; }
            var final=NightBook.Blank();
            Check(final.Record(s,0,11) && final.Valid(),"final crew settlement");
            var f=final.Stamps.Discoveries;
            var g=books[0].Stamps.Discoveries;
            Check(f.Duets.SequenceEqual(g.Duets) && f.Parcels.SequenceEqual(g.Parcels) && f.Rescues.SequenceEqual(g.Rescues) &&
                f.Refills.SequenceEqual(g.Refills) && f.Charms.SequenceEqual(g.Charms) && f.Dodges.SequenceEqual(g.Dodges),
                "trigger history independent of receipt delay");
        }
        foreach(int start in new[]{TurnSample.TandemStart,TurnSample.BonusStart,TurnSample.RescueStart,
                TurnSample.DrinkStart,TurnSample.CharmStart,TurnSample.DodgeStart}) {
            var sample=new TurnSample(start,0);
            Check(!NightBook.Blank().Record(sample.State,0,1),"no crew from cinema");
        }
        foreach(bool party in new[]{true,false}) {
            var m=Match.ForNight(154,Heroes(4),maps.Next(),31).WithTurns(false,party:party,waiver:!party);
            while(m.State.Phase!=Phase.Result) m.NextNightBeat();
            Check(!NightBook.Blank().Record(m.State,0,31),"no credit from special editions");
        }
        Check(counts.All(x=>x>0) && deferred>0 && old>0 && repeated>0 && empty>0 && paid==6480,"crew coverage");
        Console.WriteLine($"CREW_JOURNAL_OK seats={paid} acts={string.Join(',',counts)} early={deferred} legacy={old} repeats={repeated} splash={splash} aid={withAid} zero={empty}");
    }
}
