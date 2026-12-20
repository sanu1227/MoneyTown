using System;
using System.Linq;
using Sillyeok;
using P=Sillyeok.NightParade;
using G=Sillyeok.StreetGoal;

internal static partial class NightChecks
{
    // Independent street rules. Exercise all formations, look at the
    // pre-contact frame as well as the outcome and never replace a bad run.
    // The initial street was already dealt before the regular-drill
    // request was applied. Its outgoing parade affected tape splash.
    static void CheckFirstFloor()
    {
        int unseated=0;
        for(uint i=0;i<128;i++) {
            uint seed=i==0?830664:i*38699;
            int zone=i==0?3:(int)(i%5);
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[0]=zone;
            var publicPlay=new PracticeRound(seed,2,route,1,true);
            var drill=PracticeRound.RegularStreet(seed,2,zone);
            var s=drill.State;
            var n=s.Night;
            Check(n.Valid(s) && n.Drinks && n.Parades && n.Parade==0 && n.Setup<500000000 &&
                n.IsStreetTrial && !n.SingleStreet && n.Zone==zone && !n.Scored &&
                s.Enemy==n.Pack.Life.Sum(),"ordinary first street");
            if(publicPlay.State.Night.Parade!=0) unseated++;
            if(i!=0) continue;
            foreach(var game in new[]{drill,publicPlay}) {
                var f=game.State;
                bool ordinary=game==drill;
                int guard=2400;
                while(--guard>0) {
                    if(f.Picking) game.Stamp(f.Turn.Id,5+f.Turn.Number%4);
                    game.Tick();
                    var h=f.Latest;
                    if(h==null || h.At!=f.Now || h.From!=3 || h.Tape==0) continue;
                    int spread=NightCatalog.Bits(f.Night.Pack.Trail.Last().Spill);
                    Check(f.Night.Parade==(ordinary?0:3) && f.Night.FizzLog.Length==0 && h.Raw==2 &&
                        NightTape.Change(h.Tape,h.Raw,h.Original)==-3 && h.Delta==(ordinary?-1:-2) &&
                        spread==(ordinary?0:1) && f.Night.Valid(f),"tape split on opening formation");
                    break;
                }
                Check(guard>0,"landed tape");
            }
        }
        Check(unseated>0 && unseated<128,"both parade and ordinary deals");
        Console.WriteLine($"FIRST_DRILL_OK starts=128 swapped={unseated} tape=-1 parade=-2");
    }

    static void CheckParades(int per)
    {
        CheckFirstFloor();
        Check(per>=1 && per<=25000,"parade runs");
        int[] ends={50,62,74,84,92,99,100},needs={0,3,6,4,3,2,1};
        for(int i=0;i<100;i++) {
            int k=Array.FindIndex(ends,x=>i<x);
            Check(P.Draw(i*10000000)==k && P.Draw((i+1)*10000000-1)==k,"parade buckets "+i);
            if(k>0) Check(P.Draw(P.Rehearse(i*10000000+99,k))==k,"trial setup");
        }
        for(int i=0;i<7;i++) Check(P.Percent[i]==ends[i]-(i==0?0:ends[i-1]),"percent");
        Check(Enum.GetValues<G>().Length==NightCatalog.StreetNames.Length &&
            NightCatalog.Orders.Length==NightCatalog.StreetNames.Length,"mission names");
        int snapshots=0,bumps=0,mass=0,foeHeal=0,reverse=0,self=0,repeat=0,muted=0,saved=0,miss=0;
        int photos=0,contacts=0,forecast=0,ignored=0,changed=0,guarded=0;
        int[] wins=new int[7],escaped=new int[7],draws=new int[7];
        for(int sign=1;sign<=6;sign++) for(int zone=0;zone<30;zone++) for(int level=0;level<6;level++) {
            int me=(zone+level)%4;
            var play=PracticeRound.ParadeTrial(Seed(73501+sign*2073+zone*9+level),me,zone,sign,31,level);
            var s=play.State;
            var n=s.Night;
            var p=n.Pack;
            string title=$"{zone}/{sign}/{level}";
            Check(s.Phase==Phase.Draw && n.Valid(s) && n.Parades && n.SingleStreet && n.LastFight &&
                !n.Scored && n.Zone==zone && n.Round==0 && n.Wins==0 && n.Detour==0 && n.Booth==0 &&
                n.Goal==(G)(sign+15) && n.Parade==sign && n.FloatAt(n.Leg)==sign && n.CanReroll &&
                n.StreetNeed==needs[sign] && s.Enemy==p.Life.Sum() && s.Team==s.MaxTeam &&
                n.Front==n.Units && n.Units==(sign==1 || sign==2 || sign==4?3:4),"setup "+title);
            foreach(var f in s.Players) Check(StreetMap.Clear(n,f.X,f.Y),"starting lane "+title);
            for(int i=0;i<n.Front;i++) {
                StreetMap.Position(n,i,out int x,out int y);
                Check(StreetMap.Contains(n.Zone,x,y),"footing "+title);
            }
            if(level==0) {
                var odds=new Match.NightOdds(s);
                var trial=odds.Trial(78).State;
                Check(trial.Night.Parades && trial.Night.Parade==sign && trial.Night.Goal==n.Goal &&
                    trial.Night.Floats==n.Floats && trial.Team==s.Team && trial.Enemy==s.Enemy &&
                    trial.Night.Pack.Life.SequenceEqual(p.Life),"copy forecast "+title);
                var result=odds.Simulate(8,4);
                Check(result.Wins==result.Escapes && result.Battles==8 && result.Trials==8,"single forecast "+title);
                forecast++;
                int flags=n.Floats;
                n.Floats=flags^(1<<(3*n.Leg)); Check(!n.Valid(s),"wrong sign");
                n.Floats=flags|1<<19; Check(!n.Valid(s),"unknown route bits");
                n.Floats=flags;
                n.Parades=false; Check(!n.Valid(s),"missing rule"); n.Parades=true;
                n.Bonuses=false; Check(!n.Valid(s),"missing predecessor"); n.Bonuses=true;
                Check(n.Valid(s),"restored opening");
            }
            int holder=-1,score=0,previous=0,raw=0,start=s.Now;
            while(s.Phase!=Phase.Result) {
                if(s.Picking) play.Stamp(s.Turn.Id,5+me);
                int team=s.Team,foe=s.Enemy;
                int alive=p.InPlay;
                play.Tick();
                Check(s.Now-start<12000,"stalled "+title);
                var h=s.Latest;
                if(h==null || h.At!=s.Now) continue;
                contacts++;
                Check(n.Valid(s),"real parade contact "+title+" "+s.Now);
                var line=p.Trail.Last();
                int amount=Math.Abs(h.Delta);
                bool dealt=h.To<0 && h.Delta<0;
                bool count=h.Cause!=Technique.Overtime && h.Delta!=0 && s.Team>0;
                if(!count) {
                    if(h.Delta==0) muted++;
                    if(s.Team==0 && h.Blunder) miss++;
                } else {
                    switch(sign) {
                    case 1:
                        if(dealt && h.From>=0) {
                            if(h.From==holder) repeat++;
                            else { holder=h.From; score++; }
                        }
                        break;
                    case 2:
                        score=Math.Min(6,score+(h.Delta>0?3:dealt?1:0));
                        if(h.Delta>0 && h.To<0) foeHeal++;
                        break;
                    case 3:
                        if(dealt) {
                            int available=alive&~(1<<line.To),hit=0;
                            if(h.From>=0 && (h.Double || h.Partner>=0)) {
                                hit=available;
                                if((hit&(hit-1))!=0) mass++;
                            } else if(available!=0) {
                                int pos=line.To;
                                do pos=(pos+1)%4; while((available&(1<<pos))==0);
                                hit=1<<pos;
                                bumps++;
                            }
                            Check(line.Spill==hit,"next standing car "+title);
                        }
                        break;
                    case 4:
                        score=Math.Min(3,Math.Max(score,h.Order+1));
                        break;
                    case 5:
                        if(Math.Abs(previous)==amount) {
                            if(previous!=h.Delta) reverse++;
                            score=2;
                        } else score=1;
                        previous=h.Delta;
                        break;
                    case 6:
                        if(h.From>=0 && (h.To<0?h.Delta>0:h.Delta<0)) {
                            score=1;
                            if(h.From==h.To) self++;
                        }
                        break;
                    }
                }
                if(sign==3) score=p.Life.Count(x=>x==0);
                Check(n.SignBefore==raw && n.Progress(p.Gone,n.SignScore)==score,"counter "+title);
                if(sign==1) Check(P.Holder(n.SignScore)==holder,"baton");
                if(n.SignScore==raw && !count) ignored++;
                if(n.SignScore!=raw) changed++;
                raw=n.SignScore;
                n.SignScore=257; Check(!n.Valid(s),"oversized score"); n.SignScore=raw;
                if(sign!=3 && raw!=n.SignBefore) {
                    n.SignScore=n.SignBefore; Check(!n.Valid(s),"reverted change"); n.SignScore=raw;
                    guarded++;
                }
                int total=p.Life.Sum();
                bool cleared=total==0 || score>=needs[sign];
                Check(n.StreetCleared==cleared && s.Enemy==(cleared?0:total) && !(cleared && s.Team==0),"winner "+title);
                if(h.Cause==Technique.Overtime) continue;
                var before=new HitBeat(s,h.At+HitBeat.Flight-1);
                var after=new HitBeat(s,h.At+HitBeat.Flight);
                Check(!before.Landed && before.Enemy==foe && before.Team==team &&
                    after.Landed && after.Team==s.Team && after.Enemy==s.Enemy,"hp during flight "+title+" "+s.Now);
                photos++;
                if(cleared && total>0) {
                    var row=NightFinish.Read(s);
                    Check(row.Escaped && row.Score==needs[sign] && row.Prior<row.Score &&
                        row.PoolBefore==(h.To<0?foe:team+h.Aid),"objective receipt "+title);
                    saved+=total;
                }
            }
            Check(n.Valid(s) && n.Finishes.Length==0 && !n.Scored,"trial cannot pay "+title);
            if(s.Won) { wins[sign]++; if(p.Total>0) escaped[sign]++; }
        }
        for(int sign=1;sign<=6;sign++) Check(wins[sign]>0 && (sign==3?escaped[sign]==0:escaped[sign]>0),"pass "+sign);
        Check(bumps>0 && mass>0 && foeHeal>0 && reverse>0 && self>0 && repeat>0 && muted>0 &&
            saved>0 && guarded>0 && changed>0 && ignored>0,"edge cases");
        var fatal=new Impact { From=0,To=1,Delta=-1,Order=2 };
        Check(P.Next(G.Misfire,0,fatal,false)==0 && P.Next(G.Drums,1,fatal,false)==1 &&
            P.Next(G.Wave,2,fatal,false)==2,"last HP has priority");
        Console.WriteLine($"PARADE_TRIALS_OK maps=180 shifts=1080 odds={forecast} contacts={contacts} frames={photos} checks={guarded} wins={string.Join("/",wins)} escaped={string.Join("/",escaped)}");
        Console.WriteLine($"PARADE_EVENTS_OK repeat={repeat} heal={foeHeal} car={bumps} splash={mass} reverse={reverse} self={self} muted={muted} fatal={miss} escapedHP={saved}");
        for(int count=2;count<=4;count++) {
            var route=new NightRoutes(Seed(65377+count));
            for(int r=0;r<per;r++) {
                var path=route.Next();
                uint seed=Seed(90_000+count*67000+r);
                bool enabled=r%5!=0;
                var match=Match.ForNight(seed,Heroes(count),path,31).WithTurns(true,r%6,parades:enabled);
                var s=match.State;
                var n=s.Night;
                int seen=0;
                while(s.Phase!=Phase.Result) {
                    if(s.Phase==Phase.Draw && n.Round==0) {
                        int expected=enabled?Array.FindIndex(ends,x=>n.Setup/10000000<x):0;
                        seen|=expected<<(3*n.Leg);
                        Check(n.Parades==enabled && n.Parade==expected && n.Floats==seen &&
                            n.Goal==(expected>0?(G)(15+expected):NightCatalog.Goals[n.Enemy]),"route flag");
                        if(r<5) Check(new Match.NightOdds(s).Trial(45).State.Night.Floats==seen,"live odds");
                        if(enabled) draws[expected]++;
                    }
                    match.NextNightBeat();
                    if(r<24 && n.Round==0 && s.Latest?.At==s.Now) {
                        var copy=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(copy.Night.Valid(copy) && copy.Night.Floats==seen && copy.Night.SignScore==n.SignScore &&
                            copy.Night.SignBefore==n.SignBefore && copy.Night.Booths,"rejoin");
                        snapshots++;
                    }
                }
                Check(n.Valid(s) && n.Floats==seen && n.Bonuses && n.Booths && n.Detours,"final parade route");
            }
        }
        Check(per<50 || draws.All(x=>x>0),"all floats drawn");
        Console.WriteLine($"PARADE_ROOMS_OK trips={per*3} wire={snapshots} draws={string.Join("/",draws)}");
    }
}
