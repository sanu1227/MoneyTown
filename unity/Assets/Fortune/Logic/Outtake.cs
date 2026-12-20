using System;

namespace Sillyeok
{
    // Reconstruct the strip from a resolved contact. No new random draw, no
    // arbitrary chat text and no dependence on the client's replay clock.
    public enum Gag { None, Dodged, RivalMedic, Friend, Self, Duo, FreeCare,
        Oops, Fired, OwnGoal, TooLate, Close, Refund, Tiny, Payback, Boarding, Broadcast, Delivery, Traffic, Clause, Foreman, Visitor, Habit, Mask }

    [Serializable]
    public struct Outtake
    {
        public int Turn, Number, Round, At, Stub, From, To, Mate, Speak, Verb;
        public int Delta, Left, Combo, Unit, Splash, Ride, Parcel, Vehicle, Band, Habit;
        public bool Auto, Twice, Waste;

        public static readonly string[] Boasts={"적만 칠게!","다 피한다!","내가 살릴게!","한 방 컷!"};
        public Gag Joke {
            get {
                if(MaskTicket.Is(Stub)) return Gag.Mask;
                if(Habit>0) return Gag.Habit;
                if(Band>0) return Gag.Foreman;
                if(Vehicle>0) return Gag.Traffic;
                if(Parcel>0) return Gag.Delivery;
                if(Ride>0) return Gag.Boarding;
                if(VisitorTicket.Is(Stub)) return Gag.Visitor;
                if(ClauseTicket.Is(Stub)) return Gag.Clause;
                if(SignalTicket.Is(Stub)) return Gag.Broadcast;
                if(From>=0 && To>=0 && Left==0 && Delta<0)
                    return From==To?Gag.Oops:Gag.Fired;
                if(From<0 && To<0 && Left==0 && Delta<0) return Gag.OwnGoal;
                if(To>=0 && Speak==To && Verb==6 && Delta<0) return Gag.Dodged;
                if(From>=0 && (To>=0?Delta<0:Delta>0)) {
                    if(Mate>=0) return Gag.Duo;
                    if(To<0) return Gag.RivalMedic;
                    return From==To?Gag.Self:Gag.Friend;
                }
                if(From<0 && To>=0 && Delta>0) return Gag.FreeCare;
                if(From>=0 && Delta==0 && Waste) return Gag.TooLate;
                if(From>=0 && To<0 && Delta==-1 && Verb==8 && Left>0) return Gag.Tiny;
                if(From<0 && To<0 && Delta<0) return Gag.Payback;
                if(To>=0 && Left==1 && Delta<0) return Gag.Close;
                if(From>=0 && To<0 && Left==1 && Delta<0 && Verb==8) return Gag.Refund;
                return Gag.None;
            }
        }
        public bool Irony => Verb==5 && From>=0 && To>=0 && Delta<0 ||
            Verb==6 && Speak==To && Delta<0 ||
            Verb==7 && From>=0 && (To<0?Delta>0:Delta<0) ||
            Verb==8 && (From>=0 && To>=0 && Delta<0 || From>=0 && To<0 && (Delta>0 || Left==1 || Delta==-1 && Left>0));
        int Score {
            get {
                int score=Irony?50:0;
                if(Left==0 && Delta<0) score+=100;
                if(Combo!=0 || Mate>=0 || Twice) score+=19;
                if(Habit>0) score+=Math.Abs(Delta)>=8?288:122;
                if(Vehicle>0) score+=NightRoad.Direction(Round%4,Vehicle)==2?164:97;
                if(Parcel>0) score+=390;
                if(Band>0) score+=Band==NightBand.Inferno?346:248;
                if(Ride>0) score+=175;
                if(MaskTicket.Is(Stub)) score+=MaskTicket.Fit(Stub)>=MaskTicket.Promotion?850:MaskTicket.Reverse(Stub)?358:159;
                if(VisitorTicket.Is(Stub)) {
                    score+=VisitorTicket.Act(Stub)==3?385:131;
                    if(To>=0 && Delta<0 || To<0 && Delta>0) score+=42;
                }
                if(BlackTicket.Is(Stub)) score+=42;
                if(ClauseTicket.Is(Stub)) {
                    score+=600;
                    if(From<0 && Stub!=ClauseTicket.Captain && Stub!=ClauseTicket.Copy) score+=180;
                    if(From>=0 && (Stub==ClauseTicket.Captain || Stub==ClauseTicket.Copy)) score+=180;
                }
                if(SignalTicket.Is(Stub)) {
                    score+=210;
                    // Prefer the actual incident over an incidental refill.
                    if(Stub==SignalTicket.Rescue?Delta>0:Delta<0) score+=105;
                    if(Stub==SignalTicket.Bank && To<0) score+=80;
                }
                if(GoldTicket.Is(Stub)) score+=92;
                else if(Stub<=TurnTable.Rare) score+=12;
                return score+Math.Min(18,Math.Abs(Delta))-(Auto?10:0);
            }
        }

        static int Quality(Outtake[] clips,int index)
        {
            int score=clips[index].Score;
            // Keep different punchlines when two incidents are equally strong.
            for(int i=0;i<index;i++)
                if(clips[index].Joke==clips[i].Joke) return score-30;
            return score;
        }

        internal static void Save(Frame s,Impact h)
        {
            var t=s.Turn;
            if(t==null || !t.Expanded || h.Cause==Technique.Overtime) return;
            var road=s.Night?.Crossing??default;
            int pass=road.HasEffect && road.Matches(h)?road.Face:0;
            if(s.Night?.RoadReel==true && pass==0) return;
            int a=h.From,b=h.To;
            int ride=s.Night!=null && s.Night.Mounted(h)?s.Night.StuntId+1:0;
            // A broadcast strip depicts an employee's own card. Do not put
            // the presenter's words in the mouth of a follower or the rival.
            bool signed=ClauseTicket.Is(t.Stub);
            if(signed && h.Order!=0) return;
            bool aired=SignalTicket.Is(t.Stub);
            bool visitor=VisitorTicket.Is(t.Stub);
            bool costume=MaskTicket.Is(t.Stub);
            if(costume && (a!=t.Star || t.Position!=0 || h.Order!=0)) return;
            if((aired || visitor) && (a<0 || h.Order!=0)) return;
            int parcel=NightCarry.Is(h.Source-1)?h.Source-NightCarry.Start:0;
            int band=s.Night!=null && a>=0 && !signed && !aired && parcel==0 && ride==0 &&
                s.Night.Band.Matches(h)?t.Level:0;
            if(s.Night?.BandReel==true && band==0) return;
            int habit=band==0 && NightHabit.Is(h.Source-1)?h.Source-NightHabit.Start:0;
            if(s.Night?.HabitReel==true && habit==0) return;
            bool jumped=habit==0 && !signed && !aired && !visitor && !costume && parcel==0 && ride==0 && b>=0 && t.Picks[b]==6 && h.Delta<0;
            int speaker=jumped?b:a>=0?a:b;
            int unit=-1,others=0;
            if(s.Night!=null && !s.Night.Boss && (a<0 || b<0)) {
                var trail=s.Night.Pack.Trail;
                var contact=trail[trail.Count-1];
                unit=b<0?contact.To:contact.By;
                others=NightCatalog.Bits(contact.Spill);
            }
            var cut=new Outtake {
                Turn=t.Id, Number=t.Number, Round=s.RoundKey, At=h.At, Stub=t.Stub,
                From=a, To=b, Mate=h.Partner, Speak=speaker, Ride=ride, Parcel=parcel, Vehicle=pass, Band=band, Habit=habit,
                Verb=speaker>=0?t.Picks[speaker]:0, Auto=speaker>=0 && (t.TimedOut&(1<<speaker))!=0,
                Delta=h.Delta, Left=b>=0?s.Team:s.Enemy, Unit=unit, Splash=others,
                Combo=h.Combo, Twice=h.Double, Waste=h.Overflow>0 || s.Night==null && h.Delta==0 && s.Healing
            };
            if(cut.Joke==Gag.None) return;
            if(t.FunnyCount==0) t.Cuts=new Outtake[4];
            var c=t.Cuts;
            if(c[0].Turn==t.Id) {
                if(c[0].Score<cut.Score) c[0]=cut;
                return;
            }
            // Keep the newest turn and three highlights. Only one contact per
            // turn can enter the album even when several follow-ups land.
            int last=t.CutCount;
            if(last==4) {
                last=3;
                for(int i=2;i>=0;i--) if(Quality(c,i)<Quality(c,last)) last=i;
            }
            for(int i=last;i>0;i--) c[i]=c[i-1];
            t.FunnyCount++;
            c[0]=cut;
        }

        internal static bool Valid(Frame s)
        {
            var t=s.Turn;
            int length=t.Cuts?.Length??0;
            if(t.FunnyCount==0) return length==0;
            if(!t.Expanded || (uint)t.FunnyCount>t.Draws || length!=4) return false;
            int previous=t.Draws+1,previousRound=s.RoundKey,previousAt=s.Now+1;
            for(int i=0;i<t.CutCount;i++) {
                var c=t.Cuts[i];
                if(c.Turn<1 || c.Turn>=previous || c.Number<1 || c.Number>c.Turn ||
                    (uint)c.Round>previousRound || c.At<1 || c.At>=previousAt ||
                    c.Stub<=0 || c.Stub==TurnTable.Tickets || c.Stub>TurnState.LastTicket(s) ||
                    s.Night?.Masks==true && MaskTicket.Reserved(c.Stub) ||
                    MaskTicket.Is(c.Stub) && (!t.SeenMask(c.Stub) || c.From<0 || c.Speak!=c.From || c.Combo!=0 ||
                        c.Turn==t.Id && c.Stub==t.Stub && c.From!=t.Star) ||
                    s.Night?.Visitors==true && VisitorTicket.Reserved(c.Stub) ||
                    VisitorTicket.Is(c.Stub) && (!t.SeenVisitor(c.Stub) || c.From<0 || c.Speak!=c.From || c.Combo!=0) ||
                    ClauseTicket.Is(c.Stub) && (!t.SeenClause(c.Stub) || c.Speak!=(c.From>=0?c.From:c.To) || c.Combo!=0) ||
                    SignalTicket.Is(c.Stub) && (!t.SeenSignal(c.Stub) || c.From<0 || c.Speak!=c.From || c.Combo!=0) ||
                    GoldTicket.Is(c.Stub) && (t.GoldMask&(1<<(c.Stub-GoldTicket.First)))==0 ||
                    c.From< -1 || c.From>=s.Count || c.To< -1 || c.To>=s.Count ||
                    c.Mate< -1 || c.Mate>=s.Count || c.Speak< -1 || c.Speak>=s.Count ||
                    (c.Speak<0?c.Verb!=0 || c.From>=0 || c.To>=0 || c.Auto:
                     c.Verb<5 || c.Verb>8 || c.Speak!=c.From && c.Speak!=c.To) ||
                    (uint)c.Combo>16 || c.Delta< -s.MaxTeam || c.Delta>s.MaxTeam || (uint)c.Left>s.MaxTeam ||
                    (uint)c.Splash>5 || c.Unit< -1 || c.Unit>=6 ||
                    c.Joke==Gag.None) return false;
                bool street=s.Night!=null && c.Round%4!=3;
                if(c.Habit!=0) {
                    var n=s.Night;
                    if(n==null || !n.Habits || c.Round<3 || c.From<0 || c.Speak!=c.From || c.Mate!=-1 ||
                        c.Ride!=0 || c.Parcel!=0 || c.Vehicle!=0 || c.Combo!=0 || c.Band!=0 || c.Twice ||
                        (uint)(c.Habit-1)>=NightHabit.Count || TurnTable.Kind(c.Stub)!=Surprise.Normal ||
                        n.Kits==null || n.Kits.Length!=s.Count) return false;
                    var kit=n.Kits[c.From];
                    if(kit?.Items==null || kit.Items.Length!=NightCatalog.Slots ||
                        !NightCatalog.Fits(4,kit.Items[4]) || c.Habit+NightHabit.Start-1!=NightHabit.Code(c.From,kit) ||
                        kit.Habit.Mark(c.Round/4)==0 || kit.Habit.FirstAt>=c.At) return false;
                    if(c.Round/4==kit.Habit.Key/4 && (c.Round!=kit.Habit.Key || c.At!=kit.Habit.At ||
                        c.Delta!=kit.Habit.Change || c.To!=kit.Habit.To)) return false;
                }
                if(c.Band!=0) {
                    if(!street || !s.Night.Armbands || c.Band!=t.Level || c.Round%4!=NightBand.Middle ||
                        s.Night.Bands==null || c.Round/4>=s.Night.Bands.Length || c.Vehicle!=0 || c.Ride!=0 ||
                        c.Parcel!=0 || c.Speak!=c.From || c.From<0 || c.To>=0 || ClauseTicket.Is(c.Stub) || SignalTicket.Is(c.Stub))
                        return false;
                    var stamp=s.Night.Bands[c.Round/4];
                    if(!stamp.Used || stamp.At!=c.At || stamp.By!=c.From || stamp.To!=c.Unit) return false;
                }
                if(c.Vehicle!=0) {
                    var n=s.Night;
                    if(!street || !n.Traffic || (uint)(c.Vehicle-1)>=NightRoad.Faces || c.From!=-1 || c.Mate!=-1 ||
                        c.Speak!=c.To || c.Ride!=0 || c.Parcel!=0 || c.Combo!=0 ||
                        TurnTable.Kind(c.Stub)!=Surprise.Normal) return false;
                    if(c.Round/4==n.Leg) {
                        if(n.Passes==null || n.Passes.Length!=3) return false;
                        var p=n.Passes[c.Round%4];
                        if(!p.HasEffect || p.Face!=c.Vehicle || p.At!=c.At || p.To!=c.To ||
                            p.Delta!=c.Delta || p.Unit!=c.Unit) return false;
                    }
                }
                if(c.Parcel!=0) {
                    int from=c.Round/4-1;
                    if(!street || !s.Night.Carries || (uint)from>=5 || c.From<0 || c.Speak!=c.From ||
                        c.Mate>=0 || c.Ride!=0 || c.Combo!=0 || c.Twice || TurnTable.Kind(c.Stub)!=Surprise.Normal ||
                        s.Night.Cases==null || from>=s.Night.Cases.Length || c.Parcel!=1+s.Night.Zones[from]) return false;
                    var note=s.Night.Cases[from];
                    if(note==null || !note.Opened || note.At!=c.At || note.Key!=c.Round || note.Delta!=c.Delta ||
                        note.Opener!=c.From || note.To!=c.To) return false;
                }
                if(c.Ride!=0 && (!street || !s.Night.Stunts || (uint)(c.Ride-1)>=NightStunt.Names.Length ||
                    (c.Ride-1)/NightStunt.Acts!=c.Round/4 || c.From<0 || c.Speak!=c.From ||
                    c.Mate==c.From || TurnTable.Kind(c.Stub)!=Surprise.Normal || (s.Night.ActsSeen&(1<<c.Round))==0 ||
                    c.Round==s.RoundKey && (!s.Night.Arrived || c.Ride!=s.Night.StuntId+1 ||
                        c.From!=s.Night.StuntBy || c.To!=s.Night.StuntTo || c.Delta!=s.Night.StuntDelta))) return false;
                if((c.Unit>=0)!=(street && (c.From<0 || c.To<0)) ||
                    c.Splash>0 && (!street || c.To>=0 || c.Delta>=0) ||
                    c.Combo>0 && (street || s.Night==null || c.From<0) ||
                    s.Night!=null && (s.Night.Visited&(1<<c.Round))==0 ||
                    t.Step!=TurnStep.None && c.Turn==t.Id && (c.Number!=t.Number || c.Round!=s.RoundKey || c.Stub!=t.Stub ||
                        c.Speak>=0 && (c.Verb!=t.Picks[c.Speak] || c.Auto!=((t.TimedOut&(1<<c.Speak))!=0))))
                    return false;
                previous=c.Turn; previousRound=c.Round; previousAt=c.At;
            }
            return true;
        }
    }
}
