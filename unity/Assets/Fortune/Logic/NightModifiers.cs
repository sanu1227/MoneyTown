using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        int tookFor, guardSkill, chargeCutoff, pulledFrom, pulledBy;
        bool healingPassed;
        bool Primary => s.Streak==0;
        bool Personal => Primary && starter>=0 && partner<0;
        bool SpecialHit => current.Code==C.Rival || current.Code==C.Launch;
        void Modify(ref int to,ref int amount,Impact h)
        {
            tookFor=pulledFrom=pulledBy=None;
            healingPassed=false;
            guardSkill=0;
            if(amount==0) return;
            int by=h.From;
            if(Primary) {
                if(played==100) amount-=Sign(amount);
                int mask=Matching(Drawn);
                for(int i=-1;i<Count;i++) if(P(i).MagnetTime>chargeCutoff) mask&=~Bit(i);
                if(mask!=0 && current.Code!=C.Launch) {
                    int choice=Choose(mask);
                    Status(choice).Magnet=false;
                    pulledBy=P(choice).MagnetBy;
                    lastPulled=choice;
                    if(choice!=to) {
                        pulledFrom=to;
                        to=choice;
                        if(to>=0 && pulledFrom>=0 && by>=0 && by!=to) Badge(pulledBy,13);
                        if(Set(to,13,3)) Shield(to,3);
                        if(amount<0 && Use(to,190)) amount=-Up(-amount);
                    }
                }
            }
            ModifyRival(ref to,ref amount);
            if(amount>0) {
                var person=P(to);
                if(person.HandOff!=None && person.HandOffAt<s.Roll) {
                    healingPassed=to!=person.HandOff;
                    to=person.HandOff;
                    person.HandOff=None;
                    person=P(to);
                }
                if(person.Coupon>0) { amount=Math.Max(0,amount-person.Coupon); person.Coupon=0; }
                if(Status(to).Sugar && amount>0) { amount+=3; Flavor(to,true); }
                if(Status(to).Ice && amount>0 && !current.Is(Rush)) {
                    Status(to).Ice=false;
                    Reserve(by,to,amount,C.Frost,to);
                    amount=0;
                }
                return;
            }
            if(amount==0) return;
            int loss=-amount;
            bool shared=current.Is(Shared);
            if(Primary && starter==Foe && h.Cause==Technique.Basic && to>=0) {
                int horns=0;
                for(int i=0;i<Count;i++) if(P(i).Aim!=0) horns|=Bit(i);
                if(horns!=0) {
                    int extra=Choose(horns),horn=P(extra).Aim; P(extra).Aim=0;
                    if(Pick(Count+1)==Count) to=extra;
                    if(to==extra) Hit(extra,Foe,-3,horn,Retaliation);
                }
            }
            if(to>=0 && !shared) {
                int guard=0;
                for(int i=0;i<Count;i++) {
                    int kind=P(i).PendingGuard;
                    if((kind==30 && by==Foe) || (kind==233 && i!=to)) guard|=Bit(i);
                }
                int substitute=Choose(guard);
                if(substitute>=0) {
                    guardSkill=P(substitute).PendingGuard; P(substitute).PendingGuard=0;
                    if(substitute==to) Shield(to,2);
                } else {
                    substitute=RandomReady(28,to);
                    if(substitute>=0) { Use(substitute,28,to); guardSkill=28; loss--; }
                }
                if(substitute>=0 && substitute!=to) { tookFor=to; to=substitute; }
                int receipt=RandomReady(41,tookFor==None?to:tookFor);
                if(receipt>=0 && Use(receipt,41,to)) Shield(to,2);
            }
            var p=P(to);
            if(Primary && partner>=0) {
                for(int i=0;i<Count;i++) if(P(i).Bus) {
                    P(i).Bus=false;
                    if(loss>0) { loss--; Hit(i,Coin()?starter:partner,-1,247,Shared); }
                    Hit(i,starter,1,247); Hit(i,partner,1,247);
                }
            }
            if(!shared && to>=0 && loss>=2) {
                int mask=0;
                for(int i=0;i<Count;i++) if(P(i).Insurance!=0) mask|=Bit(i);
                int owner=Choose(mask);
                if(owner>=0) {
                    int part=Math.Min(2,loss/2),policy=P(owner).Insurance,friend=Friend(to);
                    loss-=part; P(owner).Insurance=0;
                    int save=priority; priority=0;
                    Hit(owner,friend,-part,policy,Shared);
                    if(policy==NightRecipe.Candy) { Hit(owner,to,1,policy); Hit(owner,friend,1,policy); }
                    priority=save;
                }
            }
            if(p.Prepaid>0 && to>=0) {
                int aid=Math.Min(s.MaxTeam-s.Team,p.Prepaid);
                s.Team+=aid; s.Players[to].Saved+=aid; p.Prepaid=0;
                h.Aid=aid;
            }
            if(P(by).StopBy>=0 && loss>0) {
                int owner=P(by).StopBy; P(by).StopBy=None;
                loss--; Hit(owner,by,-1,58,Retaliation);
            }
            if(loss>0 && p.Bumper>0) { loss+=p.Bumper; p.Bumper=0; }
            if(loss>0 && Status(to).Ice) { loss+=2; Thaw(to,by); }
            if(loss>0 && Status(to).Salt) {
                loss+=2; Flavor(to,false);
                if(Use(to,216,by)) Season(to,by,false);
            }
            if(loss>0 && current.Is(Discharge) && Use(to,95)) { loss=0; Shield(to,1); }
            if(loss>0 && SpecialHit && Use(to,37)) loss-=Math.Min(2,loss);
            if(loss>0 && SpecialHit && Use(to,95)) loss--;
            if(loss>0 && to>=0 && by>=0 && !shared) {
                if(Use(by,8,to)) { loss--; Ignite(by,to,8); }
                if(loss>0 && Use(to,39,by)) { loss--; Shield(by,1); }
            }
            if(loss>0 && by==Foe) {
                for(int i=0;i<Count;i++) if(Use(i,149)) Shield(Coin()?to:i,2);
            }
            if(loss>0 && by>=0) {
                for(int i=0;i<Count;i++) if(i!=by && P(i).Spotlight) {
                    P(i).Spotlight=false; loss+=2;
                }
            }
            if(loss>0 && to>=0) for(int i=0;i<Count;i++)
                if(i!=to && Use(i,164,to)) Shield(to,Math.Max(1,Strip(i,3,by)));
            int side=SideOf(to);
            if(loss>0 && sideCover[side]>0) { loss=Math.Max(0,loss-sideCover[side]); sideCover[side]=0; }
            if(loss>0 && p.Change>0) { loss--; p.Change=0; Hit(to,to,1,122); }
            if(loss>0 && p.Locker!=0) {
                int held=Math.Min(loss,p.Locker==32?2:3), code=p.Locker;
                loss-=held;
                p.Locker=0;
                Reserve(p.Owes,to,-held,code);
            }
            if(loss>0 && p.PupCode!=0) {
                loss=Math.Max(0,loss-2);
                int original=p.DogBy;
                p.PupCode=0; Status(to).Summons--;
                Retire(to,Dog,by,original);
            }
            h.Blocked=Strip(to,Math.Max(0,loss),by);
            amount=-Math.Max(0,loss-h.Blocked);
        }

        void AfterAction()
        {
            if(partner>=0) return;
            if(starter<0) {
                if(SpecialHit)
                    for(int i=0;i<Count;i++) if(Use(i,23)) Summon(i,Turret,23);
                return;
            }
            int me=starter,t=root.To,sign=root.Sign;
            var self=P(me);
            if(self.DuplicateAt!=None) {
                Hit(me,self.DuplicateAt,sign,Suit(5),Duplicate);
                self.DuplicateAt=None;
            }
            for(int i=0;i<Count;i++) if(i!=me && P(i).Mic!=0) {
                int source=P(i).Mic; P(i).Mic=0;
                Hit(me,Any(),-2,source);
            }
            if(Use(me,14)) Summon(me,Turret,14);
            if(Use(me,70)) {
                var photo=FriendPhoto(me);
                Hit(me,Any(),photo.Sign*2,70,Duplicate);
            }
            if(Use(me,83)) {
                var photo=FriendPhoto(me);
                Hit(me,photo.To,-photo.Sign*2,83,Duplicate);
            }
            if(Use(me,98,t)) Reserve(me,t,3*sign,98);
            if(self.Acts==2 && Use(me,107)) {
                int victim=Choose(self.Hitters); Reserve(me,victim==None?Foe:victim,-2,107);
            }
            if(self.Acts==1 && Status(me).Pending==0 && Ready(me,111) && !HasReservation(me)) {
                Use(me,111,t);
                Reserve(me,t,sign,111);
            }
            if(Use(me,146,t)) { if(Pick(4)==0) Hit(me,t,sign*4,146); else Shield(me,1); }
            if(Use(me,210)) { Season(me,Foe,false); Season(me,me,true); }
            if(Set(me,10)) {
                int amount=Coin()?2:-2;
                Hit(me,t,amount,Suit(10));
                if(Set(me,10,3)) Hit(me,Opposite(t),amount,Suit(10,3));
            }
            if(Set(me,12)) Ice(me,Foe);
            if(playSlot==2 || playSlot==3) {
                if(Use(me,97)) { int a=Any(); Electricity(me,a); Electricity(me,Other(a)); }
                if(Use(me,151)) Hit(me,Pick(6)%2==0?me:Foe,-2,151);
                if(Set(me,1)) Summon(me,Duck,Suit(1));
                if(Set(me,5)) { self.DuplicateAt=t; self.MirrorAt=t; self.ShotAt=s.Roll; }
                if(Set(me,14)) Balloon(me,me,2,Suit(14));
            }
        }
        bool HasReservation(int by)
        {
            foreach(var d in delays) if(d.Work.By==by && d.Kind==0) return true;
            return false;
        }
    }
}
