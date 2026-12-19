using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    // Restore a showcase after a balance update without ever forcing a draw.
    // Only route, seed and number of the real turn are emitted. Verification
    // replays the chosen takes on all four seats with ordinary human input.
    static bool Showcase(int index,int team,int foes,Frame s)
    {
        var turn=s.Turn;
        if(!TurnSample.Matches(index,turn.Stub)) return false;
        if(index==0) return turn.FoeChange<=-8;
        if(index==1) return team==1 && s.Team==s.MaxTeam;
        if(index==4) return team==80 && s.Team==1;
        if(index==5) return turn.FoeChange>=6;
        if(index==8) return team==78 && foes==15 && turn.TeamChange==-48 && turn.FoeChange==25;
        if(index<TurnSample.BlackStart) return true;
        switch(turn.Stub) {
            case GoldTicket.Owner: return team<60 && turn.Order[0]>=0;
            case GoldTicket.Bill: return turn.FoeChange>=6 && turn.Order[0]>=0;
            case GoldTicket.Button: return team<=40 && turn.Order[0]>=0;
            case GoldTicket.Double: return turn.Order[0]==turn.StandIn-1;
            case 201: case 206: case 211: return team<57;
            case 202: case 212: return turn.FoeChange>=10;
            case 205: case 210: return team>=60;
            default: return true;
        }
    }

    // Find a natural boarding take for each prop, with a visible effect
    // and a different rider on every button. The course is not scripted.
    static void CastStunts()
    {
        var picks=new string[NightStunt.Names.Length];
        int left=picks.Length;
        for(uint seed=724091;left>0 && seed<730091;seed++) {
            var m=Match.ForNight(seed,Heroes(4),new NightRoutes(seed^0x1a67e6d3u).Next()).WithTurns();
            var s=m.State;
            var n=s.Night;
            int leg=-1,start=0;
            while(s.Phase!=Phase.Result) {
                if(leg!=n.Leg) { leg=n.Leg; start=s.Turn.Id; }
                m.NextNightBeat();
                var h=s.Latest;
                if(h==null || h.At!=s.Now || !n.Mounted(h) || h.Delta==0 || h.To!=h.Original) continue;
                int id=n.StuntId;
                if(picks[id]!=null || n.StuntBy!=(id+n.Leg)%4 || n.Zone%5!=(id+n.Leg)%5) continue;
                picks[id]=$"new Stop({seed},{n.Zone},{s.Turn.Id-start}), // {id} {n.StuntTitle} {n.StuntBy} {h.Delta}";
                left--;
            }
        }
        for(int i=0;i<picks.Length;i++) Console.WriteLine(picks[i]??"missing "+i);
        Check(left==0,"missing stunt takes "+left);
    }

    // Show one example of every mismatch. Pick a real turn with a visible effect.
    // Each shoe gets four focused examples (boost, return, low team or copy).
    static void CastMix()
    {
        var picks=new string[NightMix.Count];
        int left=picks.Length;
        for(uint seed=825601;left>0 && seed<851001;seed++) {
            var m=Match.ForNight(seed,Heroes(4),new NightRoutes(seed^0x1a67e6d3u).Next()).WithTurns();
            var s=m.State;
            var n=s.Night;
            int leg=-1,start=0;
            while(s.Phase!=Phase.Result) {
                if(leg!=n.Leg) { leg=n.Leg; start=s.Turn.Id; }
                m.NextNightBeat();
                var h=s.Latest;
                if(h==null || h.At!=s.Now || n.Boss || h.Delta==0 || !NightMix.Is(h.Source-1) ||
                    s.Turn.Kind!=Surprise.Normal || s.Turn.Stub==0 || s.Turn.Gilded!=0) continue;
                int code=h.Source-1,id=code-NightMix.Start;
                if(picks[id]!=null || h.From!=(id/16+id/4%4+id%4)%4) continue;
                var k=n.Kits[h.From];
                int level=(id/16+id/4%4)%4;
                if(level==0 && !((id%4) switch {
                    0=>k.MixFace>28,1=>k.MixHP*2<=s.MaxTeam,2=>Math.Abs(k.MixChange)>=3,
                    _=>k.MixFace>24 })) continue;
                if(level==1 && NightMix.Hurts(code,k.MixChange)==(k.MixRaw<0)) continue;
                picks[id]=$"new Stop({seed},{n.Zone},{s.Turn.Id-start},{h.From}), // {id} {NightMix.Label(code)} {h.Delta} {k.MixFace}";
                left--;
            }
        }
        for(int i=0;i<picks.Length;i++) Console.WriteLine(picks[i]??"missing "+i);
        Check(left==0,"missing gear takes "+left);
    }

    static void Cast()
    {
        var hero=Heroes(4);
        for(int index=0;index<TurnSample.Count;index++) {
            try {
                var prior=new TurnSample(index,0);
                prior.Round.Stamp(prior.State.Turn.Id,5);
                while(prior.State.Turn.Stub==0) prior.Round.Tick();
                if(Showcase(index,prior.Team,prior.Enemy,prior.State)) continue;
            } catch(InvalidOperationException) { }
            int zone=TurnSample.Venue(index), leg=zone/5;
            for(uint seed=300000+(uint)(index*10000);;seed++) {
                if(seed>=(index>=TurnSample.GoldStart?80000000:8000000)) throw new Exception("no scene "+index);
                // Skip seeds whose wheel cannot reach the wanted face. The
                // simulation below must still actually reach it on that road.
                var bag=new DrawBag(seed^0xb8f310a1u);
                bool candidate=false;
                for(int j=1;j<=leg*28+30;j++) {
                    int code=GoldTicket.Ticket(bag.Pick(GoldTicket.Range));
                    if(j>leg*8 && TurnSample.Matches(index,code)) { candidate=true; break; }
                }
                if(!candidate) continue;
                var route=new NightRoutes(seed^0x1a67e6d3u).Next();
                route[leg]=zone;
                var m=Match.ForNight(seed,hero,route);
                m.WithTurns();
                var s=m.State;
                var n=s.Night;
                while(n.Leg<leg) m.NextNightBeat();
                int at=s.Turn.Id;
                while(!n.Boss && n.Leg==leg) {
                    if(s.Between) {
                        int team=s.Team,foes=s.Enemy;
                        m.SkipToAction();
                        if(!n.Boss && Showcase(index,team,foes,s)) {
                            Console.WriteLine($"{index} new Stop({seed},{zone},{s.Turn.Id-at}), // {team} {foes} to {s.Team} {s.Enemy}");
                            break;
                        }
                    }
                    m.NextNightBeat();
                }
                if(!n.Boss && n.Leg==leg) break;
            }
        }
    }
}
