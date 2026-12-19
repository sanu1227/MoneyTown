using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        // Even two copies of the same character remember their own marks,
        // cycles and previous hits. Only the host needs this private state.
        sealed class RivalPocket
        {
            internal readonly int Art, Unit;
            internal RivalPocket(int art,int unit)
            {
                Art=art; Unit=unit;
                if(art==11) Number=2;
            }
            internal int Mark=None, Other=None, Last=None, Store, Flags, Number, Cycle, Deck=7;
            internal int Sign, Since, Wound, TeamCure, FoeCure, Debtor=None;
            internal bool Open, Cleared;
            internal Record Photo;
        }
        readonly RivalPocket[] rivals=new RivalPocket[6];
        RivalPocket rival;
        int rivalCount;
        int Id => rival?.Art??-1;
        void BeginRival()
        {
            Array.Clear(rivals,0,rivals.Length);
            rivalCount=n.Boss?1:n.Units;
            for(int i=0;i<rivalCount;i++)
                rivals[i]=n.Boss?new RivalPocket(n.Enemy,-1):new RivalPocket(n.UnitArt(i),i);
            rival=n.Boss?rivals[0]:null;
        }

        // A replacement cannot react to the very hit which opened its lane.
        bool Present(RivalPocket r) => r.Unit<0 ||
            (n.Pack.Life[r.Unit]>0 && n.Pack.Joined[r.Unit]>=0 && n.Pack.Joined[r.Unit]<s.Now);

        RivalPocket MarkedBy(int art,int target)
        {
            if(n.Zone!=art/4) return null;
            for(int i=0;i<rivalCount;i++) {
                var r=rivals[i];
                if(r.Art==art && r.Mark==target && Present(r)) return r;
            }
            return null;
        }

        // A trap, mark or delivery can trigger inside another monster's skill.
        // Restore the caller when returning, including on an early exit.
        readonly struct SourceScope : IDisposable
        {
            readonly NightCombat game;
            readonly RivalPocket saved;
            internal SourceScope(NightCombat owner,RivalPocket source)
            {
                game=owner; saved=owner.rival; owner.rival=source;
            }
            public void Dispose() => game.rival=saved;
        }
        SourceScope Source(RivalPocket source) => new SourceScope(this,source);
        int PullToken()
        {
            if(rival.Deck==0) rival.Deck=7;
            int i=C.PickBit(draw,rival.Deck);
            rival.Deck&=~(1<<i);
            return i;
        }
        void Strike(int t,int change,int flags=0) => Hit(Foe,t,change,C.Rival,flags);
        void Special()
        {
            var r=rival;
            int a,b,c,mask;
            r.Cycle++;
            r.Since=s.Roll;
            switch(Id) {
                // Entrance
                case 0: Strike(Side(),-Count); break;
                case 1: Strike(Side(),-2); Strike(Side(),-2); break;
                case 2: if(latestHeal.Known) Strike(latestHeal.To,-3); else Strike(Foe,0); break;
                case 3: Strike(Ally(),-Count); break;
                case 4: a=Any(); Strike(a,-2); if(Status(a).Hits>0) Strike(Other(a),-1); break;
                case 5: Strike(Any(),Coin()?3:-3); break;
                case 6: Strike(Side(),-2); break;
                case 7:
                    c=0;
                    for(int i=0;i<3;i++) { a=Coin()?1:-1; Strike(Ally(),a); c+=a; }
                    if(Math.Abs(c)==3) Strike(Foe,-4);
                    break;
                case 8: r.Mark=Any(); r.Other=Other(r.Mark); break;
                case 9:
                    if(r.Mark!=None) { Strike(r.Mark,-r.Store); r.Mark=None; }
                    else Strike(Any(),-2);
                    break;
                case 10:
                    if(!Coin()) Strike(Foe,-1);
                    else { Strike(Ally(),-1); if(Coin()) { Strike(Ally(),-1); if(Coin()) Strike(Ally(),-1); } }
                    break;
                case 11:
                    mask=Everyone;
                    for(int i=0;i<Math.Min(r.Number,3);i++) { a=Choose(mask); mask&=~Bit(a); Strike(a,-2); }
                    r.Number=0;
                    break;
                case 12: r.Mark=Any(); r.Flags=1; break;
                case 13:
                    a=previous[1].Known?previous[1].To:Any();
                    Strike(a,previous[0].Known && previous[0].To==a?3:-2); break;
                case 14: r.Mark=Ally(); r.Open=true; break;
                case 15:
                    b=PullToken();
                    if(r.Deck==0) a=Coin()?r.Mark:r.Other;
                    else { a=Any(); if(C.Bits(r.Deck)==2) r.Mark=a; else r.Other=a; }
                    if(b<2) Strike(a,b==0?-3:3); else Shield(a,3);
                    break;
                case 16: a=Ally(); Magnet(Foe,a); Strike(a,-1); break;
                case 17: a=latestHurt.Known?latestHurt.By:Any(); Strike(a,-2); Strike(Other(a),-2); break;
                case 18: a=Pick(2)+Pick(2); Shield(Foe,a); if(a<2) Strike(Foe,a-2); break;
                case 19:
                    if(r.Cycle>1) Strike(lastPulled==None?r.Mark:lastPulled,-4);
                    r.Mark=r.Cycle==1?Ally():Any(); Magnet(Foe,r.Mark); break;

                // Waterfront
                case 20: r.Mark=Any(); Strike(r.Mark,-2); break;
                case 21: a=Any(); Strike(a,-2); Strike(Other(a),2); break;
                case 22:
                    b=Strip(Foe,2,Foe); c=2;
                    mask=Matching(Full,Allies);
                    while(mask!=0 && c>0) { a=Choose(mask); mask&=~Bit(a); c-=Strip(a,c,Foe); }
                    b+=2-c;
                    Strike(b==0?Foe:Ally(),b==0?-2:-b); break;
                case 23: Reserve(Foe,Foe,-4,C.Rival); break;
                case 24: a=Any(); r.Mark=Other(a); Electricity(Foe,a); Electricity(Foe,r.Mark); break;
                case 25: r.Mark=Any(); break;
                case 26:
                    a=Choose(Matching(Wired));
                    if(a==None) Electricity(Foe,Foe); else { Ground(a); Shield(Foe,3); }
                    break;
                case 27:
                    mask=Matching(Wired);
                    for(int i=0;i<3;i++) {
                        if(mask==0) Strike(Foe,-1);
                        else { a=Choose(mask); Zap(a,Foe,C.Rival); mask=Matching(Wired); }
                    }
                    break;
                case 28: a=Ally(); if(P(a).Heals>0) Strip(a,1,Foe); Strike(a,-3); break;
                case 29: if(latestHeal.Known) Strike(Opposite(latestHeal.By),Math.Min(4,latestHeal.Delta)); else Strike(Any(),-2); break;
                case 30: r.Mark=Any(); Ignite(Foe,r.Mark,C.Rival); break;
                case 31: r.Mark=Any(); r.Store=2; break;
                case 32: r.Mark=Ally(); break;
                case 33:
                    a=Any(); b=Other(a);
                    r.Number=0; Reserve(Foe,a,-2,C.Rival); Reserve(Foe,b,-2,C.Rival); break;
                case 34: r.Mark=latestHurt.Known?latestHurt.To:Any(); break;
                case 35: Reserve(Foe,Ally(),-3,C.Rival,Foe); Reserve(Foe,Foe,-3,C.Rival); break;
                case 36: a=r.Cycle%2==1?Ally():Foe; Strike(a,-2); Balloon(Foe,a,1,C.Rival); break;
                case 37:
                    a=Choose(Matching(Frozen));
                    if(a==None) Ice(Foe,Ally()); else { Thaw(a,Foe); Strike(a,2); }
                    break;
                case 38: a=Ally(); Balloon(Foe,a,2,C.Rival); Shield(a,1); Strike(latestHurt.Known?latestHurt.By:Any(),-2); break;
                case 39:
                    a=lastFlyer; Balloon(Foe,Ally(),2,C.Rival); Balloon(Foe,Foe,2,C.Rival);
                    if(a!=None) Strike(a,-3);
                    break;

                // Backstage
                case 40: Strike(latestHurt.Known?SameSide(latestHurt.To):Any(),1); break;
                case 41: Strike(Any(),4); break;
                case 42:
                    if(r.Mark!=None) Strike(r.Mark,Math.Min(4,Status(r.Mark).Hits));
                    r.Mark=r.Mark==None?Any():Other(r.Mark); break;
                case 43: r.Store=0; Strike(Ally(),3); Strike(Foe,3); break;
                case 44: a=IfKnown(lastShield); Shield(a,1+lastShieldAmount); r.Mark=a; break;
                case 45:
                    if(r.Store!=0) {
                        a=Coin()?r.Mark:Foe; r.Open=false;
                        if(r.Store==1) Ignite(Foe,a,C.Rival); else Electricity(Foe,a);
                    }
                    r.Mark=Any(); r.Store=0; r.Open=true; break;
                case 46: a=FindParcel(None,true); if(a>=0) Wake(a); else Summon(Foe,Duck,C.Rival); break;
                case 47:
                    a=Any(); b=PullToken();
                    if(b==0) Shield(a,3);
                    else if(b==1) { Ignite(Foe,a,C.Rival); Ignite(Foe,a,C.Rival); }
                    else Summon(Foe,Turret,C.Rival);
                    if(r.Deck==0) Strike(Foe,-3);
                    break;
                case 48: r.Mark=latestPlayerHurt.Known?latestPlayerHurt.To:Ally(); break;
                case 49:
                    if(r.TeamCure==r.FoeCure) Strike(Foe,-2);
                    else Strike(r.TeamCure>r.FoeCure?Ally():Foe,-Math.Min(3,Math.Max(r.TeamCure,r.FoeCure)));
                    r.TeamCure=r.FoeCure=0; break;
                case 50: r.Mark=Any(); r.Other=Other(r.Mark); break;
                case 51:
                    var refund=lastDamage[0].Delta<lastDamage[1].Delta?lastDamage[0]:lastDamage[1];
                    if(refund.Known) { Strike(refund.To,Math.Min(4,-refund.Delta)); Strike(refund.By,-2); }
                    else Strike(Any(),-2);
                    break;
                case 52: r.Mark=Any(); break;
                case 53:
                    a=FindParcel(None,false);
                    if(a<0) Reserve(Foe,Foe,2,C.Rival);
                    else {
                        var box=delays[a]; b=Other(box.Work.To);
                        Status(box.Due).Pending--; Status(b).Pending++;
                        box.Work.To=box.Due=b; delays[a]=box;
                    }
                    break;
                case 54:
                    a=Math.Min(4,Math.Abs(r.Store-r.Number)); if(a==0) Strike(Foe,3); else Strike(Ally(),-a); break;
                case 55:
                    a=Any(); Strike(a,2); Strike(a,-3); Strike(a,Coin()?2:-3); break;
                case 56: a=Ally(); Season(Foe,a,false); Strike(a,-1); Season(Foe,Foe,true); break;
                case 57: Strike(Foe,2); break;
                case 58:
                    mask=Allies;
                    for(int i=0;i<3 && mask!=0;i++) { a=Choose(mask); mask&=~Bit(a); Season(Foe,a,true); }
                    Strike(Any(),-3);
                    break;
                case 59:
                    if(r.Cycle%2==1) { a=Ally(); Season(Foe,a,false); Strike(a,-2); }
                    else { Season(Foe,Foe,true); Strike(Foe,2); }
                    break;

                // Lights out
                case 60:
                    if(!heroBasic.Known) Strike(Any(),-2);
                    else Strike(heroBasic.To<0?Foe:Friend(heroBasic.To),heroBasic.Sign*2);
                    break;
                case 61: r.Mark=Any(); break;
                case 62:
                    if(r.Photo.Known) Strike(r.Photo.To,-3*r.Photo.Sign);
                    else Strike(Any(),-2);
                    r.Photo=default; break;
                case 63: r.Mark=lastWeapon>=0?lastWeapon:Ally(); break;
                case 64:
                    if(r.Cycle%2==1) { Ignite(Foe,Foe,C.Rival); Ignite(Foe,Ally(),C.Rival); }
                    else {
                        mask=Matching(Lit);
                        while(mask!=0) { a=Choose(mask); mask&=~Bit(a); ClearSpark(a); Strike(a,1); }
                    }
                    break;
                case 65:
                    if(r.Debtor!=None) { Strike(r.Debtor,-r.Store); r.Debtor=None; }
                    r.Mark=Ally(); break;
                case 66:
                    mask=0; b=int.MaxValue;
                    for(int i=-1;i<Count;i++) {
                        if(P(i).LastHit<b) { mask=0; b=P(i).LastHit; }
                        if(P(i).LastHit==b) mask|=Bit(i);
                    }
                    Strike(hitOrdinal==0?Foe:Choose(mask),-2); break;
                case 67:
                    a=PullToken(); r.Sign=a==0?-1:a==1?1:r.Sign==0?-1:-r.Sign;
                    Strike(Any(),r.Sign*3); break;
                case 68: r.Mark=previous[0].Known?previous[0].By:Any(); break;
                case 69:
                    b=0;
                    for(int i=0;i<2;i++) if(previous[i].Known && previous[i].Amount>0) { Strike(previous[i].To,-2); b++; }
                    if(b==0) Strike(Foe,2);
                    break;
                case 70: r.Sign=Coin()?1:-1; break;
                case 71:
                    if(lastStar==None) { Strike(Foe,-2); Strike(Foe,2); Strike(Foe,-2); }
                    else { Strike(lastStar,-2); Strike(lastPartner,2); }
                    break;
                case 72: a=FindParcel(None,false); if(a<0) Charge(); else Wake(a); break;
                case 73: if(r.Number<=0) r.Number=3; break;
                case 74: Reserve(Foe,Any(),3,C.Rival); break;
                case 75:
                    if(r.Flags==0) {
                        mask=Everyone; r.Number=0;
                        for(int i=0;i<3;i++) { a=Choose(mask); mask&=~Bit(a); r.Flags|=Bit(a); Status(a).Pending++; }
                    }
                    break;
                case 76:
                    a=previous[0].Known?previous[0].To:Any();
                    Ice(Foe,a); Strike(a,previous[0].Known?-previous[0].Sign*2:-2); break;
                case 77: Electricity(Foe,latestHurt.Known?latestHurt.By:Any()); Strike(Foe,-1); Shield(Foe,2); break;
                case 78: Ice(Foe,Foe); Ice(Foe,Ally()); Strike(Choose(Matching(Frozen)),-2); break;
                case 79:
                    mask=Matching(Frozen,Allies);
                    for(int i=0;i<Count;i++) Ice(Foe,i);
                    for(int i=0;i<3 && mask!=0;i++) { a=Choose(mask); mask&=~Bit(a); Strike(a,-1); }
                    break;

                // Last performance
                case 80: Charge(); r.Mark=Ally(); Balloon(Foe,r.Mark,1,C.Rival); break;
                case 81: a=Choose(Allies&~(n.DuetMask<<1)); Shield(a==None?Foe:a,2); break;
                case 82: a=duetTarget==None?Foe:duetTarget; Ignite(Foe,a,C.Rival); Strike(a,2); break;
                case 83: r.Open=true; break;
                case 84:
                    a=Choose(Matching(Lit));
                    if(a==None) { Ignite(Foe,Foe,C.Rival); Ignite(Foe,Ally(),C.Rival); }
                    else Ignite(Foe,a,C.Rival);
                    break;
                case 85:
                    a=Any(); if(Coin()) Ignite(Foe,a,C.Rival);
                    else { Strike(a,-3); ClearSpark(a); }
                    break;
                case 86: r.Mark=IfKnown(lastBlast); Shield(r.Mark,2); break;
                case 87:
                    if(r.Mark!=None) Strike(r.Cleared?Foe:r.Mark,-Math.Min(5,r.Number+1));
                    r.Cleared=false; r.Number=0; r.Mark=Any(); break;
                case 88: r.Open=true; break;
                case 89:
                    r.Mark=IfKnown(lastCharger); r.Other=latestHeal.Known?latestHeal.By:Other(r.Mark);
                    if(r.Mark==r.Other) r.Other=Other(r.Mark);
                    break;
                case 90:
                    if(!lastBad[0].Known) Strike(Foe,-3);
                    else {
                        var fault=lastBad[lastBad[1].Known?Pick(2):0];
                        Strike(fault.By,-1); Strike(fault.To,-1);
                    }
                    break;
                case 91:
                    if(maxBlow.Known) { Strike(maxBlow.To,-Up(-maxBlow.Delta)); Strike(maxBlow.By,-maxBlow.Delta/2); }
                    else Strike(Any(),-2);
                    break;
                case 92:
                    if(previous[0].Amount>0) Strike(previous[0].By,-2);
                    else if(previous[1].Amount>0) Strike(previous[1].By,-2);
                    else Strike(Any(),4);
                    break;
                case 93: r.Mark=Ally(); r.Other=Friend(r.Mark); break;
                case 94: if(r.Open) Strike(Foe,-3); r.Open=true; break;
                case 95: r.Open=true; break;
                case 96: Balloon(Foe,Ally(),2,C.Rival); Balloon(Foe,Foe,1,C.Rival); break;
                case 97: a=MostBalloons(); Strike(a,-2-Math.Min(2,Status(a).Balloons)); break;
                case 98: a=Any(); b=Other(a); Balloon(Foe,a,2,C.Rival); Balloon(Foe,b,2,C.Rival); Magnet(Foe,Coin()?a:b); break;
                case 99:
                    a=lastLanding; Balloon(Foe,Ally(),3,C.Rival);
                    if(a!=None) Balloon(Foe,a,1,C.Rival);
                    break;

                // The trip home. Each of these five bosses has already made its
                // ticket-dependent first departure when this switch is reached.
                case 100: Reserve(Foe,Ally(),-2,C.Rival); break;
                case 101:
                    if(lastStar==None) Strike(Foe,-2); else { Strike(lastStar,-1); Strike(lastPartner,-1); }
                    break;
                case 102: Summon(Foe,returnedPets==0?Dog:C.PickBit(draw,returnedPets),C.Rival,None,true); break;
                case 103: Strike(Any(),-3); break;
                case 104:
                    if(latestPlayerHeal.Known) {
                        a=Math.Min(3,latestPlayerHeal.Delta); Strike(latestPlayerHeal.To,-a); Shield(Foe,a);
                    } else Strike(Any(),-2);
                    break;
                case 105: if(r.Number<=0) { r.Number=3; r.Store=0; } break;
                case 106:
                    a=None; b=int.MaxValue; c=0;
                    for(int i=Foe;i<Count;i++) {
                        if(Status(i).Spark && P(i).SparkTime<b) { b=P(i).SparkTime; a=i; c=1; }
                        if(Status(i).Charge && P(i).ChargeTime<b) { b=P(i).ChargeTime; a=i; c=2; }
                    }
                    if(a==None) Strike(Ally(),1);
                    else if(c==1) { ClearSpark(a); Ignite(Foe,Side(),C.Rival); }
                    else { Ground(a); Electricity(Foe,Side()); }
                    break;
                case 107:
                    a=Any(); b=Other(a);
                    if(Status(a).Hits==Status(b).Hits) Strike(Foe,-4);
                    else if(Status(a).Hits>Status(b).Hits) { Strike(a,-4); Strike(b,2); }
                    else { Strike(b,-4); Strike(a,2); }
                    break;
                case 108:
                    a=previous[0].Known?previous[0].By:Any(); b=Other(a);
                    Strike(a,-1); Strike(b,-1); Strike(Choose(Everyone&~Bit(a)&~Bit(b)),-1); break;
                case 109: r.Open=true; r.Cleared=Coin(); break;
                case 110: r.Open=true; r.Mark=None; break;
                case 111:
                    if(r.Cycle%3==1) { r.Mark=Ally(); Strike(r.Mark,-3); }
                    else if(r.Cycle%3==2) Strike(r.Mark,2);
                    else Strike(Foe,-r.Wound*2);
                    break;
                case 112: a=Ally(); b=Strip(a,2,Foe); if(b==0) Shield(a,2); else Shield(Foe,b); break;
                case 113:
                    var prev=previous[0];
                    if(!prev.Known) Strike(Any(),-2);
                    else if(Math.Abs(prev.Delta)%2==1) Strike(Opposite(prev.To),-3);
                    else Strike(SameSide(prev.To),3);
                    break;
                case 114: if(r.Mark==None) Strike(Any(),-2); else Strike(r.Mark,2); break;
                case 115:
                    if(r.Mark!=None) {
                        if(Status(r.Mark).Shield+Status(r.Other).Shield>=3) Strike(Foe,-5);
                        else { Strike(r.Mark,-2); Strike(r.Other,-2); }
                    }
                    r.Mark=Any(); r.Other=Other(r.Mark); break;
                case 116: Strike(Ally(),2); break;
                case 117: a=Any(); Magnet(Foe,a); r.Mark=Other(a); break;
                case 118: a=Any(); Balloon(Foe,a,3,C.Rival); Shield(Other(a),2); break;
                case 119: Balloon(Foe,Ally(),3,C.Rival); break;
                default: throw new InvalidOperationException("unknown night encounter "+Id);
            }
        }
    }
}
