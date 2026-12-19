using System;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    static void ParcelTests(int rounds)
    {
        Check(rounds>=1 && rounds<=100000,"case rounds");
        int landed=0,returned=0,late=0,danger=0,high=0,stopped=0,first=0,inFlight=0,waiting=0;
        int[] addresses=new int[16],cases=new int[25],counts=new int[4];
        Check(NightCarry.Names.Length==25 && NightCarry.Names.Distinct().Count()==25,"unique labels");
        int table=0;
        for(int z=0;z<25;z++)
        for(int a=0;a<4;a++)
        for(int e=0;e<4;e++)
        for(int basePower=2;basePower<=11;basePower++)
        foreach(int anchor in new[]{-1,0,1,2})
        foreach(bool heal in new[]{false,true}) {
            int expected=new[]{-1,1,anchor,0}[a];
            int change=new[]{-1,1,heal?1:-1,heal?-1:1}[e]*basePower;
            for(int f=0;f<8;f++) {
                NightCarry.Roll(z,0,1,a,e,basePower,f,anchor,heal,out int to,out int amount);
                int who=f<4?expected:f<6?expected<0?1:-1:f==6?expected:new[]{expected,0,-1,0,-1}[z/5];
                int v=f<6?change:f==6?-change:new[]{3*change,2*basePower,2*basePower,-2*basePower,-3*basePower}[z/5];
                Check(to==who && v==amount && C.Label(NightCarry.Start+z)==NightCarry.Names[z],"address table");
                table++;
            }
        }
        foreach(int size in new[]{2,3,4}) {
            var cities=new NightRoutes(101+(uint)size);
            for(int i=0;i<rounds;i++) {
                uint seed=Seed(240001+size*100000+i);
                var route=cities.Next();
                int level=Shift.Order[i%6];
                var match=Match.ForNight(seed,Heroes(size),route,31).WithTurns(true,level,party:i%5==0);
                var s=match.State; var n=s.Night;
                if(i<3) {
                    var old=Match.ForNight(seed,Heroes(size),route,31).WithTurns(true,level,party:i%5==0,carry:false);
                    var back=old.State;
                    while(back.Phase!=Phase.Result) old.NextNightBeat();
                    Check(!back.Night.Carries && back.Night.Cases.Length==0 && back.Night.Valid(back),"old room no packages");
                }
                int guard=5000;
                while(s.Phase!=Phase.Result) {
                    if(--guard<=0) throw new Exception("parcel progress");
                    if(i<12) Check(n.Valid(s),"case frame "+size+"/"+seed+"/"+s.Now+" key "+n.Key);
                    if(i<3 && n.CanDeliver && s.Phase==Phase.Draw && n.Round==0) {
                        var snapshot=Wire.Encode(s);
                        var trial=new Match.NightOdds(s).Trial(1334);
                        Check(trial.State.Night.Carries && trial.State.Night.Cases.Length==n.Leg &&
                            !ReferenceEquals(n.Incoming,trial.State.Night.Incoming),"forecast receipt copy");
                        while(trial.State.Night.Key==n.Key) trial.NextNightBeat();
                        Check(snapshot==Wire.Encode(s),"projection cannot open package on live state");
                    }
                    match.NextNightBeat();
                    if(n.InFlight(s)) {
                        waiting++;
                        if(inFlight<60) {
                            var clone=Wire.Decode<Frame>(Wire.Encode(s));
                            var c=clone.Night;
                            Check(c.Valid(clone) && c.Incoming.Face==0 && c.Incoming.Delta==0 &&
                                c.Incoming.FirstRaw==0 && !c.Incoming.Opened && !clone.Healing,"no premature answer");
                            c.Incoming.Raw=1;
                            Check(!c.Valid(clone),"no forged pending delivery");
                            c.Incoming.Raw=0; c.CaseBy=c.Incoming.Sender;
                            Check(!c.Valid(clone),"sender cannot open");
                        }
                        inFlight++;
                    }
                    var h=s.Latest;
                    if(h==null || h.At!=s.Now || !NightCarry.Is(h.Source-1)) continue;
                    var p=n.Incoming; landed++;
                    Check(n.Valid(s) && !n.Boss && n.Leg>0 && p.Matches(h) && p.Sender!=p.Opener &&
                        h.Source==NightCarry.Start+n.Origin+1 && p.Key==n.Key && p.Order>=1 && p.Order<=2 &&
                        s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) && n.StuntRoll!=h.Root,$"case landed size={size} seed={seed} now={s.Now}");
                    Check(NightCarry.RankAt(n.Kits[h.From],n.Key)==NightWork.Rank(n.Kits[h.From]),"rank at opening");
                    if(p.Order==2) {
                        var shoe=s.Hits[^2];
                        Check(NightMix.Is(shoe.Source-1) && shoe.Root==h.Root && h.From==shoe.From,"shoe before package");
                        high++;
                    }
                    var primary=s.Hits[s.Hits.Count-1-h.Order];
                    Check(primary.Order==0 && primary.Root==h.Root && primary.To==p.FirstTo && primary.Raw==p.FirstRaw,"first contact");
                    if(landed<=60 || high==1 && p.Order==2) {
                        var clone=Wire.Decode<Frame>(Wire.Encode(s)); var n2=clone.Night; var receipt=n2.Incoming;
                        Check(n2.Valid(clone),"delivery retained");
                        receipt.Face=8; Check(!n2.Valid(clone),"bad face"); receipt.Face=p.Face;
                        receipt.Key+=4; Check(!n2.Valid(clone),"bad leg"); receipt.Key-=4;
                        receipt.Raw++; Check(!n2.Valid(clone),"bad raw"); receipt.Raw--;
                        receipt.Delta++; Check(!n2.Valid(clone),"bad impact"); receipt.Delta--;
                        receipt.Sender=receipt.Opener; Check(!n2.Valid(clone),"bad sender"); receipt.Sender=p.Sender;
                        receipt.FirstRaw+=receipt.FirstRaw>0?1:-1;
                        Check(!n2.Valid(clone),"wrong anchor with same sign"); receipt.FirstRaw=p.FirstRaw;
                        n2.CaseAt--; Check(!n2.Valid(clone),"bad toss time"); n2.CaseAt++;
                        int last=n2.LastCode;
                        n2.LastCode=NightCarry.Start+(n.Origin+1)%25;
                        Check(!n2.Valid(clone),"wrong parcel on stage"); n2.LastCode=last;
                        var worker=n2.Kits[p.Sender];
                        int prior=worker.Last;
                        worker.Last=NightCarry.Start+n.Origin;
                        Check(!n2.Valid(clone),"false claim by sender"); worker.Last=prior;
                        var saved=clone.Hits[0]; clone.Hits[0]=null;
                        Check(!n2.Valid(clone),"empty hit entry"); clone.Hits[0]=saved;
                        Check(n2.Valid(clone),"receipt restored");
                        n2.Cases=null; Check(!n2.Valid(clone),"bad lengths");
                    }
                    addresses[NightCarry.Aim(n.Kits[p.Sender])*4+NightCarry.Effect(n.Kits[p.Opener])]++;
                    cases[n.Origin]++;
                    counts[NightCarry.Kind(p.Face)]++;
                    if(p.Trouble) returned++;
                    if(s.Team==0) danger++;
                    if(s.Enemy==0) stopped++;
                    if(n.Round>0) late++; else first++;
                }
                Check(n.Valid(s) && n.Cases.Length==5,"complete record");
            }
        }
        Check(landed==waiting && first+late==landed && counts.Sum()==landed,"single launch");
        if(rounds>=75) Check(addresses.All(i=>i>0) && cases.All(i=>i>0) && high>0 && late>0,"carry coverage");
        Console.WriteLine($"Parcels {table} faces, {3*rounds} trips, {landed}/{15*rounds} opened · {first} first, {late} later, {high} paired shoes · bad {returned}, KO {danger}, clear {stopped} · roll {string.Join('/',counts)}");
        Console.WriteLine("Addresses "+string.Join("/",addresses)+"; zones "+string.Join("/",cases));
    }

    static void CastCases()
    {
        bool[] found=new bool[NightCarry.Count];
        for(uint seed=241001;seed<280000 && found.Any(x=>!x);seed++) {
            int leg=1+(int)(seed%5);
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            int origin=route[leg-1];
            if(found[origin]) continue;
            int zone=route[leg];
            var practice=PracticeRound.StreetTrial(seed,0,zone,1,true,traffic:false);
            var s=practice.State; var n=s.Night;
            while(s.Phase!=Phase.Result && !n.Incoming.Opened && n.Round==0 && s.Turn.Id<=4) {
                if(s.Picking) practice.Stamp(s.Turn.Id,5+s.Turn.Id%4);
                practice.Tick();
            }
            var p=n.Incoming;
            if(!p.Opened || p.Delta==0 || n.Origin!=origin) continue;
            // Every theatre gets all four closures. The fifth pairs the
            // two inventories when the shoes can already be present.
            int which=origin%5;
            if(which<4 && NightCarry.Kind(p.Face)!=which || which==4 && leg>=4 && p.Order!=2) continue;
            if(which==4 && leg<4 && !p.Trouble) continue;
            found[origin]=true;
            Console.WriteLine($"CAST {origin:D2} new Stop({seed},{zone},{s.Turn.Id},{p.Opener}), {p.Sender}->{p.Opener} to {p.To} {p.Delta:+#;-#;0} face {p.Face} hit {p.Order+1}");
        }
        Check(found.All(x=>x),"missing delivery shots");
    }
}
