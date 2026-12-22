using System;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    static void CheckGrowthPools()
    {
        const int slot=6;
        int a=4*C.PerFamily+C.Kind(slot);
        int[] order={2,0,1};
        var crew=Array.ConvertAll(order,_=>new NightKit());
        for(int i=1;i<=128;i++) {
            var draw=new DrawBag(Seed(i));
            var expected=new DrawBag(Seed(i));
            foreach(var k in crew) {
                Array.Fill(k.Items,-1);
                k.Items[4]=a+1;
                k.Items[slot]=a;
            }
            // Seat 2 has {A,B}. Both other seats have {A,C}. Permit
            // exactly one redraw between the latter two, never with 2.
            crew[2].Items[4]=a+2;
            NightKit.SpreadVariants(crew,draw,order,slot);
            Check(crew[2].Items[slot]==a && crew[0].Items[slot]==a &&
                crew[1].Items[slot]==a+2*expected.Pick(2),"same-item but different pools");
            foreach(var k in crew) {
                k.Items[4]=a+1; k.Items[5]=a+2; k.Items[slot]=a;
            }
            NightKit.SpreadVariants(crew,draw,order,slot);
            Check(draw.Pick(int.MaxValue)==expected.Pick(int.MaxValue),"no redraw for a sole choice");
            foreach(var k in crew) Check(k.Items[slot]==a,"never repeat a personal trait");
        }
    }

    static int GrowthTwins(NightKit[] crew)
    {
        int mask=0;
        for(int slot=3;slot<=6;slot++)
            for(int i=1;i<crew.Length;i++) for(int j=0;j<i;j++)
                if(crew[i].Items[slot]==crew[j].Items[slot]) mask|=1<<(slot-3);
        return mask;
    }

    static void CheckGrowth(int runs)
    {
        if(runs<1000 || runs>1000000) throw new ArgumentOutOfRangeException(nameof(runs));
        CheckGrowthPools();
        int[] zones={0,5,10,15,20,25};
        for(int count=2;count<=4;count++) {
            int old=0,now=0,skills=0,newSkills=0,traits=0,newTraits=0,sets=0,recipes=0;
            for(int j=1;j<=runs;j++) {
                uint seed=Seed(j);
                var deal=new DrawBag(seed^0x930b75e1u);
                var left=NightState.New(count,zones,31,deal);
                NightKit.Spread(left.Kits,deal);
                var right=left.Snapshot();
                right.SpreadRewards=true;
                var before=new DrawBag(seed^0x5b1dd1b9u);
                var after=new DrawBag(seed^0x5b1dd1b9u);
                var variants=new DrawBag(unchecked(seed*0x85ebca6bu+0x6a09e667u));
                // Isolate reward draws from wins and triggered combat effects.
                for(int step=0;step<=16;step++) {
                    if(step>0) {
                        left.Leg=right.Leg=step/4;
                        left.Round=right.Round=step%4;
                        if(left.NewReward) {
                            left.Arrive(before,null);
                            right.Arrive(after,variants);
                        }
                    }
                    Check(before.Pick(1000000000)==after.Pick(1000000000),"setup stream changed");
                }
                int was=GrowthTwins(left.Kits),isNow=GrowthTwins(right.Kits);
                if(was!=0) old++;
                if(isNow!=0) now++;
                if((was&1)!=0) skills++;
                if((isNow&1)!=0) newSkills++;
                if(was>1) traits++;
                if(isNow>1) newTraits++;
                for(int p=0;p<count;p++) {
                    var a=left.Kits[p]; var b=right.Kits[p];
                    for(int slot=0;slot<=10;slot++) {
                        int item=b.Items[slot];
                        Check(C.Fits(slot,item) && b.Slot(item)==slot,"reward missing or owned twice");
                        Check(slot>=3 && slot<=6?a.Items[slot]/C.PerFamily==item/C.PerFamily:
                            a.Items[slot]==item,"unexpected family or item change");
                    }
                    Check(a.Bag==b.Bag && a.Form==b.Form && a.Suit==b.Suit && a.Pieces==b.Pieces &&
                        (NightRecipe.Id(a)>=0)==(NightRecipe.Id(b)>=0),"lost synergy");
                    if(b.Pieces>=2) sets++;
                    if(NightRecipe.Id(b)>=0) recipes++;
                }
            }
            Console.WriteLine($"GROWTH {count}p x{runs} repeats {old}->{now} "+
                $"skill2 {skills}->{newSkills} traits {traits}->{newTraits} sets {sets} menus {recipes} of {count*runs}");
            if(runs>=5000) Check(skills>newSkills && traits>newTraits && old>now &&
                newSkills>0 && newTraits>0,"reward variety without forced uniqueness");
        }
    }
}
