namespace Sillyeok
{
    // Rule ids are recorded in the room protocol and on the highlight film.
    public static class MarketRule
    {
        public const int First=0, Clinic=1, Popular=2, Frenzy=3, Entrance=4, Twin=5, Pouch=6;
        public const int Knot=7, Tonic=8;
        static readonly int[][] Draws={
            new[]{First,Knot,Tonic},new[]{Clinic,Popular,Twin},new[]{Frenzy,Entrance,Pouch}
        };

        public static bool Allowed(int stage,int rule) =>
            (uint)stage<Draws.Length && System.Array.IndexOf(Draws[stage],rule)>=0;

        internal static int Draw(int stage,DrawBag fortune)
        {
            var choices=Draws[stage];
            return choices[fortune.Pick(choices.Length)];
        }
    }

    // Cause is serialized in live forecasts, impacts and highlight films. Keep 0..5
    // for the existing seal bit positions. Extras never draw another turn or ticket.
    public static class Technique
    {
        public const int Basic=-1, Overtime=6;
        public const int Coin=7, Drum=8, Echo=9, Bite=10, Bloom=11, Duet=12, Opener=13, Pouch=14;
        public const int PouchValue=8;

        public static bool IsSeal(int cause) => cause>=0 && cause<Overtime;
        public static bool IsExtra(int cause) => cause==Echo || cause==Bloom || cause==Pouch;
        public static bool IsBasic(int cause) => cause==Basic || cause==Duet || cause==Opener ||
            cause==Coin || cause==Drum || cause==Bite;
        public static int Health(int stage,int count) => (stage==0?7:stage==1?8:12)*count;
        public static int Windup(int cause,bool spotlight,SealCue cue=SealCue.None)
        {
            if(cause==Pouch) return 18;
            if(IsExtra(cause)) return 13;
            if(IsSeal(cause)) return cue==SealCue.None?10:18;
            if(cause==Overtime || cause==Duet) return 32;
            if(cause==Coin || cause==Drum || cause==Bite) return 28;
            return spotlight?32:15;
        }

        public static string Name(int cause)
        {
            switch(cause) {
                case Coin: return "엽전 뒤집기";
                case Drum: return "두드림 · 첫 북";
                case Echo: return "두드림 · 뒷북";
                case Bite: return "꽃값 뜯기";
                case Bloom: return "꽃값 받기";
                case Duet: return "한패 합동기";
                case Opener: return "첫인상  ×3";
                case Pouch: return "복주머니";
                case Overtime: return "끝장 추첨";
                default: return IsSeal(cause)?Roster.Seals[cause]:"기본 행동";
            }
        }
    }
}
