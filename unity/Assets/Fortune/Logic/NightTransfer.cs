using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A new bag contains one weapon and the two skills. A weapon that
    // travels alone out of a mixed bag picks up a passenger on the way.
    public static class NightTransfer
    {
        public const int First=0,Second=1,Both=2,Friend=3,Eject=4,Miss=5,Count=6;
        public const int Start=NightRecipe.End+1, End=Start+1, Faces=100000, Force=40;
        public static readonly string[] Names={"첫 스킬","둘째 스킬","두 장 동승","친구 새치기","적 강제 하차","내가 내렸네"};
        public static readonly string[] Rates={"40%","40%","15%","4.998%","0.001%","0.001%"};
        public static bool Is(int code) => code==Start || code==End;
        public static string Label(int code) => Names[Eject+code-Start];
        public static bool Paired(NightKit k) => C.Fits(2,k.Items[2]) && C.Fits(3,k.Items[3])
            && k.Items[2]/C.PerFamily!=k.Items[3]/C.PerFamily;
        // Conditional on emptying this bag. A weapon already drawn cannot
        // come last. A boss opener and a duet leave the bag alone.
        public static int Denominator(NightKit k) => Paired(k) && k.CanPlay(1)?C.Bits(k.Hand):0;
        public static int Outcome(int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            return face<40000?First:face<80000?Second:face<95000?Both:face<Faces-2?Friend:face==Faces-2?Eject:Miss;
        }

        internal static TransferNote Draw(DrawBag bag,int owner,int count,int root,int at)
        {
            var note=new TransferNote { Root=root, At=at, Result=Outcome(bag.Pick(Faces)) };
            if(note.Result==Friend) {
                int buddy=bag.Pick(count-1);
                note.Guest=buddy<owner?buddy:buddy+1;
                note.Slot=2+bag.Pick(2);
            }
            return note;
        }
    }

    [Serializable]
    public struct TransferNote
    {
        // Only resolved rolls cross the wire. The visible kit supplies all
        // card IDs, so a reconnect cannot invent a passenger from another deck.
        public int Root,At,Result,Guest,Slot;
        public bool Seen => Root!=0;
        public bool Matches(Impact h) => Seen && h!=null && h.Root==Root && h.At==At &&
            h.Cause==Technique.Basic && h.Order==0 && h.Partner<0 && h.Drawn>0 && h.Source==0 && h.Tape==0;
        public bool Includes(int slot) => (slot==2 || slot==3) && Seen &&
            (Result==NightTransfer.Both || Result==slot-2);
    }

    public sealed partial class NightState
    {
        public bool Transfers;
        public TransferNote[] Changes=Array.Empty<TransferNote>();
        public TransferNote Transfer(int seat) => Changes!=null && (uint)seat<Changes.Length?Changes[seat]:default;
        public bool Transferred(Impact h) => h!=null && Transfer(h.From).Matches(h);
        public bool CanTransfer(int seat) => Transfers && Changes!=null && (uint)seat<Changes.Length &&
            !Changes[seat].Seen && NightTransfer.Paired(Kits[seat]);

        // A rare hit can be retained as a kit signal after it leaves the
        // short contact history. Always bind it to its actual ticket holder.
        bool FitsTransfer(Frame s,int code,int owner,int at)
        {
            if(!NightTransfer.Is(code)) return true;
            var a=Transfer(owner);
            if(!a.Seen || a.At>=at || a.Result!=code-NightTransfer.Start+NightTransfer.Eject ||
                s.Hits.Count==0) return false;
            if(at<s.Hits[0].At) return true;
            foreach(var hit in s.Hits) if(hit.At==at)
                return hit.Source==code+1 && hit.From==owner && hit.Root==a.Root;
            return false;
        }

        internal bool ValidTransfers(Frame s)
        {
            if(!Transfers) return Changes==null || Changes.Length==0;
            if(!Ribbons || s.Turn==null || (s.Turn.Online && !Booths) || Changes==null) return false;
            if(!FitsTransfer(s,LastCode,LastOwner,LastAt)) return false;
            for(int i=0;i<Kits.Length;i++)
                if(!FitsTransfer(s,Kits[i].Last,i,Kits[i].At)) return false;
            if(Key<C.RewardAt(3)) {
                foreach(var hit in s.Hits) if(NightTransfer.Is(hit.Source-1)) return false;
                return Changes.Length==0;
            }
            if(Changes.Length!=Kits.Length) return false;
            for(int i=0;i<Changes.Length;i++) {
                var a=Changes[i];
                if(!a.Seen) {
                    if(a.At!=0 || a.Result!=0 || a.Guest!=0 || a.Slot!=0) return false;
                    continue;
                }
                var k=Kits[i];
                if(s.Phase==Phase.Draw || a.Root<=0 || a.Root>s.Roll || a.At<=0 || a.At>s.Now || s.Hits.Count==0 ||
                    (uint)a.Result>=NightTransfer.Count || !NightTransfer.Paired(k) || (k.Used&2)==0) return false;
                if(a.Result==NightTransfer.Friend) {
                    if((uint)a.Guest>=Kits.Length || a.Guest==i || (a.Slot!=2 && a.Slot!=3) ||
                        (Kits[a.Guest].Used&(1<<a.Slot))==0) return false;
                } else if(a.Guest!=0 || a.Slot!=0) return false;
                for(int slot=2;slot<=3;slot++) if(a.Includes(slot) && (k.Used&(1<<slot))==0) return false;
                for(int j=0;j<i;j++) if(Changes[j].Root==a.Root || Changes[j].At==a.At) return false;
                bool found=false;
                foreach(var h in s.Hits) {
                    if(h.At!=a.At && (h.Root!=a.Root || h.Order!=0)) continue;
                    if(h.From!=i || !a.Matches(h) || h.Drawn!=k.Items[1]+1) return false;
                    found=true;
                }
                if(!found && a.At>=s.Hits[0].At) return false;
            }
            foreach(var h in s.Hits) {
                if(!NightTransfer.Is(h.Source-1)) continue;
                var a=Transfer(h.From);
                if(!a.Seen || h.Root!=a.Root || h.At<=a.At || h.Order<=0 || h.Cause!=Technique.NightEffect ||
                    a.Result!=h.Source-1-NightTransfer.Start+NightTransfer.Eject ||
                    h.Original!=(a.Result==NightTransfer.Eject?-1:h.From)) return false;
            }
            return true;
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag passengers;
        bool lastCard;
        internal void TransferSeed(uint seed) { passengers=new DrawBag(seed^0x4a78ed51u); }

        void TransferWeapon(Impact h)
        {
            int owner=h.From;
            var a=NightTransfer.Draw(passengers,owner,Count,h.Root,h.At);
            n.Changes[owner]=a;
            // A passenger invokes the base skill, never Play, CardCode,
            // a second transfer, a first-use transformation or a secret menu.
            // Normal contacts keep their authored order and the four-hit cap.
            if(a.Result>=NightTransfer.Eject) {
                priority=-1;
                Hit(owner,a.Result==NightTransfer.Eject?Foe:owner,-NightTransfer.Force,
                    NightTransfer.Start+a.Result-NightTransfer.Eject);
                priority=0;
            } else if(a.Result==NightTransfer.Friend) Passenger(a.Guest,a.Slot);
            else {
                if(a.Includes(2)) Passenger(owner,2);
                if(a.Includes(3)) Passenger(owner,3);
            }
        }

        void Passenger(int who,int slot)
        {
            int id=K(who).Items[slot];
            Fire(who,id,1<<slot,root.To);
            Card(who,root.To,id);
        }
    }
}
