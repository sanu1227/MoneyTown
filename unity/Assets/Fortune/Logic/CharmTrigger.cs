using System;
using C=Sillyeok.NightCatalog;
using Charm=Sillyeok.NightCharm;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        DrawBag charms;
        internal void CharmSeed(uint seed) => charms=new DrawBag(seed^0x868af32du);

        // A surcharge already follows a boss attack. It can hand the next
        // free link to its victim, but never evicts an existing reaction.
        void QueueCharm(Impact h)
        {
            if(!CharmNote.Paid(h) || queue.Count!=0 || !n.HasCharm ||
                s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn)) return;
            n.CharmRoll=s.Roll;
            Hit(h.To,h.To,0,Charm.Start+n.Zones[n.Leg-1]);
        }

        void OpenCharm()
        {
            int owner=current.By;
            bool won=n.WinnerAt(n.Leg*4-1)==1;
            int result=Charm.Draw(charms.Pick(Charm.Faces),won);
            Charm.Cast(current.Code-Charm.Start,Charm.Ring(K(owner)),result,won,owner,Count,
                s.Turn.Number,-s.Latest.Delta,out int to,out int raw);
            current=new Shot(owner,to,raw,current.Code,extra:result);
        }

        void LandCharm(Impact h)
        {
            n.CharmRoll=0;
            int seat=h.From,ring=Charm.Ring(K(seat)),index=n.CharmLog.Length;
            Array.Resize(ref n.CharmLog,index+1);
            n.CharmLog[index]=new CharmNote {
                Leg=n.Leg,Turn=s.Turn.Number,Root=h.Root,At=h.At,Order=h.Order,Owner=seat,
                Fee=-s.Latest.Delta,Zone=current.Code-Charm.Start,Ring=ring,Result=current.Extra,
                Original=h.Original,Raw=h.Raw,To=h.To,Delta=h.Delta,Left=h.To<0?s.Enemy:s.Team,
                Blocked=h.Blocked,Overflow=h.Overflow,Aid=h.Aid
            };
            Fire(seat,current.Code,0,h.To);
            if(!Alive || current.Extra>Charm.Reverse) return;
            // Magnitude changes were already applied in Cast. Ordinary
            // status effects retain their usual owners, delays and counters.
            switch(ring) {
                case 0: Ignite(seat,Foe,C.Spark); break;
                case 1: Summon(seat,Turret,C.Delay,Foe); break;
                case 2: Shield(seat,2); break;
                case 6: Electricity(seat,Foe); break;
                case 7: Reserve(seat,Foe,-2,C.Delay); break;
                case 9: Charge(2); break;
                case 11: Shield((seat+1)%Count,3); break;
                case 12: Ice(seat,Foe); break;
                case 13: Magnet(seat,Foe); break;
                case 14: Balloon(seat,Foe,1,C.Pop); break;
                case 15: Season(seat,seat,true); break;
            }
        }
    }
}
