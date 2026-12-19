using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        void ModifyRival(ref int t,ref int amount)
        {
            for(int i=0;i<rivalCount;i++) if(Present(rivals[i]))
                using(Source(rivals[i])) ModifyFromRival(ref t,ref amount);
        }
        void ModifyFromRival(ref int t,ref int amount)
        {
            var r=rival;
            int by=current.By;
            if(amount==0 || current.Code==C.Launch) return;
            switch(Id) {
                case 8:
                    if(amount<0 && (t==r.Mark || t==r.Other)) {
                        amount=Math.Min(0,amount+2); r.Mark=r.Other=None;
                    }
                    break;
                case 12:
                    if(t==r.Mark) {
                        if(r.Flags==1 && amount<0) { amount--; r.Flags=2; }
                        else if(r.Flags==2 && amount>0) { amount++; r.Mark=None; }
                    }
                    break;
                case 25:
                    if(t==r.Mark && amount>0) {
                        amount=Math.Max(0,amount-2); r.Mark=None;
                        Electricity(Foe,t);
                    }
                    break;
                case 32:
                    if(t==r.Mark && amount>0) {
                        r.Mark=None; Reserve(Foe,t,amount,C.Rival); amount=0;
                    }
                    break;
                case 34:
                    if(t==r.Mark && amount<0) {
                        r.Mark=None; amount=0; Strike(by,-2);
                    }
                    break;
                case 41:
                    if(amount<0 && r.Store>0 && SideOf(by)==r.Number) {
                        amount=Math.Min(0,amount+r.Store); r.Store=0;
                    }
                    break;
                case 44: if(amount<0 && r.Mark==by) { amount++; r.Mark=None; } break;
                case 48:
                    if(t==r.Mark && amount<0) {
                        int exchange=Math.Min(2,-amount); amount+=exchange;
                        r.Mark=None; Strike(t,exchange);
                    }
                    break;
                case 50:
                    if(amount>0 && (t==r.Mark || t==r.Other)) {
                        t=t==r.Mark?r.Other:r.Mark; r.Mark=r.Other=None;
                    }
                    break;
                case 61: if(amount>0 && t==r.Mark) { amount++; r.Mark=None; Strike(t,-2); } break;
                case 65:
                    if(t==r.Mark && amount<0) { r.Mark=None; r.Debtor=by; r.Store=-amount; amount=0; }
                    break;
                case 68:
                    if(Primary && by==r.Mark && amount<0) {
                        amount--; r.Mark=None;
                        if(SideOf(t)==SideOf(by)) Strike(Foe,-2);
                    }
                    break;
                case 88:
                    if(amount<0 && t>=0 && r.Open) { amount++; r.Open=false; Charge(); }
                    break;
                case 94: if(s.Streak==2 && r.Open) { amount*=2; r.Open=false; } break;
                case 117: if(amount<0 && r.Mark==by) { r.Mark=None; Reserve(Foe,Foe,-2,C.Rival,by); } break;
            }
        }
        bool RivalDelivery(ref Shot shot)
        {
            switch(Id) {
                case 23: shot.To=Side(); break;
                case 33: shot.Amount=(rival.Number++%2==0)?-3:-1; break;
                case 100: if(shot.Amount==0) return false; break;
            }
            return true;
        }
        bool InterceptUmbrella(bool charge)
        {
            if(n.Zone!=45/4) return false;
            for(int i=0;i<rivalCount;i++) {
                var r=rivals[i];
                if(r.Art!=45 || !r.Open || r.Store!=0 || !Present(r)) continue;
                r.Store=charge?2:1; r.Open=false;
                return true;
            }
            return false;
        }
        void AfterSignature(Impact h)
        {
            int t=h.To;
            var r=rival;
            switch(Id) {
                case 3: if(Primary && h.Delta<0) Strike(Foe,-h.Delta); break;
                case 6: if(Primary) Strike(Opposite(t),h.Delta==0?-3:-1); break;
                case 32: if(current.Is(Delivered)) Strike(t,-1); break;
                case 40: if(Primary) Ignite(Foe,t,C.Rival); break;
                case 41: if(h.Overflow>0) { r.Store=Math.Min(3,h.Overflow); r.Number=SideOf(t); } break;
                case 43:
                    r.Store+=h.Overflow;
                    if(h.Order==1 && r.Store>0) Strike(Any(),-Math.Min(6,r.Store));
                    break;
                case 55:
                    if(h.Delta<0) for(int j=0;j<queue.Count;j++) {
                        var q=queue[j];
                        if(q.Code==C.Rival) { q.Orig=q.To=Other(t); queue[j]=q; }
                    }
                    break;
                case 57: if(h.Overflow>0) Season(Foe,Ally(),false); break;
                case 103: if(Primary && h.Blocked>0) Strike(Foe,-3); break;
                case 108: if(h.Blocked>0) queue.RemoveAll(q=>q.Caster==rival); break;
                case 111: if(Primary && r.Cycle%3==1) r.Wound=Math.Max(0,-h.Delta); break;
                case 116: if(Primary) Strike(t,-1-h.Overflow); break;
            }
        }

        void RivalResponse(Impact h)
        {
            for(int i=0;i<rivalCount;i++) if(Present(rivals[i]))
                using(Source(rivals[i])) RespondToHit(h);
        }
        void RespondToHit(Impact h)
        {
            var r=rival;
            int t=h.To, by=h.From, delta=h.Delta;
            bool after=r.Since!=0 && r.Since<s.Roll;
            switch(Id) {
                case 9: if(t==Foe && delta<0 && r.Mark==None) { r.Store=Math.Min(3,-delta); r.Mark=by; } break;
                case 14:
                    if(r.Open && delta>0 && (t==r.Mark || t==Foe)) { r.Open=false; Strike(t==Foe?r.Mark:Foe,Up(delta)); }
                    break;
                case 31:
                    if(t==r.Mark && delta<0 && r.Store>0) {
                        Strike(by,2);
                        if(--r.Store==0) Strike(Foe,-4);
                    }
                    break;
                case 49:
                    if(delta>0) { if(t<0) r.FoeCure+=delta; else r.TeamCure+=delta; }
                    break;
                case 52:
                    if(delta<0 && t==r.Mark) {
                        r.Mark=None; int a=Other(t); Strike(a,-1); Strike(Choose(Everyone&~Bit(a)&~Bit(t)),-1);
                    }
                    break;
                case 54: if(delta<0) { r.Number=r.Store; r.Store=-delta; } break;
                case 62: if(delta!=0 && !r.Photo.Known && current.Code!=C.Rival) r.Photo=new Record(h); break;
                case 63:
                    if(Primary && r.Mark==starter) { r.Mark=None; Strike(Other(t),root.Sign*2); Strike(starter,-root.Sign*2); }
                    break;
                case 70:
                    if(Primary && after && r.Sign!=0) {
                        if(root.Sign==r.Sign) Strike(t,r.Sign*3); else Strike(Foe,-2);
                        r.Sign=0;
                    }
                    break;
                case 73:
                    if(Primary && r.Number>0 && after) {
                        r.Number-=partner>=0?2:1;
                        if(r.Number<=0) Strike(starter,-3);
                    }
                    break;
                case 75:
                    if(Primary && after && (r.Flags&Bit(starter))!=0) {
                        Status(starter).Pending--;
                        r.Flags&=~Bit(starter); r.Number++;
                        Strike(starter,r.Number==1?1:r.Number==2?-2:-4);
                    }
                    break;
                case 80: if(Primary && partner>=0 && r.Mark!=None) { Strike(r.Mark,-2); r.Mark=None; } break;
                case 83:
                    if(Primary && partner>=0 && r.Open) {
                        r.Open=false;
                        if(Coin()==Coin()) Strike(t,root.Sign*3);
                        else { Strike(starter,-root.Sign); Strike(partner,-root.Sign); }
                    }
                    break;
                case 89:
                    if(delta<0 && (t==r.Mark || t==r.Other)) {
                        Strike(t==r.Mark?r.Other:r.Mark,2); r.Mark=r.Other=None;
                    }
                    break;
                case 93:
                    if(Primary && partner>=0 && r.Mark>=0) {
                        if((Bit(partner)|Bit(starter))==(Bit(r.Mark)|Bit(r.Other))) Strike(Foe,-3);
                        else { Strike(r.Mark,-1); Strike(r.Other,-1); }
                        r.Mark=r.Other=None;
                    }
                    break;
                case 95:
                    if(Primary && partner>=0 && r.Open) {
                        int other=Other(t); r.Open=false;
                        Strike(other,2*root.Sign); Strike(other==starter || other==partner?other:Foe,2);
                    }
                    break;
                case 105:
                    if(Primary && after && r.Number>0) {
                        int dest=Side();
                        r.Store+=dest==Foe?-1:1; Strike(dest,-1);
                        if(--r.Number==0 && Math.Abs(r.Store)==3) Strike(Foe,-3);
                    }
                    break;
                case 110:
                    if(delta>0 && r.Open) {
                        if(r.Mark==None) r.Mark=t;
                        else {
                            r.Open=false;
                            if(SideOf(r.Mark)==SideOf(t)) Strike(Opposite(t),4); else Strike(Foe,-3);
                        }
                    }
                    break;
                case 114: if(delta<=-3) r.Mark=t; break;
            }
        }
    }
}
