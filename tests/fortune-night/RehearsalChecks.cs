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
            var original=Match.ForNight(seed,Heroes(4),zones,shelf,spread:false);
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
        int defeated=0,finished=0,attempts=0;
        for(int i=0;i<300;i++) {
            int zone=i%30,seat=i%4,shelf=i%2==0?1:31;
            uint seed=Seed(i+1602);
            var drill=PracticeRound.StreetTrial(seed,seat,zone,shelf);
            var s=drill.State;
            var n=s.Night;
            var original=Match.ForNight(seed,Heroes(4),n.Zones,shelf,spread:false);
            var other=original.State;
            while(other.Night.Key<4*(zone/5)) original.NextNightBeat();
            Check(n.IsStreetTrial && n.Zone==zone && n.Round==0 && n.Valid(s) && n.CanReroll,
                "street practice opening "+zone);
            Check(n.Kits[seat].Items.SequenceEqual(other.Night.Kits[seat].Items) && n.Setup==other.Night.Setup &&
                n.Tickets==other.Night.Tickets && n.Pack.Life.SequenceEqual(other.Night.Pack.Life),"same street deal");
            int until=s.Now+12000;
            while(s.Phase!=Phase.Result && s.Now<until) {
                if(s.Phase==Phase.Draw && s.Age==0) {
                    if(i<30) {
                        var odds=new Match.NightOdds(s).Simulate(20,20);
                        Check(odds.Escapes<=odds.Wins && (!n.LastFight || odds.Escapes==odds.Wins),"three streets only");
                    }
                    Check(n.CanReroll==(n.Round==0) && n.Zone==zone && !n.Boss,"trial stayed on the road");
                    attempts++;
                }
                if(s.Phase==Phase.Fight && s.Now%9==0) drill.Press(1+(zone+s.Now)%8);
                if(s.Phase==Phase.Replay && s.Age==0) {
                    while(other.Phase!=Phase.Replay) original.NextNightBeat();
                    Check(n.Valid(s) && other.Night.Key==n.Key && other.Team==s.Team && other.Enemy==s.Enemy &&
                        s.Now==other.Now && n.Pack.Life.SequenceEqual(other.Night.Pack.Life),"street practice parity");
                    original.NextNightBeat();
                }
                drill.Tick();
            }
            Check(s.Phase==Phase.Result && n.Valid(s) && !n.Boss && s.Won==(n.Wins==3) &&
                (s.Won || s.Team==0),"trial ends before boss "+i);
            if(s.Won) finished++;
            else defeated++;
            Check(!archive.Settle(s,seat) && !book.Record(s,seat,1),"no street trial rewards");
        }
        Check(finished>0 && defeated>0 && archive.Book.Shifts==0 && !Directory.Exists(path),"street trial outcomes");
        Console.WriteLine($"Street trials OK · 30 maps · {attempts} real fights · {finished} clears · {defeated} knockouts · no writes");
        Console.WriteLine($"Trial OK · 120 finals match live deals · {launches} launches · no save writes");
    }
}
