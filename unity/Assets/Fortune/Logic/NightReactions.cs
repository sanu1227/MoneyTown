using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        void Duet()
        {
            int a=starter,b=partner,t=root.To,sign=root.Sign;
            n.DuetMask|=(1<<a)|(1<<b);
            duetCount++;
            if(!n.Dispensed) {
                n.Dispensed=true;
                int code=C.MachineBase+n.Machine;
                switch(n.Machine) {
                    case 0: Hit(a,Side(),2,code); break;
                    case 1: Hit(a,t,sign*2,code); break;
                    case 2: Hit(a,t,-sign*2,code); break;
                    case 3: Hit(a,Other(t),sign*2,code); break;
                    case 4: Hit(a,Side(),Coin()?4:-4,code); break;
                }
            }
            priority=1;
            if(Use(b,35,a)) Shield(a,2);
            if(duetCount==1 && Use(b,135)) { Shield(a,1); Shield(b,1); }
            if(root.Delta<0 && Use(t,133)) Charge();
            for(int i=0;i<Count;i++) {
                var p=P(i);
                bool performer=i==a || i==b;
                int mate=i==a?b:a;
                if(p.FrontRow) { p.FrontRow=false; Shield(b,2); }
                if(p.Echo) { p.Echo=false; Hit(b,t,sign*2,242); }
                if(p.Guitar) { p.Guitar=false; Electricity(i,a); Electricity(i,b); }
                if(p.Slippers) { p.Slippers=false; Hit(i,Friend(i),4,109); }
                if(performer) {
                    if(Use(i,11)) Boom(i,Coin()?a:b,2,11);
                    if(Use(i,21,mate)) Summon(mate,Dog,21);
                    if(Use(i,91)) {
                        int charged=Coin()?a:b;
                        Electricity(i,charged); Hit(i,charged==a?b:a,1,91);
                    }
                    if(Use(i,132)) Hit(i,Any(),2*sign,132);
                    if(Use(i,179)) { Status(mate).Ice=false; Ice(i,Foe); }
                    if(Use(i,219,mate)) { Season(i,mate,true); Shield(mate,1); }
                }
                if(Use(i,77)) { Hit(i,a,-sign,77); Hit(i,b,-sign,77); }
                if((!performer || (Count==2 && i==b)) && Use(i,134,t)) Hit(i,t,-1,134);
                if(Use(i,139)) {
                    if(t==b) Hit(i,b,3,139); else Hit(b,t,2*sign,139);
                }
                if(Use(i,207,t)) Balloon(i,t,2,207);
                if(Set(i,9,3)) Hit(i,Choose(Everyone&~Bit(a)&~Bit(b)),-2,Suit(9,3));
                if(n.DuetMask==(1<<Count)-1) Badge(i,9);
            }
        }

        void Reactions(Impact h)
        {
            int by=h.From, t=h.To, change=h.Delta, loss=-change;
            bool hurt=change<0, healed=change>0, misfire=h.From>=0 && t>=0 && hurt && !current.Is(Shared);
            var person=P(t);
            if(tookFor>=0) {
                if(h.Blocked>0 && change==0) Badge(t,2);
                if(Set(t,2,3)) { Shield(t,1); Shield(tookFor,1); }
                if(guardSkill==233 && hurt) Hit(t,by,-Math.Min(6,loss*2),233,Retaliation);
            }
            if(pulledFrom!=None) {
                if(hurt && Use(t,193,Foe)) Hit(t,Foe,-2,193);
                for(int i=0;i<Count;i++) {
                    if(t==Foe && hurt && Use(i,191,Foe)) Hit(i,Foe,-1,191);
                    if(Use(i,195,pulledFrom)) Hit(i,pulledFrom,-Sign(h.Raw)*2,195);
                }
            }
            if(h.Order==2 && change!=0) {
                for(int i=0;i<Count;i++) if(by==i || t==i) {
                    if(Use(i,81,t)) Hit(i,t,Sign(change),81);
                    if(Use(i,136)) Charge(2);
                }
            }
            if(hurt) {
                if(Use(by,0,t)) Ignite(by,t,0);
                if(Use(by,84,t)) Electricity(by,t);
                if(Use(by,119,t)) sideCover[SideOf(t)]=2;
                if(Use(by,120,t)) person.Coupon=2;
                if(Use(by,196,t)) Balloon(by,t,2,196);
                if(Set(by,0)) Ignite(by,t,Suit(0));
                if(Set(by,7)) Reserve(by,t,-1,Suit(7));
                if(t==Foe && Use(by,161)) {
                    int seat=None;
                    for(int i=0;i<Count;i++) if(i!=by && P(i).LastHit>0 &&
                        (seat==None || P(i).LastHit>P(seat).LastHit)) seat=i;
                    Hit(by,seat==None?by:seat,2,161);
                }
                if(t>=0) {
                    if(Use(t,9,by)) Ignite(t,by,9);
                    if(loss>=4 && Use(t,10)) { Ignite(t,t,10); Ignite(t,Foe,10); }
                    if(Status(t).Hits==2 && Use(t,20)) Summon(t,Turret,20,Coin()?t:by,true);
                    if(Use(t,56,by)) Reserve(t,by,-2,56);
                    if(Use(t,62)) Hit(t,Any(),-2,62,Retaliation);
                    if(priorVictim==t && Use(t,63,by)) Hit(t,by,-3,63,Retaliation);
                    if(loss>=4 && Use(t,66,by)) Hit(t,by,-2,66,Retaliation);
                    if(by==t && Use(t,67)) Hit(t,Other(t),-Math.Min(loss,3),67,Retaliation);
                    if(Use(t,69,by)) P(by).Rebate=t+1;
                    if(Ready(t,93)) Electricity(t,t);
                    if(Use(t,105,Foe)) Reserve(t,Foe,-Up(loss),105);
                    if(Status(t).Hits==2 && Use(t,106,t)) Reserve(t,t,1,106);
                    if(person.Food>0) { Hit(t,t,person.Food,108); person.Food=0; }
                    if(Use(t,122)) person.Change=1;
                    if(Use(t,150)) { person.LooseCoin=true; person.CoinAt=s.Roll; }
                    if(Use(t,168,by)) Ice(t,by);
                    if(Status(t).Hits==2 && Use(t,175)) { Shield(t,3); Ice(t,t); }
                    if(loss>=3 && Use(t,178)) { Ice(t,Friend(t)); Hit(t,t,2,178); }
                    if(by==Foe && Use(t,218,by)) Season(t,by,false);
                    if(Use(t,220)) { Status(t).Salt=Status(t).Sugar=false; Shield(t,2); }
                    if(Set(t,4)) { P(by).Bumper++; person.BumperBy=by; person.BumperAt=s.Roll; }
                    if(Set(t,13)) Magnet(t,Foe);
                }
                if(misfire) {
                    if(Use(t,25,by)) Summon(t,Duck,25,by);
                    if(by!=t && Use(by,50,t)) Hit(by,t,2,50);
                    if(Use(t,64)) Hit(t,Coin()?by:Foe,-3,64,Retaliation);
                    if(Use(t,94,by)) Electricity(t,by);
                    if(by!=t && Use(by,104,t)) Reserve(by,t,3,104);
                    if(Use(t,167,by)) P(by).Job=t+1;
                    if(Use(t,189,by)) Magnet(t,by);
                    if(Use(by,221,t)) { Season(by,t,true); Hit(by,t,1,221); }
                    if(Set(by,8)) Reserve(by,t,1,Suit(8));
                }
                if(P(by).Rebate>0 && by!=t) { Hit(P(by).Rebate-1,by,-1,69); P(by).Rebate=0; }
            }
            if(h.Raw>0) {
                if(Set(by,15)) Season(by,Ally(),true);
                if(h.Overflow>0) {
                    if(Use(t,24)) Summon(t,Drone,24);
                    if(Use(by,42)) Hit(by,Other(t),-Math.Min(3,h.Overflow),42);
                    if(Use(by,55)) Hit(by,Other(t),Math.Min(4,h.Overflow),55);
                    if(!healed && Use(by,78)) Hit(by,Other(t),2,78);
                    if(Use(t,108)) person.Food=Math.Min(3,h.Overflow);
                    if(!healed && Use(by,147)) Hit(by,Other(t),Math.Min(h.Overflow,2),147);
                    if(Set(by,3,3)) Shield(t,Math.Min(h.Overflow,3));
                }
            }
            if(healed) {
                if(Use(t,7)) {
                    int victim=Choose(Matching(Lit));
                    if(victim==None) Ignite(t,t,7);
                    else { ClearSpark(victim); Boom(t,victim,2,7); }
                }
                if(Use(t,22)) {
                    int index=FindParcel(t,true,false);
                    if(index>=0) Wake(index);
                    else if(person.PupCode!=0) { person.PupCode=0; Status(t).Summons--; Shield(t,2); Retire(t,Dog,t,person.DogBy); }
                    else Summon(t,Duck,22);
                }
                if(Use(t,48)) Hit(t,Any(),-4,48);
                if(Use(t,49)) Hit(t,Friend(t),2,49);
                if(by==Foe && Use(t,51)) person.Heart=51;
                if(by>=0 && by!=t && Use(t,76,by)) Hit(t,by,Math.Min(3,change),76);
                if(Use(t,90,by)) Electricity(t,by);
                if(by!=t && Use(t,121,by)) Hit(t,by,-1,121);
                if(Use(by,125)) Hit(by,Coin()?by:Foe,-Math.Min(3,change),125);
                if(Use(by,140)) {
                    if(Coin()) Hit(by,t,3,140); else Hit(by,by,-3,140);
                }
                if(Use(by,153,t)) Hit(by,t,Coin()?4:-4,153);
                if(by>=0 && by!=t && Use(t,163,by)) Shield(by,2);
                if(Use(t,176,by)) Ice(t,by);
                if(Use(t,188)) Magnet(t,Any());
                if(t==Foe) {
                    if(Use(by,52)) Hit(by,Ally(),4,52);
                    if(Use(by,80)) Hit(by,by,Math.Min(change,3),80);
                    if(Use(by,112,t)) Hit(by,t,-Math.Min(change,4),112);
                    if(Use(by,118)) Hit(by,Ally(),Math.Min(change,2),118);
                    if(Use(by,137)) P(by).Spotlight=true;
                    if(Use(by,203,t)) Balloon(by,t,3,203);
                } else if(Set(by,3)) P(by).Heart=Suit(3);
            }
            if(h.Blunder && h.Cause!=Technique.Duet && Use(by,126)) Charge();
            priority=3;
            TeamResponses(h);
            ParcelHistory(h);
        }

        void TeamResponses(Impact h)
        {
            int t=h.To,by=h.From;
            bool hurt=h.Delta<0,healed=h.Delta>0;
            for(int i=0;i<Count;i++) {
                var p=P(i);
                if(Primary && p.LooseCoin && p.CoinAt<s.Roll) {
                    p.LooseCoin=false; Hit(i,starter,2,150);
                }
                if(hurt) {
                    if(t>=0 && p.Heart!=0) { Hit(i,t,2,p.Heart); p.Heart=0; }
                    if(dmgCount==2 && Use(i,6,t)) Ignite(i,t,6);
                    if(t>=0 && s.Team*2<s.MaxTeam && Use(i,38)) Shield(i,3);
                    if(t>=0 && SpecialHit && Use(i,53)) Hit(i,i,2,53);
                    if(t>=0 && i!=t && by==Foe && Use(i,65,Foe)) Hit(i,Foe,-1,65,Retaliation);
                    if(t==Foe && by==Foe && Use(i,79,Foe)) Hit(i,Foe,-1,79);
                    if(P(t).HitChain==2 && Use(i,92)) Hit(i,Other(t),-2,92);
                    if(s.Team*2<s.MaxTeam && Use(i,109)) p.Slippers=true;
                    if(s.Team*4<s.MaxTeam && Use(i,148)) Hit(i,Side(),6,148);
                    if(t>=0 && by>=0 && by!=i && !current.Is(Shared) && Use(i,160,t)) Hit(i,t,2,160);
                    if((partyHits&Bit(i))!=0 && (partyHits&~Bit(i))!=0 && Use(i,165)) {
                        Hit(i,i,1,165); Hit(i,Choose(partyHits&~Bit(i)),1,165);
                    }
                    if(p.BumperBy==by && p.BumperAt<s.Roll && Set(i,4,3))
                        Hit(i,by,-Math.Min(3,-h.Delta),Suit(4,3),Retaliation);
                    if(p.Bestie==t && !p.Paired) { p.Paired=true; Hit(i,i,2,Suit(11)); }
                    if(p.LinkAt<s.Roll && p.ShockLink!=None && (t==p.ShockLink || t==p.Drag)) {
                        int other=t==p.ShockLink?p.Drag:p.ShockLink;
                        p.ShockLink=p.Drag=None;
                        if(p.LinkCode==237) { Electricity(i,other); Hit(i,by,-2,237); }
                        else Hit(i,other,p.LinkCode==86?-1:-2,p.LinkCode);
                    }
                }
                if(healed) {
                    if(by==Foe && t==Foe && Use(i,123)) Hit(i,i,2,123);
                    if(t>=0 && Set(i,6)) Electricity(i,t);
                    if(p.Bestie==t && Set(i,11,3)) Hit(i,Foe,-2,Suit(11,3));
                }
                if(hurt || healed) {
                    if(p.Partner>=0 && (t==i || t==p.Partner)) {
                        int other=t==i?p.Partner:i;
                        p.Partner=None;
                        Hit(i,other,2*Sign(h.Delta),154);
                    }
                    if(p.MirrorAt==t && p.ShotAt<s.Roll && Set(i,5,3))
                        Hit(i,Other(t),2*Sign(h.Delta),Suit(5,3),Duplicate);
                }
            }
        }
    }
}
