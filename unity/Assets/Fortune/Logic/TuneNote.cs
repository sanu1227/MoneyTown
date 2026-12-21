using System;
using T=Sillyeok.NightTune;

namespace Sillyeok
{
    [Serializable]
    public struct TuneNote
    {
        // Input is the unmodified machine pulse. Original includes the repair.
        // To is the eventual target after ordinary protection and redirection.
        public int Leg,Turn,Root,At,Owner,Mate,Id,Result,First,Sign,Input,Power;
        public int Original,Raw,To,Delta,Left,Blocked,Overflow,Aid,FromCharge,Charge;
        public int Key => Leg*4+3;
        public bool Seen => At>0;
        public int Code => T.Code(Id,Result);
        public bool Follows(Impact h) => h!=null && h.Root==Root && h.At<At && h.Order==0 &&
            h.Cause==Technique.Duet && h.From==Owner && h.Partner==Mate && h.To==First &&
            (h.Raw>0?1:-1)==Sign;
        public bool Matches(Impact h) => Seen && h!=null && h.At==At && h.Root==Root && h.Order==1 &&
            h.From==Owner && h.Original==Original && h.Raw==Raw && h.To==To && h.Delta==Delta &&
            h.Blocked==Blocked && h.Overflow==Overflow && h.Aid==Aid && h.Cause==Technique.NightEffect &&
            h.Partner==-1 && !h.Double && h.Source==Code+1 && h.Drawn==0 && h.Combo==0 && h.Tape==0;
        public bool Matches(NightHighlight a,int seat) => Seen && a.Key==Key && a.Turn==Turn && a.At==At &&
            a.Order==1 && Owner==seat && a.To==To && a.Delta==Delta && a.Unit==0 && a.Spill==0 &&
            a.Source==Code+1 && a.Ticket==0 && !a.Before;

        internal bool ValidInput(int machine)
        {
            if(Sign!=1 && Sign!=-1) return false;
            switch(machine) {
                case 0:return Power==2;
                case 1:return Input==First && Power==Sign*2;
                case 2:return Input==First && Power==-Sign*2;
                case 3:return Input!=First && Power==Sign*2;
                case 4:return Power==4 || Power==-4;
                default:return false;
            }
        }
    }

    public sealed partial class NightState
    {
        public bool Tunes;
        public int TuneRoll;
        public TuneNote[] TuneLog=Array.Empty<TuneNote>();
        public TuneNote TuneAt(int leg)
        {
            if(Tunes && TuneLog!=null) foreach(var a in TuneLog) if(a.Leg==leg) return a;
            return default;
        }
        public bool HasTune => Tunes && Boss && T.Available(Leg) && !TuneAt(Leg).Seen;
        public bool Tuning(Frame s) => TuneRoll>0 && TuneRoll==s.Roll && HasTune && s.Phase==Phase.Fight &&
            !s.Between && s.Streak==1 && s.Cause==Technique.NightEffect;

        bool TuneSource(int code,int owner,int at)
        {
            if(!T.Is(code)) return true;
            var a=TuneAt(Leg);
            return a.Seen && a.Key==Key && a.Owner==owner && a.At==at && a.Code==code;
        }
        bool TuneTrail(Frame s,TuneNote a)
        {
            if(s.Phase==Phase.Draw || !Dispensed || s.Hits.Count==0 || a.Turn>s.Turn.Number ||
                (DuetMask&(1<<a.Owner))==0 || (DuetMask&(1<<a.Mate))==0) return false;
            for(int i=0;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(h.At!=a.At && (h.Root!=a.Root || h.Order!=1)) continue;
                if(!a.Matches(h) || i>0 && !a.Follows(s.Hits[i-1])) return false;
                if(i!=s.Hits.Count-1) return true;
                var t=s.Turn;
                int left=a.To<0?s.Enemy:s.Team;
                if(a.At<t.At && (t.Step==TurnStep.Showing || t.Step==TurnStep.Acting))
                    left-=a.To<0?t.FoeChange:t.TeamChange;
                return left==a.Left;
            }
            return s.Hits.Count==12 && s.Hits[0].At>a.At;
        }
        internal bool ValidTunes(Frame s)
        {
            if(!Tunes) return TuneRoll==0 && (TuneLog==null || TuneLog.Length==0);
            if(!Kicks || s.Turn==null || TuneLog==null || TuneLog.Length>T.Legs ||
                !TuneSource(LastCode,LastOwner,LastAt)) return false;
            for(int i=0;i<Kits.Length;i++) if(!TuneSource(Kits[i].Last,i,Kits[i].At)) return false;
            int leg=-1,last=0,roll=0;
            foreach(var a in TuneLog) {
                if(!T.Available(a.Leg) || a.Leg<=leg || a.Key>Key || WinnerAt(a.Key)<0 ||
                    a.Root<=roll || a.Root>s.Roll || a.At<=last || a.At>s.Now ||
                    a.Turn<1 || a.Turn>s.Turn.Draws || a.Turn>12000 ||
                    (uint)a.Owner>=s.Count || (uint)a.Mate>=s.Count || a.Mate==a.Owner ||
                    (uint)a.Id>=T.Count || a.Id!=T.Id(Machine,Kits[a.Owner],Kits[a.Mate]) ||
                    (uint)a.Result>=T.Outcomes || !Actor(a.Input) || !Actor(a.First) || !a.ValidInput(Machine) ||
                    !Actor(a.To) || a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam || a.Aid>0 && (a.To<0 || a.Delta>0) ||
                    (uint)a.Blocked>6 || (uint)a.Overflow>512 || (uint)a.Aid>3 || (uint)a.FromCharge>s.Capacity)
                    return false;
                T.Apply(a.Id,a.Result,a.Owner,a.Mate,a.Turn,a.Input,a.Power,out int to,out int raw,out int charge);
                int expected=Math.Max(0,Math.Min(s.Capacity,a.FromCharge+charge));
                if(a.Original!=to || a.Raw!=raw || a.Charge!=expected-a.FromCharge) return false;
                int cap=a.To<0?HealthAt(a.Key,s.Count):s.MaxTeam;
                int before=a.Left-a.Delta;
                if((uint)a.Left>cap || before<=a.Aid || before>cap ||
                    a.Overflow>0 && (a.Delta<0 || a.Left!=cap) || a.Key==Key && !TuneTrail(s,a)) return false;
                leg=a.Leg; last=a.At; roll=a.Root;
            }
            if(TuneRoll==0) return true;
            var first=s.Latest;
            return Tuning(s) && Dispensed && !s.Healing && (uint)s.Actor<s.Count &&
                first!=null && first.Order==0 && first.Cause==Technique.Duet &&
                first.From==s.Actor && first.Partner>=0 && first.Root==TuneRoll &&
                s.TargetAt-s.PhaseTicks<=T.Windup && s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn);
        }
    }
}
