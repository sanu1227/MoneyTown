using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Only an ordinary 197 opens the five-million-face insert. A boss in a
    // waiver tour signs one of the remaining clauses instead of drawing a stub.
    public static class ClauseTicket
    {
        public const int Envelope=197,Faces=5000000,Range=TurnTable.Tickets*Faces;
        public const int First=SignalTicket.Last+1, Count=6, Last=First+Count-1, All=(1<<Count)-1;
        public const int ClockOut=First,Captain=First+1,Refund=First+2,Doctor=First+3,Copy=First+4,Report=Last;
        public const string Rate="0.0000001%";
        public const double SpecialRate=SignalTicket.SpecialRate+(double)Count/Range;
        public static readonly string[] Names={
            "대리 퇴근","독박 반장","과다 환급","유급 병가","복사기 폭주","내부 고발"
        };
        public static readonly string[] Rules={
            "팀 완치 · 적이 자신에게 피해 80, 직원도 적에게 20씩",
            "직원 전원과 적이 이번 반장에게 피해 20씩",
            "양쪽 체력 절반 · 직원마다 반반으로 한쪽 회복 20 · 더 늘어난 쪽에 적이 피해 80",
            "팀 체력 1 · 적이 팀 회복 80 · 직원은 현재 팀 체력만큼 적 공격",
            "적이 반반으로 한쪽에 피해 8 · 직원은 실제 맞은 대상에게 40씩",
            "직원은 ¼로 자신, 나머지는 적에게 피해 4 · 팀이 한 번이라도 맞으면 적, 아니면 팀에 80"
        };
        public static readonly string[] Employee={
            "제 퇴근도\n찍어 주실 거죠?",
            "반장 오늘까지만\n할게요.",
            "더 받은 쪽이\n물어내래!",
            "오늘부터\n아프겠습니다.",
            "한 장만\n뽑으랬잖아!",
            "제발 한 명만\n맞아 봐."
        };
        public static readonly string[] Reply={
            "네. 제 이마에\n찍었습니다.",
            "내일 것도\n미리 줄게.",
            "영수증은\n드릴까요?",
            "다 나으셨네요.\n출근하시죠.",
            "40부라면서요?",
            "본인이 직접\n맞으셔도 됩니다."
        };
        public static bool Is(int code) => (uint)(code-First)<Count;
        public static bool RivalLast(int code) => code==Captain || code==Refund || code==Report;
        public static string Number(int code) => "197-"+(char)('A'+code-First);
        public static int Ticket(int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            return face<Count?First+face:Envelope;
        }
        internal static DrawBag Insert(uint seed)
        {
            uint x=unchecked(seed*2246822519u+3266489917u);
            return new DrawBag(x^(x>>15));
        }
        internal static int Deal(NightState n,DrawBag insert,int stub,bool first)
        {
            if(first && n.SignHere) {
                int index=C.PickBit(insert,All&~n.Signed);
                n.Signed|=1<<index;
                return First+index;
            }
            return stub==Envelope?Ticket(insert.Pick(Faces)):stub;
        }
        internal static void Open(Frame s)
        {
            var t=s.Turn;
            bool last=RivalLast(t.Stub);
            TurnTable.PlaceRival(t,last);
            t.Star=t.Order[last?0:1];
            switch(t.Stub) {
                case ClockOut: s.Team=s.MaxTeam; break;
                case Refund: BlackTicket.AdjustHealth(s,204); break;
                case Doctor: s.Team=1; break;
            }
        }

        // The gain is measured after the opening cut. Overflow is not a
        // recovery. Follow-ups and reactions can change the final invoice.
        public static int Gain(TurnState t,bool team)
        {
            int sum=0;
            var a=team?t.Team:t.Foe;
            for(int i=1;i<a.Length;i++) sum+=a[i];
            return sum;
        }
        internal static void Witness(TurnState t,Impact h)
        {
            if(h.Order!=0) return;
            // Zero = not witnessed, one = rival, seat + two = employee.
            if(t.Stub==Copy && h.From<0 ||
                t.Stub==Report && h.From>=0 && h.To>=0 && h.Delta<0 && t.Proof==0)
                t.Proof=h.To+2;
        }

        // Both sides sign. Resolve normal equipment, difficulty, redirection,
        // guard and reactions on top of the card. Never kill a reserve wave.
        internal static void Card(Frame s,DrawBag bag,ref int target,ref int value)
        {
            var t=s.Turn;
            bool rival=s.Actor<0;
            switch(t.Stub) {
                case ClockOut: target=-1; value=rival?-80:-20; break;
                case Captain: target=t.Star; value=-20; break;
                case Refund:
                    if(!rival) { target=bag.Pick(2)==0?-1:s.Actor; value=20; break; }
                    int team=Gain(t,true),foe=Gain(t,false);
                    target=(team==foe?bag.Pick(2)==0:team>foe)?t.Star:-1;
                    value=-80;
                    break;
                case Doctor: target=rival?t.Star:-1; value=rival?80:-s.Team; break;
                case Copy:
                    target=rival?(bag.Pick(2)==0?-1:t.Star):t.Proof-2;
                    value=rival?-8:-40;
                    break;
                case Report:
                    target=rival?(t.Proof==0?t.Star:-1):bag.Pick(4)==0?s.Actor:-1;
                    value=rival?-80:-4;
                    break;
            }
        }
    }

    public sealed partial class NightState
    {
        public bool Clauses, Waiver;
        public int Signed, PaidClauses;
        public bool SignHere => Waiver && Boss;
        internal bool ValidClauses(TurnState t)
        {
            if(!Clauses) return !Waiver && Signed==0 && PaidClauses==0;
            if(!Traffic || t==null || (PaidClauses&~t.ClauseMask)!=0 || (!Scored || Settled==0) && PaidClauses!=0)
                return false;
            if(!Waiver) return Signed==0;
            if(Party || IsRehearsal || (Signed&~t.ClauseMask)!=0) return false;
            bool opened=Boss && (t.Number>1 || t.Stub>0);
            if(C.Bits(Signed)!=Leg+(opened?1:0)) return false;
            return !opened || t.Number!=1 ||
                ClauseTicket.Is(t.Stub) && (Signed&(1<<(t.Stub-ClauseTicket.First)))!=0;
        }
    }
}
