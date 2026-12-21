using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    // A prepayment lands just before a -4 safety shoe. After the payment,
    // team HP is above half. The shoe already locked its power below half.
    static void PrepaidBoots()
    {
        var cities=new NightRoutes(3);
        for(int i=0;i<3817;i++) cities.Next();
        // This regression reproduces the exact pre-carry sequence from a 0.22 room.
        var game=Match.ForNight(1226918146u,Heroes(3),cities.Next(),31,spread:false).WithTurns(carry:false);
        var s=game.State;
        while(s.Phase!=Phase.Result && s.Now<17537) game.NextNightBeat();
        var k=s.Night.Kits[1];
        Check(s.Now==17537 && s.Night.Key==22 && k.MixAt==s.Now && k.MixRaw==-4 &&
            s.Latest.Aid>0 && k.MixHP*2<=s.MaxTeam && (k.MixHP+s.Latest.Aid)*2>s.MaxTeam &&
            s.Night.Valid(s),"lock HP before prepaid recovery");
    }

    static void CheckMix(int runs)
    {
        Check(runs>0 && runs<=200000,"mixed gear rounds");
        int[] routes=new int[NightMix.Count],stats=new int[NightMix.Count];
        Check(NightMix.Names.Distinct().Count()==16 && NightMix.Boots.Distinct().Count()==4,"mix names");
        var kit=new NightKit();
        for(int a=0;a<16;a++)
        for(int b=0;b<16;b++)
        for(int c=0;c<16;c++) {
            kit.Items[7]=14*a+9; kit.Items[8]=14*b+10; kit.Items[9]=14*c+11;
            int code=NightMix.Code(kit);
            bool mixed=a!=b && b!=c && c!=a;
            Check((code>=0)==mixed,"gear pair disjoint");
            if(!mixed) continue;
            int expected=16*NightWork.Department(a)+4*NightWork.Department(b)+NightWork.Department(c);
            Check(code==NightMix.Start+expected,"head, coat and boots");
            routes[expected]++;
        }
        Check(routes.All(v=>v!=0) && routes.Sum()==3360,"full set of triples");
        int table=0;
        for(int index=0;index<NightMix.Count;index++) {
            int id=NightMix.Start+index;
            Check(C.Label(id)==NightMix.Names[index/4] && C.Info(id).Contains(NightMix.Boots[index%4]),"public label");
            foreach(int size in new[]{2,3,4}) foreach(int last in new[]{-1,0,size-1})
            foreach(int change in new[]{-80,-1,2,7}) foreach(bool low in new[]{true,false}) {
                int hurt=0,swapped=0,critical=0,swappedHurt=0;
                for(int face=0;face<32;face++) {
                    NightMix.Roll(id,face,size-1,size,last,change,low,out int to,out int value);
                    int anchor=new[]{-1,size-1,last,0}[index/16];
                    Check(to==anchor || to==(anchor<0?size-1:-1),"legal return");
                    if(value<0) hurt++;
                    if(to!=anchor) { swapped++; if(value<0) swappedHurt++; }
                    int power=Math.Abs(value);
                    if(power==6) critical++;
                    Check((index%4) switch {0=>power==2 || power==6,1=>power==(low?4:2),
                        2=>power==Math.Min(5,Math.Abs(change)),_=>power==3},"boots power");
                    table++;
                }
                int expect=new[]{24,8,change<0?24:8,change<0?8:24}[index/4%4];
                Check(hurt==expect && critical==(index%4==0?4:0) && swapped==(index%4==3?8:0) &&
                    swappedHurt==(index%4==3?expect/4:0),"independent odds");
            }
        }
        int reconnect=0,late=0,proc=0,total=0,neg=0,fatal=0,mirrors=0;
        int[] net=new int[4],hits=new int[4],owner=new int[4],won=new int[4];
        foreach(int count in new[]{2,3,4}) {
            int victories=0,older=0,flips=0;
            var cities=new NightRoutes((uint)count);
            for(int i=0;i<runs;i++) {
                uint seed=Seed(i+354489);
                var route=cities.Next();
                var match=Match.ForNight(seed,Heroes(count),route,31).WithTurns();
                var s=match.State;
                var n=s.Night;
                int arrivals=0,last=-1,mask=0;
                while(s.Phase!=Phase.Result) {
                    if(n.Key!=last) { last=n.Key; mask=0; }
                    if(s.Phase==Phase.Draw && n.Key>=15) {
                        if(i<2) Check(new Match.NightOdds(s).Trial(632u).State.Night.MixedGear,"mix forecast");
                        total+=n.Kits.Count(k=>NightMix.Code(k)>=0);
                    }
                    if(i<6) Check(n.Valid(s),"mix snapshot "+n.Key+" "+s.Now);
                    if(n.Mixing(s)) {
                        int by=s.Actor;
                        Check(n.MixAt==s.Now && n.MixBy==by && s.Streak==1 && s.Latest.Delta!=0 &&
                            s.Latest.From==by && s.TargetAt-s.PhaseTicks==NightMix.Windup &&
                            !s.Healing && n.Kits[by].MixFace==0 && (mask&(1<<by))==0,"windup once before disclosure");
                        mask|=1<<by;
                        if(i<5) {
                            var snap=Wire.Decode<Frame>(Wire.Encode(s));
                            Check(snap.Night.Valid(snap) && snap.Night.Mixing(snap),"resume before roll");
                            snap.Night.Kits[by].MixFace=1;
                            Check(!snap.Night.Valid(snap),"no premature face");
                            reconnect++;
                        }
                    }
                    bool queued=n.Mixing(s);
                    int incomingHP=s.Team;
                    match.NextNightBeat();
                    var h=s.Latest;
                    bool landed=h!=null && h.At==s.Now && NightMix.Is(h.Source-1);
                    Check(queued==landed,"next contact guaranteed");
                    if(!landed) continue;
                    int code=h.Source-1;
                    var k=n.Kits[h.From];
                    var root=s.Hits[^2];
                    Check(k.MixAt==s.Now && k.MixTarget==h.To && k.MixDelta==h.Delta &&
                        k.MixChange==root.Delta && k.MixAnchor==root.To && k.MixHP==incomingHP &&
                        h.Order==1 && root.Order==0 && root.Root==h.Root && h.From==root.From &&
                        k.Suit<0 && code==NightMix.Code(k) && (k.Fired&NightMix.Flag)!=0 &&
                        (k.Used&NightMix.Flag)!=0,"first weapon follow-up");
                    NightMix.Roll(code,k.MixFace-1,h.From,count,root.To,root.Delta,k.MixHP*2<=s.MaxTeam,
                        out int target,out int amount);
                    if(target!=h.Original || amount!=h.Raw || n.MixBy!=h.From || !n.Valid(s))
                        throw new Exception($"mix replay {i} {seed} {n.Key}/{s.Now}/{code}/{k.MixFace} hp={k.MixHP}({s.Team}/{s.MaxTeam}) prev={root.To}/{root.Delta} raw={target}/{amount} live={h.Original}/{h.Raw} result={h.From}/{h.To}/{h.Delta}, busy={n.MixBy}, valid={n.Valid(s)}");
                    if(i<5) {
                        var snap=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(snap.Night.Valid(snap),"resume on follow-up");
                        snap.Night.Kits[h.From].MixRaw++;
                        Check(!snap.Night.Valid(snap),"forged boots");
                        snap.Night.Kits[h.From].MixRaw--;
                        snap.Night.MixedGear=false;
                        Check(!snap.Night.Valid(snap),"unnegotiated gear");
                        late++;
                    }
                    int outcome=h.To<0?-h.Delta:h.Delta;
                    if(outcome<0) neg++;
                    if(s.Team==0) fatal++;
                    if(h.Original!=h.To) mirrors++;
                    stats[code-NightMix.Start]++;
                    net[NightMix.Shoe(code)]+=outcome;
                    hits[NightMix.Shoe(code)]++;
                    arrivals++; proc++;
                }
                Check(n.Kits.Sum(k=>k.MixCount)==arrivals,"all triggers");
                if(s.Won) victories++;
                foreach(var k in n.Kits) {
                    int mode=k.Suit<0?0:k.Pieces==3?2:1;
                    owner[mode]++; if(s.Won) won[mode]++;
                }
                var old=Match.ForNight(seed,Heroes(count),route,31).WithTurns(false,0,true,true,true,false);
                if(i<2) Check(!new Match.NightOdds(old.State).Trial(632u).State.Night.MixedGear,"old forecast");
                while(old.State.Phase!=Phase.Result) old.NextNightBeat();
                if(old.State.Won) older++;
                if(old.State.Won!=s.Won) flips++;
                Check(old.State.Night.Kits.All(k=>k.MixCount==0),"0.21 baseline");
            }
            Console.WriteLine($"gear {count}p {victories}/{runs} before={older} flips={flips}");
        }
        int full=stats.Count(v=>v!=0);
        Check(reconnect==late && (runs<50 || reconnect>0) && (runs<500 || full==64 && mirrors>0),"mix branches");
        Console.WriteLine($"gear tables={table}, recipes={full}/64, rides={proc}/{total} mistakes={neg} redirects={mirrors} teamKO={fatal} rejoin={reconnect}+{late}");
        for(int i=0;i<4;i++) Console.WriteLine($"{NightMix.Soles[i]} {hits[i]} hits net {net[i]}");
        Console.WriteLine($"final party split mixed/pair/triple {won[0]}/{owner[0]} {won[1]}/{owner[1]} {won[2]}/{owner[2]}");
    }
}
