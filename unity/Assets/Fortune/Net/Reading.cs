using System;

namespace Sillyeok
{
    // Room time can wait. Match time must always traverse the exact same 108 draw ticks.
    [Serializable]
    public struct Reading
    {
        public const int Extra=8*Frame.Rate, Settled=24;
        public const string Done="readOdds", Undo="rereadOdds", Extend="extendOdds";
        public int Confirmed, Reader, Remaining; // Reader is a one-based seat, or zero before the extension.

        public static bool IsCommand(string op) => op==Done || op==Undo || op==Extend;
        public bool Ready(int seat) => (Confirmed&(1<<seat))!=0;
        public bool Used => Reader!=0;
        public int Count {
            get {
                int n=0;
                for(int i=0;i<4;i++) if(Ready(i)) n++;
                return n;
            }
        }

        public bool Valid(Frame s,Seat[] seats)
        {
            if(s==null || s.Phase!=Phase.Draw) return Confirmed==0 && Reader==0 && Remaining==0;
            if(s.Age<0 || s.Age>=Frame.IntroTicks || Confirmed<0 || (Confirmed>>seats.Length)!=0 ||
                Reader<0 || Reader>seats.Length || Remaining<0 || Remaining>Extra ||
                (!Used && Remaining!=0)) return false;
            for(int i=0;i<seats.Length;i++) if(Ready(i) && !seats[i].Online) return false;
            return true;
        }
    }
}
