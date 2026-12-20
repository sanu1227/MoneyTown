using System;
using C=Sillyeok.NightCatalog;
using Charm=Sillyeok.NightCharm;

namespace Sillyeok
{
    [Serializable]
    public struct CharmNote
    {
        public int Leg,Turn,Root,At,Order,Owner,Fee,Zone,Ring,Result;
        public int Original,Raw,To,Delta,Left,Blocked,Overflow,Aid;
        public int Key => Leg*4+3;
        public bool Seen => At>0;
        public int Code => Charm.Start+Zone;
        public static bool Paid(Impact h) => h!=null && h.Cause==Technique.NightEffect &&
            h.Source==C.Fare+1 && h.From<0 && h.To>=0 && h.Delta<0 && h.Order>=1 && h.Order<=2;
        public bool Follows(Impact h) => Paid(h) && h.To==Owner && h.Root==Root && h.Order+1==Order &&
            h.At<At && h.Delta==-Fee;
        public bool Matches(Impact h) => Seen && h!=null && h.At==At && h.Root==Root &&
            h.Order==Order && h.Cause==Technique.NightEffect && h.From==Owner && h.Partner==-1 &&
            !h.Double && h.Source==Code+1 && h.Original==Original && h.Raw==Raw && h.To==To &&
            h.Delta==Delta && h.Blocked==Blocked && h.Overflow==Overflow && h.Aid==Aid &&
            h.Combo==0 && h.Drawn==0 && h.Tape==0;
        public bool Matches(NightHighlight a,int seat) => Seen && a.Key==Key && a.Turn==Turn &&
            a.At==At && a.Order==Order && Owner==seat && a.Source==Code+1 && a.To==To &&
            a.Delta==Delta && !a.Before && a.Ticket==0 && a.Unit==0 && a.Spill==0;
    }

    public sealed partial class NightState
    {
        public bool Charms;
        public int CharmRoll;
        public CharmNote[] CharmLog=Array.Empty<CharmNote>();
        public CharmNote CharmAt(int leg)
        {
            if(Charms && CharmLog!=null) foreach(var note in CharmLog) if(note.Leg==leg) return note;
            return default;
        }
        public bool HasCharm => Charms && Boss && Leg>0 && !CharmAt(Leg).Seen;
        public bool Jingling(Frame s) => Charms && CharmRoll>0 && CharmRoll==s.Roll &&
            s.Phase==Phase.Fight && !s.Between && (s.Streak==2 || s.Streak==3) && s.Cause==Technique.NightEffect;

        bool ValidCharmSource(int code,int owner,int at)
        {
            if(!Charm.Is(code)) return true;
            var note=CharmAt(Leg);
            return note.Seen && note.Key==Key && note.Owner==owner && note.At==at && note.Code==code;
        }

        bool ValidCharmTrail(Frame s,CharmNote note)
        {
            if(s.Phase==Phase.Draw || s.Hits.Count==0 || note.Turn>s.Turn.Number) return false;
            for(int i=0;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(h.At!=note.At && (h.Root!=note.Root || h.Order!=note.Order)) continue;
                if(!note.Matches(h) || (i==0?s.Hits.Count!=12:!note.Follows(s.Hits[i-1]))) return false;
                if(i<s.Hits.Count-1) return true;
                int left=note.To<0?s.Enemy:s.Team;
                var t=s.Turn;
                if(note.At<t.At && (t.Step==TurnStep.Showing || t.Step==TurnStep.Acting))
                    left-=note.To<0?t.FoeChange:t.TeamChange;
                return left==note.Left;
            }
            return s.Hits.Count==12 && s.Hits[0].At>note.At;
        }

        internal bool ValidCharms(Frame s)
        {
            if(!Charms) return CharmRoll==0 && (CharmLog==null || CharmLog.Length==0);
            if(!Drinks || s.Turn==null || CharmLog==null || CharmLog.Length>Leg ||
                !ValidCharmSource(LastCode,LastOwner,LastAt)) return false;
            for(int i=0;i<Kits.Length;i++) if(!ValidCharmSource(Kits[i].Last,i,Kits[i].At)) return false;
            int leg=0,roll=0,at=0;
            foreach(var a in CharmLog) {
                if(a.Leg<=leg || a.Leg>Leg || a.Key>Key || WinnerAt(a.Key)<0 || a.Zone!=Zones[a.Leg-1] ||
                    (uint)a.Zone>=Charm.Count || (uint)a.Owner>=s.Count || (uint)a.Ring>=Charm.Rings ||
                    a.Ring!=Charm.Ring(Kits[a.Owner]) || (uint)a.Result>=Charm.Win.Length || a.Order<2 || a.Order>3 ||
                    a.Root<=roll || a.Root>s.Roll || a.At<=at || a.At>s.Now || a.Turn<1 || a.Turn>s.Turn.Draws ||
                    a.Fee<1 || a.Fee>=s.MaxTeam || !Actor(a.To) || (uint)a.Aid>3 || (uint)a.Blocked>6 ||
                    a.Aid>0 && (a.To<0 || a.Delta>0) || (uint)a.Overflow>512 ||
                    a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam) return false;
                bool won=WinnerAt(4*a.Leg-1)==1;
                Charm.Cast(a.Zone,a.Ring,a.Result,won,a.Owner,s.Count,a.Turn,a.Fee,out int to,out int raw);
                if(a.Original!=to || a.Raw!=raw) return false;
                int cap=a.To<0?HealthAt(a.Key,s.Count):s.MaxTeam;
                int before=a.Left-a.Delta;
                if((uint)a.Left>cap || before<=a.Aid || before>cap ||
                    a.Overflow>0 && (a.Delta<0 || a.Left!=cap) || a.Key==Key && !ValidCharmTrail(s,a)) return false;
                leg=a.Leg; roll=a.Root; at=a.At;
            }
            if(CharmRoll==0) return true;
            var h=s.Latest;
            return HasCharm && Jingling(s) && !s.Healing && CharmNote.Paid(h) && (uint)s.Actor<s.Count &&
                h.Root==CharmRoll && h.To==s.Actor && h.Order+1==s.Streak &&
                s.TargetAt-s.PhaseTicks<=Charm.Windup && s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn);
        }
    }
}
