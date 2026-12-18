namespace Sillyeok
{
    // Policy only. All timers come from the unscaled game clock, no background
    // process and no saved entry credentials. A manual action cancels the queue.
    internal sealed class Rejoin
    {
        public const int Limit=2;
        public int Attempts {get;private set;}
        public float Due {get;private set;}=-1;
        public bool Dialing {get;private set;}
        public bool Queued => Due>=0;
        float healthySince=-1;

        public void Reset()
        {
            Attempts=0;
            Cancel();
        }

        public void Cancel()
        {
            Dialing=false;
            healthySince=Due=-1;
        }

        public void Queue(float now)
        {
            if(Queued) return;
            Cancel();
            if(Attempts<Limit) Due=now+(Attempts==0?2:5);
        }

        public bool BeginIfDue(float now)
        {
            if(!Queued || now<Due) return false;
            Due=-1;
            Dialing=true;
            Attempts++;
            return true;
        }

        public void Received(float now)
        {
            Dialing=false;
            Due=-1;
            if(healthySince<0) healthySince=now;
            if(now-healthySince>=15) Attempts=0;
        }

        public static bool SameSeat(Report before,Report after) =>
            before!=null && after!=null && before.Playing && after.Playing &&
            before.Self==after.Self && before.Code==after.Code && before.Ticket==after.Ticket &&
            after.Run==before.Run && after.State.Now>=before.State.Now &&
            after.Seats[after.Self].Hero==before.Seats[before.Self].Hero;
    }
}
