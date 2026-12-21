using System;
using System.Linq;
using Sillyeok;
using D=Sillyeok.NightDodge;

internal static partial class NightChecks
{
    // Values before further shields, a redirect or a street objective.
    static void ExportDodgePreview()
    {
        var row=new int[24];
        for(int id=0;id<64;id++) for(int seats=2;seats<=4;seats++)
        foreach(int turn in new[]{1,2,3,6,7,8,19,20}) foreach(int change in new[]{1-20*seats,-8,-6,-5,-4,-3,-2,-1,0,1,2,3,4,5,6,8,20*seats-1}) {
            int first=(change+20*seats+turn)%seats,second=(first+1+id%(seats-1))%seats;
            row[0]=id; row[1]=seats; row[2]=turn; row[3]=change; row[4]=D.Strength(id,seats,turn,change);
            row[5]=D.Match(id)?1:0;
            for(int result=0;result<6;result++) {
                D.Throw(id,result,first,second,seats,turn,change,out row[6+result*3],out row[7+result*3]);
                row[8+result*3]=D.Guard(result);
            }
            Console.WriteLine(string.Join(",",row));
        }
    }

    static void DodgeTable()
    {
        Check(D.Start==NightCharm.End+1 && D.Count==64 && D.Balls.Distinct().Count()==16 &&
            D.Throws.Distinct().Count()==4 && D.Names.Distinct().Count()==6,"dodge set");
        foreach(bool same in new[]{false,true}) {
            var total=new int[6];
            for(int i=0;i<10000000;i++) total[D.Draw(i,same)]++;
            Check(total.SequenceEqual(new[]{same?8000000:6000000,same?1000000:3000000,900000,99998,1,1}) &&
                Enumerable.Range(0,6).Select(i=>D.Rate(i,same)).SequenceEqual(new[]{
                same?"80%":"60%",same?"10%":"30%","9%","0.99998%","0.00001%","0.00001%"}),"court odds");
        }
        int[] group={0,2,1,1,3,2,0,3,3,2,2,1,0,3,0,1};
        var a=new NightKit(); var b=new NightKit();
        for(int i=0;i<16;i++) for(int j=0;j<16;j++) {
            a.Items[3]=i*14+3; b.Items[8]=j*14+10;
            int id=D.Id(a,b);
            Check(D.Ball(id)==i && D.Coat(id)==group[j] && D.Match(id)==(group[i]==group[j]) &&
                D.Detail(id)!="" && D.Label(id)==D.Balls[i],"skill and jersey");
        }
        int tests=0;
        for(int count=2;count<=4;count++) for(int a1=0;a1<count;a1++) for(int a2=0;a2<count;a2++) {
            if(a1==a2) continue;
            foreach(int turn in new[]{1,2,3,7,8,35}) foreach(int delta in new[]{-40,-7,-6,-5,-3,-2,-1,0,1,2,3,4,5,6,7,40}) {
                int x=Math.Min(6,Math.Abs(delta));
                int[] force={x+3,count+2,x>=5?1:6-x,delta>0?7:3,delta<0?2*x:2,2*Math.Max(1,x),x%2==1?8:2,
                    turn>=7?8:turn+1,x==0?9:x,turn%2==1?3:7,x==1||x==6?10:1,count*2,Math.Min(8,x+turn),
                    x+count,9-x,x<3?4:7};
                for(int id=0;id<64;id++) for(int result=0;result<6;result++) {
                    int p=force[id/4],k=id%4;
                    int side=new[]{-1,a2,-1,a1}[k], raw=new[]{-p,p,delta<0?-p:p,delta<0?-p:p}[k];
                    switch(result) {
                        case 1: side=side<0?a1:-1; break;
                        case 2: side=a1; raw=-1-p; break;
                        case 3: side=a2; raw=p; break;
                        case 4: side=a2; raw=99; break;
                        case 5: side=a1; raw=-99; break;
                    }
                    D.Throw(id,result,a1,a2,count,turn,delta,out int to,out int amount);
                    Check(to==side && raw==amount && D.Strength(id,count,turn,delta)==p &&
                        D.Guard(result)==(result>3?4:result==3?2:0),"dodge throw");
                    tests++;
                }
            }
        }
        Console.WriteLine($"DODGE_TABLE_OK 64 pairs, {tests} throws, {D.Faces*2} faces");
    }

    static void AlterDodge(Frame s)
    {
        var n=s.Night;
        int k=n.DodgeLog.Length-1;
        var original=n.DodgeLog[k];
        void Invalid(string field) {
            Check(!n.Valid(s),"altered dodge "+field);
            n.DodgeLog[k]=original;
        }
        n.DodgeLog[k].Key=7; Invalid("stage");
        n.DodgeLog[k].Pitcher=original.Owner; Invalid("self throw");
        n.DodgeLog[k].Owner=int.MaxValue; Invalid("catcher");
        n.DodgeLog[k].Id=(original.Id+1)%64; Invalid("build");
        n.DodgeLog[k].Result=6; Invalid("result");
        n.DodgeLog[k].Original=original.Original<0?0:-1; Invalid("original");
        n.DodgeLog[k].Change=int.MinValue; Invalid("first hit");
        n.DodgeLog[k].Raw++; Invalid("raw");
        n.DodgeLog[k].At--; Invalid("timestamp");
        n.DodgeLog[k].Left++; Invalid("remaining");
        n.DodgeLog[k].Delta--; Invalid("change");
        n.DodgeLog[k].Blocked++; Invalid("block");
        n.DodgeLog[k].Overflow++; Invalid("overfill");
        n.DodgeLog[k].ShieldGain=17; Invalid("shield");
        var pass=s.Hits[^2]; int saved=pass.To;
        pass.To=pass.From; Check(!n.Valid(s),"wrong teammate"); pass.To=saved;
        n.Dodges=false; Check(!n.Valid(s),"dodge in old room"); n.Dodges=true;
        Check(n.Valid(s),"restored catch");
    }

    static void CheckDodges(int per)
    {
        DodgeTable();
        var seen=new bool[D.Count];
        int throws=0,starts=0,ended=0,stopped=0,moved=0,shield=0,same=0,flip=0;
        for(int count=2;count<=4;count++) {
            var routes=new NightRoutes(550180);
            int wins=0,old=0,changes=0,one=0,two=0,hit=0;
            long ticks=0;
            for(int r=0;r<per;r++) {
                uint seed=Seed(r+510218);
                var route=routes.Next();
                Match Play(bool active) => Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,r%6,dodges:active,kicks:false);
                var match=Play(true); var other=Play(false); var repeat=r<8?Play(true):null;
                var s=match.State; var n=s.Night;
                if(r<8) Check(new Match.NightOdds(s).Trial(95).State.Night.Dodges &&
                    !new Match.NightOdds(other.State).Trial(95).State.Night.Dodges &&
                    !Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,charms:false).State.Night.Dodges,
                    "forecast negotiated dodge");
                int guard=16000,legs=0;
                while(s.Phase!=Phase.Result && --guard>0) {
                    bool wind=n.DodgeRoll!=0;
                    var first=s.Latest;
                    if(wind) {
                        starts++;
                        Check(n.HasBall && n.Returning(s) && DodgeNote.Catch(first) && first.To==s.Actor &&
                            !s.Healing && !s.Double && s.TargetAt-s.PhaseTicks==D.Windup &&
                            s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) &&
                            (legs&(1<<n.Leg))==0 && n.Valid(s),$"sealed dodge {seed} {n.Key} {s.Now}");
                        if(r<16) {
                            var clone=Wire.Decode<Frame>(Wire.Encode(s));
                            Check(clone.Night.Valid(clone) && clone.Night.Returning(clone) &&
                                clone.Night.DodgeLog.SequenceEqual(n.DodgeLog),"rejoin before catch");
                            clone.Actor=first.From;
                            Check(!clone.Night.Valid(clone),"fake catcher");
                        }
                    }
                    match.NextNightBeat(); repeat?.NextNightBeat();
                    if(repeat!=null) {
                        var v=repeat.State;
                        Check(v.Now==s.Now && v.Team==s.Team && v.Enemy==s.Enemy &&
                            n.DodgeRoll==v.Night.DodgeRoll && n.DodgeLog.SequenceEqual(v.Night.DodgeLog),"dodge determinism");
                    }
                    var h=s.Latest;
                    Check(wind==(h!=null && h.At==s.Now && D.Is(h.Source-1)),"dodge landing");
                    if(!wind) continue;
                    var a=n.DodgeAt(n.Leg);
                    Check(!n.Boss && n.Leg>=2 && n.Leg<=3 && a.Follows(first) && a.Matches(h) &&
                        !n.HasBall && n.DodgeRoll==0 && n.Valid(s),$"dodge note {seed} {s.Now}");
                    if(r<16) {
                        AlterDodge(s);
                        var clone=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(clone.Night.Valid(clone) && clone.Night.DodgeLog.SequenceEqual(n.DodgeLog),"rejoin after catch");
                        var copied=n.Snapshot(); copied.DodgeLog[^1].Raw++;
                        Check(n.DodgeAt(n.Leg).Matches(h),"isolated catch");
                    }
                    if(a.ShieldGain>0) { Check(a.Result>=D.Bench,"shield on regular throw"); shield++; }
                    if(a.Result<D.Bench) Check(a.ShieldGain==0,"unearned shield");
                    if(a.To!=a.Original) moved++;
                    if(a.Blocked+a.Overflow>0) stopped++;
                    if(s.Phase==Phase.Replay) ended++;
                    if(D.Match(a.Id)) same++;
                    if(a.Result==D.Bank) flip++;
                    throws++; hit++; seen[a.Id]=true; legs|=1<<n.Leg;
                }
                Check(guard>0 && n.Valid(s) && n.DodgeLog.Length==NightCatalog.Bits(legs),"dodge finish");
                if(n.DodgeLog.Length==1) one++;
                if(n.DodgeLog.Length==2) two++;
                while(other.State.Phase!=Phase.Result && --guard>0) other.NextNightBeat();
                var prior=other.State;
                Check(guard>0 && prior.Night.Valid(prior) && prior.Night.Charms && !prior.Night.Dodges &&
                    prior.Night.DodgeLog.Length==0 && prior.Night.DodgeRoll==0,"0.54 compatibility");
                ticks+=s.Now-prior.Now;
                if(s.Won) wins++;
                if(prior.Won) old++;
                if(s.Won!=prior.Won) changes++;
                if(legs==0) Check(s.Team==prior.Team && s.Enemy==prior.Enemy && s.Now==prior.Now &&
                    n.Victories==prior.Night.Victories && n.TriggerCount==prior.Night.TriggerCount,"untouched seed");
            }
            Console.WriteLine($"DODGE_RATE {count}p runs={per} any={one+two} twice={two} catches={hit} wins={old}->{wins} changed={changes} ticks={ticks}");
        }
        Check(throws==starts && (per<100 || stopped>0 && same>0 && flip>0 && ended>0),"dodge coverage");
        Console.WriteLine($"DODGE_OK hits={throws} pairs={seen.Count(x=>x)} same={same} banks={flip} shield={shield} blocked={stopped} moved={moved} finished={ended}");
    }
}
