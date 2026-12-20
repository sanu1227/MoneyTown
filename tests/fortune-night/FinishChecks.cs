using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    static void CheckFinishes(int per)
    {
        Check(per>0 && per<=30000,"run count");
        int total=0,omitted=0,exits=0,failed=0,react=0,own=0,splash=0,tug=0,peak=0,hold=0;
        int overtime=0,clocked=0,fired=0;
        var modes=new int[NightCatalog.StreetNames.Length];
        var maps=new NightRoutes(94104);
        for(int run=0;run<per*3;run++) {
            int count=2+run%3,level=(run/3)%6,special=(run/18)%3;
            var m=Match.ForNight(Seed(run+11043),Heroes(count),maps.Next(),31)
                .WithTurns((run&1)>0,level,party:special==1,waiver:special==2);
            var s=m.State; var n=s.Night;
            var actual=new List<NightFinish>();
            int turns=0,guard=7000;
            while(s.Phase!=Phase.Result && guard-->0) {
                Check(n.Finishes.Length==0,"do not send history during combat");
                bool live=s.Phase==Phase.Fight;
                // A reveal may refill a balloon before the first contact.
                // Compare the instant before the move, not before drawing the ticket.
                if(live) m.SkipToAction();
                int before=live && !n.Boss?n.Progress(n.Pack.Gone,n.SignScore):0;
                int moved=s.Now;
                m.NextNightBeat();
                if(s.Phase!=Phase.Replay) continue;
                var h=s.Latest;
                Check(moved<h.At && live && h.At==s.Now,"timely contact");
                var r=NightFinish.Read(s);
                actual.Add(r);
                total++; turns+=r.Hit.Turn;
                int painted=n.Boss?n.Enemy:h.From<0?n.UnitArt(n.Pack.Trail.Last().By):n.Enemy;
                int target=n.Boss || h.To>=0?n.Enemy:n.UnitArt(n.Pack.Trail.Last().To);
                Check(r.Key==n.Key && r.Goal(n)==n.Goal && r.Hit.Turn==s.Turn.Number && r.Hit.At==s.Now &&
                    r.Hit.To==h.To && r.From==h.From && r.Attacker(n)==painted && r.Hit.Stage(n)==target &&
                    r.Hit.Delta==h.Delta && r.Aid==h.Aid && r.Cause==h.Cause && r.Hit.Partner==h.Partner+1 &&
                    r.Hit.Order==h.Order && r.Double==h.Double && r.Team==s.Team && r.Won==(s.Enemy==0),"final contact");
                modes[(int)n.Goal]++;
                if(!r.Won) failed++;
                if(r.Hit.Order>0) react++;
                if(h.To==h.From && h.Cause!=Technique.Overtime) own++;
                if(h.Cause==Technique.Overtime) {
                    if(BlackTicket.Ends(s.Turn.Stub)) {
                        if(s.Turn.Stub==BlackTicket.Finish) clocked++; else fired++;
                        Check(r.Hit.Ticket==s.Turn.Stub && r.Won==(s.Turn.Stub==BlackTicket.Finish),"immediate result");
                    } else overtime++;
                }
                if(r.Hit.Spill>0) splash++;
                if(n.Boss) continue;
                if(r.Left!=n.Pack.Life.Sum() || r.Prior!=before || r.Score!=n.Progress(n.Pack.Gone,n.SignScore))
                    throw new Exception("street score "+run+" key="+n.Key+" "+n.Goal+" before="+before+" read="+r.Prior);
                if(r.Escaped) {
                    exits++;
                    Check(r.FinishedJob(n) && r.Left>0 && r.Score==n.StreetNeed && r.Prior<r.Score,"objective finish");
                    if(n.Goal==StreetGoal.Tug && h.To>=0 && h.Delta>0) tug++;
                }
            }
            Check(guard>0 && turns==s.Turn.Draws && n.Finishes.Length==n.Played && n.Valid(s),"all fights "+run);
            Check(n.Finishes.SequenceEqual(actual),"fight equals final table");
            omitted+=24-n.Finishes.Length;
            foreach(var row in n.Finishes) {
                if(row.Hit.Kept) hold++;
                Check(n.WinnerAt(row.Key)==(row.Won?1:0),"no skipped fight in table");
            }
            if(run>=108) continue;
            var text=Wire.Encode(s);
            peak=Math.Max(peak,Wire.Utf8.GetByteCount(text));
            var clone=Wire.Decode<Frame>(text);
            var c=clone.Night;
            var all=c.Finishes;
            Check(c.Valid(clone) && all.SequenceEqual(n.Finishes),"full history after rejoin");
            c.Finishes=Array.Empty<NightFinish>();
            Check(c.Valid(clone),"old host");
            c.Finishes=all.Skip(1).ToArray();
            Check(!c.Valid(clone),"missing fight");
            c.Finishes=all;
            var old=all[0];
            void Reject(NightFinish fake,string why) {
                all[0]=fake; Check(!c.Valid(clone),why); all[0]=old;
            }
            Reject(all[1],"duplicate row");
            var bad=old; bad.From=count; Reject(bad,"outside team");
            bad=old; bad.Hit.Unit=7; Reject(bad,"unknown enemy");
            bad=old; bad.Team=s.MaxTeam+1; Reject(bad,"overheal");
            bad=old; bad.Hit.Turn++; Reject(bad,"missing turn");
            bad=old; bad.Hit.Ticket=1000; Reject(bad,"event");
            bad=old; bad.Hit.At=s.Now; Reject(bad,"out of order");
            bad=old; bad.Score=-1; Reject(bad,"score");
            bad=old; bad.Prior=77; Reject(bad,"prior");
            bad=old; bad.Hit.Source=int.MinValue; Reject(bad,"source");
            bad=old; bad.Aid=4; Reject(bad,"prepaid");
            bad=old; bad.Hit.Delta=0; Reject(bad,"zero cannot end a fight");
            bad=old; bad.Hit.Delta=-old.Hit.Delta; Reject(bad,"wrong direction");
            bad=old; bad.PoolBefore++; Reject(bad,"altered prior pool");
            Check(c.Valid(clone),"restored");
        }
        Check(peak<32768 && exits>0 && failed>0 && own>0 && react>0 &&
            (per<100 || omitted>0 && modes.All(x=>x>0) && tug>0),"coverage");
        Check(per<10000 || overtime>0 && clocked>0 && fired>0,"ruling coverage");
        Console.WriteLine($"FINISH_OK runs={3*per} fights={total} skipped={omitted} fled={exits} failed={failed} reaction={react} self={own} spill={splash} tug={tug} overtime={overtime} finish={clocked} fired={fired} gold={hold} peak={peak} goals={string.Join("/",modes)}");
    }
}
