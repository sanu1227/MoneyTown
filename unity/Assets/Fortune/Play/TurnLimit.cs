namespace Sillyeok
{
    // The 100 seconds belong to the action clock. Picking, rolling, showing
    // the ticket and landing between turns never spend this budget.
    internal readonly struct TurnLimit
    {
        public const int Lead=10;
        public readonly int Seconds,Ticket;
        public readonly bool Warning,Pending,Drawing;
        public bool Locked => BlackTicket.Ends(Ticket);
        public bool Award => Ticket==BlackTicket.Finish;
        public bool Toss => Drawing && !Locked;
        public string Notice => Seconds>0?"끝장 "+Seconds+"초":Pending?"판정 대기":"마무리 중";

        public TurnLimit(Frame s,HitBeat beat)
        {
            Warning=Pending=Drawing=false;
            Seconds=Ticket=0;
            var turn=s.Turn;
            if(turn==null || s.Phase!=Phase.Fight) return;
            // Instant tickets set the same final technique as a timeout but
            // have a guaranteed verdict. Don't promise a coin toss for them.
            Ticket=turn.Stub;
            bool acting=turn.Step==TurnStep.Acting;
            bool final=acting && s.Cause==Technique.Overtime;
            if(final) {
                // The previous blow may still be in the air when the engine
                // prepares its next move. Let the previous employee finish the caption.
                Pending=beat.Hit!=null && beat.Hit.At>=turn.At && (!beat.Landed || beat.Caption);
                Drawing=!Pending;
            }
            if(Locked || Drawing) return;
            int left=Frame.Limit-s.PhaseTicks;
            Warning=left<=Frame.Rate*Lead;
            if(Warning && left>0) Seconds=(left+Frame.Rate-1)/Frame.Rate;
        }
    }
}
