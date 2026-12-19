using System;

namespace Sillyeok
{
    // Of the 50,000 equally likely copies of ticket 199, four carry a
    // hologram. The other 199 numbers (including 200) retain their weights.
    public static class GoldTicket
    {
        public const int Range=10000000,First=213,Count=4,Last=First+Count-1;
        public const int Owner=First,Bill=First+1,Button=First+2,Double=Last;
        public const double SpecialRate=BlackTicket.SpecialRate+(double)Count/Range;
        public const string Rate="0.00001%";
        public static readonly string[] Names={"놀이공원 인수","단체 감봉","퇴근 버튼","보스 대역"};
        public static readonly string[] Rules={
            "팀 완치 · 우리 카드로 적에게 피해 40",
            "적 완치 · 우리 카드로 옆 동료에게 피해 40",
            "카드마다 반반 · 적이나 나에게 피해 40",
            "대역은 적에게 피해 60 · 나머지는 대역에게 피해 20"
        };
        public static readonly string[] Repeat={
            "적에게 피해 40","옆 동료에게 피해 40","반반으로 적 또는 나에게 피해 40","대역은 적에게 60 · 나머지는 대역에게 20"
        };
        public static readonly string[] Quips={
            "사장님, 첫 업무는 사장님 해고입니다.",
            "옆 사람 월급에서 빼 주세요.",
            "왼쪽이 퇴근 맞지?  …오른쪽이었나?",
            "잠깐, 저 탈 안에 우리 애 있어!"
        };
        public static bool Is(int code) => (uint)(code-First)<Count;
        public static string Number(int code) => "199-"+(char)('A'+code-First);
        public static int Ticket(int roll)
        {
            if((uint)roll>=Range) throw new ArgumentOutOfRangeException(nameof(roll));
            int face=roll%BlackTicket.Range;
            if(face==198 && roll/BlackTicket.Range<Count) return First+roll/BlackTicket.Range;
            return BlackTicket.Ticket(face);
        }
        public static bool Applies(TurnState t) => t!=null && t.Gilded!=0 && t.Stub!=0 &&
            (Is(t.Stub) || t.Kind==Surprise.Normal);
        internal static void Open(Frame s)
        {
            var t=s.Turn;
            t.Gilded=t.Stub;
            if(t.Stub==Owner || t.Stub==Bill)
                BlackTicket.AdjustHealth(s,t.Stub==Owner?201:202);
        }
        internal static void Card(Frame s,DrawBag bag,ref int target,ref int value)
        {
            var t=s.Turn;
            value=-40;
            switch(t.Gilded) {
                case Owner: target=-1; break;
                case Bill: target=(s.Actor+1)%s.Count; break;
                case Button: target=bag.Pick(2)==0?-1:s.Actor; break;
                case Double:
                    bool lead=t.StandIn==s.Actor+1;
                    target=lead?-1:t.StandIn-1;
                    value=lead?-60:-20;
                    break;
            }
        }
    }
}
