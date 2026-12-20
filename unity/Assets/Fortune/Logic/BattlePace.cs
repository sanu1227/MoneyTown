namespace Sillyeok
{
    // A preset is a number of additional half-ticks per ordinary action.
    // A choice, ticket, surprise or replay always receives its normal span.
    public static class BattlePace
    {
        public static bool Valid(int speed) => (uint)speed<=2;
        public static int Extra(Frame frame,int speed)
        {
            if(speed<1 || !Valid(speed) || frame?.Turn==null || frame.Phase!=Phase.Fight) return 0;
            var turn=frame.Turn;
            if(turn.Step!=TurnStep.Acting || frame.Cause==Technique.Overtime ||
                frame.Now-frame.SlowAt<22 || GoldTicket.Applies(turn) ||
                turn.Kind!=Surprise.Normal && turn.Kind!=Surprise.Ride) return 0;
            return speed;
        }
        public static float Rate(Frame frame,int speed) => 1+Extra(frame,speed)*.5f;
    }
}
