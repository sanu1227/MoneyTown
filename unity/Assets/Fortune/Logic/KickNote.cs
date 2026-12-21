using System;
using C=Sillyeok.NightCatalog;
using K=Sillyeok.NightKick;

namespace Sillyeok
{
    [Serializable]
    public struct KickNote
    {
        public int Key,Turn,Root,At,Owner,Id,Result,Fallen,Hit,Charge;
        public int Original,Raw,To,Delta,Unit,Spill,Left,Blocked,Overflow,Aid;
        public int Leg => Key/4;
        public bool Seen => At>0;

        // Fallen is the one-based unit struck directly, never a casualty of splash.
        public static bool Knockout(Impact h,StreetContact line,NightPack pack) => h!=null && h.From>=0 &&
            h.Order==0 && h.Drawn>0 && h.Cause==Technique.Basic && h.Partner==-1 && h.Source==0 &&
            h.Combo==0 && h.Tape==0 && h.To==-1 && (uint)line.To<pack.Count &&
            line.MainChange(h.Delta)<0 && pack.Down[line.To]==h.At;
        public bool Follows(Impact h,StreetContact line,NightPack pack) => Knockout(h,line,pack) &&
            h.Root==Root && h.From==Owner && h.At<At && line.To+1==Fallen && Hit==-line.MainChange(h.Delta);
        public bool Matches(NightHighlight a,int seat) => Seen && a.Key==Key && a.Turn==Turn && a.At==At &&
            a.Order==1 && Owner==seat && a.To==To && a.Delta==Delta && a.Unit==Unit && a.Spill==Spill &&
            a.Source==K.Start+Id+1 && a.Ticket==0 && !a.Before;
        public bool Matches(Impact h) => Seen && h!=null && h.From==Owner && h.At==At && h.Root==Root &&
            h.Order==1 && h.Cause==Technique.NightEffect && h.Partner==-1 && !h.Double &&
            h.Source==K.Start+Id+1 && h.To==To && h.Delta==Delta && h.Original==Original &&
            h.Raw==Raw && h.Blocked==Blocked && h.Overflow==Overflow && h.Aid==Aid &&
            h.Combo==0 && h.Tape==0 && h.Drawn==0;
    }

    public sealed partial class NightState
    {
        public bool Kicks;
        public int KickRoll;
        public KickNote[] KickLog=Array.Empty<KickNote>();
        public KickNote KickAt(int leg)
        {
            if(Kicks && KickLog!=null) foreach(var a in KickLog) if(a.Leg==leg) return a;
            return default;
        }
        public bool Flying(Frame s) => Kicks && KickRoll>0 && s.Roll==KickRoll && s.Phase==Phase.Fight &&
            !s.Between && s.Streak==1 && s.Cause==Technique.NightEffect;
        public bool HasKick => Kicks && !Boss && K.Available(Leg) && !KickAt(Leg).Seen;

        bool ValidKickSource(int code,int owner,int at)
        {
            if(!K.Is(code)) return true;
            var a=KickAt(Leg);
            return a.Seen && a.Key==Key && a.Owner==owner && a.At==at && code==K.Start+a.Id;
        }
        bool ValidKickTrail(Frame s,KickNote a)
        {
            if(s.Phase==Phase.Draw || s.Hits.Count==0 || a.Root==StuntRoll || a.Turn>s.Turn.Number ||
                Pack.Down[a.Fallen-1]<=0 || Pack.Down[a.Fallen-1]>=a.At || a.Hit>UnitHP(a.Fallen-1)) return false;
            for(int i=0;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(h.At!=a.At && (h.Root!=a.Root || h.Order!=1)) continue;
                var line=Pack.Trail[i];
                if(!a.Matches(h) || i>0 && !a.Follows(s.Hits[i-1],Pack.Trail[i-1],Pack) ||
                    line.To+1!=a.Unit || C.Bits(line.Spill)!=a.Spill) return false;
                if(i!=s.Hits.Count-1) return true;
                int left=a.To<0?Pack.Life[a.Unit-1]:s.Team;
                var t=s.Turn;
                if(a.At<t.At && (t.Step==TurnStep.Showing || t.Step==TurnStep.Acting)) {
                    if(a.To<0 && t.FoeChange!=0) return true;
                    if(a.To>=0) left-=t.TeamChange;
                }
                return left==a.Left;
            }
            return s.Hits.Count==12 && s.Hits[0].At>a.At;
        }

        internal bool ValidKicks(Frame s)
        {
            if(!Kicks) return KickRoll==0 && (KickLog==null || KickLog.Length==0);
            if(!Dodges || s.Turn==null || KickLog==null || KickLog.Length>K.Legs ||
                !ValidKickSource(LastCode,LastOwner,LastAt)) return false;
            for(int i=0;i<Kits.Length;i++) if(!ValidKickSource(Kits[i].Last,i,Kits[i].At)) return false;
            int leg=-1,last=0,roll=0;
            foreach(var a in KickLog) {
                if((uint)a.Key>Key || a.Leg<=leg || !K.Available(a.Leg) || a.Key%4==3 || WinnerAt(a.Key)<0 ||
                    a.Root<=roll || a.Root>s.Roll || a.At<=last || a.At>s.Now || a.Turn<1 || a.Turn>s.Turn.Draws || a.Turn>12000 ||
                    (uint)a.Owner>=s.Count || (uint)a.Id>=K.Count || a.Id!=K.Id(Kits[a.Owner]) ||
                    (uint)a.Result>=K.Outcomes || !Actor(a.To) || a.Hit<1 || a.Hit>s.MaxTeam ||
                    a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam || a.Aid>0 && (a.To<0 || a.Delta>0) ||
                    (uint)a.Blocked>6 || (uint)a.Overflow>512 || (uint)a.Aid>3) return false;
                int count=UnitCount(GoalAt(a.Leg,a.Key%4));
                if(a.Fallen<1 || a.Fallen>count || a.Charge< -s.Capacity || a.Charge>s.Capacity ||
                    a.Charge!=0 && Math.Sign(a.Charge)!=K.Meter(a.Id,a.Result)) return false;
                K.Shoot(a.Id,a.Result,a.Owner,s.Count,a.Turn,a.Fallen,a.Hit,out int to,out int raw);
                if(a.Original!=to || a.Raw!=raw) return false;
                if(a.To<0) {
                    if(a.Unit<1 || a.Unit>count || a.Unit==a.Fallen || (uint)a.Spill>=count-1 ||
                        a.Spill>0 && a.Delta>= -a.Spill) return false;
                } else if(a.Spill!=0 || a.Unit!=0) return false;
                int cap=a.To<0 && a.Key==Key?UnitHP(a.Unit-1):s.MaxTeam;
                int before=a.Left-a.Delta-a.Spill;
                if((uint)a.Left>cap || before<=a.Aid || before>cap || a.Overflow>0 &&
                    (a.Delta<0 || (a.To>=0 || a.Key==Key) && a.Left!=cap)) return false;
                if(a.Key==Key && !ValidKickTrail(s,a)) return false;
                leg=a.Leg; last=a.At; roll=a.Root;
            }
            if(KickRoll==0) return true;
            return HasKick && Flying(s) && !s.Healing && (uint)s.Actor<s.Count &&
                Pack.Trail.Count>0 && KickNote.Knockout(s.Latest,Pack.Trail[Pack.Trail.Count-1],Pack) &&
                s.Latest.From==s.Actor && s.Latest.Root==KickRoll && !Mounted(s.Latest) &&
                s.TargetAt-s.PhaseTicks<=K.Windup && s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn);
        }
    }
}
