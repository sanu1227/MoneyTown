using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    static void CheckStunts(int runs)
    {
        Check(runs>=1 && runs<=200000,"stunt sample count");
        int[] counts={4,2,1,1};
        for(int i=0;i<4;i++) {
            Check(Enumerable.Range(0,NightStunt.Faces).Count(v=>NightStunt.Pick(v)==i)==counts[i],"stunt odds");
            Check(NightStunt.Rate(i)==new[]{"50%","25%","12.5%","12.5%"}[i],"printed odds");
        }
        Check(NightStunt.Names.Distinct().Count()==24 && NightStunt.Lines.Distinct().Count()==24 &&
            NightStunt.Local.Distinct().Count()==30,"stunt vocabulary");
        for(int leg=0;leg<6;leg++) Check(NightStunt.Motor.Skip(leg*5).Take(5).OrderBy(v=>v)
            .SequenceEqual(new byte[]{0,1,2,3,4}),"five motors for "+leg);
        var plays=new int[24];
        var signs=new int[90];
        var ranks=new int[4];
        int eligible=0,triggered=0,good=0,down=0,protectedHits=0,tries=0,reads=0,wires=0,mirrored=0;
        var routes=new NightRoutes(34673218);
        foreach(int count in new[]{2,3,4})
        for(int run=0;run<runs;run++) {
            var game=Match.ForNight(Seed(154803+run),Heroes(count),routes.Next(),31)
                .WithTurns(true,run%Shift.Count);
            var s=game.State; var n=s.Night;
            int activated=0;
            while(s.Phase!=Phase.Result) {
                if(run<12) {
                    Check(n.Valid(s),"stunt state on "+n.Key+" "+s.Phase+" "+s.Now+" "+s.Turn.Step);
                    reads++;
                }
                if(s.Phase==Phase.Draw) {
                    if(!n.Boss) eligible++;
                    Check(n.Stunts && n.StuntRoll==0 && n.StuntCount==activated,"reset only this street");
                    if(run==0) Check(new Match.NightOdds(s).Trial(9821u).State.Night.Stunts,"forecast enabled");
                }
                if(s.Between) game.SkipToAction();
                if(n.Mounted(s)) {
                    Check(s.Turn.Kind==Surprise.Normal && !n.Boss && s.Actor>=0 && n.Pack.Gone!=0 &&
                        s.Streak==0 && s.Turn.Gilded==0 && s.Actor==n.StuntBy,"mount condition");
                    Check(n.StuntPower==NightStunt.Base(n.Zone,n.Kits[s.Actor])+NightStunt.Extra(s),"rider stats");
                    Check(s.TargetAt-s.PhaseTicks==NightStunt.Windup+(n.Pack.LastEntry==n.StuntAt?8:0),"timed reveal");
                    if(run<3) {
                        var restored=Wire.Decode<Frame>(Wire.Encode(s));
                        var a=restored.Night;
                        Check(a.Valid(restored) && a.Mounted(restored) && a.StuntPower==n.StuntPower,"resume ride");
                        a.StuntPower++;
                        Check(!a.Valid(restored),"wrong ride power");
                        a.StuntPower=n.StuntPower; a.StuntBy=count;
                        Check(!a.Valid(restored),"invalid rider");
                        a.StuntBy=n.StuntBy; a.ActsSeen^=n.Mask;
                        Check(!a.Valid(restored),"missing road stamp");
                        a.ActsSeen=n.ActsSeen; a.StuntId=24;
                        Check(!a.Valid(restored),"wrong act");
                        a.StuntId=n.StuntId; restored.TargetAt=restored.PhaseTicks+NightStunt.Windup+9;
                        Check(!a.Valid(restored),"extended cue");
                        wires++;
                    }
                    if(n.Leg==3 && NightStunt.Extra(s)>0) mirrored++;
                    tries++;
                }
                game.NextNightBeat();
                var h=s.Latest;
                if(h==null || h.At!=s.Now || !n.Mounted(h)) continue;
                Check(n.Arrived && n.StuntTo==h.To && n.StuntDelta==h.Delta && n.StuntTeam==s.Team &&
                    n.StuntEnemy==(n.Parade>0?n.Pack.Life.Sum():s.Enemy) && n.StuntCharge==s.Charge,"exact ride receipt");
                if(run<3) {
                    var copy=Wire.Decode<Frame>(Wire.Encode(s));
                    Check(copy.Night.Valid(copy) && copy.Night.Arrived,"resume on impact");
                    copy.Night.StuntDelta++;
                    Check(!copy.Night.Valid(copy),"forged receipt");
                }
                activated++;
                int id=n.StuntId,raw=NightStunt.Force[id]*n.StuntPower;
                if(raw>0 && s.Rule==MarketRule.Clinic) raw*=2;
                Check(n.StuntCount==activated && h.Combo==0 && h.Raw==raw &&
                    h.Original==NightStunt.Seat(id,n.StuntBy,count),"card amount and seat");
                if(h.Original!=h.To || h.Blocked!=0) protectedHits++;
                if(h.To<0?h.Delta<0:h.Delta>0) good++;
                if(s.Team==0) down++;
                plays[id]++; signs[n.Zone*3+n.Round]++; triggered++;
                ranks[NightWork.Rank(n.Kits[n.StuntBy])-1]++;
            }
            Check(n.StuntCount==activated,"one stamp per triggered road");
            if(run>=3) continue;
            var old=Match.ForNight(Seed(154803+run),Heroes(count),n.Zones,31).WithTurns(false,0,true,true,false);
            Check(!new Match.NightOdds(old.State).Trial(9821u).State.Night.Stunts,"legacy estimate");
            while(old.State.Phase!=Phase.Result) {
                old.NextNightBeat();
                Check(!old.State.Night.Stunts && old.State.Night.StuntCount==0,"legacy ride");
            }
        }
        Check(tries==triggered,"exactly one reveal per ride");
        if(runs>=60) Check(plays.All(v=>v>0) && signs.All(v=>v>0) && ranks.All(v=>v>0) &&
            protectedHits>0 && down>0 && mirrored>0 && wires>10,"all ride branches");
        Console.WriteLine($"Rides {triggered}/{eligible} friendly result={good} KO={down} redirected/guarded={protectedHits} " +
            $"levels={string.Join('/',ranks)} snapshots={reads} reconnect={wires}");
        for(int i=0;i<6;i++)
            Console.WriteLine($"  {NightStunt.Props[i]} {string.Join('/',plays.Skip(i*4).Take(4))}");
    }
}
