using System;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;
using X=Sillyeok.NightTransfer;

internal static partial class NightChecks
{
    static void CheckTransferDraws()
    {
        var bins=new int[X.Count];
        for(int i=0;i<X.Faces;i++) bins[X.Outcome(i)]++;
        Check(bins.SequenceEqual(new[]{40000,40000,15000,4998,1,1}),"six transfer results");
        for(int i=0;i<bins.Length;i++) Check(decimal.Parse(X.Rates[i].TrimEnd('%'),
            System.Globalization.CultureInfo.InvariantCulture)==100m*bins[i]/X.Faces,"listed frequency");
        foreach(int value in new[]{-1,X.Faces}) {
            bool threw=false;
            try { X.Outcome(value); } catch(ArgumentOutOfRangeException) { threw=true; }
            Check(threw,"unknown passenger ticket");
        }
        var k=new NightKit();
        var random=new DrawBag(0x826e799u);
        k.Deal(random);
        Check(!X.Paired(k) && X.Denominator(k)==0,"one skill only");
        int pairs=0,menus=0;
        for(int a=0;a<C.FormBase;a++) if(C.Fits(2,a))
        for(int b=a+1;b<C.FormBase;b++) if(C.Fits(3,b)) {
            k.Items[2]=a; k.Items[3]=b;
            bool mixed=a/C.PerFamily!=b/C.PerFamily;
            Check(X.Paired(k)==mixed && (NightRecipe.Id(k)<0)==mixed,"mutually exclusive branches");
            if(mixed) pairs++; else menus++;
            for(int mask=0;mask<16;mask+=2) {
                k.Bag=mask;
                int expected=!mixed || (k.Hand&2)==0?0:C.Bits(k.Hand);
                Check(X.Denominator(k)==expected,"last weapon from any hand");
            }
        }
        Check(pairs==1080 && menus==48,"all unordered skill pairs");
        k.Bag=0;
        var orders=new int[6];
        int last=0;
        for(int i=0;i<24000;i++) {
            int used=0;
            int opener=k.Play(random,false,false);
            used|=1<<opener;
            Check((used&k.Hand)==0 && (used|k.Hand)==14 && C.Bits(k.Hand)==2,"first draw");
            int second=k.Play(random,false,false);
            used|=1<<second;
            Check((used&k.Hand)==0 && (used|k.Hand)==14 && C.Bits(k.Hand)==1,"two cards away");
            int end=k.Play(random,false,false);
            Check((used&(1<<end))==0 && (used|(1<<end))==14 && k.Hand==14 && k.Bag==0,"bag reset");
            if(end==1) last++;
            orders[(opener-1)*2+(second<end?0:1)]++;
        }
        double x2=orders.Sum(v=>(v-4000)*(double)(v-4000)/4000);
        Check(x2<20.52 && last>7610 && last<8390,"3-card shuffle "+x2);
        Console.WriteLine($"TRANSFER_BAGS pairs={pairs} menus={menus} orders={string.Join("/",orders)} last={last}/24000 chi2={x2:F2}");
    }

    static void BadTransfer(Frame s,int i)
    {
        var copy=Wire.Decode<Frame>(Wire.Encode(s));
        var n=copy.Night;
        Check(n.Valid(copy),"roundtrip transfer");
        var a=n.Changes[i];
        var b=a;
        void Reject(TransferNote fake) {
            n.Changes[i]=fake;
            Check(!n.Valid(copy),"false transfer "+fake.Result);
            n.Changes[i]=a;
        }
        int fakeCode=a.Result==X.Eject?X.End:X.Start;
        int saved=n.LastCode;
        n.LastCode=fakeCode;
        Check(!n.Valid(copy),"unrelated rare signal");
        n.LastCode=saved;
        saved=n.Kits[i].Last;
        n.Kits[i].Last=fakeCode;
        Check(!n.Valid(copy),"unrelated passenger in a kit");
        n.Kits[i].Last=saved;
        b.At++; Reject(b);
        b=a; b.Root--; Reject(b);
        b=a; b.Result=X.Count; Reject(b);
        b=a; b.Result=X.Friend; b.Guest=i; b.Slot=2; Reject(b);
        b.Guest=(i+1)%s.Count; b.Slot=1; Reject(b);
        b.Slot=3; b.Guest=-1; Reject(b);
        b.Guest=4; Reject(b);
        b=a; b.Result=X.Both; b.Slot=2; Reject(b);
        n.Transfers=false; Check(!n.Valid(copy),"missing rule");
        n.Transfers=true;
        n.Changes=Array.Empty<TransferNote>(); Check(!n.Valid(copy),"missing rows");
    }

    static void TransferGames(int per)
    {
        Check(per>0 && per<=100000,"transfer sample size");
        CheckTransferDraws();
        int games=0,pairs=0,guests=0,actors=0,transfers=0,weapons=0,doubleOpen=0,skipped=0,frames=0;
        int four=0,duos=0,opener=0,allied=0,paid=0;
        int[] bins=new int[X.Count],priorHand=new int[4],priorUsed=new int[4];
        const int FirstUse=NightKit.FormFlag|NightRecipe.Flag;
        for(int count=2;count<=4;count++) for(int run=0;run<per;run++) {
            uint seed=Seed(732480+run+per*(count-2));
            int level=run%6,mask=0;
            int[] route=new NightRoutes(seed).Next();
            Match New(bool current) => Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,level,transfers:current);
            var game=New(true);
            var s=game.State; var n=s.Night;
            var replay=run<8?New(true):null;
            if(replay!=null) replay.State.Night.Id=n.Id;
            var legacy=run<6?New(false):null;
            var rng=new DrawBag(seed^0x4a78ed51u);
            int repeats=0,guard=5000;
            var opened=new bool[count];
            games++;
            while(s.Phase!=Phase.Result && --guard>0) {
                int key=n.Key;
                if(s.Phase==Phase.Draw) {
                    mask=0;
                    Check(n.Transfers && (n.Changes.Length==(key<7?0:count)) &&
                        n.Changes.All(a=>!a.Seen) && n.Valid(s),"clean arrival");
                    if(key==7) {
                        pairs+=n.Kits.Count(X.Paired);
                        if(run<6) {
                            var sim=new Match.NightOdds(s).Trial(241);
                            Check(sim.State.Night.Transfers && sim.State.Night.Changes!=n.Changes,"forecast copy");
                            n.Changes[0].Slot=2; Check(!n.Valid(s),"future slot"); n.Changes[0]=default;
                        }
                    }
                }
                for(int i=0;i<count;i++) { priorHand[i]=n.Kits[i].Hand; priorUsed[i]=n.Kits[i].Used; }
                game.NextNightBeat();
                replay?.NextNightBeat();
                if(legacy!=null && legacy.State.Phase!=Phase.Result) {
                    var ls=legacy.State;
                    if(ls.Phase==Phase.Draw && ls.Night.Key==7)
                        Check(!new Match.NightOdds(ls).Trial(52).State.Night.Transfers,"old estimator");
                    legacy.NextNightBeat();
                    Check(ls.Night.Booths && !ls.Night.Transfers && ls.Night.Changes.Length==0 &&
                        ls.Night.Valid(ls),"0.43 untouched");
                }
                if(run<10) Check(n.Valid(s),"bad transfer frame "+games+"/"+s.Now);
                if(replay!=null) Check(replay.State.Now==s.Now && replay.State.Team==s.Team &&
                    replay.State.Enemy==s.Enemy && replay.State.Night.Key==n.Key,"replay clock");
                frames++;
                if(key!=n.Key) continue;
                var h=s.Latest;
                if(h==null || h.At!=s.Now) continue;
                Check(h.Order<=3,"bounded follow-ups");
                if(h.Order==3) four++;
                if(h.Partner>=0) duos++;
                if(h.From<0 || h.Order!=0 || h.Drawn==0) {
                    Check(!n.Transferred(h),"not a drawn weapon");
                    continue;
                }
                int owner=h.From;
                var k=n.Kits[owner];
                if(h.Drawn==k.Items[10]+1) {
                    opener++;
                    Check(priorHand[owner]==k.Hand && !n.Transferred(h),"ultimate leaves the last card alone");
                }
                bool weapon=h.Drawn==k.Items[1]+1;
                bool last=weapon && priorHand[owner]==2 && X.Paired(k);
                bool eligible=last && (mask&(1<<owner))==0;
                if(weapon && X.Paired(k)) weapons++;
                if(last && !eligible) skipped++;
                Check(n.Transferred(h)==eligible,"only on the last card "+n.Key+"/"+s.Now);
                if(!eligible) continue;
                Check(k.Bag==0 && !n.CanTransfer(owner) && n.Valid(s),"fresh bag after passenger");
                mask|=1<<owner;
                opened[owner]=true;
                transfers++; repeats++;
                if(h.Double) doubleOpen++;
                var a=n.Transfer(owner);
                var expected=X.Draw(rng,owner,count,h.Root,h.At);
                Check(a.Equals(expected),"one draw per transfer");
                if(bins[a.Result]++==0 || transfers<12) BadTransfer(s,owner);
                if(a.Result==X.Friend) {
                    var f=n.Kits[a.Guest];
                    Check(a.Guest!=owner && a.Slot>=2 && a.Slot<=3 && f.Hand==priorHand[a.Guest] &&
                        f.FiredSlot(a.Slot),"friend kept both cards");
                    Check((priorUsed[a.Guest]&FirstUse)==(f.Used&FirstUse),"no form/menu spent");
                    guests++;
                }
                if(h.To>=0) allied++;
                Check((priorUsed[owner]&FirstUse)==(k.Used&FirstUse),"owner keeps one-shot upgrades");
            }
            Check(guard>0 && n.Valid(s),"complete transfer game");
            if(replay!=null) Check(Wire.Encode(replay.State)==Wire.Encode(s),"identical final state");
            if(repeats>0) paid++;
            actors+=opened.Count(v=>v);
        }
        Check(bins.Take(4).All(n=>n>0) && four>0 && duos>0 && opener>0 && allied>0 && guests==bins[3],"live results");
        Console.WriteLine($"TRANSFER_GAME games={games} mixed={pairs} activated={paid} weapons={weapons} transfers={transfers} results={string.Join("/",bins)} repeatSkipped={skipped} uniquePerRun={actors} doubles={doubleOpen} cap4={four} frames={frames}");
    }
}
