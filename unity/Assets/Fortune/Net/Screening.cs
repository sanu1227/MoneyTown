using System;

namespace Sillyeok
{
    // A temporary screening refers to a recorded scene in the finished match.
    // The room sends no pictures and never advances the match clock here.
    [Serializable]
    public sealed class Screening
    {
        public const int Wait=12*Frame.Rate, CountIn=3*Frame.Rate, Tail=2*Frame.Rate;
        public const int CheerHold=2*Frame.Rate, CheerGap=Frame.Rate/2;
        public const int OfferGap=3*Frame.Rate;
        public int Id, Owner, Pick, Viewers, Age, Start=-1, Duration;
        public int[] Cheers=new int[4], Sent=new int[4];

        public bool Started => Start>=0 && Age>=Start;
        public bool Contains(int seat) => (uint)seat<4 && (Viewers&(1<<seat))!=0;
        public bool Multiple => (Viewers&(Viewers-1))!=0;
        public int Count {
            get {
                int count=0;
                for(int i=0;i<4;i++) if(Contains(i)) count++;
                return count;
            }
        }

        public static int Length(Moment clip) => clip.Hits.Count==1?50:32*clip.Hits.Count;

        // One-based. The first three scenes belong to the rounds, followed by the
        // nine bingo cells. The final four ids are optional and address the
        // last chain in the shared result, never a private recording.
        public const int FinishCell=-2;
        const int FinishSlot=3+Bingo.Count;
        public static bool IsFinish(int pick) => pick>4*FinishSlot && pick<=4*(FinishSlot+1);

        public static int Select(int stage,int square,int contact)
        {
            if((uint)stage>=3 || square<FinishCell || square>=Bingo.Count || (uint)contact>=4) return 0;
            int slot=square==FinishCell?FinishSlot:square<0?stage:3+square;
            return 1+slot*4+contact;
        }

        public static Moment Resolve(Frame frame,int pick,out int square,out int contact)
        {
            square=contact=-1;
            if(frame==null || frame.Phase!=Phase.Result || pick<1 || pick>4*(FinishSlot+1)) return null;
            int slot=(pick-1)/4;
            contact=(pick-1)%4;
            Moment clip;
            if(slot==FinishSlot) {
                square=FinishCell;
                clip=Moment.Finish(frame);
            } else if(slot<3) {
                if(frame.Moments==null || slot>=frame.Moments.Count) return null;
                clip=frame.Moments[slot];
            } else {
                square=slot-3;
                clip=Bingo.Replay(frame,square,out int at);
                if(at!=contact) return null;
            }
            return clip!=null && clip.Hits!=null && contact<clip.Hits.Count?clip:null;
        }

        // Validate only after the report has validated the film and bingo lists.
        public bool Valid(Frame frame,Seat[] seats)
        {
            if(Id<=0 || seats==null || (uint)Owner>=seats.Length ||
                Viewers<=0 || Viewers>=(1<<seats.Length) || Age<0 || Start< -1 ||
                Start>=Wait+CountIn || Cheers==null || Cheers.Length!=4 || Sent==null || Sent.Length!=4)
                return false;
            var clip=Resolve(frame,Pick,out _,out _);
            if(clip==null || Duration!=Length(clip)) return false;
            if(!Started && !Contains(Owner)) return false;
            if(Start<0) {
                if(Age>=Wait || Multiple) return false;
            } else if(Start<CountIn || Start>Age+CountIn || Age>=Start+Duration+Tail ||
                (!Started && !Multiple)) return false;
            for(int seat=0;seat<4;seat++) {
                if(Contains(seat) && (!seats[seat].Online || seats[seat].Ready || seats[seat].Lobby)) return false;
                if(Cheers[seat]==0) {
                    if(Sent[seat]!=0) return false;
                } else if(!Contains(seat) || !Started || Cheers[seat]<1 || Cheers[seat]>Roster.Cheers.Length ||
                    Sent[seat]<Start || Sent[seat]>Age || Age-Sent[seat]>=CheerHold) return false;
            }
            return true;
        }
    }
}
