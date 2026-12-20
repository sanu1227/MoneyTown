namespace Sillyeok
{
    // The client spends less wall time per ordinary tick. Every simulation
    // tick still runs, including the last tick before a new draw or a replay.
    internal static class TurnPace
    {
        internal const float Tick=1f/Frame.Rate;
        internal static float Rate(Frame frame,int speed)
        {
            var turn=frame?.Turn;
            if(speed<1 || turn==null || turn.Online || frame.Phase!=Phase.Fight ||
                turn.Step!=TurnStep.Acting || frame.Cause==Technique.Overtime ||
                frame.Now-frame.SlowAt<22 || GoldTicket.Applies(turn) ||
                turn.Kind!=Surprise.Normal && turn.Kind!=Surprise.Ride) return 1;
            return speed==1?1.5f:2;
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
