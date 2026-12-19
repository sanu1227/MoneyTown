using System;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    // Check the visible street goals separately from the final escape rate.
    static void CheckPacks()
    {
        int kills=0, splashes=0, escapes=0, contacts=0, moves=0, samples=0;
        var rules=new int[5]; var times=new int[5]; var groups=new int[5];
        var reached=new bool[120];
        var styles=new bool[120];
        int chain=0,mixed=0,uses=0,visitors=0;
        foreach(int count in new[]{2,3,4}) {
            var routes=new NightRoutes((uint)count+43);
            for(int run=1;run<=60;run++) {
                var game=Match.ForNight(Seed(run),Heroes(count),routes.Next());
                var s=game.State;
                var n=s.Night;
                int start=0;
                while(s.Phase!=Phase.Result) {
                    if(s.Phase==Phase.Draw) {
                        start=s.Now; chain=0;
                        if(n.Boss) Check(n.Pack.Count==0 && n.Pack.Trail.Count==0,"boss formation");
                        else {
                            Check(n.Front>=2 && NightCatalog.Bits(n.Pack.InPlay)==n.Front && n.Pack.Total==s.MaxEnemy,
                                "street spawns");
                            for(int k=0;k<n.Units;k++) Check(n.UnitArt(k)/4==n.Zone && n.UnitArt(k)%4<3,"boss on street");
                            foreach(var f in s.Players) Check(StreetMap.Clear(n,f.X,f.Y),"initial overlap "+n.Enemy);
                            reached[n.Enemy]=true;
                        }
                    }
                    if(!n.Boss && s.Phase==Phase.Fight) {
                        for(int seat=0;seat<count;seat++) {
                            var f=s.Players[seat];
                            if(!game.Press(seat,1+(seat+s.Now)%8)) continue;
                            if(f.X!=f.StartX || f.Y!=f.StartY) moves++;
                            samples++;
                            Check(StreetMap.Contains(n.Zone,f.X,f.Y),"walked outside "+n.Enemy);
                        }
                    }
                    int caster=n.Pack.Acting;
                    game.NextNightBeat();
                    var p=n.Pack;
                    if(n.Boss || s.Phase==Phase.Draw) continue;
                    Check(n.Valid(s),"street invalid "+n.Enemy+" at "+s.Now);
                    var h=s.Latest;
                    if(h==null || s.Now!=h.At) continue;
                    var c=p.Trail[^1];
                    contacts++;
                    if(h.Cause==Technique.NightSpecial) {
                        Check(c.Cast==caster && caster>=0,"signature from announced unit");
                        int style=n.UnitArt(caster);
                        styles[style]=true;
                        chain|=1<<(style%4);
                        if(style!=n.Enemy) visitors++;
                        uses++;
                        // This unit sends two separate beats instead of a coin.
                        if(style==1) Check(h.Raw==-2 && c.By==caster,"DJ special");
                        if(style==0) Check(h.Raw==-count && c.By==caster,"token special");
                    } else Check(c.Cast==-1,"false special");
                    if(c.To>=0 && h.Cause!=Technique.Overtime) {
                        Check(c.MainChange(h.Delta)<=n.UnitHP(c.To) && c.MainChange(h.Delta)>=-n.UnitHP(c.To),"body damage");
                        if(p.Down[c.To]==s.Now) kills++;
                        if(c.Spill!=0) splashes++;
                    }
                    for(int i=0;i<p.Count;i++) {
                        if(p.Joined[i]<0 && p.Life[i]>0) Check(p.Life[i]==n.UnitHP(i),"reserve hit");
                        if(p.Joined[i]==s.Now) Check(p.Life[i]==n.UnitHP(i),"hit new arrivals on the spawning blow");
                        if(p.Down[i]>=0) Check(p.Life[i]==0,"dead unit healed");
                    }
                    if(s.Phase==Phase.Replay) {
                        if(NightCatalog.Bits(chain)>1) mixed++;
                        int rule=(int)n.Goal;
                        groups[rule]++;
                        times[rule]+=s.Now-start-n.Intro;
                        if(s.Enemy==0) {
                            rules[rule]++;
                            Check((p.Gone&n.Objective)==n.Objective,"victory before objective");
                            if(p.Total>0) {
                                Check(n.Goal==StreetGoal.Keys,"only escorts leave");
                                escapes++;
                            }
                        }
                    }
                }
            }
        }
        Check(reached.Count(v=>v)==90 && rules.All(v=>v>0),"cover all 90 streets");
        Check(kills>0 && splashes>0 && escapes>0 && moves>.98*samples,"multitarget / retreat / movement");
        for(int k=0;k<5;k++) Console.WriteLine($"{NightCatalog.StreetNames[k]} · {rules[k]}/{groups[k]} won · fight {times[k]/20d/groups[k]:F1}s");
        Console.WriteLine($"Pack checks · 90 streets · {contacts} strikes · {splashes} splashes · {escapes} retreats · {moves}/{samples} moves");
        Check(styles.Count(v=>v)==90 && mixed>0 && visitors>0,"distinct monster actions");
        Console.WriteLine($"Pack members · {uses} casts · {visitors} outside headline · {mixed} mixed fights · all 90 signatures");
        RejectBadPacks();
    }

    static void RejectBadPacks()
    {
        var game=Match.ForNight(718,Heroes(4),new NightRoutes(92).Next());
        var s=game.State; var n=s.Night; var p=n.Pack;
        Check(n.Valid(s),"clean street");
        var life=p.Life; p.Life=null; Check(!n.Valid(s),"missing street"); p.Life=life;
        p.Life[0]--; Check(!n.Valid(s),"forged totals"); p.Life[0]++;
        p.Joined[0]=1; Check(!n.Valid(s),"future unit"); p.Joined[0]=0;
        p.Lane[0]=1; Check(!n.Valid(s),"two in same spot"); p.Lane[0]=0;
        p.Acting=6; Check(!n.Valid(s),"bad shooter"); p.Acting=-1;
        while(s.Hits.Count==0) game.NextNightBeat();
        var c=p.Trail[0];
        p.Trail.Clear(); Check(!n.Valid(s),"missing contact");
        p.Trail.Add(new StreetContact {To=4}); Check(!n.Valid(s),"unknown victim");
        var bad=c; bad.By=99; p.Trail[0]=bad; Check(!n.Valid(s),"unknown actor");
        bad=c; bad.Cast=99; p.Trail[0]=bad; Check(!n.Valid(s),"unknown caster");
        bad=c; bad.Spill=127; p.Trail[0]=bad; Check(!n.Valid(s),"impossible splash");
        p.Trail[0]=c;
        Check(n.Valid(s),"restored pack");
    }
}
