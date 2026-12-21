using System;
using System.Linq;
using Sillyeok;
using M=Sillyeok.MaskTicket;
using R=Sillyeok.NightRibbon;

internal static partial class NightChecks
{
    static void CheckSouvenirs()
    {
        // Use the live expedition for each of the four friendship episodes.
        // The final cast is unchanged when the recap is not reset for practice.
        var stamps=NightBook.Blank();
        int combo=TurnSample.RibbonId(R.Count);
        uint[] seeds={2951096,2950755,3773966,3312223,2950356};
        int[] staff={3,1,2,3,0};
        int[] expected={R.Straight,R.Reversed,R.DayOff,R.DayOff,R.DayOff};
        for(int i=0;i<seeds.Length;i++) {
            uint seed=seeds[i];
            var m=Match.ForNight(seed,Heroes(4),new NightRoutes(seed^0x1a67e6d3u).Next(),spread:false).WithTurns(false,detours:false,transfers:false);
            var s=m.State;
            while(s.Phase!=Phase.Result) m.NextNightBeat();
            var n=s.Night;
            var a=n.Tie(staff[i]);
            Check(a.Seen && a.Result==i%4 && R.Id(n.Kits[staff[i]])==combo,"ribbon episode "+i);
            Check(stamps.Record(s,2,47) && stamps.Valid(),"valid new receipt "+i);
            var d=stamps.Stamps.Discoveries;
            var rec=d.Ribbon(combo);
            Check(rec.Result==expected[i] && (rec.Outcomes&(1<<(i%4)))!=0,"rarity, then redirect, then strength "+i);
            if(i>=2) {
                Check(rec.Giver==3 && rec.Receiver==2 && rec.Route==RibbonNote.Pulled &&
                    rec.Aim<0 && rec.To==1 && rec.Raw== -4 && rec.Amount(combo)== -32 && rec.Delta== -32 &&
                    rec.Zone==29 && rec.Self && rec.Peer,"magnet proof "+i);
            }
            var wireCopy=Wire.Decode<NightBook>(Wire.Encode(stamps));
            Check(wireCopy.Valid() && wireCopy.Stamps.Discoveries.Ribbon(combo).Equals(rec),"stored event reload");
            // A 0.39/0.40 relay sends only the live log. It remains definitive
            // in a settled result, even when the optional copy is absent.
            n.PaidMasks=Array.Empty<int>();
            var old=NightBook.Blank();
            Check(n.Valid(s) && old.Record(s,0,49) && old.Valid() &&
                (s.Turn.MaskCount==0?old.Stamps.Discoveries.FitCount==0:
                 s.Turn.MaskLog.SequenceEqual(old.Stamps.Discoveries.Costumes)),"legacy receipt");
            n.PaidMasks=new[]{-1};
            Check(!n.Valid(s),"short mask receipt");
            n.PaidMasks=new int[M.Fits]; n.PaidMasks[2]=1<<M.Suits;
            Check(!n.Valid(s),"invented paid costume");
        }
        Check(stamps.Stamps.Discoveries.Ribbon(combo).Outcomes==15 && stamps.Stamps.Unlocked(44),"all four events");
        var sample=new TurnSample(TurnSample.RibbonStart+R.Count+R.Overtime,0);
        Check(!stamps.Record(sample.State,0,324),"never record a demonstration");
        Console.WriteLine("SOUVENIR_CAST_OK · 4 rare and common outcomes, retained magnet accident, repeated combination, legacy receipts");
    }
}
