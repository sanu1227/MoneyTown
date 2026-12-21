using System;
using System.Linq;
using Sillyeok;
using B=Sillyeok.NightKick;

internal static partial class NightChecks
{
    static void ExportKickPreview()
    {
        var row=new int[29];
        for(int id=0;id<B.Count;id++) for(int seats=2;seats<=4;seats++)
        foreach(int turn in new[]{1,2,3,6,7,8,19,12000}) for(int fallen=1;fallen<=6;fallen++)
        foreach(int hit in new[]{1,2,3,4,7,8,9,20*seats}) {
            int owner=(id+fallen+turn+hit)%seats;
            row[0]=id; row[1]=seats; row[2]=owner; row[3]=turn; row[4]=fallen; row[5]=hit;
            row[6]=B.Power(id,turn,fallen,hit);
            row[28]=TurnSample.KickStart+id+1;
            for(int result=0;result<B.Outcomes;result++) {
                B.Shoot(id,result,owner,seats,turn,fallen,hit,out row[7+result*3],out row[8+result*3]);
                row[9+result*3]=B.Meter(id,result);
            }
            Console.WriteLine(string.Join(",",row));
        }
    }

    static void KickTable()
    {
        int[,] chances={{75,10,5},{40,10,40},{50,30,10},{55,15,20}};
        int hits=0,edges=0;
        for(int id=0;id<64;id++) {
            int sum=0;
            var k=new NightKit();
            k.Items[9]=id/4*14+11;
            k.Items[6]=new[]{0,2,1,4}[id%4]*14+7;
            Check(B.Id(k)==id && B.Label(id)==NightCatalog.Part[k.Items[9]],"shoe and third trait");
            for(int res=0;res<7;res++) {
                int w=res<3?chances[id%4,res]*1000000:res==3?9990000:res==4?9998:1;
                Check(B.Weight(id,res)==w && B.Draw(id,sum)==res && B.Draw(id,sum+w-1)==res,
                    "first and last face of each landing");
                Check(B.Rate(id,res)==(w/1000000m).ToString("0.######",System.Globalization.CultureInfo.InvariantCulture)+"%","landing odds");
                sum+=w;
                edges+=2;
            }
            Check(sum==B.Faces,"100% placements");
            for(int seats=2;seats<=4;seats++)
            foreach(int turn in new[]{1,2,3,6,8,17,12000})
            for(int fallen=1;fallen<=6;fallen++)
            foreach(int hit in new[]{1,2,3,4,6,8,9,11,20*seats}) {
                int owner=(turn+id+hit)%seats, next=(owner+1)%seats;
                bool match=NightWork.Department(id/4)==id%4;
                int x=Math.Clamp((id/4) switch {
                    0=>hit+1,1=>turn+1,2=>fallen+2,3=>3+(int)Math.Ceiling(hit*.5),
                    4=>turn%2==0?6:3,5=>turn==1?7:4,6=>hit>3?7:3,7=>8-turn,
                    8=>hit,9=>match?8:3,10=>fallen%2==0?2:7,11=>match?4:6,
                    12=>turn*2,13=>hit==1?8:4,14=>8-fallen,_=>5
                },1,8);
                Check(B.Power(id,turn,fallen,hit)==x,"shoe power");
                for(int res=0;res<7;res++) {
                    B.Shoot(id,res,owner,seats,turn,fallen,hit,out int to,out int raw);
                    int amt=res switch {
                        0 or 1=>-x,2=>x,4=>4*x,5=>99,6=>-99,_=>(id%4) switch {
                            0=>-3*x,1=>3*x,2=>turn%2==0?2*x:-2*x,_=>x }
                    };
                    int target=res switch {
                        0 or 4=>-1,1 or 5 or 6=>owner,2=>next,_=>id%4==3?next:amt>0?owner:-1
                    };
                    int meter=res==6?-1:res==5 || (res==3 && id%4==3)?1:0;
                    Check(amt==raw && to==target && B.Meter(id,res)==meter,"kick rule "+id+"/"+res);
                    hits++;
                }
            }
        }
        Console.WriteLine($"KICK_TABLE_OK shoes=16 paths=4 throws={hits} boundaries={edges} faces={B.Faces}");
    }

    static void AlterKick(Frame s)
    {
        var n=s.Night; int k=n.KickLog.Length-1;
        var saved=n.KickLog[k];
        void Invalid(string what) {
            Check(!n.Valid(s),"altered kick "+what);
            n.KickLog[k]=saved;
        }
        n.KickLog[k].Id=(saved.Id+1)%64; Invalid("kit");
        n.KickLog[k].Key=15; Invalid("boss");
        n.KickLog[k].Owner=99; Invalid("owner");
        n.KickLog[k].Fallen=0; Invalid("source target");
        n.KickLog[k].Hit++; Invalid("KO power");
        n.KickLog[k].Charge=100; Invalid("charge");
        n.KickLog[k].At--; Invalid("timing");
        n.KickLog[k].Original=7; Invalid("destination");
        n.KickLog[k].Raw--; Invalid("power");
        n.KickLog[k].To=-7; Invalid("target");
        n.KickLog[k].Unit=0x7fffffff; Invalid("unit");
        n.KickLog[k].Delta++; Invalid("delta");
        n.KickLog[k].Left++; Invalid("clamp");
        n.KickLog[k].Result=B.Outcomes; Invalid("face");
        n.Kicks=false; Check(!n.Valid(s),"kick on old host"); n.Kicks=true;
        var lead=s.Hits[^2];
        int prev=lead.Delta; lead.Delta=0; Check(!n.Valid(s),"fake KO"); lead.Delta=prev;
        Check(n.Valid(s),"kick restored");
    }

    static void CheckKicks(int per)
    {
        Check(per>0 && per<=100000,"kick sample");
        KickTable();
        int all=0,changed=0,stopped=0,moved=0,finished=0,gain=0;
        var seen=new bool[B.Count]; var offices=new int[4]; var faces=new int[7];
        for(int count=2;count<=4;count++) {
            var routes=new NightRoutes(570411);
            int wins=0,priorWins=0,diff=0,one=0,two=0;
            long ticks=0;
            for(int r=0;r<per;r++) {
                uint seed=Seed(570411+r);
                var route=routes.Next();
                Match Play(bool active) => Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,r%6,kicks:active,tunes:false);
                var match=Play(true); var old=Play(false); var same=r<12?Play(true):null;
                var s=match.State; var n=s.Night;
                if(r<5) Check(new Match.NightOdds(s).Trial(44).State.Night.Kicks &&
                    !new Match.NightOdds(old.State).Trial(44).State.Night.Kicks &&
                    !Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,dodges:false).State.Night.Kicks,
                    "negotiated kick forecast");
                int guard=16000,legs=0;
                while(s.Phase!=Phase.Result && --guard>0) {
                    bool flying=n.KickRoll!=0;
                    var first=s.Latest;
                    if(flying) {
                        Check(n.HasKick && n.Flying(s) && KickNote.Knockout(first,n.Pack.Trail[^1],n.Pack) &&
                            s.Actor==first.From && !s.Healing && !s.Double && s.TargetAt-s.PhaseTicks==B.Windup &&
                            s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) &&
                            (legs&(1<<n.Leg))==0 && n.Valid(s),$"sealed kick {seed} {n.Key} {s.Now}");
                        if(r<40) {
                            var copy=Wire.Decode<Frame>(Wire.Encode(s));
                            Check(copy.Night.Valid(copy) && copy.Night.Flying(copy) && copy.Night.KickLog.SequenceEqual(n.KickLog),
                                "join before landing");
                            copy.Actor=(copy.Actor+1)%s.Count;
                            Check(!copy.Night.Valid(copy),"switched shooter");
                        }
                    }
                    match.NextNightBeat(); same?.NextNightBeat();
                    if(same!=null) {
                        var v=same.State;
                        Check(v.Now==s.Now && v.Team==s.Team && v.Enemy==s.Enemy &&
                            v.Night.KickRoll==n.KickRoll && v.Night.KickLog.SequenceEqual(n.KickLog),"replay kick");
                    }
                    var h=s.Latest;
                    Check(flying==(h!=null && h.At==s.Now && B.Is(h.Source-1)),"one landing");
                    if(!flying) continue;
                    var a=n.KickAt(n.Leg);
                    Check(!n.Boss && n.Leg>=4 && n.Leg<=5 && a.Matches(h) &&
                        a.Follows(first,n.Pack.Trail[^2],n.Pack) && !n.HasKick && n.KickRoll==0 &&
                        n.Valid(s),$"kick receipt {seed} {n.Key} {s.Now} id={a.Id} face={a.Result} raw={a.Raw} target={a.To}");
                    if(r<40) {
                        AlterKick(s);
                        var copy=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(copy.Night.Valid(copy) && copy.Night.KickLog.SequenceEqual(n.KickLog),"join after landing");
                        var snap=n.Snapshot(); snap.KickLog[^1].Raw++;
                        Check(n.KickAt(n.Leg).Matches(h),"do not mutate previous hit");
                    }
                    if(a.Charge!=0) gain++;
                    if(a.Original!=a.To) moved++;
                    if(a.Blocked+a.Overflow>0) stopped++;
                    if(s.Phase==Phase.Replay) finished++;
                    if(a.Result==B.Office) offices[a.Id%4]++;
                    all++; legs|=1<<n.Leg;
                    seen[a.Id]=true; faces[a.Result]++;
                }
                Check(guard>0 && n.Valid(s) && n.KickLog.Length==NightCatalog.Bits(legs),$"kick end {seed} seats={count}");
                if(n.KickLog.Length==1) one++;
                if(n.KickLog.Length==2) two++;
                while(old.State.Phase!=Phase.Result && --guard>0) old.NextNightBeat();
                var prev=old.State;
                Check(guard>0 && prev.Night.Valid(prev) && prev.Night.Dodges && !prev.Night.Kicks &&
                    prev.Night.KickLog.Length==0 && prev.Night.KickRoll==0,"0.56 room");
                if(legs==0) Check(s.Team==prev.Team && s.Enemy==prev.Enemy && s.Now==prev.Now &&
                    n.Victories==prev.Night.Victories && n.TriggerCount==prev.Night.TriggerCount,"no kick unchanged");
                if(s.Won) wins++;
                if(prev.Won) priorWins++;
                if(s.Won!=prev.Won) diff++;
                ticks+=s.Now-prev.Now;
            }
            changed+=diff;
            Console.WriteLine($"KICK_RATE {count}p runs={per} any={one+two} twice={two} hits={one+two*2} wins={priorWins}->{wins} changed={diff} ticks={ticks}");
        }
        Check(all>0 && (per<2000 || seen.All(x=>x) && stopped>0 && finished>0 && offices.All(x=>x>0)),
            "kick coverage");
        Console.WriteLine($"KICK_OK hits={all} pairs={seen.Count(x=>x)} landings={string.Join("/",faces)} offices={string.Join("/",offices)} meter={gain} blocked={stopped} moved={moved} finished={finished} swing={changed}");
    }
}
