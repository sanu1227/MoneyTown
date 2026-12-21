using System;
using S=Sillyeok.NightScratch;

namespace Sillyeok
{
    [Serializable]
    public struct ScratchNote
    {
        public int At,Turn,Root,Order,Owner,Mate,Id,Result,Original,To,Raw,Delta,Left,Blocked,Overflow,Aid,FromCharge,Charge;
        public const int Key=3;
        public bool Seen => At>0;
        public int Code => S.Code(Id,Result);
        public bool Matches(Impact h) => Seen && h!=null && h.At==At && h.Root==Root && h.Order==Order &&
            h.From==-1 && h.Original==Original && h.To==To && h.Raw==Raw && h.Delta==Delta &&
            h.Blocked==Blocked && h.Overflow==Overflow && h.Aid==Aid && h.Cause==Technique.NightEffect &&
            h.Partner==-1 && !h.Double && h.Source==Code+1 && h.Drawn==0 && h.Combo==0 && h.Tape==0;
    }

    public sealed partial class NightState
    {
        public bool Scratches;
        public int ScratchRoll,ScratchOwner,ScratchMate;
        public ScratchNote[] ScratchLog=Array.Empty<ScratchNote>();
        public ScratchNote Scratch => Scratches && ScratchLog?.Length==1?ScratchLog[0]:default;
        public bool HasScratch => Scratches && Key==ScratchNote.Key && !Scratch.Seen;
        public bool Scratching(Frame s) => ScratchRoll>0 && ScratchRoll==s.Roll && HasScratch &&
            s.Phase==Phase.Fight && !s.Between && s.Streak>=1 && s.Streak<=3 && s.Cause==Technique.NightEffect;
        bool ScratchTrail(Frame s,ScratchNote a)
        {
            if(s.Phase==Phase.Draw || s.Hits.Count==0 || a.Turn>s.Turn.Number) return false;
            for(int i=0;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(h.At!=a.At && (h.Root!=a.Root || h.Order!=a.Order)) continue;
                if(!a.Matches(h) || i>0 && (s.Hits[i-1].Root!=a.Root || s.Hits[i-1].Order!=a.Order-1)) return false;
                if(i!=s.Hits.Count-1) return true;
                var t=s.Turn;
                int left=a.To<0?s.Enemy:s.Team;
                if(a.At<t.At && (t.Step==TurnStep.Showing || t.Step==TurnStep.Acting))
                    left-=a.To<0?t.FoeChange:t.TeamChange;
                return left==a.Left;
            }
            return s.Hits.Count==12 && s.Hits[0].At>a.At;
        }
        internal bool ValidScratch(Frame s)
        {
            if(!Scratches) return (ScratchRoll|ScratchOwner|ScratchMate)==0 &&
                (ScratchLog==null || ScratchLog.Length==0);
            if(!Tunes || s.Turn==null || ScratchLog==null || ScratchLog.Length>1) return false;
            var a=Scratch;
            if(S.Is(LastCode) && (Key!=ScratchNote.Key || !a.Seen || LastOwner!=-1 || LastAt!=a.At ||
                LastCode!=a.Code || LastTarget!=a.To)) return false;
            foreach(var k in Kits) if(S.Is(k.Last)) return false;
            if(ScratchRoll!=0) {
                var prev=s.Latest;
                return ScratchLog.Length==0 && Scratching(s) && !s.Healing && s.Actor==-1 &&
                    (uint)ScratchOwner<s.Count && (uint)ScratchMate<s.Count && ScratchOwner!=ScratchMate &&
                    prev!=null && prev.Root==ScratchRoll && prev.Order==s.Streak-1 &&
                    s.TargetAt-s.PhaseTicks<=S.Windup && s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn);
            }
            if((ScratchOwner|ScratchMate)!=0) return false;
            if(ScratchLog.Length==0) return true;
            if(!a.Seen || Key<ScratchNote.Key || WinnerAt(ScratchNote.Key)<0 ||
                a.Root<1 || a.Root>s.Roll || a.At>s.Now || a.Order<1 || a.Order>3 ||
                a.Turn<1 || a.Turn>s.Turn.Draws || a.Turn>12000 || (uint)a.Owner>=s.Count ||
                (uint)a.Mate>=s.Count || a.Owner==a.Mate || a.Id!=S.Id(Kits[a.Owner],Kits[a.Mate]) ||
                (uint)a.Result>=S.Outcomes || !Actor(a.To) || a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam ||
                (uint)a.Blocked>6 || (uint)a.Overflow>512 || (uint)a.Aid>3 || a.Aid>0 && (a.To<0 || a.Delta>0) ||
                (uint)a.FromCharge>s.Capacity) return false;
            S.Apply(a.Id,a.Result,a.Owner,a.Mate,s.Count,a.Turn,out int to,out int amount,out int meter);
            if(amount<0 && to>=0) amount=-Shift.Incoming(s.Turn.Level,-amount);
            int charge=Math.Max(0,Math.Min(s.Capacity,a.FromCharge+meter))-a.FromCharge;
            int cap=a.To<0?HealthAt(ScratchNote.Key,s.Count):s.MaxTeam;
            int before=a.Left-a.Delta;
            return a.Original==to && a.Raw==amount && a.Charge==charge && (uint)a.Left<=cap &&
                before>a.Aid && before<=cap && (a.Overflow==0 || a.Delta>=0 && a.Left==cap) &&
                (Key!=ScratchNote.Key || ScratchTrail(s,a));
        }
    }
}
