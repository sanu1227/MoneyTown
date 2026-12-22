using System;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    sealed class DealCounts
    {
        public int Repeat, Main, Weapon, Twins, Form, Suit, Recipe, SameSkill, SameCard;
        public int[,] Combinations=new int[4,256];

        public void Count(NightKit[] crew,uint seed)
        {
            int mains=0,weapons=0;
            bool both=false,same=false,shown=false;
            for(int i=1;i<crew.Length;i++) for(int j=0;j<i;j++) {
                same |= crew[i].Items[2]==crew[j].Items[2];
                shown |= crew[i].CardCode(2,true)==crew[j].CardCode(2,true);
            }
            if(same) SameSkill++;
            if(shown) SameCard++;
            var growth=new DrawBag(seed^0x42583521u);
            for(int i=0;i<crew.Length;i++) {
                var k=crew[i];
                Combinations[i,16*k.Main+k.Weapon]++;
                for(int j=0;j<i;j++)
                    if(crew[j].Main==k.Main && crew[j].Weapon==k.Weapon) both=true;
                mains|=1<<k.Main;
                weapons|=1<<k.Weapon;
                // Same stream for both groups. Measure the kit alone, without
                // effects that require hitting an opponent or finishing a boss.
                for(int slot=3;slot<=10;slot++) k.Add(slot,growth);
                if(k.Form>=0) Form++;
                if(k.Pieces>=2) Suit++;
                if(NightRecipe.Id(k)>=0) Recipe++;
            }
            bool m=C.Bits(mains)<crew.Length,w=C.Bits(weapons)<crew.Length;
            if(m || w) Repeat++;
            if(m) Main++;
            if(w) Weapon++;
            if(both) Twins++;
        }
    }

    static void CheckSkillRedraw()
    {
        int[] order={2,0,3,1};
        var crew=Array.ConvertAll(order,_=>new NightKit());
        int start=7*C.PerFamily+C.Kind(2);
        for(int i=1;i<=64;i++) {
            var draw=new DrawBag(Seed(i));
            var expected=new DrawBag(Seed(i));
            foreach(var kit in crew) kit.Items[2]=start;
            NightKit.SpreadVariants(crew,draw,order,2);
            Check(crew[order[0]].Items[2]==start,"first seat keeps skill");
            for(int j=1;j<order.Length;j++)
                Check(crew[order[j]].Items[2]==start+expected.Pick(C.Variants(2)),
                    "one draw per seat even with multiple duplicates");
            // No new draw for different variants or the same variant in another family.
            for(int j=0;j<crew.Length;j++)
                crew[j].Items[2]=start+(j==3?C.PerFamily:j);
            NightKit.SpreadVariants(crew,draw,order,2);
            Check(draw.Pick(int.MaxValue)==expected.Pick(int.MaxValue),"no extra skill draws");
        }
    }

    static void CheckDeals(int runs)
    {
        if(runs<5000 || runs>1000000) throw new ArgumentOutOfRangeException(nameof(runs));
        CheckSkillRedraw();
        int[] zones={0,5,10,15,20,25};
        for(int count=2;count<=4;count++) {
            var old=new DealCounts();
            var roles=new DealCounts();
            var now=new DealCounts();
            int rerolled=0,changed=0;
            var heroes=Heroes(count);
            for(int j=0;j<runs;j++) {
                uint seed=Seed(j+1);
                var draw=new DrawBag(seed^0x930b75e1u);
                var n=NightState.New(count,zones,31,draw);
                var prior=Array.ConvertAll(n.Kits,k=>k.Copy());
                var order=draw.SeatOrder(count);
                NightKit.SpreadRoles(n.Kits,draw,order);
                var first=Array.ConvertAll(n.Kits,k=>k.Copy());
                NightKit.SpreadVariants(n.Kits,draw,order,2);
                for(int p=0;p<count;p++) {
                    int seat=order[p];
                    var before=first[seat];
                    var after=n.Kits[seat];
                    bool duplicate=false;
                    for(int q=0;q<p;q++) duplicate|=before.Items[2]==n.Kits[order[q]].Items[2];
                    if(duplicate) rerolled++;
                    if(before.Items[2]!=after.Items[2]) {
                        Check(duplicate,"only an exact skill match in earlier seats can change");
                        changed++;
                    }
                    Check(before.Items[2]/C.PerFamily==after.Items[2]/C.PerFamily &&
                        before.Main==after.Main && before.Support==after.Support && before.Items[1]==after.Items[1] &&
                        before.Form==after.Form && before.Bag==after.Bag &&
                        NightTape.Recipe(before,2)==NightTape.Recipe(after,2),"skill family and opening links");
                }
                if(j<48) {
                    var live=Match.ForNight(seed,heroes,zones,31).WithTurns().State;
                    var legacy=Match.ForNight(seed,heroes,zones,31,spread:false).WithTurns().State;
                    var forecast=new Match.NightOdds(live).Trial(seed+1).State;
                    Check(live.Night.SpreadRewards && forecast.Night.SpreadRewards &&
                        !legacy.Night.SpreadRewards && !new Match.NightOdds(legacy).Trial(seed+1).State.Night.SpreadRewards,
                        "reward rule carried into future odds");
                    Check(live.Night.Valid(live) && legacy.Night.Valid(legacy) &&
                        live.Rule==legacy.Rule && live.Night.Setup==legacy.Night.Setup &&
                        live.Night.Machine==legacy.Night.Machine,"independent opening");
                    for(int i=0;i<count;i++)
                        Check(prior[i].Items.SequenceEqual(legacy.Night.Kits[i].Items) &&
                            n.Kits[i].Items.SequenceEqual(live.Night.Kits[i].Items) &&
                            n.Kits[i].Items.SequenceEqual(forecast.Night.Kits[i].Items),
                            "deal must be final before odds");
                }
                int mains=0,weapons=0;
                foreach(var k in prior) { mains|=1<<k.Main; weapons|=1<<k.Weapon; }
                for(int i=0;i<count;i++) {
                    var k=n.Kits[i];
                    Check(k.Main!=k.Support && (k.Main==k.Weapon || k.Support==k.Weapon) &&
                        k.Items[1]%14==prior[i].Items[1]%14 && k.Bag==6 &&
                        C.Fits(0,k.Items[0]) && C.Fits(1,k.Items[1]) && C.Fits(2,k.Items[2]),"opening bag");
                    if(C.Bits(mains)==count) Check(k.Main==prior[i].Main,"unique mains");
                    if(C.Bits(weapons)==count) Check(k.Weapon==prior[i].Weapon,"unique weapons");
                    if(C.Bits(mains)==count && C.Bits(weapons)==count)
                        Check(first[i].Items.SequenceEqual(prior[i].Items) && k.Support==prior[i].Support,"unchanged role draw");
                }
                old.Count(prior,seed);
                roles.Count(first,seed);
                now.Count(n.Kits,seed);
                for(int i=0;i<count;i++) {
                    var a=first[i];
                    var b=n.Kits[i];
                    Check(a.Form==b.Form && a.FormSlot==b.FormSlot && a.Suit==b.Suit &&
                        a.Items[3]/C.PerFamily==b.Items[3]/C.PerFamily &&
                        (NightRecipe.Id(a)>=0)==(NightRecipe.Id(b)>=0),"later skill compatibility");
                    for(int slot=4;slot<=10;slot++) Check(a.Items[slot]==b.Items[slot],"unchanged trait and outfit");
                }
            }
            Check(roles.SameSkill>now.SameSkill && now.SameSkill>0 && changed>0 &&
                Math.Abs(changed-rerolled*2.0/3)<3*Math.Sqrt(rerolled),"single random same-family redraw");
            if(runs>=100000) Check(2*now.SameSkill<roles.SameSkill && now.SameCard<roles.SameCard,
                "fewer repeated skills, both before and after first-use transformations");
            Check(now.Main>0 && now.Weapon>0 && now.Repeat*3<old.Repeat,"one redraw per repeated family");
            if(runs>=100000 && count==4) Check(now.Twins>0,"identical roles still possible");
            for(int i=0;i<count;i++) for(int a=0;a<16;a++) {
                int main=0,weapon=0;
                for(int b=0;b<16;b++) {
                    Check(now.Combinations[i,16*a+b]>0,"unreachable pair");
                    main+=now.Combinations[i,16*a+b];
                    weapon+=now.Combinations[i,16*b+a];
                }
                Check(Math.Abs(main-runs/16.0)<2*Math.Sqrt(runs) &&
                      Math.Abs(weapon-runs/16.0)<2*Math.Sqrt(runs),"seat or family bias");
            }
            int kits=count*runs;
            Check(Math.Abs(now.Form-old.Form)<kits/50 && Math.Abs(now.Suit-old.Suit)<kits/50 &&
                Math.Abs(now.Recipe-old.Recipe)<kits/50,"preserve kit opportunities");
            Console.WriteLine($"DEALS {count}p x{runs} repeated {old.Repeat}->{now.Repeat} "+
                $"main {old.Main}->{now.Main} weapon {old.Weapon}->{now.Weapon} "+
                $"twins {old.Twins}->{now.Twins} forms {old.Form}->{now.Form} "+
                $"suits {old.Suit}->{now.Suit} recipes {old.Recipe}->{now.Recipe} of {kits} "+
                $"sameSkill {roles.SameSkill}->{now.SameSkill} sameCard {roles.SameCard}->{now.SameCard} "+
                $"newSkill {changed} of {rerolled}");
        }
    }
}
