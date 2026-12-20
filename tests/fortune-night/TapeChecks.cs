using System;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;
using T=Sillyeok.NightTape;

internal static partial class NightChecks
{
    // A short scene only requires a seed, venue, turn and performer. Prefer a
    // clean change on a single target so the arithmetic can be read on screen.
    static void CastTapes()
    {
        int[] grade=new int[T.Clips];
        string[] picks=new string[T.Clips];
        for(uint i=0;i<16000;i++) {
            uint seed=830211+i;
            int zone=(int)(i%10);
            var p=PracticeRound.StreetTrial(seed,0,zone,1,true);
            var s=p.State;
            var n=s.Night;
            int opened=-1,id=-1;
            while(s.Phase!=Phase.Result) {
                if(s.Picking && id!=s.Turn.Id) {
                    id=s.Turn.Id; opened=s.Now; p.Stamp(id,5+id%4);
                }
                p.Tick();
                if(opened<0 || s.Turn.Step!=TurnStep.Landing && s.Phase!=Phase.Replay) continue;
                if(s.Turn.Kind!=Surprise.Normal || s.Turn.Gilded!=0) { opened=-1;continue; }
                var list=s.Hits.Where(h=>h.Tape!=0 && h.At>opened).ToArray();
                foreach(var h in list) {
                    int code=T.Id(h.Tape),r=T.Outcome(T.Read(h.Tape)),clip=T.Clip(code,r);
                    int add=T.Change(h.Tape,h.Raw,h.Original),sum=h.Raw+add;
                    if(h.Delta!=sum || h.To!=h.Original || h.Aid!=0 || h.Blocked!=0 ||
                        h.Overflow!=0 || n.Pack.Trail[s.Hits.IndexOf(h)].Spill!=0) continue;
                    bool flip=sum*h.Raw<0;
                    bool fixEnemyHeal=code==4 && r==1 && h.To<0 && h.Raw>0 && sum<0;
                    bool enemy=code==1 && r==1 || code==2 && r==0 || code==5 && r==1 ||
                        code==8 && r==0 || code==10 && r==2 || code==12 && r==0 || code==13 && r==1 ||
                        code==14 && r==2 || code==15 && r==0;
                    int score=100+(fixEnemyHeal?500:0)+(enemy && h.To<0?220:0)+
                        Math.Abs(h.Delta)+(h==s.Latest?60:0)+(list.Length==1?50:0)+
                        (h.From==code%4?32:0)+(h.To>=0 && h.From!=h.To?14:0)+
                        (T.Low(T.Read(h.Tape))?55:0)+(flip?38:0)+(n.StuntRoll==0?25:0)+
                        (sum==0?(r==1?36:-50):0)+(zone==clip%10?29:0);
                    if(score<=grade[clip]) continue;
                    grade[clip]=score;
                    picks[clip]=$"new Stop({seed},{zone},{id},{h.From}), // {T.Names[code]} {T.Results[r]} | {h.Raw} {add:+0;-0} = {sum} to {h.To}";
                }
                opened=-1;
            }
        }
        for(int i=0;i<picks.Length;i++) Console.WriteLine(picks[i]??"Missing tape "+i);
        Check(picks.All(s=>s!=null),"all tape cast");
    }

    // Recast the live HUD probes when the pool of ordinary tickets changes.
    // The public cinema deliberately keeps its own historical rules and seeds.
    static void CastTapeActions()
    {
        int[] codes={0,3,7,5,3},faces={0,1,2,0,2},delta={-1,0,8,1,-16};
        int[] counts=new int[codes.Length];
        for(uint i=0;i<72000 && counts.Min()<2;i++) {
            uint seed=830211+i;
            int zone=(int)(i%10);
            var p=PracticeRound.StreetTrial(seed,2,zone,1,true);
            var s=p.State;
            ulong seen=0;
            while(s.Phase!=Phase.Result) {
                if(s.Picking) p.Stamp(s.Turn.Id,5+s.Turn.Number%4);
                p.Tick();
                var h=s.Latest;
                if(h==null || h.Tape==0 || s.Now-h.At!=4) continue;
                int code=T.Id(h.Tape);
                ulong bit=1UL<<(code*4+h.From);
                if((seen&bit)!=0) continue;
                seen|=bit;
                if(h.To!=h.Original || h.Delta!=h.Raw+T.Change(h.Tape,h.Raw,h.Original) ||
                   h.Aid!=0 || h.Blocked!=0 || s.Turn.Kind!=Surprise.Normal) continue;
                int roll=T.Read(h.Tape);
                for(int j=0;j<codes.Length;j++) {
                    if((j==0 || j==2) && zone>=5) continue; // The weapon opens on the first leg.
                    if(counts[j]>=2 || codes[j]!=code || T.Outcome(roll)!=faces[j] || h.Delta!=delta[j] ||
                       T.Low(roll)!=(j==3) || (h.Raw*h.Delta<0)!=(j==0 || j==2 || j==3)) continue;
                    counts[j]++;
                    Console.WriteLine($"probe {j}: {seed} zone {zone} actor {h.From}, turn {s.Turn.Number} {h.Raw} -> {h.Delta}");
                }
            }
        }
        Check(counts.Min()>0,"live tape probes");
    }

    static void TapeChecks(int runs)
    {
        if(runs<1 || runs>100000) throw new ArgumentOutOfRangeException(nameof(runs));
        Check(T.Names.Length==16 && T.Names.Distinct().Count()==16,"tape titles");
        int[] paths=new int[16],outcomes=new int[3];
        int combinations=0,contacts=0,flips=0,blank=0,low=0,clones=0,afterForm=0;
        int[,] weights={{12,4,0},{14,2,0},{8,6,2},{10,5,1}};
        for(int w=0;w<16;w++) for(int family=0;family<16;family++) {
            var k=new NightKit { Items=Enumerable.Repeat(-1,C.Slots).ToArray() };
            k.Items[1]=w*14+1;
            k.Items[2]=family*14+3;
            int code=T.Recipe(k,2);
            Check((code<0)==(k.Form>=0),"no tape on matched skill");
            if(code<0) continue;
            Check(code==4*NightWork.Department(w)+NightWork.Department(family),"tape departments");
            paths[code]++;
        }
        Check(paths.All(p=>p>0) && paths.Sum()==224,"all mismatched family pairs");
        for(int code=0;code<16;code++) {
            int[] seen=new int[3];
            for(int face=0;face<16;face++) {
                int result=T.Pick(code,face);
                seen[result]++;
                foreach(bool emergency in new[]{false,true}) foreach(int slot in new[]{2,3}) {
                    bool boost=emergency && code%4==1 && result==0;
                    int mark=T.Mark(slot,result,boost),id=T.Encode(code,mark);
                    Check(T.Read(id)==mark && T.Id(id)==code && T.Slot(mark)==slot && T.ValidMark(code,mark) &&
                        T.Outcome(mark)==result && T.Low(mark)==boost,"tape serialization");
                    foreach(int target in new[]{-1,0,1}) foreach(int raw in new[]{-8,-3,-1,1,3,8}) {
                        int power=(code%4) switch {
                            0=>result==0?3:5, 1=>result==0?(boost?5:2):3,
                            2=>result==0?2:result==1?4:8, _=>result==2?12:Math.Abs(raw)
                        };
                        int direction=(code/4) switch {0=>-1,1=>1,2=>Math.Sign(raw),_=>target<0?-1:1};
                        Check(T.Change(id,raw,target)==power*direction*(result==1?-1:1),"tape sign");
                        combinations++;
                    }
                }
            }
            for(int r=0;r<3;r++) Check(seen[r]==weights[code%4,r] && seen[r]==T.Weight(code,r),"roll weights");
            Check(!T.ValidMark(code,0) && !T.ValidMark(code,15),"unused or bad tape");
        }

        Array.Clear(paths);
        for(int count=2;count<=4;count++) {
            var routes=new NightRoutes((uint)(816+count));
            for(int j=0;j<runs;j++) {
                var match=Match.ForNight(Seed(j+7127*count),Heroes(count),routes.Next(),31)
                    .WithTurns(j%2==0,j%6,party:j%9==7,waiver:j%9==8);
                var s=match.State;
                var n=s.Night;
                int[] history=new int[count];
                for(int i=0;s.Phase!=Phase.Result;i++) {
                    if(i>12000) throw new Exception("tape run did not settle");
                    if(s.Phase==Phase.Draw) {
                        Check(n.Valid(s),"invalid tape between fights");
                        if(i==0 && j<9) {
                            var p=new Match.NightOdds(s).Trial(19).State;
                            Check(p.Night.Taped && n.Kits.Zip(p.Night.Kits,(a,b)=>a.TapeLog==b.TapeLog).All(x=>x),
                                "forecast uses current tape rules");
                        }
                    }
                    int hp=s.Team;
                    match.NextNightBeat();
                    var h=s.Latest;
                    if(h==null || h.At!=s.Now || h.Tape==0) continue;
                    var k=n.Kits[h.From];
                    int mark=T.Read(h.Tape),code=T.Id(h.Tape);
                    Check(n.Valid(s) && h.Order==0 && h.Combo==0 && s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) &&
                        !n.Mounted(h) && h.Partner<0 && h.Cause==Technique.Basic && k.Form<0,"contact order");
                    Check(code==T.Recipe(k,T.Slot(mark)) && T.Entry(k,n.Leg)==mark &&
                        T.Low(mark)==(code%4==1 && T.Outcome(mark)==0 && hp*2<=s.MaxTeam),"actual recipe");
                    Check((history[h.From]&(15<<(4*n.Leg)))==0,"second activation in a leg");
                    history[h.From]|=mark<<(4*n.Leg);
                    int total=h.Raw+T.Change(h.Tape,h.Raw,h.Original);
                    if(total==0) blank++;
                    else if(Math.Sign(total)!=Math.Sign(h.Raw)) flips++;
                    if(T.Low(mark)) low++;
                    paths[code]++;
                    outcomes[T.Outcome(mark)]++;
                    contacts++;
                    if(j<3) {
                        var copy=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(copy.Night.Valid(copy) && copy.Latest.Tape==h.Tape,"tape wire");
                        copy.Latest.Tape=1+h.Tape;
                        Check(!copy.Night.Valid(copy),"altered tape");
                        copy.Latest.Tape=h.Tape;
                        copy.Night.Kits[h.From].TapeLog|=15<<(4*n.Leg);
                        Check(!copy.Night.Valid(copy),"altered tape record");
                        copy.Night.Kits[h.From].TapeLog=k.TapeLog;
                        copy.Night.Taped=false;
                        Check(!copy.Night.Valid(copy),"legacy with tape");
                        clones++;
                    }
                }
                Check(n.Valid(s) && history.SequenceEqual(n.Kits.Select(k=>k.TapeLog)),"no unseen tape");
                afterForm+=n.Kits.Count(k=>k.TapeLog!=0 && k.Form>=0);
            }
        }
        if(runs>=36) Check(paths.All(x=>x>0) && outcomes.All(x=>x>0) &&
            flips>0 && blank>0 && low>0 && afterForm>0 && clones>0,"sample coverage");
        Console.WriteLine($"Tape · {combinations} rolls, {contacts} contacts, results {string.Join("/",outcomes)}, "+
            $"flips {flips}, cancelled {blank}, emergency {low}, replaced by form {afterForm}, wire {clones}");
    }
}
