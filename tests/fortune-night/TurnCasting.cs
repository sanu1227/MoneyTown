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
        if(index==8) return turn.TeamChange<=-45 && turn.FoeChange>=21 && foes>0;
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
