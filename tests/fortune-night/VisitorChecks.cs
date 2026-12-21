using System;
using System.Linq;
using Sillyeok;
using V=Sillyeok.VisitorTicket;

internal static partial class NightChecks
{
    // Find naturally occurring hands. Replays use the seed and normal match
    // path, never a forced outcome. Leave room for changes to the current act.
    static int FirstVisitor(uint seed)
    {
        int roll=new DrawBag(seed^0xb8f310a1u).Pick(GoldTicket.Range);
        int card=GoldTicket.Ticket(roll);
        return V.Reserved(card)?V.Deal(card,roll)-V.First:-1;
    }

    static void CastVisitors()
    {
        var best=new string[V.Count];
        var grades=new int[V.Count];
        var seen=new int[V.Count];
        for(uint seed=904021;seed<2604021;seed++) {
            int act=FirstVisitor(seed);
            if(act<0 || seen[act]>=48) continue;
            int zone=(act/4+seen[act]++)%5;
            var play=PracticeRound.StreetTrial(seed,0,zone,1,true);
            var s=play.State;
            var t=s.Turn;
            while(!s.Picking) play.Tick();
            Check(play.Stamp(t.Id,5+t.Id%4),"missing visitor prompt");
            int start=s.Now;
            while(t.Step!=TurnStep.Landing && s.Phase!=Phase.Replay && s.Phase!=Phase.Result) {
                play.Tick(); Check(s.Now-start<1600,"visitor casting timeout");
            }
            Check(t.Stub==V.First+act && s.Night.Valid(s),"first visitor hand "+seed);
            var actions=s.Hits.Where(h=>h.At>start && h.Order==0 && h.From>=0).ToArray();
            if(actions.Length==0) continue;
            bool friend=actions.Any(h=>h.Delta<0 && h.To>=0),foe=actions.Any(h=>h.To<0 && h.Delta<0);
            int fit=actions.Length*33+actions.Count(h=>h.Delta!=0)*10+(friend && foe?15:0)+
                (zone==(act/4+act%4)%5?8:0)+(s.Night.Crossing.HasEffect?0:6)+
                actions.Count(h=>h.Raw==h.Delta)*3+actions.Select(h=>h.From).Distinct().Count();
            if(grades[act]>=fit) continue;
            grades[act]=fit;
            best[act]=$"new Stop({seed},{zone},1,{t.Star}), // {V.Names[act]} ";
            if(seen.All(n=>n>=48)) break;
        }
        Check(best.All(line=>line!=null),"every visitor caught on film");
        foreach(string item in best) Console.WriteLine(item.TrimEnd());
    }

    // Check the printed rules separately from damage mitigation, retargeting,
    // and overkill. Give the first and last cards to different seats in each party.
    static void VisitorCards()
    {
        foreach(int count in new[]{2,3,4}) {
            var t=new TurnState();
            t.Reset(count);
            var s=new Frame {Turns=new[]{t},Players=new Fighter[count],MaxTeam=80,Team=40,Enemy=104};
            var rng=new DrawBag(29819);
            t.Order=Enumerable.Range(0,count).Reverse().Append(-1).ToArray();
            int last=count-1;
            (int,int) Play(int act,int index,int aim=-1,int amount=-5)
            {
                t.Stub=V.First+act;
                t.Position=index;
                s.Actor=t.Order[index];
                V.Card(s,rng,ref aim,ref amount);
                return (aim,amount);
            }
            Check(Play(0,0)==(-1,-7) && Play(0,last)==(0,-2) &&
                  Play(1,0)==(-1,9) && Play(1,last)==(-1,-3),"order at the snack stall");
            Check(Play(3,last)==(-1,-80),"gull limit");
            s.Enemy=17;
            Check(Play(3,0)==(-1,-17),"gull reads remaining life");
            Check(Play(4,0)==(-1,-3) && Play(4,last,1,3)==(1,2) && Play(5,0,0,-4)==(0,4) &&
                  Play(5,0,0,7)==(0,-7),"pool rounding and sign");
            Check(Play(6,last)==(0,10),"rescue at exactly half");
            s.Team=41;
            Check(Play(6,0)==(-1,-3),"rescue above half");
            t.Stub=V.First+7;
            V.Open(s,rng);
            Check(s.Team==80 && Play(7,0)==(last,8),"bath opens");
            Check(Play(8,last,1,4)==(1,8) && Play(8,last)==(-1,-5),"only heals refill");
            for(int slot=0;slot<count;slot++) {
                Check(Play(10,slot)==(-1,new[]{-2,-4,-8,-16}[slot]) &&
                      Play(11,slot)==(t.Order[slot],-40),"popcorn bucket");
                Check(Play(16,slot)==(-1,-1-slot) && Play(17,slot)==(slot==last?(0,-8):(-1,-4)) &&
                      Play(18,slot)==(slot%2==0?(t.Order[slot],6):(-1,-6)) &&
                      Play(19,slot)==(slot==last?(-1,-80):(t.Order[slot],4)),"microphone order");
            }
            Check(Play(12,0,0)==(0,-5) && Play(14,0,0)==(0,-5),"lead photo");
            t.Team[last+1]=3; t.Foe[last+1]=4;
            Check(Play(12,1)==(-1,6) && Play(14,1)==(-1,-7),"photo net heal and damage tie");
            t.Team[last+1]=-5; t.Foe[last+1]=-4;
            Check(Play(12,1)==(last-1,6) && Play(14,1)==(last-1,-7),"photo heal tie and net damage");
            Check(Play(13,0)==(last,-5) && Play(13,last,1,8)==(-1,8),"film negative");
            int seen=0;
            for(int j=0;j<128;j++) {
                t.Stub=V.First+15;
                V.Open(s,rng);
                Check((t.PhotoSide==1 || t.PhotoSide==2) && t.Star==last,"one focus");
                seen|=1<<(t.PhotoSide-1);
                for(int k=0;k<count;k++) Check(Play(15,k)==(t.PhotoSide==1?-1:last,-20),"same group");
                foreach(int act in new[]{2,9,23}) {
                    var card=Play(act,0);
                    var a=act==9?(-1,-1):act==2?(-1,-8):(-1,-80);
                    var b=act==9?(-1,-15):act==2?(last,-8):(last,-80);
                    Check(card==a || card==b,"coin outcomes "+act);
                    seen|=(card==a?1:2)<<(act==2?2:act==9?4:6);
                }
            }
            Check(seen==255,"both sides of all four coin flips");
            Check(Play(20,0)==(-1,-10) && Play(20,last)==(-1,-3) &&
                  (count==2 || Play(20,1)==(-1,-5)),"train doors");
            s.Charge=3; t.Stub=V.First+21;
            V.Open(s,rng);
            Check(s.Charge==0 && Play(21,0)==(last,-6) && Play(21,1)==(-1,-5),"fare missing");
            Check(Play(22,0)==(-1,-7),"even health");
            s.Team=79;
            Check(Play(22,last)==(0,7),"odd health");
        }
    }

    static void CheckVisitors(int repeats)
    {
        VisitorCards();
        int[] total=new int[V.Last+1];
        var print=new uint[V.Count];
        for(int roll=0;roll<GoldTicket.Range;roll++) {
            int before=GoldTicket.Ticket(roll);
            int stub=V.Deal(before,roll);
            if(!V.Reserved(before)) Check(stub==before,"non-visitor changed");
            total[stub]++;
        }
        Check(V.Weights.SequenceEqual(new[]{60,30,9,1}) && V.Visitors.Length==6 &&
              V.Names.Distinct().Count()==V.Count && V.Rules.Length==V.Count && V.Lines.Length==V.Count &&
              Math.Abs(V.SpecialRate-.095000466)<1e-12,"visitor catalogue");
        for(int i=0;i<V.Count;i++) {
            int stub=V.First+i;
            Check(V.Guest(stub)==i/4 && V.Act(stub)==i%4 && TurnTable.Kind(stub)==Surprise.Visitor &&
                total[stub]==500*V.Weights[i%4] && total[V.Envelope+i/4]==0 &&
                TurnTable.Rate(stub)==new[]{"0.3%","0.15%","0.045%","0.005%"}[i%4] &&
                TurnTable.Name(null,stub)==V.Names[i] && TurnTable.Rule(null,stub)==V.Rules[i],
                "visitor print "+stub);
        }
        for(uint seed=1;seed<1600000;seed++) {
            int act=FirstVisitor(seed);
            if(act<0 || print[act]!=0) continue;
            print[act]=seed;
            if(print.All(x=>x!=0)) break;
        }
        Check(print.All(x=>x>0),"visitor seeds");
        int runs=0,contacts=0;
        int[] tries=new int[V.Count];
        for(int cycle=0;cycle<repeats;cycle++) foreach(int count in new[]{2,3,4})
        for(int act=0;act<V.Count;act++) {
            uint seed=print[act];
            int level=Shift.Order[cycle%Shift.Order.Length];
            var path=new NightRoutes((uint)(335+act+cycle*7)).Next();
            var match=Match.ForNight(seed,Heroes(count),path,31).WithTurns(true,level);
            var old=Match.ForNight(seed,Heroes(count),path,31).WithTurns(true,level,visitors:false);
            var s=match.State;
            var t=s.Turn;
            var view=new Report {Protocol=Wire.Protocol,Code="ABCDEF",Ticket=new string('A',32),Run=1,
                Self=0,Expedition=true,Shelf=31,NewRules=true,GoldRules=true,StuntRules=true,MixRules=true,SignalRules=true,CarryRules=true,TrafficRules=true,ClauseRules=true,BandRules=true,TapeRules=true,VisitorRules=true,HabitRules=true,DetourRules=true,RecipeRules=true,MaskRules=true,RibbonRules=true,BoothRules=true,TransferRules=true,TandemRules=true,BonusRules=true,ParadeRules=true,RescueRules=true,DrinkRules=true,CharmRules=true,DodgeRules=true,KickRules=true,TuneRules=true,ScratchRules=true,Level=level,Playing=true,
                Seats=Heroes(count).Select(k=>new Seat {Hero=k,Name="손님"+k,Online=true}).ToArray(),State=s};
            while(!s.Picking) { match.Tick(); old.Tick(); }
            for(int i=0;i<count;i++) {
                match.Stamp(i,t.Id,5+(i+cycle)%4);
                old.Stamp(i,t.Id,8-i);
            }
            while(t.Stub==0) { match.Tick(); old.Tick(); }
            Check(old.State.Turn.Stub==V.Envelope+act/4 && old.State.Turn.Kind==Surprise.Normal &&
                !old.State.Night.Visitors && old.State.Night.Taped && old.State.Night.Valid(old.State),"retained old print");
            Check(t.Stub==V.First+act && t.Kind==Surprise.Visitor && t.Star==t.Order[0] && t.Order[count]==-1 &&
                t.Rare[0]==t.Stub && t.Total((int)Surprise.Visitor)==1 && t.Draws==1 && t.VisitorMask==1<<act &&
                t.SpecialCount==1 && view.IsValid(),"visitor reveal "+act);
            var decoded=Wire.Decode<Report>(Wire.Encode(view));
            Check(decoded.IsValid() && decoded.State.Turn.Stub==t.Stub,"visitor wire "+act);
            var copy=decoded.State.Turn;
            copy.PhotoSide=act==15?0:2;
            Check(!decoded.IsValid(),"wrong photograph");
            copy.PhotoSide=t.PhotoSide;
            copy.Stub=V.Envelope+act/4;
            Check(!decoded.IsValid(),"unresolved print");
            copy.Stub=t.Stub;
            copy.VisitorMask=0;
            Check(!decoded.IsValid(),"visitor mask lost");
            copy.VisitorMask=t.VisitorMask;
            decoded.VisitorRules=decoded.State.Night.Visitors=false;
            Check(!decoded.IsValid(),"visitor in previous room");
            int start=s.Now;
            while(t.Step!=TurnStep.Landing && s.Phase==Phase.Fight) {
                match.Tick();
                if(s.Latest?.At==s.Now || t.At==s.Now) Check(view.IsValid(),"visitor at impact "+act);
                Check(s.Now-start<1800,"visitor stuck");
            }
            foreach(var h in s.Hits.Where(h=>h.Order==0 && h.From>=0)) {
                Check(h.Tape==0 && h.Combo==0,"ordinary bonuses stayed on the shelf");
                tries[act]++; contacts++;
            }
            Check(t.CutCount==1 && t.Cuts[0].Joke==Gag.Visitor && t.Cuts[0].Stub==t.Stub &&
                t.Cuts[0].From==t.Cuts[0].Speak,"visitor comic "+act);
            Check(view.IsValid(),"visitor end "+act);
            runs++;
        }
        Check(tries.All(x=>x>=3*repeats),"all guests acted");
        Console.WriteLine($"Visitors · 10M prints, {V.Count} outcomes, {runs} current/0.28 pairs, {contacts} opening contacts");
    }
}
