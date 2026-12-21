using System;
using System.Linq;
using Sillyeok;
using H=Sillyeok.NightHighlight;

internal static partial class NightChecks
{
    static void GildedHighlights()
    {
        int banks=0,raw=0,finished=0;
        // Opening effects can finish the stage before a kept ticket fires.
        // 4720 carries a gold highlight with refills. Route 4701 also
        // retains one after keyrings change the later boss fights.
        // 4705 additionally keeps a gold highlight after a late kick (3P, level 5).
        foreach(uint route in new uint[]{4707,4756,4702,4720,4701,4705})
        foreach(uint seed in GoldStarts)
        foreach(int count in new[]{2,3,4})
        foreach(int level in Shift.Order) {
            var m=Match.ForNight(seed,Heroes(count),new NightRoutes(route).Next(),31).WithTurns(true,level);
            var s=m.State;
            var paid=new System.Collections.Generic.Dictionary<int,int>();
            while(s.Phase!=Phase.Result && s.Now<75000) {
                m.NextNightBeat();
                if(s.Latest is Impact h && h.At==s.Now && GoldTicket.Applies(s.Turn))
                    paid[h.At]=s.Turn.Kind==Surprise.Normal?-s.Turn.Gilded:s.Turn.Stub;
            }
            Check(s.Phase==Phase.Result && s.Night.Valid(s),"gold results");
            foreach(var finish in s.Night.Finishes) {
                var hit=finish.Hit;
                bool seen=paid.TryGetValue(hit.At,out int real);
                Check(seen==GoldTicket.Is(hit.Ticket),"gold finish is attached to final contact only");
                if(!seen) continue;
                Check(real==(hit.Kept?-hit.Ticket:hit.Ticket),"gold finish label");
                finished++;
            }
            foreach(var a in s.Night.Highlights) {
                bool seen=paid.TryGetValue(a.At,out int real);
                Check(seen==GoldTicket.Is(a.Ticket),"gold reveal bound to the hit");
                if(!seen) continue;
                Check(real==(a.Kept?-a.Ticket:a.Ticket),"gold ticket vs carry");
                if(a.Kept) banks++; else raw++;
            }
        }
        Console.WriteLine($"HIGHLIGHT_GOLD_OK direct={raw} carry={banks} finishes={finished}");
        Check(banks>0 && raw>0 && finished>0,"gold carry and activation both seen");
    }

    static void HighlightGames(int per)
    {
        Check(per>0 && per<=20000,"highlight sample");
        GildedHighlights();
        int games=0,events=0,noChange=0,earliest=0,peer=0,spills=0,offscreen=0;
        int longest=0,aid=0,banked=0,rides=0,covered=0,tickets=0,kept=0;
        var tally=new int[4];
        var maps=new NightRoutes(18307);
        for(int run=0;run<per*3;run++) {
            int m=run/18%3,count=2+run/6%3;
            var match=Match.ForNight(Seed(run+2957),Heroes(count),maps.Next(),31)
                .WithTurns((run/3&1)!=0,run%6,party:m==1,waiver:m==2);
            var s=match.State; var n=s.Night;
            var totals=new int[4*count];
            var contacts=new int[4*count];
            var best=new Impact[4*count];
            var stage=new int[4*count];
            var leg=new int[4*count];
            var turn=new int[4*count];
            var ride=new int[4*count];
            var ticket=new int[4*count];
            int guard=6000,lastHit=0;
            while(s.Phase!=Phase.Result && --guard>0) {
                Check(!n.HasHighlights,"no early disclosure");
                match.NextNightBeat();
                var h=s.Latest;
                if(h==null || h.At<=lastHit) continue;
                lastHit=h.At;
                if(h.Aid>0) {
                    aid++;
                    if(h.Delta==0) covered++;
                    Record(new Impact { At=h.At, To=h.To, From=h.To, Delta=h.Aid, Order=h.Order, Aid=h.Aid, Partner=-1 });
                }
                Record(h);
                void Record(Impact eventHit) {
                    if(eventHit.From<0 || eventHit.Cause==Technique.Overtime) return;
                    if(eventHit.Delta==0) { noChange++; return; }
                    int j=eventHit.From*4+(eventHit.To<0?(eventHit.Delta<0?0:1):eventHit.Delta<0?2:3);
                    contacts[j]++;
                    totals[j]+=Math.Abs(eventHit.Delta);
                    events++;
                    if(best[j]!=null) {
                        if(Math.Abs(best[j].Delta)==Math.Abs(eventHit.Delta)) earliest++;
                        if(Math.Abs(best[j].Delta)>=Math.Abs(eventHit.Delta)) return;
                    }
                    best[j]=eventHit;
                    leg[j]=n.Key;
                    turn[j]=s.Turn.Number;
                    ticket[j]=s.Turn.Kind!=Surprise.Normal?s.Turn.Stub:-s.Turn.Gilded;
                    ride[j]=n.Mounted(eventHit)?n.StuntId+1:0;
                    stage[j]=n.Enemy;
                    if(eventHit.To<0 && !n.Boss) {
                        var line=n.Pack.Trail.Last();
                        if(line.Spill!=0) spills++;
                        Check(line.To>=0 && line.To<n.Units,"actual enemy");
                        stage[j]=n.UnitArt(line.To);
                    }
                }
            }
            Check(guard>0 && n.HasHighlights && n.Highlights.Length==count*4,"no missing score");
            if(!n.ValidHighlights(s)) {
                Console.WriteLine("bad receipt run="+run+" roll="+s.Roll+" now="+s.Now+" turns="+s.Turn.Draws+" max="+s.MaxTeam);
                for(int j=0;j<4*count;j++) Console.WriteLine(j+"="+s.Players[j/4].Stat(j%4)+" "+Wire.Encode(n.Highlights[j]));
                throw new Exception("result summary");
            }
            Check(n.Valid(s),"result scope "+run);
            games++;
            for(int seat=0;seat<count;seat++) {
                for(int j=4*seat;j<4*seat+4;j++) {
                    var a=n.Highlight(seat,j%4);
                    Check(s.Players[seat].Stat(j%4)==totals[j] && a.Count==contacts[j],"accounted "+run+"/"+j+" expected "+totals[j]+" "+contacts[j]+" got "+s.Players[seat].Stat(j%4)+" "+a.Count);
                    var h=best[j];
                    Check(a.Seen==(h!=null),"missing scene");
                    if(!a.Seen) continue;
                    tally[j%4]++;
                    if(a.Key!=23) offscreen++;
                    if(a.Before) banked++;
                    Check(ticket[j]==(a.Kept?-a.Ticket:a.Ticket),"event in the recorded turn");
                    if(a.Ticket>0) tickets++;
                    if(a.Kept) kept++;
                    if(a.Ride>0) rides++;
                    Check(a.Partner==h.Partner+1 && a.Ride==ride[j] &&
                        a.Before==(j%4==3 && h.Aid>0),"right source "+run+"/"+j);
                    if(h.From!=h.To && h.To>=0) peer++;
                    Check(a.At==h.At && a.Key==leg[j] && a.Turn==turn[j] && a.To==h.To &&
                        a.Delta==h.Delta && a.Source==h.Source && a.Order==h.Order && a.Combo==h.Combo &&
                        a.Tape==(h.Tape==0?0:1+NightTape.Id(h.Tape)) && a.Stage(n)==stage[j],"right incident "+run+"/"+j);
                }
                foreach(bool good in new[]{false,true}) {
                    int item=n.BestSide(seat,good);
                    var a=n.Highlight(seat,item);
                    Check(H.Helps(item)==good,"right side");
                    for(int i=0;i<4;i++) if(H.Helps(i)==good) {
                        int amount=Math.Abs(best[4*seat+i]?.Delta??0);
                        Check(a.Value>=amount && (a.Value!=amount || amount==0 || a.At<=best[4*seat+i].At),"strongest");
                    }
                }
            }
            if(run<90) {
                var lines=Wire.Encode(s);
                longest=Math.Max(longest,Wire.Utf8.GetByteCount(lines));
                var copy=Wire.Decode<Frame>(lines);
                Check(copy.Night.Valid(copy) && n.Highlights.SequenceEqual(copy.Night.Highlights),"all receipts preserved");
                var slots=copy.Night.Highlights;
                copy.Night.Highlights=Array.Empty<H>();
                Check(copy.Night.Valid(copy) && !copy.Night.HasHighlights,"older hosts only have totals");
                copy.Night.Highlights=slots.Skip(1).ToArray();
                Check(!copy.Night.Valid(copy),"truncated ledger");
                copy.Night.Highlights=slots;
                int z=Array.FindIndex(slots,a=>a.Seen);
                if(z<0) continue;
                var old=slots[z];
                void Reject(H fake,string why) {
                    slots[z]=fake; Check(!copy.Night.Valid(copy),why); slots[z]=old;
                }
                var fake=old; fake.Key=24; Reject(fake,"future zone");
                fake=old; fake.Count=0; Reject(fake,"zero hits");
                fake=old; fake.Delta=int.MinValue; Reject(fake,"overflow");
                fake=old; fake.To=count; Reject(fake,"forged target");
                fake=old; fake.Spill=99; Reject(fake,"too many hits");
                fake=old; fake.At=s.Now+1; Reject(fake,"future contact");
                fake=old; fake.Source=int.MaxValue; Reject(fake,"unknown move");
                fake=old; fake.Turn=0; Reject(fake,"earlier turn");
                fake=old; fake.Order=4; Reject(fake,"chain");
                fake=old; fake.Ride=100; Reject(fake,"ride");
                fake=old; fake.Ticket=1000; Reject(fake,"invalid event");
                fake=old; fake.Ticket=1; fake.Kept=true; Reject(fake,"invalid gold");
                fake=old; fake.Partner=z/4+1; Reject(fake,"duet");
                fake=old; fake.Unit=-1; Reject(fake,"enemy");
                Check(copy.Night.Valid(copy),"restored");
            }
        }
        Check(tally.All(v=>v>0) && noChange>0 && peer>0 && offscreen>0 && earliest>0,"coverage");
        Console.WriteLine($"HIGHLIGHTS_OK games={games} columns={string.Join("/",tally)} contacts={events} zero={noChange} peer={peer} prior={offscreen} ties={earliest} area={spills} aid={aid} banked={banked} blocked={covered} rides={rides} tickets={tickets} kept={kept} peak={longest}");
    }
}
