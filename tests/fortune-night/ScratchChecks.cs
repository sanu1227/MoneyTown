using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;
using S=Sillyeok.NightScratch;

internal static partial class NightChecks
{
    static void CheckScratches(int runs)
    {
        var labels=new HashSet<string>();
        int checks=0;
        for(int id=0;id<S.Count;id++) {
            int at=0;
            for(int result=0;result<S.Outcomes;result++) {
                int width=S.Weight(id,result),code=S.Code(id,result);
                Check(width>0 && S.Draw(id,at)==result && S.Draw(id,at+width-1)==result &&
                    S.Is(code) && S.Rule(id,result).Length>0,"ticket boundary");
                labels.Add(S.Outcome(id,result));
                at+=width;
                for(int count=2;count<=4;count++) for(int i=0;i<count;i++) for(int j=0;j<count;j++) {
                    if(i==j) continue;
                    foreach(int turn in new[]{1,2,12}) {
                        S.Apply(id,result,i,j,count,turn,out int to,out int hp,out int gauge);
                        Check((to==-1 || to==i || to==j) && hp!=0 && Math.Abs(hp)<=99 && Math.Abs(gauge)<=99,"valid scratch");
                        switch(result) {
                            case S.Blank: Check(to==i && hp==-count,"unchanged"); break;
                            case S.Left: Check(to==i && hp==-((count+1)/2),"half"); break;
                            case S.Right: Check(to==j && hp==-2*count,"double"); break;
                            case S.Pair:
                                Check(Math.Abs(hp)<=9 && hp*(to<0?-1:1)>0 && gauge>=0,"pair");
                                if(S.Weapon(id)==12) Check((turn%2==0?to==i:to==-1) && Math.Abs(hp)==S.Power(id),"parity");
                                break;
                            case S.Stamp: Check(to==-1 && hp==-2*count,"boss pays"); break;
                            case S.Expired: Check(to==-1 && hp==12 && gauge==-99,"expired"); break;
                            case S.Pass: Check(to==-1 && hp==-99 && gauge==99,"admission"); break;
                            case S.Contract: Check(to==i && hp==-99 && gauge==-99,"contract"); break;
                        }
                        checks++;
                    }
                }
            }
            Check(at==S.Faces && S.Weight(id,S.Left)+S.Weight(id,S.Pair)==495000000 &&
                S.Weight(id,S.Right)+S.Weight(id,S.Pair)==9900000*S.RightChance[S.Dept(id)] &&
                S.Weight(id,S.Stamp)==9000000 && S.Weight(id,S.Expired)==999998 &&
                S.Rate(id,S.Pass)=="0.0000001%" && S.Weight(id,S.Contract)==1,"ticket odds");
        }
        Check(labels.Count==23 && !S.Is(S.Start-1) && !S.Is(S.End+1),"ticket labels");
        Console.WriteLine($"SCRATCH TABLE {S.Count} pairings · {checks} payouts · {labels.Count} outputs");
        int hits=0,flips=0,ends=0,seen=0,order=0,tests=0,skipped=0;
        var pairs=new HashSet<int>();
        for(int count=2;count<=4;count++) for(int i=0;i<runs;i++) {
            uint seed=Seed(6000000+i);
            var route=new NightRoutes(seed).Next();
            var m=Match.ForNight(seed,Heroes(count),route,31).WithTurns(false,i%6);
            var prior=Match.ForNight(seed,Heroes(count),route,31).WithTurns(false,i%6,scratches:false);
            var s=m.State;var n=s.Night;var old=prior.State;
            bool fired=false;
            while(n.Key<=3) {
                bool live=n.ScratchRoll!=0;
                int owner=n.ScratchOwner,mate=n.ScratchMate;
                if(live) {
                    Check(n.Scratching(s) && s.Actor==-1 && !s.Healing && owner!=mate && n.ScratchLog.Length==0 &&
                        s.TargetAt-s.PhaseTicks==S.Windup && n.Valid(s),$"unopened {seed}/{count} {s.Now}");
                    if(i<8) {
                        var copy=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(copy.Night.Valid(copy) && copy.Night.Scratching(copy) && !copy.Night.Scratch.Seen,"unopened copy");
                        copy.Night.ScratchMate=owner;
                        Check(!copy.Night.Valid(copy),"one employee cannot scratch both");
                    }
                }
                m.NextNightBeat();
                var h=s.Latest;
                Check(live==(h!=null && h.At==s.Now && S.Is(h.Source-1)),"ticket timing");
                if(!live) continue;
                var a=n.Scratch;
                Check(!fired && a.Matches(h) && a.Owner==owner && a.Mate==mate && !n.HasScratch &&
                    n.Key==3 && n.Valid(s),$"paid {seed}/{count} {s.Now} result {a.Result} {a.Raw} {a.Delta} {a.Order}");
                if(i<12) {
                    var copy=Wire.Decode<Frame>(Wire.Encode(s));
                    var saved=copy.Night;
                    Check(saved.Valid(copy) && saved.Scratch.Equals(a),"ticket copy");
                    void Bad(string label) {
                        Check(!saved.Valid(copy),"invalid scratch "+label);
                        saved.ScratchLog[0]=a;
                    }
                    saved.ScratchLog[0].Raw++; Bad("amount");
                    saved.ScratchLog[0].Id^=1; Bad("gear");
                    saved.ScratchLog[0].Mate=a.Owner; Bad("seat");
                    saved.ScratchLog[0].At++; Bad("time");
                    saved.ScratchLog[0].Left++; Bad("life");
                    saved.ScratchLog[0].Result=8; Bad("draw");
                    saved.ScratchLog[0].Charge++; Bad("charge");
                    saved.ScratchLog=new[]{a,a};
                    Check(!saved.Valid(copy),"two tickets");
                    saved.ScratchLog=Array.Empty<ScratchNote>();
                    Check(!saved.Valid(copy),"lost ticket");
                }
                fired=true; hits++; order|=1<<a.Order; seen|=1<<a.Result; pairs.Add(a.Id);
            }
            while(old.Night.Key<=3) prior.NextNightBeat();
            Check(!old.Night.Scratches && !old.Night.Scratch.Seen && n.Valid(s),"older campaign");
            if(!fired) {
                Check(s.Now==old.Now && n.Victories==old.Night.Victories && s.Team==old.Team && s.Charge==old.Charge,"unchanged without a ticket");
                skipped++;
            }
            if(n.WinnerAt(3)!=old.Night.WinnerAt(3)) flips++;
            if(i<20 || fired && n.Scratch.Left==0) {
                while(s.Phase!=Phase.Result) m.NextNightBeat();
                Check(n.Valid(s),$"closing log {seed}/{count}");
                if(S.Is(n.Finishes[3].Hit.Source-1)) {
                    Check(n.Finishes[3].From==-1 && n.Finishes[3].Hit.At==n.Scratch.At && n.Scratch.Left==0,"park finisher");
                    ends++;
                }
            }
            tests++;
        }
        Console.WriteLine($"SCRATCH PASS {tests} first bosses · {hits} tickets · {skipped} skipped · {pairs.Count} pairings · {seen:X2} results · {order:X} orders · {ends} finishers · {flips} changed winners");
        if(runs>=10000) Check(ends>0 && seen==63 && pairs.Count==64 && flips>0 && skipped>0,"broad coverage");
    }
}
