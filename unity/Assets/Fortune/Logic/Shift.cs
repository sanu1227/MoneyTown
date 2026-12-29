using System;

namespace Sillyeok
{
    // Zero deliberately means standard on older room messages and saved starts.
    // Rating changes the strength of an enemy hit, never who or what gets drawn.
    public static class Shift
    {
        public const int Count=6;
        public static readonly int[] Order={1,2,0,3,4,5};
        public static readonly string[] Names={"보통","매우 쉬움","쉬움","어려움","매우 어려움","극한"};
        public static readonly string[] Rules={"기본 피해","상대 공격 -3","상대 공격 -1","상대 공격 +1","상대 공격 +3","상대 공격 +7"};
        public static readonly string[] Voices={
            "오늘은 제시간에 가겠지.", "단체 사진 찍고 갈게요.", "매점 한 번만 들렀다 가자.",
            "막차 시간표 좀 보내 줘.", "내일 출근 찍고 갈까?", "퇴근은 전설 속의 이야기래."
        };
        public static bool Valid(int level) => (uint)level<Count;
        // Echo difficulty and programme on Ready. A delayed approval of the previous
        // programme or speed cannot start a different kind of expedition.
        public static int Confirmation(int level,bool party,bool waiver=false,int pace=0,bool random=false) =>
            level+(waiver?2*Count:party?Count:0)+pace*3*Count+(random?9*Count:0);
        public static int Change(int level) => level==1?-3:level==2?-1:level==3?1:level==4?3:level==5?7:0;
        public static int Incoming(int level,int magnitude) => Math.Max(1,magnitude+Change(level));
        internal static int Pressure(Frame s,int actor,int target,int value)
        {
            if(actor>=0 || target<0 || value>=0 || s.Turn==null || s.Turn.Level==0 ||
                s.Cause==Technique.Overtime || s.Cause==Technique.Payback) return value;
            return -Incoming(s.Turn.Level,-value);
        }
    }
}
