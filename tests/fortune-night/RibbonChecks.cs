using System;
using System.Linq;
using Sillyeok;
using R=Sillyeok.NightRibbon;

internal static partial class NightChecks
{
    // Reproduce the last train using the normal deal. The filter only avoids
    // simulating 9,998 ordinary envelopes in a row when looking for an outlier.
    static void CastRibbons()
    {
        var best=new string[R.Count+4];
        var score=new int[best.Length];
        int trials=0;
        void Consider(uint seed,bool first)
        {
            var p=PracticeRound.BossTrial(seed,0,new NightRoutes(seed^0x1a67e6d3u).Next(),1,true);
            var s=p.State; var n=s.Night; var t=s.Turn;
            trials++;
            int guard=4000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"ribbon choice");
                p.Tick();
                var h=s.Latest;
                if(h==null || h.At!=s.Now || !n.Tied(h)) continue;
                int seat=h.From;
                var k=n.Kits[seat];
                var a=n.Tie(seat);
                int id=R.Id(k);
                int points=1+(h.Drawn>0?1:0)+(a.Bonus?7:0)+(a.Aim==a.To?4:0)+
                    (a.Delta==a.Amount(k)?6:0)+Math.Min(32,Math.Abs(a.Delta))+(h.Combo==0?4:0)+
                    (a.Aim<0?5:0)+(a.Amount(k)!=0?3:0);
                void Offer(int index) {
                    if(score[index]>=points) return;
                    Check(n.Valid(s),"valid ribbon cast "+index);
                    score[index]=points;
                    best[index]=$"new Stop({seed},{n.Zone},{t.Id},{seat},true), // {R.Names[id]} · {R.Events[a.Result]}";
                }
                if(a.Result==R.Straight) Offer(id);
                if(k.Items[10]/14==11 && k.Items[11]/14==11 && (a.Result<2 || Math.Abs(a.Delta)>=8)) Offer(R.Count+a.Result);
                if(first) return;
            }
            Check(guard>0,"ribbon scene duration");
        }
        for(uint seed=2950000;seed<2951500;seed++) Consider(seed,false);
        for(uint seed=3080000;seed<13080000 && best.Any(item=>item==null);seed++) {
            int result=R.Outcome(new DrawBag(seed^0x71a3df49u).Pick(R.Faces));
            if(result>=2 && best[R.Count+result]==null) Consider(seed,true);
            if(seed%2000==0 && best.Take(R.Count+2).Any(item=>item==null)) Consider(seed,false);
        }
        Console.WriteLine("RIBBON SEEDS "+trials);
        foreach(var item in best) Console.WriteLine(item??"MISSING");
        Check(best.All(item=>item!=null),"all 68 scenes");
    }

    static void RibbonMath()
    {
        int[] histogram=new int[4];
        for(int i=0;i<R.Faces;i++) histogram[R.Outcome(i)]++;
        Check(histogram.SequenceEqual(new[]{9500,498,1,1}),"ribbon faces");
        Check(R.Names.Length==64 && R.Names.Distinct().Count()==64 && R.Conditions.Length==16,"ribbon text");
        int[] colors=new int[4];
        Check(R.Id(-1,13)==-1 && R.Id(12,222)==-1,"wrong slot");
        for(int a=0;a<16;a++)
        for(int b=0;b<16;b++) {
            int card=14*a+12, gift=14*b+13;
            int id=R.Id(card,gift),color=NightWork.Department(b);
            Check(id==a*4+color && R.Paired(card,gift)==(a==b),"ribbon identity");
            colors[id%4]++;
            foreach(int raw in new[]{-16,-4,-2,-1,1,2,4,16})
            foreach(bool bonus in new[]{false,true}) {
                int power=R.Power(card,gift,bonus);
                Check(power==2+(a==b?1:0)+(bonus?2:0),"ribbon strength");
                int expected=color==0?raw-power:color==1?raw+power:Math.Sign(raw)*(Math.Abs(raw)+power)*(color==3?-1:1);
                Check(R.Tied(id,power,raw,0,0)==expected && R.Tied(id,power,raw,-1,1)==-expected,"ribbon arithmetic");
                foreach(int aim in new[]{-1,0,1,2,3}) {
                    int good=aim==-1?-32:32;
                    Check(R.Tied(id,power,raw,aim,2)==good && R.Tied(id,power,raw,aim,3)==-good,"ribbon accidents");
                }
            }
        }
        Check(colors.All(c=>c==64),"four balanced colors");
        foreach(Surprise kind in Enum.GetValues<Surprise>())
            Check(R.Allowed(kind)==(kind==Surprise.Ride || kind==Surprise.Normal),"no story overprint");
    }

    static void CheckRibbons(int per)
    {
        RibbonMath();
        int[] IDs=new int[64], faces=new int[4], conditions=new int[16];
        int runs=0,pairs=0,ready=0,changed=0,wires=0,knockouts=0,preview=0;
        var path=new NightRoutes(Seed(417));
        for(int count=2;count<=4;count++)
        for(int level=0;level<6;level++)
        for(int i=0;i<per;i++) {
            int step=runs++;
            uint seed=Seed(1290021+step);
            var route=path.Next();
            Match New(bool enabled=true) => Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,level,ribbons:enabled,booths:false);
            var a=New();
            var b=New();
            var prior=i==0?New(false):null;
            var s=a.State;
            var v=b.State;
            var n=s.Night;
            var view=new Report {Protocol=Wire.Protocol,Code="ABCDEF",Ticket=new string('A',32),Run=1,
                Self=0,Expedition=true,Shelf=31,NewRules=true,GoldRules=true,StuntRules=true,MixRules=true,
                SignalRules=true,CarryRules=true,TrafficRules=true,ClauseRules=true,BandRules=true,TapeRules=true,
                VisitorRules=true,HabitRules=true,DetourRules=true,RecipeRules=true,MaskRules=true,RibbonRules=true,
                Level=level,Playing=true,Seats=Heroes(count).Select(k=>new Seat{Hero=k,Name="직원"+k,Online=true}).ToArray(),State=s};
            int guard=4000,used=0;
            while(s.Phase!=Phase.Result && --guard>0) {
                if(n.GiftRound && s.Phase==Phase.Draw) {
                    Check(n.Ties.Length==0,"no early receipt");
                    foreach(int j in Heroes(count)) {
                        var offer=n.Kits[j];
                        Check(offer.Items[11]==-1 && offer.Unwrapped==-1 && offer.Giver!=j && offer.Gifts.All(g=>R.Id(offer.Items[10],g)>=0),"public candidates");
                        Check(b.Wish(j,1+j%3),"wish");
                        preview+=3;
                    }
                }
                if(n.GiftRound && s.Phase==Phase.Replay) {
                    for(int j=count-1;j>=0;j--) Check(b.OpenGift(j) && !b.OpenGift(j),"opening in reverse");
                }
                if(n.Final && s.Phase==Phase.Draw) {
                    Check(n.Ties.Length==count && n.Ties.All(x=>!x.Seen) && n.Valid(s),"clean finale");
                    Check(n.Kits.Select(k=>k.Items[11]).SequenceEqual(v.Night.Kits.Select(k=>k.Items[11])),"equal gifts");
                    if(i==0) {
                        Check(!prior.State.Night.Ribbons && prior.State.Night.Masks && prior.State.Night.Valid(prior.State),"previous finale");
                        Check(new Match.NightOdds(s).Trial(11).State.Night.Ribbons &&
                            !new Match.NightOdds(prior.State).Trial(11).State.Night.Ribbons,"forecast agreement");
                        n.Ties[0].Result=1;
                        Check(!n.Valid(s),"no premature result"); n.Ties[0]=default;
                    }
                }
                if(prior!=null && prior.State.Phase!=Phase.Result) prior.NextNightBeat();
                a.NextNightBeat();
                b.NextNightBeat();
                Check(s.Now==v.Now && s.Phase==v.Phase && s.Team==v.Team && s.Enemy==v.Enemy &&
                    s.Roll==v.Roll && s.Turn.Stub==v.Turn.Stub && s.Charge==v.Charge,"wish or timing changed combat");
                if(!n.Final) {
                    if(prior!=null) Check(s.Team==prior.State.Team && s.Enemy==prior.State.Enemy &&
                        s.Now==prior.State.Now && s.Roll==prior.State.Roll,"rules applied before last boss");
                    continue;
                }
                Check(n.Valid(s),"bad ribbon frame "+step+"/"+s.Now);
                var h=s.Latest;
                if(h==null || h.At!=s.Now || !n.Tied(h)) continue;
                int seat=h.From;
                var k=n.Kits[seat];
                var x=n.Tie(seat);
                Check(!h.Double && h.Partner<0 && h.Order==0 && h.Tape==0 && R.Allowed(s.Turn.Kind) &&
                    x.Stub==s.Turn.Stub && (used&(1<<seat))==0 && x.Equals(v.Night.Tie(seat)),"ribbon contact");
                used|=1<<seat;
                Check(h.Drawn==k.Items[10]+1 || h.Drawn==0 && s.Phase==Phase.Replay,"keep the ultimate");
                if(h.Drawn==0) knockouts++;
                int id=R.Id(k);
                IDs[id]++; faces[x.Result]++;
                if(x.Bonus) { ready++; conditions[id/4]++; }
                if(R.Paired(k.Items[10],k.Items[11])) pairs++;
                if(x.Delta!=x.Amount(k)) changed++;
                Check(x.Aim==x.To || x.Route!=0,"origin of redirected strike");
                if(x.Aim<0 && x.To>=0 && x.Amount(k)<0) Check((x.Route&RibbonNote.Pulled)!=0,"magnet crossed teams");
                if(i<4 || x.Result>=R.DayOff) {
                    var copy=Wire.Decode<Report>(Wire.Encode(view));
                    Check(copy.IsValid() && copy.State.Night.Tied(copy.State.Latest),"ribbon room "+step+"/"+s.Now); wires++;
                    ref var bad=ref copy.State.Night.Ties[seat];
                    bad.Delta++;
                    Check(!copy.IsValid(),"changed ribbon receipt");
                    bad=x; bad.Route=RibbonNote.Covered|RibbonNote.SharedHeal;
                    Check(!copy.IsValid(),"damage and healing cannot both move");
                    bad=x; bad.Result=4;
                    Check(!copy.IsValid(),"out of range");
                    bad=x; bad.Stub=MaskTicket.Envelope;
                    Check(!copy.IsValid(),"mask collision");
                    bad=x; copy.State.Night.Ties=Array.Empty<RibbonNote>();
                    Check(!copy.IsValid(),"missing final table");
                }
            }
            Check(guard>0 && s.Won==v.Won && n.Valid(s),"paired result");
            if(prior!=null) {
                while(prior.State.Phase!=Phase.Result && --guard>0) prior.NextNightBeat();
                Check(guard>0 && prior.State.Night.Valid(prior.State) && prior.State.Night.Ties.Length==0,"legacy receipts");
            }
        }
        Console.WriteLine($"RIBBON_OK runs={runs} openers={IDs.Sum()} pairs={pairs} conditions={ready} adjusted={changed} KOs={knockouts} preview={preview} receipts={wires} ids={IDs.Count(m=>m>0)} outcomes={string.Join('/',faces)}");
        Console.WriteLine("Ribbon conditions "+string.Join('/',conditions));
        if(per>=50) Check(IDs.All(m=>m>0) && faces[1]>0 && changed>0 && ready>0 && pairs>0 && knockouts>0,"ribbon spread");
    }
}
