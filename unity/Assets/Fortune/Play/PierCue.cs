using System;

namespace Sillyeok
{
    // Read the same contact as the health bars. No hidden target or damage
    // feeds the lamps while a new object is in the air.
    internal readonly struct PierCue
    {
        public readonly int Stage;
        public readonly float Tick,Age,Power;
        public readonly bool Full,Inward,Pair;
        public bool Visible => Full || Power>0;

        public PierCue(int stage,int feedback,float tick,HitBeat beat)
        {
            this=default;
            Stage=stage;
            Full=feedback==2;
            if(feedback<=0) return;
            // A paused highlight and its live contact have the same backdrop.
            Tick=beat.Recap?beat.Hit.At+HitBeat.Flight+beat.Age:tick;
            if(!beat.Landed || beat.Hit.Delta==0 || beat.Age>=10) return;
            var hit=beat.Hit;
            Age=beat.Age;
            Inward=(hit.To<0)!=(hit.Delta<0);
            Pair=hit.Partner>=0;
            Power=beat.Finisher?1:(Pair || beat.Heavy || hit.Order>0)?.88f:.64f;
            if(!Full) Power*=.32f*(1-Age/10);
        }

        // The two rails share a 0..1 coordinate from the booth to the crowd.
        // Opposite outcomes reverse the chase. Reduced feedback never travels.
        public float Lamp(float distance)
        {
            if(Power<=0) return 0;
            float d=Inward?1-distance:distance;
            if(!Full) return Power*(1-.7f*d);
            float phase=Age-5.4f*d;
            float peak=Math.Max(0,1-Math.Abs(phase-1)/2);
            if(Pair) peak=Math.Max(peak,.65f*Math.Max(0,1-Math.Abs(phase-3)/1.45f));
            return Power*peak;
        }
    }
}
