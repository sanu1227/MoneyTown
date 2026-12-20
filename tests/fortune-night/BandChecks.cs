using System;
using System.Linq;
using Sillyeok;
using B=Sillyeok.NightBand;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    static void CastBands()
    {
        // Choose real samples with a legible actor and the effect at the end
        // of a turn. No forced targets or injected items.
        var found=new string[12];
        int[] rank=new int[12], desired={0,13,11,9,7,27,4,17,2,28,16,19};
        for(int level=1;level<=5;level++) {
            int first=2*level-2,last=level==5?12:first+2;
            int tries=level==5?10000:3200;
            for(uint i=0;i<tries;i++) {
                uint seed=(uint)(403321+level*100000)+i;
                int zone=(int)((7*i+(uint)level)%30);
                var p=PracticeRound.StreetTrial(seed,0,zone,1,true,level);
                var s=p.State; var n=s.Night;
                while(s.Phase!=Phase.Result && n.Round<=1 && !n.Band.Used) {
                    if(s.Picking) p.Stamp(s.Turn.Id,5);
                    p.Tick();
                }
                var b=n.Band;
                if(!b.Used || s.Turn.Stub<53 || s.Turn.Stub>199 || b.By<0 || n.Mounted(s.Latest)) continue;
                int id=first;
                switch(level) {
                    case B.Picnic: if(b.Change==0) continue; if(n.Pack.Trail.Last().Spill!=0 && b.Unit!=b.To) id++;break;
                    case B.Stroll: if(b.Change==0) continue; if(b.Before+b.Change==s.Capacity) id++;break;
                    case B.Late: if(b.Power>b.Change) id++;break;
                    case B.Overnight: if(b.Unit!=b.To) id++;break;
                    case B.Inferno:
                        if(b.Face==B.Cake) { if(b.Change<15) continue;id+=3; }
                        else if(b.Face>B.Blast) id+=2;
                        else if(b.Before+b.Change==1 && b.Before>=3) id++;
                        else if(b.Change!=-20) continue;
                        break;
                }
                int grade=1+Math.Abs(b.Change)+(s.Turn.Position==s.Count?40:0)+(s.Enemy==0?55:0)+
                    (s.Latest.Order==0?60:0)+(s.Latest.Source==0?7:0)+(n.Goal==StreetGoal.Keys?12:0);
                if(zone==desired[id]) grade+=240;
                if(b.By==id%4) grade+=18;
                if(grade<=rank[id]) continue;
                rank[id]=grade;
                found[id]=$"BAND {id:D2} new Stop({seed},{zone},{s.Turn.Id},{b.By}), grade {grade} {n.Goal} duty {b.Unit} to {b.To} start {b.Before} change {b.Change} power {b.Power} face {b.Face} hp {s.Team} vs {s.Enemy} order {s.Latest.Order}";
                if(i>800 && rank.Skip(first).Take(last-first).All(x=>x>=340)) break;
            }
            for(int i=first;i<last;i++) Console.WriteLine(found[i]??"Missing "+i);
        }
        Check(found.All(x=>x!=null),"missing band reels");
    }

    static void BandChecks(int rounds)
    {
        Check(rounds>=1 && rounds<=100000,"band rounds");
        Check(B.Jobs.Length==6 && B.Rules.Length==6 && B.Orders.Length==6 && B.Jobs.Distinct().Count()==6,"difficulty names");
        foreach(int size in new[]{2,3,4}) {
            int hp=20*size;
            for(int value=1;value<=hp;value++) {
                Check(value+B.Amount(B.Picnic,value,hp,0)==Math.Min(hp,value+size*4),"food limits");
                for(int face=1;face<=256;face++) {
                    int next=value+B.Amount(B.Inferno,value,hp,face);
                    Check(next==(face<=192?Math.Max(1,value-size*5):face==256?hp:value),"sealed crate");
                }
            }
            for(int hpLeft=1;hpLeft<=10*size;hpLeft++) for(int harm=1;harm<=200;harm++) {
                Check(B.Protect(B.Late,true,hpLeft,harm)==0 && B.Protect(B.Late,false,hpLeft,harm)==Math.Min(3,harm),"guard cannot protect self");
                Check(hpLeft-harm+B.Protect(B.Overnight,true,hpLeft,harm)==Math.Max(1,hpLeft-harm),"last hp");
            }
        }
        foreach(int i in new[]{-1,0,257,int.MaxValue}) {
            bool bad=false;
            try { B.Amount(B.Inferno,23,80,i); } catch(ArgumentOutOfRangeException) { bad=true; }
            Check(bad,"invalid crate");
        }
        int[] active=new int[6],used=new int[6],landed=new int[6],faces=new int[3],maps=new int[30];
        int frames=0,checks=0,bystander=0,spill=0,skip=0,marked=0,forecast=0,matchups=0;
        var profiles=new int[6,C.StreetNames.Length];
        for(int size=2;size<=4;size++) {
            var route=new NightRoutes((uint)(size+8867));
            for(int i=0;i<rounds;i++) {
                uint seed=Seed(i+size*50961);
                var path=route.Next();
                int level=i%6;
                bool party=i%11==1,tour=i%11==2;
                // Compare 0.26 and 0.27 with only the band feature toggled.
                bool legacy=level==0 && i<48;
                var play=Match.ForNight(seed,Heroes(size),path,31).WithTurns(true,level,party:party,waiver:tour,tape:!legacy);
                var s=play.State; var n=s.Night;
                var t=s.Turn;
                if(i<6 || legacy) {
                    var old=Match.ForNight(seed,Heroes(size),path,31).WithTurns(true,level,party:party,waiver:tour,bands:false);
                    var v=old.State;
                    while(v.Phase!=Phase.Result) old.NextNightBeat();
                    Check(v.Night.Valid(v) && !v.Night.Armbands && v.Night.Bands.Length==0,"0.26 has no bands");
                    if(level==0) {
                        while(s.Phase!=Phase.Result) play.NextNightBeat();
                        s.Night.Id=v.Night.Id;
                        s.Night.Armbands=false;
                        Check(Wire.Encode(s)==Wire.Encode(v),"normal preserves every outcome");
                        matchups++;
                        continue;
                    }
                }
                int lastKey=-1,prior=0,handled=-1;
                for(int guard=0;s.Phase!=Phase.Result;guard++) {
                    if(guard>10000) throw new Exception("band run not settled");
                    if(i<9 || n.OnDuty && s.Latest?.At==s.Now && i<60) {
                        frames++;
                        if(!n.Valid(s)) throw new Exception($"armband state {seed} {level} key {n.Key} at {s.Now}");
                    }
                    Check(n.Armbands && n.OnDuty==(level!=0 && n.Round==1),"street only");
                    if(n.Key!=lastKey) {
                        lastKey=n.Key;
                        if(n.OnDuty) {
                            var b=n.Band;
                            Check(s.Phase==Phase.Draw && !b.Used && b.Unit>=0 && b.Unit<n.Front && (n.Objective&(1<<b.Unit))!=0,"mark is in starting objective");
                            active[level]++; maps[n.Zone]++; marked++;
                            if(i<6) {
                                var snap=Wire.Encode(s);
                                var next=new Match.NightOdds(s).Trial(8234);
                                var f=next.State;
                                Check(f.Night.Band.Pin==b.Pin && f.Turn.Level==level && !ReferenceEquals(n.Bands,f.Night.Bands),"foreman visible in odds");
                                while(f.RoundKey==s.RoundKey && f.Phase!=Phase.Result) next.NextNightBeat();
                                Check(snap==Wire.Encode(s),"simulation cannot open real crate");
                                forecast++;
                            }
                        }
                    }
                    if(n.OnDuty && n.Band.Used) {
                        var b=n.Band;
                        Check(b.At>=prior,"at most one activation");
                        if(n.Leg!=handled) {
                            Check(b.At==s.Now && b.At>prior && b.Matches(s.Latest),"causal hit");
                            var c=n.Pack.Trail.Last();
                            Check(c.To==b.To,"corresponding foe");
                            prior=b.At; handled=n.Leg;
                            used[level]++; profiles[level,(int)n.Goal]++;
                            if(b.Change!=0) landed[level]++;
                            if(B.Guards(level)) {
                                if(b.To!=b.Unit) bystander++;
                                Check(c.MainChange(s.Latest.Delta)==Math.Max(-b.Before,b.Change-b.Power),"prevented amount");
                                if(level==B.Overnight) Check(n.Pack.Life[b.To]==1,"survived at one");
                                if(level==B.Late) Check(b.To!=b.Unit && b.Change==Math.Min(3,b.Power),"three point guard");
                            } else {
                                Check(n.Pack.Down[b.Unit]==s.Now,"fallen unit");
                                if(b.To!=b.Unit) { Check((c.Spill&(1<<b.Unit))!=0,"splash defeat");spill++; }
                                if(level!=B.Stroll) Check(b.Change+b.Before==s.Team && s.Team>=1,"signed team hp");
                                if(level==B.Inferno) faces[b.Face<=192?0:b.Face<256?1:2]++;
                            }
                            if(i<12) {
                                var clone=Wire.Decode<Frame>(Wire.Encode(s)); var w=clone.Night;
                                Check(w.Valid(clone) && w.Band.Pin==b.Pin,"reconnect after opening");
                                w.Bands[w.Leg].Change++;
                                Check(!w.Valid(clone),"tamper change");
                                w.Bands[w.Leg]=b;
                                w.Bands[w.Leg].Pin=w.Front+1;
                                Check(!w.Valid(clone),"pin on reserve");
                                w.Bands[w.Leg]=b;
                                w.Bands[w.Leg].Face=257;
                                Check(!w.Valid(clone),"invalid face");
                                w.Bands[w.Leg]=b;
                                w.Armbands=false;
                                Check(!w.Valid(clone),"legacy client with stamps");
                                checks++;
                            }
                        } else Check(prior==b.At,"activation repeated");
                    }
                    play.NextNightBeat();
                }
                Check(n.Valid(s),"final bands");
                if(level!=0) for(int leg=0;leg<6;leg++) {
                    if(n.WinnerAt(leg*4+1)<0) { Check(!n.Bands[leg].Assigned,"no mark on skipped street");skip++; }
                    else Check(n.Bands[leg].Assigned,"missing assignment");
                }
            }
        }
        if(rounds>=60) {
            Check(maps.All(x=>x>0) && landed.Skip(1).All(x=>x>0) && bystander>0 && spill>0 && skip>0,"band coverage");
            for(int l=1;l<=5;l++) for(int goal=0;goal<5;goal++) Check(profiles[l,goal]>0,"goal x level "+l+"/"+goal);
        }
        Console.WriteLine($"Armbands · {rounds*3} runs · {frames} states · {marked} assignments, {skip} skipped, {bystander} teammate guards, {spill} splash triggers, {forecast} previews · {checks} resumed · {matchups} unchanged normal");
        for(int i=1;i<6;i++) Console.WriteLine($"  {Shift.Names[i]} seen {active[i]} triggered {used[i]} changed {landed[i]}");
        Console.WriteLine("  192/63/1 crate outcomes "+string.Join("/",faces));
    }
}
