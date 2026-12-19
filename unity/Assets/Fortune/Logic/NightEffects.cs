using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        const int Bare=1, Lit=2, Wired=3, Frozen=4, Drawn=5, Salty=6, Full=7;
        int Matching(int filter,int mask=-1)
        {
            int result=0;
            for(int i=-1;i<Count;i++) if((mask&Bit(i))!=0) {
                var st=Status(i);
                if(filter==Bare?st.Shield==0:filter==Lit?st.Spark:filter==Wired?st.Charge:
                   filter==Frozen?st.Ice:filter==Drawn?st.Magnet:filter==Salty?st.Salt:st.Shield>0) result|=Bit(i);
            }
            return result;
        }

        void Shield(int who,int amount)
        {
            if(amount<=0 || who< -1) return;
            var mark=MarkedBy(20,who);
            if(mark!=null) { mark.Mark=None; amount--; }
            var st=Status(who);
            int got=Math.Min(4-st.Shield,amount);
            if(got<=0) return;
            st.Shield+=got;
            lastShield=who; lastShieldAmount=got;
            if(Use(who,162)) Shield(Friend(who),1);
        }
        int Strip(int who,int amount,int by)
        {
            var st=Status(who);
            int lost=Math.Min(st.Shield,amount);
            st.Shield-=lost;
            if(lost>0 && st.Shield==0) {
                if(Use(who,36)) Shield(Friend(who),2);
                if(Use(who,66,by)) Hit(who,by,-2,66,Retaliation);
                if(Use(who,192,by) && by!=who) Shield(who,Strip(by,2,who));
                if(Use(who,206)) Balloon(who,who,2,206);
                for(int i=0;i<Count;i++) {
                    if((P(i).Await&Bit(who))!=0) { P(i).Await=0; Shield(who,2); }
                    if(P(i).BounceBy==who) { P(i).BounceBy=None; Hit(i,by,-3,229,Retaliation); }
                }
                var trap=MarkedBy(86,who);
                if(trap!=null) using(Source(trap)) { trap.Mark=None; Boom(Foe,by,2,C.Rival); }
            }
            return lost;
        }
        void ClearSpark(int who)
        {
            Status(who).Spark=false;
            P(who).SparkBy=None;
            if(n.Enemy==87) rivals[0].Cleared=true;
        }
        void Ignite(int by,int to,int code,int bonus=0)
        {
            if(InterceptUmbrella(false)) return;
            if(Status(to).Spark) {
                int original=P(to).SparkBy;
                if(original>=0 && by>=0 && original!=by && to==Foe) Badge(original,0);
                ClearSpark(to);
                Boom(by,to,2+bonus,code);
                if(Use(by,13,to)) Ignite(by,to,13);
                return;
            }
            Status(to).Spark=true;
            P(to).SparkBy=by;
            P(to).SparkTime=++serial;
        }
        void Boom(int by,int to,int damage,int code)
        {
            lastBlast=to;
            if(n.Enemy==87) rivals[0].Number++;
            Hit(by,to,-damage,code,Explosion);
            if(Set(by,0,3)) Hit(by,Other(to),-2,Suit(0,3),Explosion);
        }
        void Electricity(int by,int to)
        {
            if(InterceptUmbrella(true)) return;
            if(Use(to,93)) to=Foe;
            var st=Status(to);
            if(!st.Charge) P(to).ChargeTime=++serial;
            st.Charge=true; P(to).ChargeBy=by;
            lastCharger=to;
        }
        void Ground(int who)
        {
            Status(who).Charge=false;
            P(who).ChargeBy=None;
        }
        void Zap(int conductor,int by,int code)
        {
            int original=P(conductor).ChargeBy;
            Ground(conductor);
            int to=Other(conductor);
            int owner=original==None?by:original;
            Hit(owner,to,-2,code,Discharge,original);
            if(Set(owner,6,3)) Hit(owner,Other(to),-1,Suit(6,3),Discharge,owner);
            int twin=P(conductor).ChargeTwin;
            if(twin!=None) {
                P(conductor).ChargeTwin=P(twin).ChargeTwin=None;
                if(Status(twin).Charge) Zap(twin,owner,236);
            }
            var trap=MarkedBy(24,conductor);
            if(trap!=null) using(Source(trap)) { trap.Mark=None; Hit(Foe,Foe,-1,C.Rival); }
        }
        void Ice(int by,int to)
        {
            if(Use(to,177)) { Shield(to,2); return; }
            Status(to).Ice=true;
            P(to).IceBy=by;
        }
        void Thaw(int who,int by)
        {
            var st=Status(who);
            if(!st.Ice) return;
            st.Ice=false;
            int owner=P(who).IceBy;
            P(who).IceBy=None;
            if(who==Foe && by>=0 && owner>=0 && by!=owner) Badge(owner,12);
            if(Use(owner,174)) Hit(owner,Foe,-2,174);
            if(Use(who,181)) Ice(who,Foe);
            if(Set(by,12,3)) Ice(by,Other(who));
        }
        void Magnet(int by,int to)
        {
            Status(to).Magnet=true;
            P(to).MagnetBy=by; P(to).MagnetTime=++serial;
        }
        int MostBalloons()
        {
            int most=-1,mask=0;
            for(int i=-1;i<Count;i++) {
                int value=Status(i).Balloons;
                if(value>most) { mask=0; most=value; }
                if(value==most) mask|=Bit(i);
            }
            return Choose(mask);
        }
        void Balloon(int by,int to,int count,int code)
        {
            var st=Status(to);
            st.Balloons+=count;
            if(st.Balloons<3) return;
            st.Balloons=0;
            int landing=Other(to);
            lastFlyer=to; lastLanding=landing;
            if(to>=0 && by>=0 && by!=to && landing==Foe) Badge(by,14);
            Hit(by,landing,-2,code,0,to);
            if(n.Enemy==119 && by==Foe && code==C.Rival)
                Hit(Foe,landing==Foe?Foe:to,landing==Foe?-4:-2,C.Rival);
            if(Use(to,205)) Shield(to,3);
            if(Use(to,204)) { Hit(to,to,-2,204); Hit(to,Foe,-2,204); }
            if(to>=0) for(int i=0;i<Count;i++) if(i!=to && Use(i,202,to)) Hit(i,to,2,202);
            if(Set(by,14,3)) { int a=Ally(); Shield(a,2); Shield(Friend(a),2); }
            if(Use(by,209)) Balloon(by,Any(),2,209);
        }
        void Season(int by,int to,bool sugar)
        {
            if(sugar) { Status(to).Sugar=true; P(to).SugarBy=by; }
            else { Status(to).Salt=true; P(to).SaltBy=by; }
            if(Use(by,223)) Season(by,Other(to),sugar);
        }
        void Flavor(int who,bool sugar)
        {
            int by=sugar?P(who).SugarBy:P(who).SaltBy;
            if(sugar) {
                Status(who).Sugar=false;
                if(Use(who,217)) Hit(who,Friend(who),2,217);
            } else {
                Status(who).Salt=false;
                if(Set(by,15,3)) Hit(by,by,3,Suit(15,3));
            }
            if(by>=0) {
                P(by).SaltSeen|=sugar?2:1;
                if(P(by).SaltSeen==3) Badge(by,15);
            }
        }
    }
}
