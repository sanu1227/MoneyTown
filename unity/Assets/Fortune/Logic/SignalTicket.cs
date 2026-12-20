using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A 198 has one extra reel of 500,000 faces. Only those envelopes open
    // the reel, on a stream separate from the wheel, acting and equipment.
    public static class SignalTicket
    {
        public const int Envelope=198,Faces=500000,Range=TurnTable.Tickets*Faces;
        public const int First=GoldTicket.Last+1,Count=6,Last=First+Count-1,All=(1<<Count)-1;
        public const int Quit=First,Live=First+1,Cannon=First+2,Rescue=First+3,Encore=First+4,Bank=Last;
        public const double SpecialRate=GoldTicket.SpecialRate+(double)Count/Range;
        public const string Rate="0.000001%";
        public static readonly string[] Names={
            "퇴사 인터뷰","뒷담화 생중계","경품 대포","엉터리 구조대","앵콜 지옥","인간 저금통"
        };
        public static readonly string[] Quips={
            "마지막으로 한마디만 할게요.",
            "야, 걔 듣고 있는 거 아니지?",
            "경품은 저쪽으로… 잠깐, 이쪽이야?",
            "일단 누구든 깨워 봐!",
            "한 번 더!   …그걸 왜 나한테?",
            "돈 없다고! 흔들어 봐도 없다니까!"
        };
        public static readonly string[] Rules={
            "첫 타자 → 적 피해 77 · 나머지는 첫 타자 회복 7",
            "첫 타자 → 옆 동료 피해 77 · 나머지는 첫 타자 회복 7",
            "포수 체력을 7씩 회복 · 포수는 적과 자신 중 한쪽에 피해 77",
            "양쪽 체력 1 · 첫 타자 회복 39, 뒤엔 피해 7 · 적과 자신 반반",
            "팀 차례마다 피해 7, 14, 28, 56 · 매번 적 또는 자신",
            "저금통에 피해 7씩 · 마지막에 적에게 잃은 체력 × 4 + 1 (최대 77)"
        };
        public static bool Is(int code) => (uint)(code-First)<Count;
        public static bool Closer(int code) => code==Cannon || code==Bank;
        public static string Number(int code) => "198-"+(char)('A'+code-First);
        public static int Cash(int lost) => Math.Min(77,1+4*lost);
        public static int Ticket(int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            return face<Count?First+face:Envelope;
        }
        internal static DrawBag Reel(uint seed)
        {
            var mixed=unchecked(seed*747796405u+2891336453u);
            return new DrawBag(mixed^(mixed>>16));
        }

        // In the special show, street and boss slots each get their own set
        // of six drawn without replacement. There is no future order to leak.
        internal static int Deal(NightState n,DrawBag reel,int stub,bool first)
        {
            if(first && n.ShowSlot) {
                int i=C.PickBit(reel,All&~n.Shown);
                if(n.Boss) n.BossShows|=1<<i;
                else n.StreetShows|=1<<i;
                return First+i;
            }
            return stub==Envelope?Ticket(reel.Pick(Faces)):stub;
        }
        internal static void Open(Frame s)
        {
            var t=s.Turn;
            TurnTable.PlaceRival(t,true);
            t.Star=t.Order[Closer(t.Stub)?s.Count-1:0];
            if(t.Stub==Rescue) BlackTicket.AdjustHealth(s,203);
        }

        // A cast is the initial intent only. Magnets, borrowed protection,
        // equipment and other reactions get the same chance to spoil it.
        internal static void Card(Frame s,DrawBag bag,ref int target,ref int value)
        {
            var t=s.Turn;
            bool lead=s.Actor==t.Star;
            target=t.Star; value=7;
            switch(t.Stub) {
                case Quit: case Live:
                    if(lead) { target=t.Stub==Quit?-1:(s.Actor+1)%s.Count; value=-77; }
                    break;
                case Cannon:
                    if(lead) { target=bag.Pick(2)==0?-1:s.Actor; value=-77; }
                    break;
                case Rescue:
                    target=bag.Pick(2)==0?-1:s.Actor;
                    value=lead?39:-7;
                    break;
                case Encore:
                    target=bag.Pick(2)==0?-1:s.Actor;
                    value=-(7<<t.Position);
                    break;
                case Bank:
                    if(lead) { target=-1; value=-Cash(s.MaxTeam-s.Team); }
                    else value=-7;
                    break;
            }
        }
    }

    public sealed partial class NightState
    {
        public bool Signals,Party;
        public int StreetShows,BossShows,PaidSignals;
        public bool ShowSlot => Party && (Boss || Round==0);
        public int Shown => Boss?BossShows:StreetShows;
        public bool Scored => !Party && !Waiver && !IsRehearsal;

        internal bool ValidSignals(TurnState t)
        {
            if(!Signals) return !Party && StreetShows==0 && BossShows==0 && PaidSignals==0;
            if(t==null || !MixedGear || (PaidSignals&~t.SignalMask)!=0 ||
                (Settled==0 || !Scored) && PaidSignals!=0) return false;
            if(!Party) return StreetShows==0 && BossShows==0;
            if(IsRehearsal || ((StreetShows|BossShows)&~t.SignalMask)!=0) return false;
            bool opened=t.Number>1 || t.Stub>0;
            int streets=Leg+(Round>0 || opened?1:0),bosses=Leg+(Boss && opened?1:0);
            if(C.Bits(StreetShows)!=streets || C.Bits(BossShows)!=bosses || t.SignalCount<streets+bosses) return false;
            return !ShowSlot || t.Number!=1 || !opened ||
                SignalTicket.Is(t.Stub) && (Shown&(1<<(t.Stub-SignalTicket.First)))!=0;
        }
    }
}
