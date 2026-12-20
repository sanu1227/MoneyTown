using System;
using System.Linq;
using Sillyeok;
using R=Sillyeok.NightRescue;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    // Stream the actual, unmodified game rules to the optional offline
    // manual test. No generated fixtures or saves are written to disk.
    static void ExportRescuePreview()
    {
        var row=new int[14];
        for(int id=0;id<R.Count;id++) for(int seats=2;seats<=4;seats++)
        for(int anchor=-1;anchor<seats;anchor++) for(int amount=1;amount<=80;amount++) {
            row[0]=id; row[1]=seats; row[2]=anchor; row[3]=anchor<0?amount:-amount;
            for(int i=0;i<5;i++) R.Apply(id,i,0,seats,1,anchor,row[3],out row[4+i*2],out row[5+i*2]);
            Console.WriteLine(string.Join(",",row));
        }
    }

    static void RescueTable()
    {
        int[] frequency=new int[5];
        for(int face=0;face<100000;face++) frequency[R.Draw(face)]++;
        Check(frequency.SequenceEqual(new[]{65000,20000,14998,1,1}) && frequency.SequenceEqual(R.Weights) &&
            Enumerable.Range(0,5).Select(R.Rate).SequenceEqual(new[]{"65%","20%","14.998%","0.001%","0.001%"}),"rescue odds");
        Check(R.FirstLeg*4==C.RewardAt(9)+1 && R.Start==NightBonus.End+1 && R.Count==64,"uniform arrival");
        var k=new NightKit();
        int[] outfits=new int[64];
        for(int hat=0;hat<16;hat++) for(int suit=0;suit<16;suit++) for(int shoes=0;shoes<16;shoes++) {
            k.Items[7]=hat*14+9; k.Items[8]=suit*14+10; k.Items[9]=shoes*14+11;
            for(int gun=0;gun<16;gun++) {
                k.Items[1]=gun*14+1;
                int id=R.Id(k);
                if(hat!=suit || hat!=shoes) { Check(id<0,"incomplete uniform"); continue; }
                Check(R.Suit(id)==suit && R.Dept(id)==NightWork.Department(gun) && C.Label(R.Start+id)==R.Label(id) &&
                    C.Info(R.Start+id)==R.Detail(id),"rescue combination");
                outfits[id]++;
            }
        }
        Check(outfits.Sum()==256 && outfits.All(x=>x>=3),"all departments");
        for(int seats=2;seats<=4;seats++) for(int owner=0;owner<seats;owner++)
        for(int starter=0;starter<seats;starter++) if(starter!=owner)
        for(int anchor=-1;anchor<seats;anchor++) foreach(int amount in new[]{1,2,3,4,5,6,7,80}) {
            int x=Math.Min(amount,6),delta=anchor<0?amount:-amount,unit=Math.Sign(delta)*x;
            bool injured=anchor>=0;
            int patient=injured?anchor:owner;
            (int,int)[] plain={
                (-1,-4),(patient,4),(-1,injured?-6:-3),(patient,x+2),
                (-1,-2*x),(anchor,-unit),(-1,injured?-2:-7),(starter,starter==anchor?7:3),
                (anchor,-2*unit),(-1,-2*seats),x%2==0?(starter,7):(-1,-7),(owner,2*seats),
                (anchor,injured?5:-3),injured?(-1,-2-x):(owner,2+x),
                injured && starter!=anchor?(anchor,6):(-1,-3),x>3?(owner,6):(-1,-6)
            };
            (int,int)[] guns={(-1,-12),(starter,12),(anchor,-4*unit),(injured?-1:owner,4*unit)};
            for(int id=0;id<64;id++) for(int result=0;result<5;result++) {
                R.Apply(id,result,owner,seats,starter,anchor,delta,out int to,out int raw);
                var expected=result==0?plain[id/4]:result==1?(anchor,unit*2):result==2?guns[id%4]:(starter,result==3?99:-99);
                Check((to,raw)==expected,"remedy table");
            }
        }
        foreach(int face in new[]{-1,100000,int.MaxValue}) {
            try { R.Draw(face); throw new Exception("illegal rescue face"); }
            catch(ArgumentOutOfRangeException) {}
        }
        Console.WriteLine("RESCUE_TABLE_OK uniforms=4096 weapons=16 builds=64 faces=100000");
    }

    static void RescueWire(Frame original)
    {
        var s=Wire.Decode<Frame>(Wire.Encode(original)); var n=s.Night;
        Check(n.Valid(s) && original.Night.RescueLog.SequenceEqual(n.RescueLog),"rescue snapshot");
        if(n.Responding(s)) {
            int root=n.RescueRoll,seat=s.Actor;
            n.RescueRoll=root+1; Check(!n.Valid(s),"rescue from different root"); n.RescueRoll=root;
            s.Actor=s.Latest.From; Check(!n.Valid(s),"own rescue"); s.Actor=seat;
            s.Healing=true; Check(!n.Valid(s),"no preview"); s.Healing=false;
            s.Latest.Delta=0; Check(!n.Valid(s),"nothing to correct");
            return;
        }
        var log=n.RescueLog;
        int i=log.Length-1;
        if(i<0) return;
        n.Rescues=false; Check(!n.Valid(s),"old rescue rules"); n.Rescues=true;
        n.RescueLog=null; Check(!n.Valid(s),"missing rescue log"); n.RescueLog=log;
        n.RescueLog=log.Concat(new[]{log[i]}).ToArray(); Check(!n.Valid(s),"duplicate rescue"); n.RescueLog=log;
        var a=log[i];
        void Bad(RescueNote bad,string label)
        {
            log[i]=bad; Check(!n.Valid(s),"forged rescue "+label); log[i]=a;
        }
        var x=a; x.Id=(a.Id+1)%64; Bad(x,"weapon");
        x=a; x.Starter=x.Owner; Bad(x,"self");
        x=a; x.Owner=-1; Bad(x,"enemy");
        x=a; x.Result=5; Bad(x,"face");
        x=a; x.Key=12; Bad(x,"before shoes");
        x=a; x.Key=a.Leg*4+3; Bad(x,"boss");
        x=a; x.At=0; Bad(x,"time");
        x=a; x.Raw++; Bad(x,"attempt");
        x=a; x.Original=x.Original<0?0:-1; Bad(x,"planned recipient");
        x=a; x.Anchor=s.Count; Bad(x,"wrong accident target");
        x=a; x.Change=-a.Change; Bad(x,"no accident");
        x=a; x.Change=int.MinValue; Bad(x,"extreme change");
        x=a; x.Left=-1; Bad(x,"HP");
        x=a; x.Spill=7; Bad(x,"splash");
        x=a; x.Unit=7; Bad(x,"unit");
        x=a; x.Delta=int.MaxValue; Bad(x,"effect");
        if(a.At==s.Now && a.Matches(s.Latest)) {
            x=a; x.To=x.To<0?0:-1; Bad(x,"recipient");
            x=a; x.Left=a.Left==0?1:a.Left-1; Bad(x,"after");
            var first=s.Hits[s.Hits.Count-2];
            int who=first.From;
            first.From=a.Owner;
            Check(!n.Valid(s),"other employee"); first.From=who;
            int code=s.Latest.Source;
            s.Latest.Source=R.Start+(a.Id+1)%64+1;
            Check(!n.Valid(s),"other code"); s.Latest.Source=code;
        }
        Check(n.Valid(s),"restored rescue");
    }

    static void CheckUniformPractice()
    {
        // The three normal buckets have identical public limits. A change
        // to any one of them must not quietly shorten the practice route.
        for(int i=0;i<100;i++) {
            int setup=NightDetour.Rehearse(i*10000000+9999999,0);
            Check(NightParade.Draw(setup)==0 && NightBooth.Draw(setup)==0 && NightDetour.Draw(setup)==0,
                "ordinary setup "+i);
        }
        int fights=0,clears=0,calls=0;
        for(int i=0;i<150;i++) {
            int zone=20+i%10,me=i%4;
            var p=PracticeRound.RegularStreet(Seed(504+i),me,zone,1,i%6);
            var s=p.State; var n=s.Night;
            int guard=12000;
            while(s.Phase!=Phase.Result && --guard>0) {
                if(s.Phase==Phase.Draw && s.Age==0) {
                    Check(n.Rescues && n.Valid(s) && n.IsStreetTrial && !n.SingleStreet && !n.Scored &&
                        n.Wins==n.Round && n.Zone==zone && n.Goal==C.Goals[zone*4+n.Round],"three street opening");
                    var trial=new Match.NightOdds(s).Trial(13);
                    while(trial.State.Phase!=Phase.Result && --guard>0) {
                        Check(!trial.State.Night.SingleStreet,"no special route in odds");
                        trial.NextNightBeat();
                    }
                    fights++;
                }
                if(s.Picking && !s.Turn.Chosen(me)) p.Stamp(s.Turn.Id,5);
                p.Tick();
            }
            Check(guard>0 && n.Valid(s) && !n.Boss && (s.Team==0 || s.Won && n.Wins==3),"three street completion");
            if(s.Won) clears++;
            calls+=n.RescueLog.Length;
        }
        Check(clears>0 && calls>0,"rescues in practice");
        Console.WriteLine($"RESCUE_PRACTICE_OK starts=150 fights={fights} clears={clears} calls={calls}");
    }

    static void CheckRescues(int per)
    {
        Check(per>0 && per<=100000,"rescue sample count");
        RescueTable();
        CheckUniformPractice();
        int[] ids=new int[64],faces=new int[5];
        int redirected=0,blocked=0,paid=0,assists=0,spill=0,finished=0,healed=0,eligible=0,split=0;
        for(int seats=2;seats<=4;seats++) {
            int uniform=0,actual=0,count=0,wins=0,winsWith=0,beforeWins=0,changed=0;
            var routes=new NightRoutes(857012);
            for(int run=0;run<per;run++) {
                uint seed=Seed(run+89622);
                var route=routes.Next();
                Match Play(bool rescue) => Match.ForNight(seed,Heroes(seats),route,31).WithTurns(true,0,rescues:rescue,drinks:false);
                var m=Play(true); var s=m.State; var n=s.Night;
                var repeat=run<25?Play(true):null;
                var previous=run<2000?Play(false):null;
                int guard=12000,mask=0;
                while(s.Phase!=Phase.Result && --guard>0) {
                    if(s.Phase==Phase.Draw && run<3) {
                        var trial=new Match.NightOdds(s).Trial(17).State.Night;
                        Check(trial.Rescues && trial.RescueLog.SequenceEqual(n.RescueLog) &&
                            !ReferenceEquals(trial.RescueLog,n.RescueLog),"rescue forecast isolated");
                    }
                    var first=s.Latest;
                    int before=n.RescueLog.Length,team=s.Team,enemy=n.Pack.Total;
                    bool open=n.Responding(s);
                    if(open) {
                        int seatsOpen=n.Responders(first.From);
                        Check(n.Valid(s) && n.Leg>=4 && !n.Boss && s.Streak==1 && !s.Healing &&
                            s.Actor!=first.From && (seatsOpen&(1<<s.Actor))!=0 && first.Order==0 &&
                            first.Root==n.RescueRoll && first.Blunder && !n.Mounted(first) &&
                            s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) && first.Tape==0 &&
                            !n.RescueAt(n.Leg).Seen && !n.InFlight(s) && !n.Repeating(s) && !n.Mixing(s),
                            $"sealed rescue {seats}p {seed} at {n.Key} {s.Now}");
                        if(C.Bits(seatsOpen)>1) split++;
                        if(run<40) RescueWire(s);
                    }
                    m.NextNightBeat();
                    repeat?.NextNightBeat();
                    if(repeat!=null) {
                        var r=repeat.State;
                        Check(s.Now==r.Now && s.Team==r.Team && s.Enemy==r.Enemy &&
                            n.RescueLog.SequenceEqual(r.Night.RescueLog),"repeat rescue");
                    }
                    Check(s.Streak<4 && n.RescueLog.Length==before+(open?1:0),"rescue count and contact cap");
                    if(!open) continue;
                    var a=n.RescueLog[before]; var h=s.Latest;
                    Check((mask&(1<<n.Leg))==0 && n.RescueRoll==0 && a.Key==n.Key && a.At==s.Now &&
                        a.Turn==s.Turn.Number && a.Owner!=a.Starter && a.Id==R.Id(n.Kits[a.Owner]) &&
                        a.Follows(first) && a.Matches(h) && n.RescueAt(n.Leg).Equals(a) && n.Valid(s),
                        $"rescue receipt {seats}p {seed} at {n.Key} {s.Now}");
                    Check(a.To<0?team==s.Team && n.Pack.Total==enemy+h.Delta && n.Pack.Life[a.Unit-1]==a.Left:
                        enemy==n.Pack.Total && team+a.Aid==a.Prior && a.Left==s.Team,"actual rescue totals");
                    mask|=1<<n.Leg; paid++; ids[a.Id]++; faces[a.Result]++;
                    if(a.Original!=a.To) redirected++;
                    if(a.Anchor<0) healed++;
                    if(a.Blocked>0) blocked++;
                    if(a.Aid>0) assists++;
                    if(a.Spill>0) spill++;
                    if(s.Phase==Phase.Replay) finished++;
                    if(run<40) RescueWire(s);
                }
                Check(guard>0 && n.Valid(s) && n.RescueLog.Length==C.Bits(mask),"final rescue history");
                if(run<80) RescueWire(s);
                if(s.Won) wins++;
                if(n.Kits.Any(k=>k.Pieces==3)) uniform++;
                if(mask!=0) actual++;
                count+=n.RescueLog.Length;
                if(previous!=null) {
                    var old=previous.State;
                    if(run==0) Check(!new Match.NightOdds(old).Trial(42).State.Night.Rescues,"older estimate");
                    while(old.Phase!=Phase.Result && --guard>0) previous.NextNightBeat();
                    Check(guard>0 && old.Night.Parades && !old.Night.Rescues && old.Night.RescueLog.Length==0 &&
                        old.Night.Valid(old),"0.50 expedition");
                    if(mask==0) Check(s.Now==old.Now && s.Team==old.Team && s.Enemy==old.Enemy &&
                        n.Victories==old.Night.Victories && n.TriggerCount==old.Night.TriggerCount,"unchanged without response");
                    if(old.Won) beforeWins++;
                    if(s.Won) winsWith++;
                    if(s.Won!=old.Won) changed++;
                }
            }
            eligible+=uniform;
            Console.WriteLine($"RESCUE_RATE {seats}p runs={per} dressed={uniform} responded={actual} contacts={count} wins={wins} paired={Math.Min(per,2000)} {beforeWins}->{winsWith} changed={changed}");
        }
        Check(per<50 || paid>0 && eligible>0,"real rescues");
        Console.WriteLine($"RESCUE_OK count={paid} distinct={ids.Count(x=>x>0)} faces={string.Join('/',faces)} foeHeal={healed} choice={split} redirected={redirected} blocked={blocked} aid={assists} splash={spill} finished={finished}");
    }
}
