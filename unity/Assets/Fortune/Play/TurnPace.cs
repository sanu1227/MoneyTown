namespace Sillyeok
{
    // The client spends less wall time per ordinary tick. Every simulation
    // tick still runs, including the last tick before a new draw or a replay.
    internal static class TurnPace
    {
        internal const float Tick=1f/Frame.Rate;
        internal static float Rate(Frame frame,int speed)
        {
            if(frame?.Turn==null || frame.Turn.Online) return 1;
            return BattlePace.Rate(frame,speed);
        }

        // Carry is measured in simulation seconds for interpolation. Budget
        // stays in real seconds so a boundary cannot rush a rare reveal.
        internal static bool Next(ref float budget,ref float carry,float rate)
        {
            float cost=(Tick-carry)/rate;
            if(budget<cost) {
                carry+=budget*rate;
                budget=0;
                return false;
            }
            budget-=cost;
            carry=0;
            return true;
        }
    }
}
