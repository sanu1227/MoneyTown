using System;
using C=Sillyeok.NightCatalog;
using D=Sillyeok.NightDodge;

namespace Sillyeok
{
    [Serializable]
    public struct DodgeNote
    {
        public int Key,Turn,Root,At,Owner,Pitcher,Change,Id,Result;
        public int Original,Raw,To,Delta,Unit,Spill,Left,Blocked,Overflow,Aid,ShieldGain;
        public int Leg => Key/4;
        public bool Seen => At>0;
        public static bool Catch(Impact h) => h!=null && h.From>=0 && h.Order==0 && h.Drawn>0 &&
            h.Cause==Technique.Basic && h.Partner==-1 && h.Source==0 && h.Combo==0 && h.Tape==0 &&
            h.To>=0 && h.To!=h.From;
        public bool Follows(Impact h) => Catch(h) && h.Root==Root && h.From==Pitcher &&
            h.At<At && h.To==Owner && h.Delta==Change;
        public bool Matches(NightHighlight a,int seat) => Seen && a.Key==Key && a.Turn==Turn && a.At==At &&
            a.Order==1 && Owner==seat && a.To==To && a.Delta==Delta && a.Unit==Unit && a.Spill==Spill &&
            a.Source==D.Start+Id+1 && a.Ticket==0 && !a.Before;
        public bool Matches(Impact h) => Seen && h!=null && h.From==Owner && h.At==At && h.Root==Root &&
            h.Order==1 && h.Cause==Technique.NightEffect && h.Partner==-1 && !h.Double &&
            h.Source==D.Start+Id+1 && h.To==To && h.Delta==Delta && h.Original==Original &&
            h.Raw==Raw && h.Blocked==Blocked && h.Overflow==Overflow && h.Aid==Aid &&
            h.Combo==0 && h.Tape==0 && h.Drawn==0;
    }

    public sealed partial class NightState
    {
        public bool Dodges;
        public int DodgeRoll;
        public DodgeNote[] DodgeLog=Array.Empty<DodgeNote>();
        public DodgeNote DodgeAt(int leg)
        {
            if(Dodges && DodgeLog!=null) foreach(var note in DodgeLog) if(note.Leg==leg) return note;
            return default;
        }
        public bool Returning(Frame s) => Dodges && DodgeRoll>0 && s.Roll==DodgeRoll &&
            s.Phase==Phase.Fight && !s.Between && s.Streak==1 && s.Cause==Technique.NightEffect;
        public bool HasBall => Dodges && !Boss && Leg>=D.FirstLeg && Leg<D.FirstLeg+D.Legs && !DodgeAt(Leg).Seen;

        bool ValidDodgeSource(int code,int owner,int at)
        {
            if(!D.Is(code)) return true;
            var note=DodgeAt(Leg);
            return note.Seen && note.Key==Key && note.Owner==owner && note.At==at && code==D.Start+note.Id;
        }
        bool ValidDodgeTrail(Frame s,DodgeNote a)
        {
            if(s.Phase==Phase.Draw || s.Hits.Count==0 || a.Root==StuntRoll || a.Turn>s.Turn.Number) return false;
            for(int i=0;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(h.At!=a.At && (h.Root!=a.Root || h.Order!=1)) continue;
                var line=Pack.Trail[i];
                if(!a.Matches(h) || i>0 && !a.Follows(s.Hits[i-1]) || line.To+1!=a.Unit ||
                    C.Bits(line.Spill)!=a.Spill) return false;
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
        internal bool ValidDodges(Frame s)
        {
            if(!Dodges) return DodgeRoll==0 && (DodgeLog==null || DodgeLog.Length==0);
            if(!Charms || s.Turn==null || DodgeLog==null || DodgeLog.Length>D.Legs ||
                !ValidDodgeSource(LastCode,LastOwner,LastAt)) return false;
            for(int i=0;i<Kits.Length;i++) if(!ValidDodgeSource(Kits[i].Last,i,Kits[i].At)) return false;
            int leg=-1,last=0,roll=0;
            foreach(var a in DodgeLog) {
                if((uint)a.Key>Key || a.Leg<=leg || a.Leg<D.FirstLeg || a.Leg>=D.FirstLeg+D.Legs || a.Key%4==3 || WinnerAt(a.Key)<0 ||
                    a.Root<=roll || a.Root>s.Roll || a.At<=last || a.At>s.Now || a.Turn<1 || a.Turn>s.Turn.Draws || a.Turn>12000 ||
                    (uint)a.Owner>=s.Count || (uint)a.Pitcher>=s.Count || a.Owner==a.Pitcher ||
                    (uint)a.Id>=D.Count || a.Id!=D.Id(Kits[a.Pitcher],Kits[a.Owner]) ||
                    (uint)a.Result>=D.Loose.Length || !Actor(a.To) || a.Change< -s.MaxTeam || a.Change>s.MaxTeam ||
                    (uint)a.ShieldGain>(a.Result==D.Meteor?4:D.Guard(a.Result)==0?0:s.Count*4) ||
                    a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam || a.Aid>0 && (a.To<0 || a.Delta>0) ||
                    (uint)a.Blocked>6 || (uint)a.Overflow>512 || (uint)a.Aid>3) return false;
                D.Throw(a.Id,a.Result,a.Pitcher,a.Owner,s.Count,a.Turn,a.Change,out int to,out int raw);
                if(a.Original!=to || a.Raw!=raw) return false;
                if(a.To<0) {
                    int count=UnitCount(GoalAt(a.Leg,a.Key%4));
                    if(a.Unit<1 || a.Unit>count || (uint)a.Spill>=count || a.Spill>0 && a.Delta>= -a.Spill) return false;
                } else if(a.Spill!=0 || a.Unit!=0) return false;
                int cap=a.To<0 && a.Key==Key?UnitHP(a.Unit-1):s.MaxTeam;
                int before=a.Left-a.Delta-a.Spill;
                if((uint)a.Left>cap || before<=a.Aid || before>cap || a.Overflow>0 &&
                    (a.Delta<0 || (a.To>=0 || a.Key==Key) && a.Left!=cap)) return false;
                if(a.Key==Key && !ValidDodgeTrail(s,a)) return false;
                leg=a.Leg; last=a.At; roll=a.Root;
            }
            if(DodgeRoll==0) return true;
            var first=s.Latest;
            return HasBall && Returning(s) && !s.Healing && DodgeNote.Catch(first) && (uint)s.Actor<s.Count &&
                first.To==s.Actor && first.From<s.Count && first.Root==DodgeRoll && !Mounted(first) && s.TargetAt-s.PhaseTicks<=D.Windup &&
                s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn);
        }
    }
}
