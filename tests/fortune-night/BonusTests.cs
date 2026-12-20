using System;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;
using B=Sillyeok.NightBonus;

internal static partial class NightChecks
{
    static void BonusTable()
    {
        var range=new int[B.Weights.Length];
        for(int i=0;i<100000;i++) range[B.Draw(i)]++;
        Check(range.SequenceEqual(new[]{75000,24000,998,1,1}) && range.SequenceEqual(B.Weights) &&
            Enumerable.Range(0,5).Select(B.Rate).SequenceEqual(new[]{"75%","24%","0.998%","0.001%","0.001%"}),"bonus weights");
        var tally=new int[48];
        var k=new NightKit(); int pairs=0,mixed=0,sets=0;
        for(int a=0;a<16;a++) for(int b=0;b<16;b++) for(int c=0;c<16;c++) {
            k.Items[7]=14*a+9;
            k.Items[8]=14*b+10;
            k.Items[9]=-1;
            Check(B.Id(k)==-1,"no bonus without shoes");
            k.Items[9]=14*c+11;
            int id=B.Id(k);
            if(a==b && b==c) { sets++; Check(id<0,"complete set"); continue; }
            if(a!=b && a!=c && b!=c) { mixed++; Check(id<0,"three-way mix"); continue; }
            int same=a==b || a==c?a:b;
            int odd=a==b?c:a==c?b:a;
            int slot=a==b?2:a==c?1:0;
            Check(id==slot*16+4*NightWork.Department(same)+NightWork.Department(odd) &&
                B.Place(id)==slot && B.Pair(id)==NightWork.Department(same) &&
                B.Extra(id)==NightWork.Department(odd),"department mapping");
            tally[id]++; pairs++;
        }
        Check(pairs==720 && mixed==3360 && sets==16 && tally.All(x=>x==12 || x==16),"partition");
        for(int id=0;id<48;id++) {
            Check(B.Is(B.Start+id) && C.Label(B.Start+id)==B.Label(id) && !string.IsNullOrWhiteSpace(B.Detail(id)),"label");
            for(int seats=2;seats<=4;seats++) for(int owner=0;owner<seats;owner++)
            for(int anchor=-1;anchor<seats;anchor++) foreach(int change in new[]{-71,-5,-1,2,5,51})
            for(int r=0;r<5;r++) {
                int whom=new[]{-1,owner,anchor,(owner+1)%seats}[id/4%4];
                int copy=Math.Clamp(change,-5,5);
                int value=new[]{-3,3,copy,-copy}[id%4];
                if(r==1 && id<16) whom=whom<0?owner:-1;
                if(r==1 && id>=16) value*=id<32?-1:2;
                if(r==2) value*=10;
                if(r>=3) { whom=-1; value=r==3?-100:100; }
                B.Apply(id,r,owner,seats,anchor,change,out int to,out int raw);
                Check(to==whom && value==raw,"bonus address and strength");
            }
        }
        foreach(int bad in new[]{-1,100000,int.MinValue,int.MaxValue}) {
            try { B.Draw(bad); throw new Exception("bad bonus face"); }
            catch(ArgumentOutOfRangeException) {}
        }
        Console.WriteLine("2+1 table OK | 4096 outfits, 720 pairs, 48 combinations, 100000 faces");
    }

    static void BonusWire(Frame original)
    {
        var s=Wire.Decode<Frame>(Wire.Encode(original)); var n=s.Night;
        Check(n.Valid(s) && original.Night.BonusLog.SequenceEqual(n.BonusLog),"bonus wire");
        if(n.Wrapping(s)) {
            int root=n.BonusRoll;
            n.BonusRoll=root+1; Check(!n.Valid(s),"other weapon"); n.BonusRoll=root;
            s.Latest.Delta=0; Check(!n.Valid(s),"unchanged weapon");
            return;
        }
        var log=n.BonusLog;
        int i=log.Length-1;
        if(i<0) return;
        n.Bonuses=false; Check(!n.Valid(s),"old rules"); n.Bonuses=true;
        n.BonusLog=null; Check(!n.Valid(s),"no invoice"); n.BonusLog=log;
        n.BonusLog=log.Concat(new[]{log[i]}).ToArray(); Check(!n.Valid(s),"duplicate"); n.BonusLog=log;
        var a=log[i];
        void Bad(BonusNote bad,string label)
        {
            log[i]=bad; Check(!n.Valid(s),"forged bonus "+label); log[i]=a;
        }
        var x=a; x.Id=(x.Id+1)%48; Bad(x,"outfit");
        x=a; x.Raw++; Bad(x,"before defence");
        x=a; x.Original=x.Original<0?0:-1; Bad(x,"planned target");
        x=a; x.At=0; Bad(x,"time");
        x=a; x.Turn=s.Turn.Draws+1; Bad(x,"turn");
        x=a; x.Leg=2; Bad(x,"early");
        x=a; x.Change=0; Bad(x,"zero change");
        x=a; x.Change=int.MinValue; Bad(x,"extreme change");
        x=a; x.Anchor=s.Count; Bad(x,"no anchor");
        x=a; x.Left=-1; Bad(x,"negative HP");
        x=a; x.Delta=int.MaxValue; Bad(x,"delta");
        x=a; x.Result=5; Bad(x,"face");
        if(a.At==s.Now && s.Latest!=null && a.Matches(s.Latest)) {
            x=a; x.To=x.To<0?0:-1; Bad(x,"landed target");
            x=a; x.Left=x.Left==0?1:x.Left-1; Bad(x,"final hp");
            var h=s.Hits[s.Hits.Count-2];
            int old=h.Delta;
            h.Delta=old<0?-1:1;
            if(old==h.Delta) h.Delta*=2;
            Check(!n.Valid(s),"different card change"); h.Delta=old;
        }
        Check(n.Valid(s),"restore bonus copy");
    }

    static void CheckBonuses(int per)
    {
        Check(per>0 && per<=100000,"bonus count");
        BonusTable();
        int[] kinds=new int[B.Count],faces=new int[B.Weights.Length];
        int paid=0,redirect=0,blocked=0,killed=0,aid=0,clipped=0,visible=0;
        for(int seats=2;seats<=4;seats++) {
            var routes=new NightRoutes(5118);
            int total=0,owners=0,oldwins=0,won=0;
            for(int run=0;run<per;run++) {
                uint seed=Seed(run+79881);
                var route=routes.Next();
                Match Play(bool bonus) => Match.ForNight(seed,Heroes(seats),route,31).WithTurns(true,0,bonuses:bonus);
                var m=Play(true); var s=m.State; var n=s.Night;
                var prior=run<Math.Min(per,2000)?Play(false):null;
                var replay=run<50?Play(true):null;
                int guard=12000,seen=0;
                while(s.Phase!=Phase.Result && --guard>0) {
                    if(s.Phase==Phase.Draw && run<4) {
                        var copy=new Match.NightOdds(s).Trial(17).State.Night;
                        Check(copy.Bonuses && copy.BonusLog.SequenceEqual(n.BonusLog) &&
                            !ReferenceEquals(copy.BonusLog,n.BonusLog),"opening preview copy");
                        if(copy.BonusLog.Length>0) {
                            copy.BonusLog[0].Result=99;
                            Check(n.BonusLog[0].Result!=99,"trial changed live bonus");
                        }
                    }
                    int before=n.BonusLog.Length,team=s.Team,enemy=s.Enemy,leg=n.Leg;
                    bool open=n.Wrapping(s);
                    var first=s.Latest;
                    if(open) {
                        visible++;
                        Check(leg>=3 && n.Boss && !n.BonusAt(leg).Seen && s.Streak==1 && !s.Healing &&
                            n.Valid(s) && n.BonusRoll==first.Root && first.Order==0 && first.Delta!=0 &&
                            first.Cause==Technique.Basic && first.From==s.Actor && first.Combo==0 && first.Tape==0 &&
                            first.Drawn==n.Kits[first.From].Items[1]+1 &&
                            !GoldTicket.Applies(s.Turn) && s.Turn.Kind==Surprise.Normal,"sealed face");
                        if(run<6) BonusWire(s);
                    }
                    m.NextNightBeat();
                    replay?.NextNightBeat();
                    if(replay!=null) Check(n.BonusLog.SequenceEqual(replay.State.Night.BonusLog) &&
                        s.Team==replay.State.Team && s.Enemy==replay.State.Enemy,"same-seed receipt");
                    Check(n.BonusLog.Length==before+(open?1:0) && s.Streak<4,"bonus count and chain cap");
                    if(!open) continue;
                    var a=n.BonusLog[before];
                    var h=s.Latest;
                    Check((seen&(1<<leg))==0 && n.BonusRoll==0 && a.Leg==leg && a.At==s.Now &&
                        a.Turn==s.Turn.Number && a.Id==B.Id(n.Kits[first.From]) && a.Follows(first,n.Kits[a.Owner]) &&
                        a.Matches(h) && n.BonusAt(leg).Equals(a) && n.Valid(s),"bonus contact");
                    Check(a.Prior==(a.To<0?enemy:team+a.Aid) && a.Left==(a.To<0?s.Enemy:s.Team) &&
                        (a.To<0?team==s.Team:enemy==s.Enemy),"bonus HP and side");
                    if(run<6) BonusWire(s);
                    seen|=1<<leg; paid++; kinds[a.Id]++; faces[a.Result]++;
                    if(a.To!=a.Original) redirect++;
                    if(a.Blocked>0) blocked++;
                    if(a.Aid>0) aid++;
                    if(a.Overflow>0) clipped++;
                    if(a.Left==0) killed++;
                }
                Check(guard>0 && n.Valid(s) && n.BonusLog.Length==C.Bits(seen),"final bonus log");
                if(run<24) BonusWire(s);
                if(n.BonusLog.Length>0) owners++;
                total+=n.BonusLog.Length;
                if(s.Won) won++;
                if(prior!=null) {
                    var old=prior.State;
                    if(run==0) Check(!new Match.NightOdds(old).Trial(17).State.Night.Bonuses,"old preview");
                    while(old.Phase!=Phase.Result && --guard>0) prior.NextNightBeat();
                    Check(guard>0 && !old.Night.Bonuses && old.Night.Tandems && old.Night.BonusLog.Length==0 &&
                        old.Night.Valid(old),"0.48 rules");
                    if(old.Won) oldwins++;
                }
            }
            Console.WriteLine($"2+1 {seats}p {per} games, any {owners}, receipts {total}, wins {won}, 0.48 wins {oldwins}/{Math.Min(per,2000)}");
        }
        Check(paid==visible && (per<200 || kinds.All(v=>v>0) && faces.Take(3).All(v=>v>0) &&
            redirect>0 && clipped>0 && blocked>0 && killed>0),"bonus coverage");
        Console.WriteLine($"BONUSES OK | {kinds.Count(v=>v>0)} combinations, faces {string.Join(",",faces)} opened {paid} redirected {redirect} blocked {blocked} aid {aid} capped {clipped} final {killed}");
    }
}
