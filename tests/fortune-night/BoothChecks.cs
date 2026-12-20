using System;
using System.Linq;
using Sillyeok;
using S=Sillyeok.StreetGoal;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    // Rebuild each attraction from actual contacts and defeated enemies.
    // Do not use progression functions to decide if the independent game won.
    static void CheckBooths(int per)
    {
        for(int i=0;i<10;i++) {
            int code=i<5?0:i-4;
            Check(NightBooth.Draw(i*100000000)==code &&
                NightBooth.Draw((i+1)*100000000-1)==code,"ten equal setup buckets");
            if(i>=5) Check(NightBooth.Draw(NightBooth.Rehearse(99428810,code))==code,"real setup");
        }
        int frames=0,contacts=0,wires=0,rolls=0,redirects=0,moved=0,overflow=0,head=0,
            backwards=0,heals=0,revived=0,unchanged=0,both=0,finishes=0;
        int[] wins=new int[6],fast=new int[6],byHits=new int[6],byTime=new int[6];
        for(int sign=1;sign<=5;sign++) for(int zone=0;zone<30;zone++) for(int level=0;level<6;level++) {
            int seat=(zone+level)%4;
            uint seed=Seed(379+zone*351+level*17+sign*5000);
            var play=PracticeRound.BoothTrial(seed,seat,zone,sign,1,level);
            var s=play.State;
            var n=s.Night;
            Check(s.Phase==Phase.Draw && n.Valid(s) && n.Booths && n.Detours && n.SingleStreet && n.CanReroll &&
                n.Zone==zone && n.Booth==sign && n.Round==1 && n.Wins==1 && n.LastFight && !n.Scored &&
                n.Goal==(S)(sign+10) && n.UnitHP(0)>0 && n.Pack.Total==s.Enemy && n.StallAt(n.Leg)==sign &&
                n.Units==(sign==2 || sign==3?3:4) && n.Pack.InPlay==(1<<n.Units)-1 && n.Detour==0 &&
                (level==0 || n.OnDuty && n.Band.Unit<n.Front),$"open booth {zone}/{sign}/{level}");
            if(level==0) {
                var odds=new Match.NightOdds(s);
                var fresh=odds.Trial(12).State;
                Check(fresh.Night.Booth==sign && fresh.Team==s.Team && s.Enemy==fresh.Enemy &&
                    fresh.Night.Pack.Life.SequenceEqual(n.Pack.Life),"forecast carries same public attraction");
                var f=odds.Simulate(8,4);
                Check(f.Wins==f.Escapes && f.Battles==8 && f.Trials==8,"one booth forecast");
            }
            int claw=n.Setup%4,faces=n.Setup%6+1,darts=0,bowling=0,rope=0;
            int last=-1,start=s.Now,prior=0;
            bool clear=false;
            var p=n.Pack;
            while(s.Phase!=Phase.Result) {
                if(s.Picking) play.Stamp(s.Turn.Id,5+seat);
                play.Tick(); frames++;
                Check(s.Now-start<10000 && s.Team>=0 && s.Enemy>=0,"booth timed out");
                if(s.Latest!=null && last!=s.Latest.At) {
                    var h=s.Latest;
                    var c=p.Trail.Last();
                    contacts++; byHits[sign]++; last=h.At;
                    Check(n.SignBefore==prior,"previous score until landing");
                    prior=n.SignScore;
                    if(h.Cause!=Technique.Overtime) {
                        if(h.To<0 && h.Delta<0) {
                            int mask=(1<<c.To)|c.Spill;
                            if(sign==1) {
                                if((mask&(1<<claw))!=0) {
                                    clear=true;
                                    var flight=new HitBeat(s,last+HitBeat.Flight-1);
                                    var impact=new HitBeat(s,last+HitBeat.Flight);
                                    Check(flight.Prize==-1 && !flight.Lifted && impact.Prize==claw &&
                                        impact.Lifted==(c.To==claw) && impact.Thrown==(c.To!=claw),"picked up correct toy");
                                    if(c.To!=claw) redirects++;
                                }
                                else {
                                    do claw=(claw+1)%4; while(p.Life[claw]==0 && p.Total>0);
                                    moved++;
                                }
                            }
                            if(sign==2) {
                                faces^=mask;
                                clear=faces==0 || faces==7;
                                if(c.Spill!=0) both++;
                            }
                            if(sign==3) {
                                bool ascend=true;
                                if(darts-h.Delta>7) overflow++;
                                for(int j=0;j< -h.Delta;j++) {
                                    if(darts==7) ascend=false;
                                    if(darts==0) ascend=true;
                                    darts+=ascend?1:-1;
                                }
                                clear=darts==7;
                            }
                            if(sign==4) {
                                int down=p.Down.Count(x=>x==last);
                                bowling=Math.Max(bowling,Math.Min(2,down));
                                int lead=n.Setup%4;
                                for(int j=0;j<4 && p.Down[lead]>=0 && p.Down[lead]<last;j++) lead=(lead+1)%4;
                                if(c.To==lead) {
                                    int expected=0;
                                    for(int j=0;j<p.Count;j++) if(j!=c.To && (p.Down[j]<0 || p.Down[j]==last)) expected|=1<<j;
                                    Check(c.Spill==expected,"head pin spills once");
                                    if(c.Spill!=0) head++;
                                }
                                clear=bowling==2;
                            }
                        }
                        if(sign==5) {
                            if(h.Delta==0) unchanged++;
                            else if(h.To<0?h.Delta<0:h.Delta>0) {
                                if(rope<0) revived++;
                                rope++;
                                if(h.To>=0) heals++;
                            } else { rope=Math.Max(-2,rope-1); backwards++; }
                            clear=rope==2;
                            if(clear && h.To>=0) finishes++;
                        }
                    }
                    if(level==0) {
                        int save=n.SignScore;
                        n.SignScore=32;
                        Check(!n.Valid(s),"oversize score");
                        n.SignScore=save;
                        if(n.SignScore!=0) {
                            n.SignScore=0;
                            Check(!n.Valid(s),"lost score");
                            n.SignScore=save;
                        }
                    }
                }
                bool timeout=s.Latest?.Cause==Technique.Overtime;
                if(!timeout) switch(sign) {
                    case 1: Check(n.ClawSlot(p.Gone,n.SignScore)==(clear?-1:claw),"claw location"); break;
                    case 2: Check(n.FlipFaces(n.SignScore)==faces,"faces and splash"); break;
                    case 3: Check(n.SignScore==darts,"reflected dart"); break;
                    case 4: Check(n.SignScore==bowling,"pin count"); break;
                    case 5: Check(n.SignScore==rope,"real change only"); break;
                }
                Check((clear || p.Total==0)==(s.Enemy==0) && s.Enemy==(clear?0:p.Total),"correct early exit");
                if(!n.Valid(s)) throw new Exception($"booth frame {zone}/{sign}/{level}/{s.Now} {s.Phase} hp={s.Enemy} before={n.SignBefore} score={n.SignScore}");
            }
            Check(s.Won==(s.Enemy==0) && n.IsStreetTrial && n.Key==4*(zone/5)+1 && n.Settled==zone/5,"one street result");
            if(s.Won) { wins[sign]++; if(p.Total>0) fast[sign]++; }
            byTime[sign]+=s.Now-start;
        }
        for(int i=1;i<=5;i++) Check(wins[i]>0 && fast[i]>0,"early win "+i);
        Check(moved>0 && redirects>0 && overflow>0 && both>0 && head>0 && backwards>0 && heals>0 &&
            revived>0 && unchanged>0,"tested unusual outcomes");

        int[] frequencies=new int[6],completed=new int[6],seconds=new int[6];
        int[] results=new int[2],bossWins=new int[2];
        int reached=0;
        for(int count=2;count<=4;count++) {
            var route=new NightRoutes(Seed(22134+count));
            for(int r=0;r<per;r++) {
                uint seed=Seed(900000+count*74000+r);
                var zones=route.Next();
                for(int current=0;current<2;current++) {
                    var game=Match.ForNight(seed,Heroes(count),zones).WithTurns(true,r%6,booths:current!=0);
                    var s=game.State;
                    var n=s.Night;
                    int seen=0,start=0;
                    while(s.Phase!=Phase.Result) {
                        if(s.Phase==Phase.Draw) {
                            if(n.Round==1) {
                                if(current==0) {
                                    Check(!n.Booths && n.Stalls==0 && n.Booth==0 && n.Goal==C.Goals[n.Enemy],"0.41 layout");
                                    if(r<10) Check(!new Match.NightOdds(s).Trial(55).State.Night.Booths,"0.41 odds");
                                } else {
                                    int id=Math.Max(0,n.Setup/100000000-4);
                                    Check(n.Booths && n.Booth==id && n.Valid(s),"booth arrived");
                                    frequencies[id]++; reached++; start=s.Now;
                                    seen|=id<<(n.Leg*3);
                                    if(id!=0 && r<64) {
                                        int original=n.Stalls;
                                        n.Stalls|=7<<(3*n.Leg); Check(!n.Valid(s),"bad code");
                                        n.Stalls=original^(1<<(3*n.Leg)); Check(!n.Valid(s),"different booth");
                                        n.Stalls=original;
                                        n.Booths=false; Check(!n.Valid(s),"old game has no booths");
                                        n.Booths=true;
                                    }
                                }
                            }
                            if(current==1) Check(n.Stalls==seen && n.Valid(s),"history and armbands");
                        }
                        if(s.Phase==Phase.Replay && n.Round==1 && current==1) {
                            completed[n.Booth]+=s.Enemy==0?1:0;
                            seconds[n.Booth]+=s.Now-start;
                        }
                        if(s.Phase==Phase.Replay && n.Boss && s.Enemy==0) bossWins[current]++;
                        game.NextNightBeat();
                        if(n.Booth>0 && n.SignScore!=n.SignBefore && s.Now==s.Latest?.At && r<25) {
                            var snapshot=Wire.Decode<Frame>(Wire.Encode(s));
                            Check(snapshot.Night.Valid(snapshot) && snapshot.Night.Stalls==seen &&
                                snapshot.Night.SignScore==n.SignScore && snapshot.Night.SignBefore==n.SignBefore &&
                                snapshot.Night.Pack.Life.SequenceEqual(n.Pack.Life),"arrival after impact");
                            wires++;
                        }
                    }
                    if(s.Won) results[current]++;
                    Check(n.Valid(s) && n.Stalls==seen && n.Ribbons,"preserve history and gift finale");
                    rolls++;
                }
            }
        }
        Check(per<30 || frequencies.All(x=>x>0) && wires>0,"each booth seen");
        Console.WriteLine($"BOOTH_OK 900 games, {frames} frames, {contacts} hits, {wires} reconnects · {rolls} normal+legacy, {reached} rolls · boss {string.Join('/',bossWins)} home {string.Join('/',results)}");
        Console.WriteLine($"claw {moved} splash {redirects} flips {both} reflected {overflow} head {head} against {backwards} healed {heals} wins by heal {finishes} rallied {revived} zero {unchanged}");
        for(int i=0;i<=5;i++) if(frequencies[i]>0) Console.WriteLine($"booth {i} trial won {wins[i]} early {fast[i]} hits {byHits[i]} ticks {byTime[i]} · {completed[i]}/{frequencies[i]} · {seconds[i]/(double)frequencies[i]/Frame.Rate:0.0}s");
    }
}
