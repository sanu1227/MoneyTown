using System;
using System.Linq;
using Sillyeok;
using S=Sillyeok.StreetGoal;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    // Recompute the objective from contacts and the individual HP bars.
    // This never consults the HUD's progress / mission helpers.
    static int GoalCount(NightState n,int balloon,int damage)
    {
        int gone=n.Pack.Gone;
        switch(n.Goal) {
            case S.Balloons: return C.Bits(balloon);
            case S.Circuit:
                int a=(n.Setup&1)==0?3:5;
                return ((gone&a)!=0?1:0)+((gone&(15^a))!=0?1:0);
            case S.Tail: return gone>=32?1:0;
            case S.Meter: return Math.Min(damage,(n.Kits.Length*30+3)/4);
            case S.Bell: return gone>0?1:0;
            default: throw new Exception("not a detour");
        }
    }

    static void CheckDetours(int runs)
    {
        Check(runs>=1 && runs<=10000,"detour sample count");
        int[] expected={50,15,15,10,9,1},buckets=new int[6];
        for(int face=0;face<100;face++) {
            int at=face*10000000,sign=NightDetour.Draw(at);
            buckets[sign]++;
            Check(sign==NightDetour.Draw(at+9999999),"complete bucket");
            for(int i=0;i<=5;i++) Check(NightDetour.Draw(NightDetour.Rehearse(at+9999999,i))==i,"rehearsal range");
        }
        Check(buckets.SequenceEqual(expected) && buckets.SequenceEqual(NightDetour.Percent),"exact weight");
        int rehearsals=0,acts=0,frames=0,gauge=0,refills=0,arrivals=0,reentry=0;
        int[] endings=new int[6],early=new int[6],roads=new int[6],won=new int[6],time=new int[6];
        for(int sign=1;sign<=5;sign++) for(int zone=0;zone<30;zone++) for(int level=0;level<6;level++) {
            int seat=(zone+level)%4;
            var play=PracticeRound.DetourTrial(Seed(37+zone*19+level),seat,zone,sign,1,level);
            var s=play.State;
            var n=s.Night;
            Check(s.Phase==Phase.Draw && n.Valid(s) && n.Detours && n.IsStreetTrial && n.CanReroll &&
                n.Zone==zone && n.Detour==sign && n.Round==2 && n.Wins==2 && n.LastFight &&
                n.Goal==(S)(sign+5) && n.UnitHP(0)>0 && n.Pack.Total==s.Enemy &&
                n.Pack.Count==(sign==3?6:sign<=2?4:3) && C.Bits(n.Pack.InPlay)==(sign<=2?4:3),
                $"rehearse {zone}/{sign}/{level}");
            if(sign==5) Check(n.Pack.Life.All(value=>value==1),"one clean hit rings the bell");
            if(level==0) {
                var odds=new Match.NightOdds(s);
                var trial=odds.Trial(33).State;
                Check(trial.Night.Detour==sign && s.Enemy==trial.Enemy && s.Team==trial.Team &&
                    n.Pack.Life.SequenceEqual(trial.Night.Pack.Life),"forecast opening");
                var forecast=odds.Simulate(8,4);
                Check(forecast.Wins==forecast.Escapes && forecast.Battles==8 && forecast.Trials==8,"one battle forecast");
                gauge++;
            }
            int balloons=0,damage=0,last=-1;
            int start=s.Now,need=sign==1?4:sign==2?2:sign==4?30:1;
            Check(n.StreetNeed==need,"goal threshold");
            while(s.Phase!=Phase.Result) {
                if(s.Picking) play.Stamp(s.Turn.Id,5+seat);
                var p=n.Pack;
                play.Tick(); frames++;
                Check(s.Now-start<10000 && s.Team>=0 && s.Enemy>=0,"time bounds");
                if(s.Latest!=null && last!=s.Latest.At) {
                    var h=s.Latest;
                    var target=p.Trail.Last();
                    acts++; last=h.At;
                    if(h.To<0 && h.Delta<0) {
                        damage-=h.Delta;
                        balloons|=target.Spill|1<<target.To|p.Gone;
                    }
                    if(sign==3 && p.Joined[5]==s.Now) arrivals++;
                }
                if(sign==1) for(int j=0;j<4;j++) if((balloons&1<<j)!=0 && p.Life[j]==n.UnitHP(j)) {
                    balloons^=1<<j;
                    refills++;
                }
                int score=GoalCount(n,balloons,damage);
                bool done=score>=need || p.Total==0;
                Check(done==(s.Enemy==0) && done==n.StreetCleared && n.Progress(p.Gone,n.SignScore)==score,
                    $"objective {zone}/{sign}/{level}/{s.Now} {score}/{need}");
                if(!n.Valid(s)) throw new Exception($"detour frame {zone}/{sign}/{level}/{s.Now} {s.Phase} {s.Turn.Step} hp={s.Enemy} before={n.SignBefore} score={n.SignScore}");
            }
            Check(s.Won==(s.Enemy==0) && n.Rehearsal && n.Key==4*(zone/5)+2 && n.Settled==zone/5,"practice result");
            if(s.Won) {
                endings[sign]++;
                if(n.Pack.Total>0) early[sign]++;
            }
            rehearsals++;
        }
        for(int i=1;i<6;i++) Check(endings[i]>0 && early[i]>0,"valid early exits "+i);

        foreach(int players in new[]{2,3,4}) {
            for(int i=0;i<runs;i++) {
                uint seed=Seed(200300+i);
                var route=new NightRoutes(seed).Next();
                var game=Match.ForNight(seed,Heroes(players),route).WithTurns(false,i%6);
                var s=game.State;var n=s.Night;
                int history=0,start=0;
                while(s.Phase!=Phase.Result) {
                    if(s.Phase==Phase.Draw && n.Round==2) {
                        Check(n.Valid(s) && n.SignAt(n.Leg)==NightDetour.Draw(n.Setup),"arrival roll");
                        history|=n.Detour<<(n.Leg*3);
                        roads[n.Detour]++;
                        start=s.Now;
                        int cached=n.Signs;
                        n.Signs|=7<<(n.Leg*3); Check(!n.Valid(s),"forged sign code");
                        n.Signs=cached^1<<(n.Leg*3); Check(!n.Valid(s),"switched sign");
                        n.Signs=cached;
                        n.SignScore=int.MaxValue; Check(!n.Valid(s),"meter before opening");
                        n.SignScore=0;
                    }
                    Check(n.Signs==history,"reached street history");
                    if(!n.Valid(s)) throw new Exception($"detour history {players}/{i}/{n.Key}/{s.Now} {s.Turn.Step} {n.Goal} {s.Latest?.Source}");
                    if(s.Phase==Phase.Replay && n.Round==2) {
                        won[n.Detour]+=s.Enemy==0?1:0;
                        time[n.Detour]+=s.Now-start;
                        if(i%17==0 && n.Detour!=0) {
                            var copy=Wire.Decode<Frame>(Wire.Encode(s));
                            Check(copy.Night.Valid(copy) && copy.Night.Detour==n.Detour &&
                                copy.Night.StreetCleared==n.StreetCleared,"detour snapshot");
                            reentry++;
                        }
                    }
                    game.NextNightBeat();
                }
                Check(n.Signs==history && n.Valid(s),"surviving road signs");
            }
            var legacy=Match.ForNight(55877,Heroes(players),new NightRoutes(9).Next()).WithTurns(detours:false);
            while(legacy.State.Phase!=Phase.Result) {
                var n=legacy.State.Night;
                Check(n.Signs==0 && n.SignScore==0 && n.SignBefore==0 && n.Goal==C.Goals[n.Enemy],"0.32 roads untouched");
                legacy.NextNightBeat();
            }
        }
        Check(refills>0 && arrivals>0 && gauge==150 && acts>1000,"refills, tails and forecasts");
        Console.WriteLine($"DETOUR_OK rehearsals={rehearsals} frames={frames} hits={acts} refills={refills} tails={arrivals} forecasts={gauge} wire={reentry} runs={3*runs}");
        for(int i=0;i<6;i++) Console.WriteLine($"ROAD {i} rolled={roads[i]} won={won[i]} earlyTrials={early[i]} time={time[i]/20.0/Math.Max(1,roads[i]):F2}");
    }
}
