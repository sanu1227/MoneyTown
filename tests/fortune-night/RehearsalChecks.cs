using System;
using System.IO;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    static void Rehearsals()
    {
        var routes=new NightRoutes(92344);
        var bosses=new int[5];
        int launches=0;
        var path=Path.Combine(Path.GetTempPath(),"night-test-"+Guid.NewGuid().ToString("N"));
        var archive=new NightArchive(path);
        var book=NightBook.Blank();
        for(int i=0;i<120;i++) {
            var zones=routes.Next();
            int seat=i%4, shelf=i%2==0?1:31;
            uint seed=Seed(i+502);
            var drill=PracticeRound.BossTrial(seed,seat,zones,shelf);
            var s=drill.State;
            var n=s.Night;
            Check(n.IsRehearsal && n.Final && !n.Launched && s.Phase==Phase.Draw && n.Valid(s),"boss practice opening");
            Check(n.Kits.All(k=>k.Items.Length==12 && k.Items.All(id=>id>=0) && k.Fired==k.Used),"complete kits");
            Check(s.Players.All(p=>p.Saved==0 && p.Dealt==0 && p.Friendly==0 && p.EnemyHeal==0),"practice scoreboard");
            Check(!archive.Settle(s,seat) && !book.Record(s,seat,3),"no practice income");
            var original=Match.ForNight(seed,Heroes(4),zones,shelf);
            var other=original.State;
            while(!other.Night.Final) original.NextNightBeat();
            Check(!other.Night.IsRehearsal && other.Team==s.Team && other.Charge==s.Charge &&
                n.Tickets==other.Night.Tickets && n.Machine==other.Night.Machine && s.Rule==other.Rule,"same opening odds");
            for(int j=0;j<4;j++) {
                var k=n.Kits[j];
                var o=other.Night.Kits[j];
                Check(k.Items.SequenceEqual(o.Items) && k.Hand==o.Hand && k.Giver==o.Giver,"same random loadout");
            }
            bosses[n.Zone%5]++;
            if(i%5==0) {
                var x=new Match.NightOdds(s).Simulate(16,16);
                Check(x.Wins==x.Escapes && x.Battles==x.Trials,"boss only forecast");
            }
            int guard=s.Now+6000;
            while(s.Phase!=Phase.Result && s.Now<guard) {
                if(s.Phase==Phase.Fight && s.Now%12==0) drill.Press(7);
                bool launch=n.Launched;
                drill.Tick();
                if(!launch && n.Launched) {
                    launches++;
                    Check(s.Latest?.Source==NightCatalog.Launch+1,"launch cue");
                }
            }
            while(other.Phase!=Phase.Result) original.NextNightBeat();
            Check(s.Phase==Phase.Result && s.Won==other.Won && s.Now==other.Now && n.Valid(s) &&
                s.Team==other.Team && s.Enemy==other.Enemy,"same finale");
            Check(!archive.Settle(s,seat) && !book.Record(s,seat,1),"practice cannot be collected");
        }
        Check(bosses.All(n=>n==24) && launches>110 && archive.Book.Shifts==0 && !Directory.Exists(path),
            "five bosses and isolated save");
        Console.WriteLine($"Trial OK · 120 finals match live deals · {launches} launches · no save writes");
    }
}
