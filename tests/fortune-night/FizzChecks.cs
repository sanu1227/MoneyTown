using System;
using System.Linq;
using Sillyeok;
using F=Sillyeok.NightFizz;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    // Compact rows for the bundled guide. 1P made the original heal.
    static void ExportDrinkPreview()
    {
        var row=new int[20];
        for(int id=0;id<64;id++) for(int seats=2;seats<=4;seats++)
        for(int anchor=-1;anchor<seats;anchor++) foreach(int waste in new[]{1,2,3,4,5,6,7,8,9,80})
        for(int energy=0;energy<=seats+1;energy++) {
            row[0]=id; row[1]=seats; row[2]=anchor; row[3]=waste; row[4]=energy;
            for(int i=0;i<5;i++) {
                F.Serve(id,i,0,seats,anchor,waste,out row[5+3*i],out row[6+3*i]);
                row[7+3*i]=energy+F.Power(id,i,seats+1,energy);
            }
            Console.WriteLine(string.Join(",",row));
        }
    }

    static void FizzTable()
    {
        int[] mass=new int[5];
        for(int face=0;face<1000000;face++) mass[F.Draw(face)]++;
        Check(mass.SequenceEqual(new[]{650000,250000,99998,1,1}) && mass.SequenceEqual(F.Weights) &&
            Enumerable.Range(0,5).Select(F.Rate).SequenceEqual(new[]{"65%","25%","9.9998%","0.0001%","0.0001%"}),"drink odds");
        foreach(int face in new[]{-1,1000000,int.MaxValue}) {
            try { F.Draw(face); throw new Exception("illegal drink face"); }
            catch(ArgumentOutOfRangeException) {}
        }
        var k=new NightKit();
        int[] dept={0,2,1,1,3,2,0,3,3,2,2,1,0,3,0,1};
        int[] charge={0,1,2,0,1,1,-1,2,0,1,0,1,0,2,3,2};
        Check(F.Start==NightRescue.End+1 && F.Count==64 && F.Flavors.Distinct().Count()==16 &&
            F.Cups.Distinct().Count()==4 && F.Legs==2,"drink menu");
        for(int i=0;i<16;i++) for(int skill=0;skill<16;skill++) {
            k.Items[0]=i*14; k.Items[2]=skill*14+2;
            int id=F.Id(k);
            Check(id==i*4+dept[skill] && F.Flavor(id)==i && F.Cup(id)==dept[skill] &&
                F.Detail(id).Length>0 && F.Label(id)==F.Flavors[i],"drink recipe");
        }
        int trials=0;
        for(int seats=2;seats<=4;seats++) for(int who=0;who<seats;who++)
        for(int anchor=-1;anchor<seats;anchor++) foreach(int waste in new[]{1,2,3,4,5,6,7,8,9,19,80,512}) {
            int x=Math.Min(8,waste),next=(who+1)%seats;
            (int,int)[] flavors={
                (-1,-x-2),(next,x+1),(who,x),(next,x*2),(anchor,-x),(anchor<0?next:-1,x+1),
                (-1,-x*2),(next,3),(who,x+3),(-1,-4),((x%2==0)?-1:who,-7),(next,2*seats),
                (-1,-3),(who,-x),(next,-1),(who,seats+2)
            };
            for(int id=0;id<64;id++) for(int r=0;r<5;r++) {
                var (target,raw)=flavors[id/4];
                if(r==1) {
                    if(id%4==0) raw*=2;
                    if(id%4==1) { target=who; raw=Math.Abs(raw); }
                    if(id%4==2) raw=-raw;
                    if(id%4==3) target=target==-1?next:-1;
                }
                if(r>=2) { target=who; raw=r==2?-1:r==3?99:-99; }
                F.Serve(id,r,who,seats,anchor,waste,out int recipient,out int amount);
                Check((target,raw)==(recipient,amount),"drink table");
                for(int before=0;before<=6;before++) {
                    int after=r==3?6:r==4?0:Math.Clamp(before+(r==2?2:charge[id/4]),0,6);
                    Check(before+F.Power(id,r,6,before)==after,"drink charge cap");
                }
                trials++;
            }
        }
        Console.WriteLine($"DRINK_TABLE_OK builds=64 cases={trials} faces=1000000");
    }

    static void FizzWire(Frame frame)
    {
        var s=Wire.Decode<Frame>(Wire.Encode(frame));
        var n=s.Night;
        Check(n.Valid(s) && n.FizzLog.SequenceEqual(frame.Night.FizzLog),"drink snapshot");
        if(n.Pouring(s)) {
            int root=n.FizzRoll,seat=s.Actor;
            n.FizzRoll=root+1; Check(!n.Valid(s),"wrong root"); n.FizzRoll=root;
            s.Actor=(seat+1)%s.Count; Check(!n.Valid(s),"other owner"); s.Actor=seat;
            s.Healing=true; Check(!n.Valid(s),"early drink answer"); s.Healing=false;
            s.Latest.Overflow=0; Check(!n.Valid(s),"no leftovers");
            return;
        }
        var log=n.FizzLog;
        int i=log.Length-1;
        if(i<0) return;
        n.Drinks=false; Check(!n.Valid(s),"legacy drink"); n.Drinks=true;
        n.FizzLog=null; Check(!n.Valid(s),"missing drinks"); n.FizzLog=log;
        n.FizzLog=log.Concat(new[]{log[i]}).ToArray(); Check(!n.Valid(s),"duplicate cup"); n.FizzLog=log;
        var a=log[i];
        void Bad(FizzNote bad,string label)
        {
            log[i]=bad; Check(!n.Valid(s),"forged drink "+label); log[i]=a;
        }
        var x=a; x.Id=(x.Id+1)%64; Bad(x,"other flavor");
        x=a; x.Owner=-1; Bad(x,"enemy");
        x=a; x.Result=5; Bad(x,"face");
        x=a; x.Key=8; Bad(x,"expired");
        x=a; x.Key=a.Leg*4+3; Bad(x,"boss");
        x=a; x.At=0; Bad(x,"time");
        x=a; x.Raw++; Bad(x,"attempt");
        x=a; x.Waste=0; Bad(x,"empty");
        x=a; x.Original=x.Original<0?0:-1; Bad(x,"planned recipient");
        x=a; x.Anchor=s.Count; Bad(x,"wrong full target");
        x=a; x.Energy=s.Capacity+1; Bad(x,"charge");
        x=a; x.Gain++; Bad(x,"charge delta");
        x=a; x.Spill=-1; Bad(x,"splash");
        if(s.Now==a.At) {
            x=a; x.Left++; Bad(x,"hp");
            x=a; x.Waste++; Bad(x,"from different overflow");
            x=a; x.Delta++; Bad(x,"actual contact");
        }
        Check(n.Valid(s),"drink restored");
    }

    static void CheckFizz(int per)
    {
        Check(per>0 && per<=100000,"drink sample count");
        FizzTable();
        int[] ids=new int[64],faces=new int[5];
        int blocked=0,aided=0,redirected=0,splash=0,spill=0,ice=0,through=0,added=0,removed=0,full=0;
        for(int seats=2;seats<=4;seats++) {
            int any=0,twice=0,wins=0,oldWins=0,newWins=0,changed=0;
            var routes=new NightRoutes(530135);
            for(int run=0;run<per;run++) {
                uint seed=Seed(run+161533);
                var route=routes.Next();
                Match Play(bool drinks) => Match.ForNight(seed,Heroes(seats),route,31).WithTurns(true,0,drinks:drinks,charms:false);
                var m=Play(true); var s=m.State; var n=s.Night;
                var repeat=run<15?Play(true):null;
                var previous=run<2000?Play(false):null;
                int guard=16000,mask=0;
                while(s.Phase!=Phase.Result && --guard>0) {
                    if(s.Phase==Phase.Draw && run<3) {
                        var trial=new Match.NightOdds(s).Trial(223).State.Night;
                        Check(trial.Drinks && trial.FizzLog.SequenceEqual(n.FizzLog) &&
                            !ReferenceEquals(trial.FizzLog,n.FizzLog),"drink trial isolated");
                    }
                    int start=s.Now,slow=s.SlowAt,before=n.FizzLog.Length,team=s.Team,enemy=n.Pack.Total,charge=s.Charge;
                    var first=s.Latest;
                    bool open=n.Pouring(s);
                    if(open) {
                        Check(n.Valid(s) && n.HasCup && n.Leg<2 && !n.Boss && s.Streak==1 && !s.Healing &&
                            s.Actor==first.From && first.Root==n.FizzRoll && FizzNote.Empty(first) && !n.Mounted(first) &&
                            s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) && !n.DrinkAt(n.Leg).Seen &&
                            !n.InFlight(s) && !n.Repeating(s) && !n.Mixing(s) && !n.Responding(s) &&
                            s.TargetAt-s.PhaseTicks==F.Windup,$"sealed refill {seats}p {seed} at {n.Key} {s.Now}");
                        if(run<80) FizzWire(s);
                    }
                    m.NextNightBeat();
                    repeat?.NextNightBeat();
                    if(repeat!=null) {
                        var r=repeat.State;
                        Check(s.Now==r.Now && s.Team==r.Team && s.Enemy==r.Enemy && s.Charge==r.Charge &&
                            n.FizzLog.SequenceEqual(r.Night.FizzLog),"repeat drink");
                    }
                    Check(s.Streak<4 && n.FizzLog.Length==before+(open?1:0),"drink count and contact cap");
                    if(!open) continue;
                    var a=n.FizzLog[before]; var h=s.Latest;
                    Check((mask&(1<<n.Leg))==0 && n.FizzRoll==0 && a.Key==n.Key && a.At==s.Now &&
                        a.Turn==s.Turn.Number && a.Id==F.Id(n.Kits[a.Owner]) && a.At-start==F.Windup+Math.Clamp((22-(start-slow))/2,0,11) &&
                        a.Follows(first) && a.Matches(h) && n.DrinkAt(n.Leg).Equals(a) && n.Valid(s),
                        $"drink receipt {seats}p {seed} at {n.Key} {s.Now} windup={a.At-start} follow={a.Follows(first)} match={a.Matches(h)} valid={n.Valid(s)}");
                    Check(a.To<0?team==s.Team && n.Pack.Total==enemy+h.Delta && n.Pack.Life[a.Unit-1]==a.Left:
                        enemy==n.Pack.Total && team+a.Aid+h.Delta==a.Left && a.Left==s.Team,"actual drink totals");
                    Check(a.Energy==charge && a.Gain==F.Power(a.Id,a.Result,s.Capacity,charge),"actual charge");
                    mask|=1<<n.Leg; ids[a.Id]++; faces[a.Result]++;
                    if(a.Original!=a.To) redirected++;
                    if(a.Blocked>0) blocked++;
                    if(a.Aid>0) aided++;
                    if(a.Spill>0) splash++;
                    if(a.Overflow>0) spill++;
                    if(a.Result==F.Ice) ice++;
                    if(a.Anchor<0) full++;
                    if(a.Gain>0) added++;
                    if(a.Gain<0) removed++;
                    if(s.Phase==Phase.Replay) through++;
                    if(run<80) FizzWire(s);
                }
                Check(guard>0 && n.Valid(s) && n.FizzLog.Length==C.Bits(mask),$"final drinks {seats}p {seed}");
                if(run<40) FizzWire(s);
                if(s.Won) wins++;
                if(mask!=0) any++;
                if(mask==3) twice++;
                if(previous==null) continue;
                var old=previous.State;
                if(run==0) Check(!new Match.NightOdds(old).Trial(42).State.Night.Drinks,"older drink forecast");
                while(old.Phase!=Phase.Result && --guard>0) previous.NextNightBeat();
                Check(guard>0 && old.Night.Rescues && !old.Night.Drinks && old.Night.FizzLog.Length==0 &&
                    old.Night.Valid(old),"0.52 expedition");
                if(mask==0) Check(s.Now==old.Now && s.Team==old.Team && s.Enemy==old.Enemy && s.Charge==old.Charge &&
                    n.Victories==old.Night.Victories && n.TriggerCount==old.Night.TriggerCount,"unchanged without drinks");
                if(old.Won) oldWins++;
                if(s.Won) newWins++;
                if(s.Won!=old.Won) changed++;
            }
            Console.WriteLine($"DRINK_RATE {seats}p runs={per} poured={any} double={twice} wins={wins} paired={Math.Min(2000,per)} {oldWins}->{newWins} changed={changed}");
        }
        Check(per<50 || full>0 && ids.Sum()>0,"real drinks");
        Console.WriteLine($"DRINK_OK count={ids.Sum()} distinct={ids.Count(x=>x>0)} faces={string.Join('/',faces)} fullFoe={full} redirected={redirected} blocked={blocked} aid={aided} splash={splash} overflow={spill} ice={ice} finished={through} meter=+{added}/-{removed}");
    }
}
