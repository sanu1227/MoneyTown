using System;

namespace Sillyeok
{
    // A complete reconnectable turn. The wheel seed and unopened results never
    // enter a frame. Seat -1 is the enemy side; scores slot 0 is that side.
    [Serializable]
    public sealed class TurnState
    {
        public TurnStep Step;
        public bool Online, Expanded, Gold;
        public int MaskCount, MaskPower;
        public int[] MaskLog=Array.Empty<int>();
        public int VisitorCount, VisitorMask, PhotoSide;
        public int ClauseCount, ClauseMask, Proof;
        public int SignalCount, SignalMask;
        public int GoldCount, GoldMask, Gilded, StandIn;
        public int BlackCount, BlackMask, Level;
        public Outtake[] Cuts=Array.Empty<Outtake>();
        public int FunnyCount;
        public int CutCount => Math.Min(4,FunnyCount);
        public int Id, Number, Waited, At, Stub, Star=-1, Position=-1, TimedOut;
        public int TeamChange, FoeChange, PowerChange;
        public int[] Order, Picks, Team, Foe, Hits;
        public int[] Totals=new int[5];
        // The last four rare tickets, newest first. Keep across a change of venue.
        public int[] Rare=new int[4], Where=new int[4], When=new int[4];
        public bool Picking => Step==TurnStep.Picking;
        public bool Paused => Step!=TurnStep.Acting;
        public Surprise Kind => TurnTable.Kind(Stub);
        public int Seconds => TurnTable.OnlineSeconds-Waited/Frame.Rate;
        public int Ready {
            get {
                int count=0;
                foreach(int p in Picks) if(p!=0) count++;
                return count;
            }
        }
        public int SpecialCount => Totals[1]+Totals[2]+Totals[3]+BlackCount+GoldCount+SignalCount+ClauseCount+VisitorCount+MaskCount;
        public int Total(int kind) => kind==(int)Surprise.Mask?MaskCount:kind==(int)Surprise.Visitor?VisitorCount:kind==(int)Surprise.Clause?ClauseCount:kind==(int)Surprise.Signal?SignalCount:kind==(int)Surprise.Gold?GoldCount:kind==(int)Surprise.Black?BlackCount:Totals[kind];
        public int Draws => SpecialCount+Totals[0]+Totals[4];
        public bool Chosen(int seat) => (uint)seat<Picks.Length && Picks[seat]>0;

        internal void Reset(int count,bool restart=false)
        {
            if(Order==null) {
                Order=new int[count+1]; Picks=new int[count];
                Team=new int[count+1]; Foe=new int[count+1]; Hits=new int[count+1];
            }
            if(restart) {
                FunnyCount=0; Cuts=Array.Empty<Outtake>();
                MaskCount=0; MaskLog=Array.Empty<int>();
                Id=VisitorCount=VisitorMask=ClauseMask=ClauseCount=SignalMask=SignalCount=BlackCount=BlackMask=GoldMask=GoldCount=0; Array.Clear(Totals,0,5); Array.Clear(Rare,0,4);
                Array.Clear(Where,0,4); Array.Clear(When,0,4);
            }
            MaskPower=PhotoSide=Proof=Gilded=StandIn=0;
            Step=TurnStep.None;
            Number=Waited=At=Stub=TimedOut=0;
            Star=Position=-1;
            ClearResults();
            Array.Clear(Picks,0,count);
            for(int i=0;i<=count;i++) Order[i]=i-1;
        }
        internal void Begin(int now)
        {
            Id++; Number++;
            MaskPower=PhotoSide=Proof=Waited=Stub=TimedOut=0; Star=Position=-1;
            Array.Clear(Picks,0,Picks.Length);
            Step=TurnStep.Picking; At=now;
        }
        internal void ClearResults()
        {
            TeamChange=FoeChange=PowerChange=0;
            Array.Clear(Team,0,Team.Length);
            Array.Clear(Foe,0,Foe.Length);
            Array.Clear(Hits,0,Hits.Length);
        }
        internal void Record(int key)
        {
            if(MaskTicket.Is(Stub)) {
                if(MaskCount++==0) MaskLog=new int[MaskTicket.Fits];
                MaskLog[MaskTicket.Fit(Stub)]|=1<<MaskTicket.Suit(Stub);
            }
            else if(VisitorTicket.Is(Stub)) {
                VisitorCount++;
                VisitorMask|=1<<(Stub-VisitorTicket.First);
            }
            else if(ClauseTicket.Is(Stub)) {
                ClauseCount++;
                ClauseMask|=1<<(Stub-ClauseTicket.First);
            }
            else if(SignalTicket.Is(Stub)) {
                SignalCount++;
                SignalMask|=1<<(Stub-SignalTicket.First);
            }
            else if(GoldTicket.Is(Stub)) {
                GoldCount++;
                GoldMask|=1<<(Stub-GoldTicket.First);
            }
            else if(BlackTicket.Is(Stub)) {
                BlackCount++;
                BlackMask|=1<<(Stub-BlackTicket.First);
            }
            else {
                Totals[(int)Kind]++;
                if(Stub>TurnTable.Rare) return;
            }
            for(int i=3;i>0;i--) { Rare[i]=Rare[i-1]; Where[i]=Where[i-1]; When[i]=When[i-1]; }
            Rare[0]=Stub; Where[0]=key; When[0]=Number;
        }
        internal void Register(Impact h)
        {
            if(Position<0 || h.Cause==Technique.Overtime) return;
            ClauseTicket.Witness(this,h);
            int slot=Order[Position]+1;
            Hits[slot]++;
            // Prepaid aid is part of this hit even when it cancels the damage exactly.
            Team[slot]+=h.Aid;
            if(h.To<0) Foe[slot]+=h.Delta; else Team[slot]+=h.Delta;
        }

        internal bool SeenMask(int code) => MaskTicket.Is(code) && MaskLog?.Length==MaskTicket.Fits &&
            (MaskLog[MaskTicket.Fit(code)]&(1<<MaskTicket.Suit(code)))!=0;
        bool MasksValid(Frame s)
        {
            bool enabled=s.Night?.Masks==true;
            if((uint)MaskCount>Id || MaskCount>0 && !enabled ||
                enabled && (!s.Night.Recipes || MaskTicket.Reserved(Stub)) ||
                (MaskLog?.Length??0)!=(MaskCount==0?0:MaskTicket.Fits)) return false;
            if(MaskCount!=0) {
                int used=0;
                foreach(int log in MaskLog) {
                    if((uint)log>=1<<MaskTicket.Suits) return false;
                    used+=NightCatalog.Bits(log);
                }
                if(used==0 || used>MaskCount) return false;
            }
            if(!MaskTicket.Is(Stub)) return MaskPower==0;
            if(!SeenMask(Stub) || Order[s.Count]!=-1 || Star!=Order[0]) return false;
            int fit=MaskTicket.Fit(Stub);
            if(fit>=MaskTicket.Promotion) return MaskPower==-80;
            int scale=fit==MaskTicket.Giant?3:1;
            return MaskPower!=0 && MaskPower>=-19*scale && MaskPower<=14*scale && MaskPower%scale==0;
        }
        internal bool SeenVisitor(int code) => VisitorTicket.Is(code) && (VisitorMask&(1<<(code-VisitorTicket.First)))!=0;
        bool VisitorsValid(Frame s)
        {
            bool active=s.Night?.Visitors==true;
            if((uint)VisitorMask>VisitorTicket.All || (uint)VisitorCount>Id || (VisitorCount==0)!=(VisitorMask==0) ||
                NightCatalog.Bits(VisitorMask)>VisitorCount || VisitorCount>0 && !active ||
                active && (!s.Night.Taped || VisitorTicket.Reserved(Stub))) return false;
            if(PhotoSide!=0 && Stub!=VisitorTicket.First+15) return false;
            if(!VisitorTicket.Is(Stub)) return true;
            return SeenVisitor(Stub) && Order[s.Count]==-1 && Star==Order[0] &&
                (Stub!=VisitorTicket.First+15 || PhotoSide==1 || PhotoSide==2);
        }
        internal static int LastTicket(Frame s) => s.Night?.Masks==true?MaskTicket.Last:s.Night?.Visitors==true?VisitorTicket.Last:s.Night?.Clauses==true?
            ClauseTicket.Last:s.Night?.Signals==true?SignalTicket.Last:s.Turn.Gold?GoldTicket.Last:s.Turn.Expanded?BlackTicket.Last:TurnTable.Tickets;

        internal bool SeenClause(int code) => ClauseTicket.Is(code) && (ClauseMask&(1<<(code-ClauseTicket.First)))!=0;
        bool ClausesValid(Frame s)
        {
            if((uint)ClauseMask>ClauseTicket.All || (uint)ClauseCount>Id || (ClauseCount==0)!=(ClauseMask==0) ||
                NightCatalog.Bits(ClauseMask)>ClauseCount || ClauseCount>0 && s.Night?.Clauses!=true) return false;
            if(!ClauseTicket.Is(Stub)) return Proof==0;
            bool last=ClauseTicket.RivalLast(Stub);
            if(!SeenClause(Stub) || Order[last?s.Count:0]!=-1 || Star!=Order[last?0:1] || (uint)Proof>s.Count+1) return false;
            if(Stub==ClauseTicket.Copy) return (Proof!=0)==(Hits[0]>0);
            return Proof==0 || Stub==ClauseTicket.Report && Proof>1 && Position>=0 && Step!=TurnStep.Showing;
        }
        internal bool SeenSignal(int code) => SignalTicket.Is(code) && (SignalMask&(1<<(code-SignalTicket.First)))!=0;
        bool SignalsValid(Frame s)
        {
            if((uint)SignalMask>SignalTicket.All || (uint)SignalCount>Id || (SignalCount==0)!=(SignalMask==0) ||
                NightCatalog.Bits(SignalMask)>SignalCount || SignalCount>0 && s.Night?.Signals!=true) return false;
            if(!SignalTicket.Is(Stub)) return true;
            return SeenSignal(Stub) && Order[s.Count]==-1 && Star==Order[SignalTicket.Closer(Stub)?s.Count-1:0];
        }
        bool SeenGold(int stub) => GoldTicket.Is(stub) && (GoldMask&(1<<(stub-GoldTicket.First)))!=0;
        bool GoldValid(int count)
        {
            if(Gold && !Expanded || !Gold && (GoldCount!=0 || Gilded!=0) ||
                (uint)GoldCount>Id || (uint)GoldMask>=1<<GoldTicket.Count ||
                (GoldCount==0)!=(GoldMask==0) || NightCatalog.Bits(GoldMask)>GoldCount ||
                Gilded!=0 && (Number==0 || !SeenGold(Gilded)) ||
                GoldTicket.Is(Stub) && Stub!=Gilded) return false;
            return Gilded==GoldTicket.Double?(uint)(StandIn-1)<count:StandIn==0;
        }

        internal bool SawSpecial(int code) => SeenMask(code) || SeenVisitor(code) || SeenClause(code) ||
            SeenSignal(code) || SeenGold(code) ||
            BlackTicket.Is(code) && (BlackMask&(1<<(code-BlackTicket.First)))!=0;

        public static bool Valid(Frame s)
        {
            // A protocol-6 quick host predating turns omits this field.
            if(s.Turns==null || s.Turns.Length==0) return true;
            if(s.Turns.Length!=1) return false;
            int count=s.Count;
            var t=s.Turn;
            if(t==null || t.Order?.Length!=count+1 || t.Picks?.Length!=count ||
                t.Team?.Length!=count+1 || t.Foe?.Length!=count+1 || t.Hits?.Length!=count+1 ||
                t.Totals?.Length!=5 || t.Rare?.Length!=4 || t.Where?.Length!=4 || t.When?.Length!=4 ||
                (uint)t.Step>(uint)TurnStep.Landing || (uint)t.Id>12000 || (uint)t.Number>t.Id ||
                (uint)t.At>s.Now || (uint)t.Waited>TurnTable.OnlineSeconds*Frame.Rate ||
                (uint)t.BlackMask>=1<<BlackTicket.Count || (t.BlackMask==0)!=(t.BlackCount==0) ||
                NightCatalog.Bits(t.BlackMask)>t.BlackCount || (uint)t.BlackCount>t.Id || !Shift.Valid(t.Level) || (!t.Expanded && (t.Level!=0 || t.BlackCount!=0)) ||
                !t.GoldValid(count) || !t.SignalsValid(s) || !t.ClausesValid(s) || !t.VisitorsValid(s) || !t.MasksValid(s) || (uint)t.Stub>LastTicket(s) || (t.Expanded && t.Stub==TurnTable.Tickets) || (uint)t.TimedOut>=(1<<count) ||
                (BlackTicket.Focus(t.Stub) || MaskTicket.Is(t.Stub) || VisitorTicket.Is(t.Stub) || ClauseTicket.Is(t.Stub) || SignalTicket.Is(t.Stub)?(uint)t.Star>=count:t.Star!=-1) || t.Position< -1 || t.Position>count ||
                t.PowerChange< -s.Capacity || t.PowerChange>s.Capacity ||
                t.TeamChange< -s.MaxTeam || t.TeamChange>s.MaxTeam ||
                t.FoeChange< -s.MaxEnemy || t.FoeChange>s.MaxEnemy) return false;
            if(!Outtake.Valid(s)) return false;
            int seen=0;
            for(int i=0;i<=count;i++) {
                int a=t.Order[i];
                if(a< -1 || a>=count || (seen&(1<<(a+1)))!=0 || (uint)t.Hits[i]>4 ||
                    t.Team[i]< -320 || t.Team[i]>320 || t.Foe[i]< -320 || t.Foe[i]>320) return false;
                seen|=1<<(a+1);
                if(i<count && (t.Picks[i]!=0 && (t.Picks[i]<5 || t.Picks[i]>8))) return false;
            }
            foreach(int n in t.Totals) if((uint)n>t.Id) return false;
            int pending=t.Picking || t.Step==TurnStep.Spinning?1:0;
            if(t.Draws+pending!=t.Id || (pending!=0 && t.Stub!=0) ||
                (t.Picking && (t.TimedOut!=0 || t.Seconds<=0))) return false;
            for(int i=0;i<4;i++) {
                bool used=i<t.SpecialCount;
                if(((uint)t.Rare[i]>TurnTable.Rare && !t.SawSpecial(t.Rare[i])) || (t.Rare[i]>0)!=used ||
                    (uint)t.Where[i]>s.RoundKey || (uint)t.When[i]>t.Id || (t.When[i]!=0)!=used) return false;
            }
            if((MaskTicket.Is(t.Stub) || VisitorTicket.Is(t.Stub) || ClauseTicket.Is(t.Stub) || SignalTicket.Is(t.Stub) || GoldTicket.Is(t.Stub) || BlackTicket.Is(t.Stub) || t.Stub>0 && t.Stub<=TurnTable.Rare) &&
                (t.Rare[0]!=t.Stub || t.When[0]!=t.Number || t.Where[0]!=s.RoundKey)) return false;
            if(s.Phase==Phase.Draw) return t.Step==TurnStep.None && t.Number==0 && t.Ready==0 && t.Position==-1 && t.Stub==0;
            if(t.Step==TurnStep.None || t.Number==0 || (t.Step!=TurnStep.Picking && t.Ready!=count)) return false;
            if(t.Paused && (s.Phase!=Phase.Fight || s.Actor!=-1 || s.Partner!=-1 || s.Streak!=0 ||
                s.Cause!=Technique.Basic || s.Spotlight || s.Double || s.TargetAt!=s.PhaseTicks+1)) return false;
            int age=s.Now-t.At;
            switch(t.Step) {
                case TurnStep.Picking: return t.Position==-1 && age==0;
                case TurnStep.Spinning: return t.Position==-1 && age<TurnTable.Spin;
                case TurnStep.Showing: return t.Position==-1 && t.Stub>0 && age<TurnTable.Duration(t.Stub);
                case TurnStep.Landing: return t.Position==count && t.Stub>0 && age<TurnTable.Landing;
                default: return t.Stub>0 && t.Position>=0 && (s.Phase!=Phase.Fight || s.Streak!=0 ||
                    s.Cause==Technique.Overtime || t.Order[t.Position]==s.Actor);
            }
        }
    }
}
