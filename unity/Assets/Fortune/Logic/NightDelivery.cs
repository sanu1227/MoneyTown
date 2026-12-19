using System;
using System.Collections.Generic;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        const int Turret=1, Duck=2, Drone=3, Dog=4, Fiery=5;
        struct Parcel
        {
            internal Shot Work;
            internal int Due, Roll, Kind, Owner;
        }
        readonly List<Parcel> delays=new List<Parcel>(12);
        int returnedPets;

        void Reserve(int by,int to,int amount,int code,int due=None,int extra=0)
        {
            if(due==None) due=to;
            if(Set(by,7,3)) {
                amount+=Sign(amount);
                int next=Other(to);
                if(due==to) due=next;
                to=next;
            }
            var parcel=new Parcel { Work=new Shot(by,to,amount,code,Delivered,0,extra) { Caster=code==C.Rival?rival:null }, Due=due, Roll=s.Roll };
            if(n.Zone==109/4) for(int i=0;i<rivalCount;i++) {
                var trap=rivals[i];
                if(trap.Art!=109 || !trap.Open || !Present(trap)) continue;
                trap.Open=false;
                if(trap.Cleared) { Receive(parcel); return; }
                Reserve(by,Other(to),amount,code,None,extra);
                break;
            }
            delays.Add(parcel);
            Status(due).Pending++;
        }

        // Only packages from an older root can mature. A new reservation from a
        // delivery cannot wake itself, even if sender and recipient are identical.
        void Deliver(int actor)
        {
            for(int i=0;i<delays.Count;) {
                if(delays[i].Due==actor && delays[i].Roll<s.Roll) Wake(i);
                else i++;
            }
            var p=P(actor);
            if(Status(actor).Charge && p.ChargeTime<=chargeCutoff) Zap(actor,actor,C.Zap);
            if(p.Job>0) {
                int by=p.Job-1;
                p.Job=0;
                Hit(by,root.To,-root.Sign*2,167);
            }
        }
        int FindParcel(int who,bool summons,bool waitingOnly=true)
        {
            int choice=-1,count=0;
            for(int i=0;i<delays.Count;i++) {
                var d=delays[i];
                if((who==None || d.Due==who) && (d.Kind!=0)==summons &&
                    (!waitingOnly || d.Roll<s.Roll) && Pick(++count)==0) choice=i;
            }
            return choice;
        }
        void Wake(int index)
        {
            var parcel=delays[index];
            delays.RemoveAt(index);
            if(parcel.Kind!=0) {
                Status(parcel.Due).Summons--;
                if(parcel.Kind==Dog) {
                    DogGuard(parcel.Due,parcel.Work.Code,parcel.Owner);
                    return;
                }
                using(Source(parcel.Work.Caster))
                    PetAct(parcel.Work.By,parcel.Kind,parcel.Work.To,parcel.Work.Code,parcel.Owner);
            } else {
                Status(parcel.Due).Pending--;
                Receive(parcel);
            }
        }
        void Receive(Parcel d)
        {
            var w=d.Work;
            using var origin=Source(w.Caster);
            int by=w.By,to=w.To,amount=w.Amount;
            if(w.Code==C.Rival && !RivalDelivery(ref w)) return;
            if(w.Code==110 || w.Code==241) w.Amount=Math.Abs(amount)*(Coin()?1:-1);
            if(w.Amount<0 && Use(w.To,106)) w.Amount++;
            Hit(by,w.To,w.Amount,w.Code,Delivered,w.Extra);
            if(w.Code==238 && amount<0) Reserve(by,to,3,238);
            if(w.Code==Suit(8) && Set(by,8,3)) Hit(by,Foe,-2,Suit(8,3));
            if(Use(by,111,w.To)) Reserve(by,w.To,Sign(w.Amount),111);
        }
        void ParcelHistory(Impact h)
        {
            for(int i=0;i<delays.Count;i++) {
                var d=delays[i];
                if(d.Kind!=0 || d.Roll>=s.Roll) continue;
                if(d.Work.Code==98 && h.Delta>0 && d.Work.To==h.To && d.Work.Extra==0) {
                    d.Work.Amount=-d.Work.Amount;
                    d.Work.Extra=1;
                } else if(d.Work.Code==C.Rival) {
                    switch(d.Work.Caster?.Art) {
                        case 23: if(h.Delta>0 && d.Work.Amount<0) d.Work.Amount++; break;
                        case 35: if(h.Delta>0 && d.Work.To==h.To) d.Work.Amount=3; break;
                        case 74: if(h.Delta>0) d.Work.Amount=-3; break;
                        case 100: if(h.Delta<0 && h.To==d.Work.To) d.Work.Amount=0; break;
                    }
                }
                delays[i]=d;
            }
        }

        void DogGuard(int by,int code,int original=None)
        {
            if(P(by).PupCode==0) Status(by).Summons++;
            P(by).PupCode=code+1;
            P(by).DogBy=original;
        }
        void Summon(int by,int kind,int code,int to=None,bool instant=false,int original=None)
        {
            if(n.Enemy==11) rivals[0].Number=Math.Min(3,rivals[0].Number+1);
            var match=MarkedBy(30,by);
            if(match!=null) using(Source(match)) {
                match.Mark=None;
                if(Status(by).Spark) { ClearSpark(by); Boom(Foe,by,2,C.Rival); }
            }
            if(kind==Dog) { DogGuard(by,code,original); return; }
            if(instant || kind==Duck) { PetAct(by,kind,to,code,original); return; }
            delays.Add(new Parcel { Work=new Shot(by,to,0,code) { Caster=code==C.Rival?rival:null }, Due=by, Roll=s.Roll,
                Kind=kind,Owner=original });
            Status(by).Summons++;
        }
        void PetAct(int by,int kind,int to,int code,int original)
        {
            int flags=Pet|(original==None?0:Handoff);
            if(kind==Drone) {
                int lit=Choose(Matching(Lit,Allies));
                if(lit!=None) ClearSpark(lit);
                else Hit(by,by<0?Foe:Ally(),2,code,flags,original);
            } else {
                to=IfKnown(to);
                Hit(by,to,kind==Duck?-1:-2,code,flags,original);
                if(kind==Fiery) Ignite(by,to,code);
            }
            Retire(by,kind,to,original);
        }
        void Retire(int by,int kind,int to,int original)
        {
            P(by).PetKind=kind;
            returnedPets|=1<<kind;
            if(Set(by,1,3)) {
                if(kind==Dog) Shield(by,2);
                else PetAct(by,kind,to==None?Any():Other(to),Suit(1,3),original);
            }
            if(original==None && Use(by,27)) {
                int friend=Friend(by);
                Signal(by,27,friend);
                Summon(friend,kind,27,None,false,by);
            }
        }
    }
}
