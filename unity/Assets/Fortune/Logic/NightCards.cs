using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        // The switch keys are the stable part IDs emitted by Sync-Night.cjs.
        // A transformation replaces only its first matching skill this fight.
        void Card(int me,int target,int id)
        {
            if(NightRecipe.Is(id)) { Cook(me,target,id); return; }
            int a,b,c,mask,sign=root.Sign;
            var self=P(me);
            void Send(int to,int amount,int flags=0) => Hit(me,to,amount,id,flags);
            void Later(int to,int amount) => Reserve(me,to,amount,id);
            void Pair(int first,int second) { int t=Any(); Send(t,first); Send(Other(t),second); }
            switch(id) {
                // Fireworks
                case 1: Ignite(me,target,id,1); break;
                case 2: Ignite(me,target,id); Ignite(me,Other(target),id); break;
                case 3:
                    a=Choose(Matching(Lit));
                    if(a==None) { a=target; Ignite(me,a,id); }
                    else { ClearSpark(a); Boom(me,a,2,id); }
                    Ignite(me,Other(a),id); break;
                case 4: Boom(me,Coin()?me:Foe,2,id); break;
                case 5:
                    a=Any(); b=Other(a);
                    Ignite(me,a,id); Ignite(me,b,id); Ignite(me,Coin()?a:b,id); break;
                case 12:
                    for(int i=0;i<3;i++) {
                        a=Any(); b=Status(a).Spark?3:2;
                        if(b==3) ClearSpark(a);
                        Boom(me,a,b,id);
                    }
                    break;
                // Summoning
                case 15: Summon(me,Turret,id,target); break;
                case 16: Summon(me,Dog,id); break;
                case 17: Summon(me,Drone,id); break;
                case 18:
                    a=Any(); Summon(me,Duck,id,a); Summon(me,Duck,id,Other(a)); break;
                case 19: Summon(me,self.PetKind==0?Turret:self.PetKind,id); break;
                case 26:
                    Summon(me,Duck,id); Summon(me,Turret,id,None,true); Summon(me,Drone,id,None,true); break;
                // Protection
                case 29: Shield(target!=me?me:Friend(me),2); break;
                case 30: self.PendingGuard=id; break;
                case 31:
                    mask=Matching(Bare,Allies);
                    a=Choose(mask);
                    if(a==None) Shield(Ally(),2);
                    else {
                        b=Choose(mask&~Bit(a));
                        Shield(a,b==None?2:1);
                        if(b!=None) Shield(b,1);
                    }
                    break;
                case 32: self.Locker=id; self.Owes=me; break;
                case 33: a=Friend(me); Shield(a,3+Strip(me,1,me)); break;
                case 40: for(int i=0;i<3;i++) Shield(Ally(),2); break;
                // Treatment
                case 43: Send(SameSide(target),2); break;
                case 44: Shield(me,1); Send(Ally(),1); break;
                case 45: a=Friend(me); Send(a,1); Send(Count==2?me:Choose(Allies&~Bit(me)&~Bit(a)),1); break;
                case 46: Send(Pick(4)==0?Foe:Ally(),3); break;
                case 47: Send(Any(),4); break;
                case 54: Send(Ally(),3); Send(Foe,3); Send(Ally(),3); break;
                // Counterattack
                case 57: Send(self.Hitter==None?me:self.Hitter,-2,Retaliation); break;
                case 58: P(target).StopBy=me; break;
                case 59:
                    if(self.Hitter==None) Shield(me,2);
                    else Send(self.Hitter,-Math.Min(4,self.Loss),Retaliation);
                    break;
                case 60: self.Aim=id; break;
                case 61: a=Strip(me,3,me); if(a==0) Shield(me,2); else Send(target,-a,Retaliation); break;
                case 68:
                    if(self.Hitter==None) Send(Any(),-2,Retaliation);
                    else {
                        Send(self.Hitter,-2,Retaliation);
                        if(self.Earlier!=None) Send(self.Earlier,-2,Retaliation);
                        if(self.Oldest!=None) Send(self.Oldest,-2,Retaliation);
                    }
                    break;
                // Photography
                case 71: Send(target,sign*Up(Math.Abs(root.Amount)),Duplicate); break;
                case 72: Send(Other(target),sign*2,Duplicate); break;
                case 73:
                    var film=P(Foe).Basic.Known?P(Foe).Basic:root;
                    Send(film.Sign>0?Foe:me,film.Sign*3,Duplicate); break;
                case 74: Hit(Friend(me),Any(),2*sign,id,Duplicate); break;
                case 75: a=Sign(root.Delta!=0?root.Delta:recent.Known?recent.Delta:root.Amount); Pair(a,a); break;
                case 82:
                    for(int i=1;i>=0;i--) Send(Any(),2*(previous[i].Known?previous[i].Sign:sign),Duplicate);
                    Send(Any(),2*sign,Duplicate); break;
                // Electricity
                case 85:
                    if(Status(target).Charge) Zap(target,me,id);
                    else Electricity(me,target);
                    break;
                case 86: Link(me,me,target==me?Friend(me):target,id); break;
                case 87:
                    mask=Matching(Wired);
                    if(mask==0) Electricity(me,Any());
                    else for(int i=0;i<2 && mask!=0;i++) {
                        a=Choose(mask); Zap(a,me,id); mask=Matching(Wired)&~Bit(a);
                    }
                    break;
                case 88: Pair(-2,-1); break;
                case 89:
                    a=Choose(Matching(Wired,Allies));
                    if(a==None) Shield(Ally(),2);
                    else { Ground(a); Electricity(me,Foe); }
                    break;
                case 96:
                    a=Any();
                    for(int i=0;i<3;i++) { Send(a,-2,Discharge); a=Other(a); }
                    break;
                // Reservations
                case 99: Later(target,-2); break;
                case 100: Reserve(me,target,sign*2,id,me); break;
                case 101: self.Prepaid=3; break;
                case 102: a=Ally(); P(a).Locker=id; P(a).Owes=me; break;
                case 103:
                    a=FindParcel(me,false);
                    if(a>=0) Wake(a); else Reserve(me,Ally(),2,id,me);
                    break;
                case 110: Later(me,3); Later(Friend(me),3); Later(Foe,3); break;
                // Returns
                case 113: Send(target,-2*sign); break;
                case 114: Send(Opposite(target),-2*sign); break;
                case 115:
                    a=None;
                    for(int i=0;i<Count;i++) if(i!=me && P(i).LastHit>0 &&
                        (a==None || P(i).LastHit>P(a).LastHit)) a=i;
                    if(a==None) Send(Ally(),1); else { Send(a,Math.Min(3,P(a).Loss)); Send(me,-1); }
                    break;
                case 116:
                    var refund=previous[0].Known?previous[0]:root;
                    Send(refund.To,-Sign(refund.Delta)*Math.Min(4,Math.Abs(refund.Delta))); break;
                case 117: if(sign>0) Send(Any(),2); else Shield(target,2); break;
                case 124:
                    Send(target,-sign*2);
                    for(int i=0;i<2;i++) {
                        var rec=previous[i].Known?previous[i]:root;
                        Send(rec.To,-rec.Sign*2);
                    }
                    break;
                // Stage crew
                case 127: if(sign<0) Charge(); else Shield(Friend(me),2); break;
                case 128: Send(lastPartner>=0?lastPartner:Friend(me),2); break;
                case 129: self.FrontRow=true; break;
                case 130: self.Mic=id; break;
                case 131: Charge(); Send(me,1); Send(Friend(me),1); break;
                case 138: Charge(s.Capacity); Send(Ally(),2); Send(Foe,2); break;
                // Arcade
                case 141:
                    a=Pick(6);
                    if(a==0) Send(Foe,-6); else if(a<=2) Send(me,-2); else self.WheelMiss=true;
                    break;
                case 142: Send(Coin()?Foe:Friend(me),1<<Pick(3)); break;
                case 143: a=Pick(3); Send(a==1?Ally():Foe,a==0?-4:4); break;
                case 144: if(Coin()==Coin()) Send(Foe,-4); else Send(me,-2); break;
                case 145: a=Pick(3); if(a==0) Shield(me,2); else if(a==1) Ignite(me,me,id); else Electricity(me,me); break;
                case 152:
                    for(int i=0;i<3;i++) {
                        a=Pick(3); Send(a==0?Foe:Ally(),a==0?-3:a==1?2:-2);
                    }
                    break;
                // Friendship
                case 155: Send(target,1); Send(Other(target),1); break;
                case 156: a=Friend(me); Link(me,target,a==target?me:a,id); break;
                case 157: self.HandOff=Friend(me); self.HandOffAt=s.Roll; break;
                case 158: self.Insurance=id; break;
                case 159: a=Friend(me); Send(me,1); Send(a,1); Shield(a,1); break;
                case 166: a=Friend(me); Send(me,2); Send(a,2); Hit(Coin()?me:a,Foe,-3,id); break;
                // Ice
                case 169: if(Status(target).Ice) Send(target,-3); else Ice(me,target); break;
                case 170:
                    Ice(me,me); Ice(me,Ally());
                    for(int i=0;i<Count;i++) Shield(i,1);
                    break;
                case 171: a=Any(); Ice(me,a); Ice(me,Other(a)); break;
                case 172:
                    mask=Matching(Frozen);
                    if(mask==0) Ice(me,Foe);
                    else for(int i=0;i<2 && mask!=0;i++) { a=Choose(mask); mask&=~Bit(a); Send(a,-2); }
                    break;
                case 173:
                    mask=Matching(Frozen,Allies);
                    if(mask==0) Send(me,1);
                    while(mask!=0) { a=Choose(mask); mask&=~Bit(a); Status(a).Ice=false; Send(a,2); }
                    break;
                case 180: a=Ally(); Ice(me,a); Ice(me,Friend(a)); Ice(me,Foe); Pair(-2,-2); break;
                // Magnet
                case 183: Magnet(me,target); break;
                case 184: a=Choose(Matching(Drawn)); if(a==None) Magnet(me,me); else Send(a,-3); break;
                case 185: a=Coin()?me:Foe; Magnet(me,a); Shield(a,2); break;
                case 186: Magnet(me,Ally()); Send(Foe,-2); break;
                case 187: Magnet(me,self.Hitter==None?me:self.Hitter); break;
                case 194: a=Any(); b=Other(a); Send(Any(),-Math.Min(6,2+Strip(a,4,me)+Strip(b,4,me))); break;
                // Balloons
                case 197: Balloon(me,target,2,id); break;
                case 198: a=MostBalloons(); Send(a,-1-Status(a).Balloons); Status(a).Balloons=0; break;
                case 199: for(int i=0;i<Count;i++) Balloon(me,i,1,id); Balloon(me,Foe,2,id); break;
                case 200: Balloon(me,Ally(),3,id); break;
                case 201: a=Status(me).Balloons; Status(me).Balloons=0; Balloon(me,Foe,Math.Max(a,1),id); break;
                case 208:
                    a=Any(); b=Other(a); c=Choose(Everyone&~Bit(a)&~Bit(b));
                    Balloon(me,a,3,id); Balloon(me,b,2,id); Balloon(me,c,1,id); break;
                // Kitchen
                case 211: Season(me,target,false); break;
                case 212: Season(me,target,true); break;
                case 213: a=Any(); Season(me,a,true); Send(a,2); break;
                case 214:
                    a=Any(); b=Other(a); Season(me,a,false); Season(me,b,true); Send(a,-1); Send(b,1); break;
                case 215:
                    mask=Matching(Salty);
                    if(mask==0) Season(me,Foe,false);
                    for(int i=0;i<3 && mask!=0;i++) { a=Choose(mask); mask&=~Bit(a); Send(a,-1); }
                    break;
                case 222:
                    a=Ally(); Season(me,Foe,false); Send(Foe,-2); Season(me,a,true); Send(a,2); Send(Any(),-2); break;

                // Weapon + skill pairs. IDs 224..255 always track the catalogue order.
                case 224: Ignite(me,target,id); Ignite(me,target,id); Ignite(me,Other(target),id); break;
                case 225: Boom(me,Pick(3)==0?me:Foe,4,id); break;
                case 226: Summon(me,Turret,id); Summon(me,Drone,id); break;
                case 227: Summon(me,Fiery,id,target); break;
                case 228:
                    a=Ally(); b=Friend(a); Shield(a,2); Shield(b,2); self.Await=Bit(a)|Bit(b); break;
                case 229: a=Ally(); Shield(a,3); self.BounceBy=a; break;
                case 230: Send(target,2); Send(target,2); Send(target,2); break;
                case 231: Send(Ally(),2); break;
                case 232:
                    if(self.Hitter!=None) Send(self.Hitter,-2,Retaliation); else Shield(me,1);
                    if(self.Earlier!=None) Send(self.Earlier,-2,Retaliation); else Shield(me,1);
                    break;
                case 233: self.PendingGuard=id; break;
                case 234: Send(target,sign,Duplicate); Send(Other(target),sign,Duplicate); Send(target,sign,Duplicate); break;
                case 235:
                    var snap=FriendPhoto(me);
                    Send(snap.To,-snap.Sign*3,Duplicate); Send(Other(snap.To),snap.Sign*2,Duplicate); break;
                case 236:
                    a=Any(); b=Other(a); Electricity(me,a); Electricity(me,b);
                    P(a).ChargeTwin=b; P(b).ChargeTwin=a; break;
                case 237: Link(me,me,Friend(me),id); break;
                case 238: Later(target,-3); break;
                case 239:
                    var saved=self.Basic.Known?self.Basic:root;
                    Later(saved.To,2*saved.Sign); Later(target,2*sign); break;
                case 240:
                    Send(latestPlayerHurt.Known?latestPlayerHurt.To:Ally(),sideLoss[1]>0?Math.Min(3,sideLoss[1]):-1);
                    Send(Foe,sideLoss[0]>0?Math.Min(3,sideLoss[0]):-1); break;
                case 241: a=Any(); P(a).Locker=id; P(a).Owes=me; break;
                case 242: Charge(2); self.Echo=true; break;
                case 243: Charge(); self.Guitar=true; break;
                case 244:
                    a=Pick(3); if(a==0) Send(Foe,-5); else if(a==1) Send(Ally(),5);
                    else { Send(Foe,-3); Send(Ally(),-3); }
                    break;
                case 245: Send(Any(),Coin()?4:-4); break;
                case 246:
                    a=Friend(me); b=Count==2?a:Choose(Allies&~Bit(me)&~Bit(a));
                    Send(me,1); Send(a,1); Send(b,1); Shield(b,1); break;
                case 247: self.Bus=true; break;
                case 248: Ice(me,Foe); Send(Foe,-3); Ice(me,Ally()); break;
                case 249: Ice(me,Foe); Magnet(me,Foe); break;
                case 250: Magnet(me,Foe); Shield(me,2); Shield(Friend(me),2); break;
                case 251: a=Choose(Matching(Drawn)); Balloon(me,a==None?(Coin()?me:Foe):a,3,id); break;
                case 252: Balloon(me,me,3,id); Balloon(me,Foe,3,id); break;
                case 253: a=Ally(); Balloon(me,a,2,id); Season(me,a,true); Send(a,2); break;
                case 254: a=Any(); Season(me,a,false); Send(a,-1); Season(me,a,true); Send(a,1); break;
                case 255: a=Any(); Season(me,a,false); Ice(me,a); Send(a,-2); break;
                default: throw new InvalidOperationException("unknown night card "+id);
            }
        }

        void AfterDirect(Impact h)
        {
            int code=current.Code, by=h.From;
            if(code==C.Rival) AfterSignature(h);
            if((code==47 || code==NightRecipe.HalfDose) && h.Overflow>0) Hit(by,h.To,-h.Overflow,code);
            if(code==NightRecipe.Instructions && h.Overflow>0) Hit(by,Opposite(h.To),-h.Overflow,code);
            if(code==230 && h.Overflow>0) {
                int to=Opposite(h.To);
                for(int i=0;i<queue.Count;i++) {
                    var shot=queue[i];
                    if(shot.Code==code && shot.Extra==0) { shot.To=shot.Orig=to; shot.Extra=1; queue[i]=shot; }
                }
            }
            if(code==231 && !current.Is(Delivered)) Reserve(by,h.Overflow>0?Foe:h.To,2,231,by);
            if(code==245 && h.Overflow>0 && !current.Is(Duplicate)) Hit(by,Other(h.To),4,245,Duplicate);
            if(code==141 && h.To==Foe && h.Delta<=-6 && P(by).WheelMiss) Badge(by,10);
            if(code==165 && h.Delta>0 && ++P(by).HitsTogether==2) Badge(by,11);
            if(current.Is(Handoff) && h.To==current.Extra && h.Delta<0) Badge(h.To,1);
            if(current.Is(Discharge) && h.To==current.Extra && h.Delta<0) Badge(h.To,6);
            if(code==42 && h.To>=0 && h.Delta<0) Badge(by,3);
            if(current.Is(Duplicate) && by>=0 && h.Delta<0 && h.To>=0) {
                var source=FriendPhoto(by);
                if(source.By!=by && source.To==h.To && source.Delta<0) Badge(by,5);
            }
        }

        void Link(int by,int a,int b,int code)
        {
            P(by).ShockLink=a;
            P(by).Drag=b;
            P(by).LinkCode=code;
            P(by).LinkAt=s.Roll;
        }
    }
}
