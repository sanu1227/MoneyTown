using System;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.MaskTicket;
using R=Sillyeok.NightRibbon;

namespace Sillyeok
{
    // Local, compact keepsake. Store only the cast from the game, never
    // a player's chosen name, account, room, clock or session identifier.
    [Serializable]
    public struct RibbonMemory
    {
        public const int Mine=1, Others=2;
        public int SeenBy, Outcomes, Result, Receiver, Giver, Zone, Gift;
        public int Raw, Aim, To, Delta, Route;
        public bool Bonus;
        public bool Seen => SeenBy!=0;
        public bool Self => (SeenBy&Mine)!=0;
        public bool Peer => (SeenBy&Others)!=0;
        public static int Ultimate(int id) => id/R.Colors*C.PerFamily+C.Kind(10);
        public int Power(int id) => R.Power(Ultimate(id),Gift,Bonus);
        public int Amount(int id) => R.Tied(id,Power(id),Raw,Aim,Result);
        static int Rarity(int outcome) => Math.Min(outcome,R.DayOff);
        static int Cast(Frame s,int index) => index<0?-1:s.Players[index].Hero;

        internal void Remember(Frame s,int owner,int seat)
        {
            var n=s.Night;
            var note=n.Tie(owner);
            var kit=n.Kits[owner];
            // Prefer a rarer result, then reroutes, then the larger actual
            // gain/loss. Ties keep the most recent. All witnesses still count.
            bool keep=Seen && (Rarity(Result)!=Rarity(note.Result)?Rarity(Result)>Rarity(note.Result):
                (Route!=0)!=(note.Route!=0)?Route!=0:Math.Abs(Delta)>Math.Abs(note.Delta));
            SeenBy|=owner==seat?Mine:Others;
            Outcomes|=1<<note.Result;
            if(keep) return;
            Result=note.Result; Route=note.Route; Bonus=note.Bonus;
            Receiver=Cast(s,owner); Giver=Cast(s,kit.Giver); Gift=kit.Items[11];
            Zone=n.Zone; Raw=note.Raw; Delta=note.Delta;
            Aim=Cast(s,note.Aim); To=Cast(s,note.To);
        }

        internal bool Valid(int id)
        {
            if(!Seen) return (Outcomes|Result|Receiver|Giver|Zone|Gift|Raw|Aim|To|Delta|Route)==0 && !Bonus;
            if((uint)SeenBy>3 || (uint)Result>R.Overtime || (uint)Outcomes>15 || (Outcomes&(1<<Result))==0 ||
                Result<R.DayOff && Outcomes>=2<<Result || (uint)Receiver>=4 || (uint)Giver>=4 || Receiver==Giver ||
                (uint)(Zone-25)>=5 || R.Id(Ultimate(id),Gift)!=id || Raw==0 || Raw< -512 || Raw>512 ||
                Aim< -1 || Aim>=4 || To< -1 || To>=4 || Delta< -80 || Delta>80) return false;
            int amount=Amount(id);
            return RibbonNote.ValidRoute(Route,Aim,To,amount) && (Delta==0 || Math.Sign(amount)==Math.Sign(Delta));
        }
    }

    public sealed partial class NightFindings
    {
        // One bit per costume in each of its five fits. Only the costume
        // counts toward completion. No ultra-rare ending is required.
        public int[] Costumes;
        public RibbonMemory[] Ribbons;

        internal void ResetSouvenirs()
        {
            Costumes=new int[M.Fits];
            Ribbons=Array.Empty<RibbonMemory>();
        }
        public int Suits => Costumes[0]|Costumes[1]|Costumes[2]|Costumes[3]|Costumes[4];
        public bool HasSuit(int id) => (uint)id<M.Suits && (Suits&(1<<id))!=0;
        public bool HasFit(int id,int fit) => (uint)id<M.Suits && (uint)fit<M.Fits && (Costumes[fit]&(1<<id))!=0;
        public int CostumeCount => C.Bits(Suits);
        public int FitCount => Sum(Costumes);
        public int TripleCount => C.Bits(Costumes[M.FitsWell]&Costumes[M.Backwards]&Costumes[M.Giant]);
        public int SuitGroup(int group) => C.Bits((Suits>>(group*M.PerGroup))&((1<<M.PerGroup)-1));
        public int VisitedGroups {
            get {
                int value=0;
                for(int i=0;i<M.Groups;i++) if(SuitGroup(i)>0) value++;
                return value;
            }
        }
        public RibbonMemory Ribbon(int id) => (uint)id<Ribbons.Length?Ribbons[id]:default;
        public bool HasRibbon(int id) => Ribbon(id).Seen;
        public int RibbonCount => RibbonTypes(0);
        public int RibbonTypes(int roles)
        {
            int value=0;
            foreach(var note in Ribbons) if(note.Seen && (note.SeenBy&roles)==roles) value++;
            return value;
        }
        public int RibbonColors(int family)
        {
            int colors=0;
            for(int i=0;i<R.Colors;i++) if(HasRibbon(family*R.Colors+i)) colors|=1<<i;
            return colors;
        }
        public int RibbonGroups(bool colors)
        {
            int found=0;
            for(int f=0;f<C.Families;f++) {
                int bits=RibbonColors(f);
                if(bits!=0) found|=colors?bits:1<<f;
            }
            return C.Bits(found);
        }

        bool SouvenirsValid(int shifts,int completed)
        {
            if(Costumes?.Length!=M.Fits || (uint)Suits>=1<<M.Suits || shifts==0 && Suits!=0 ||
                Ribbons==null || Ribbons.Length!=0 && Ribbons.Length!=R.Count) return false;
            int casts=0;
            for(int i=0;i<Ribbons.Length;i++) {
                var a=Ribbons[i];
                if(!a.Valid(i)) return false;
                casts+=Math.Max(C.Bits(a.SeenBy),C.Bits(a.Outcomes));
            }
            return casts<=4*completed && RibbonTypes(RibbonMemory.Mine)<=completed &&
                RibbonTypes(RibbonMemory.Others)<=3*completed;
        }

        void CollectSouvenirs(Frame s,int seat)
        {
            var n=s.Night;
            // A 0.39/0.40 host only has a running total. Trust it at a boss
            // receipt, otherwise let the next settled boss catch us up.
            var masks=n.Settled>n.Leg?s.Turn.MaskLog:n.PaidMasks;
            if(n.Masks && masks?.Length==M.Fits)
                for(int i=0;i<M.Fits;i++) Costumes[i]|=masks[i];
            if(n.Settled!=C.Legs || !n.Ribbons) return;
            for(int i=0;i<n.Kits.Length;i++) if(n.Tie(i).Seen) {
                if(Ribbons.Length==0) Ribbons=new RibbonMemory[R.Count];
                Ribbons[R.Id(n.Kits[i])].Remember(s,i,seat);
            }
        }
    }
}
