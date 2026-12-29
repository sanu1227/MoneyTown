namespace Sillyeok
{
    // Rule ids are recorded in the room protocol and on the highlight film.
    public static class MarketRule
    {
        public const int First=0, Clinic=1, Popular=2, Frenzy=3, Entrance=4, Twin=5, Pouch=6;
        public const int Knot=7, Tonic=8, Payback=9;
        static readonly int[][] Draws={
            new[]{First,Knot,Tonic},new[]{Clinic,Popular,Twin,Payback},new[]{Frenzy,Entrance,Pouch}
        };

        public static bool Allowed(int stage,int rule) =>
            (uint)stage<Draws.Length && System.Array.IndexOf(Draws[stage],rule)>=0;

        internal static int Draw(int stage,DrawBag fortune,bool allowPayback)
        {
            var choices=Draws[stage];
            // Payback is last so a room with an older guest draws exactly
            // the same tables and consumes the same samples as before.
            return choices[fortune.Pick(stage==1 && !allowPayback?3:choices.Length)];
        }
    }

    // Cause is serialized in live forecasts, impacts and highlight films. Keep 0..5
    // for the existing seal bit positions. Extras never draw another turn or ticket.
    public static class Technique
    {
        public const int Basic=-1, Overtime=6;
        public const int Coin=7, Drum=8, Echo=9, Bite=10, Bloom=11, Duet=12, Opener=13, Pouch=14, Payback=15;
        public const int NightSpecial=16, NightEffect=17;
        public const int PouchValue=8;
        // Each type is stamped once per semifinal. Only an actual opening
        // hit on a teammate or a successful heal of the rival can use one.
        public const int ReturnDamage=1,ReturnHeal=2;
        public static int PaybackKind(Impact h) =>
            h!=null && h.Order==0 && h.From>=0 && h.From!=h.To &&
            (h.Cause==Basic || h.Cause==Duet) ?
            (h.To>=0 && h.Delta<0?ReturnDamage:h.To<0 && h.Delta>0?ReturnHeal:0):0;

        public static bool IsSeal(int cause) => cause>=0 && cause<Overtime;
        public static bool IsExtra(int cause) => cause==Echo || cause==Bloom || cause==Pouch || cause==Payback;
        public static bool IsBasic(int cause) => cause==Basic || cause==Duet || cause==Opener ||
            cause==Coin || cause==Drum || cause==Bite;
        public static int Health(int stage,int count) => (stage==0?7:stage==1?8:12)*count;
        public static int Windup(int cause,bool spotlight,SealCue cue=SealCue.None)
        {
            if(cause==Pouch || cause==Payback) return 18;
            if(cause==NightEffect) return 10;
            if(IsExtra(cause)) return 13;
            if(IsSeal(cause)) return cue==SealCue.None?10:18;
            if(cause==Overtime || cause==Duet) return 32;
            if(cause==Coin || cause==Drum || cause==Bite) return 28;
            return spotlight?32:15;
        }

        public static string Name(int cause)
        {
            switch(cause) {
                case NightSpecial: return "고유기";
                case NightEffect: return "연쇄";
                case Coin: return "토큰 뒤집기";
                case Drum: return "더블 비트 · 1타";
                case Echo: return "더블 비트 · 2타";
                case Bite: return "사탕 뺏기";
                case Bloom: return "사탕 받기";
                case Duet: return "둘이서 합동기";
                case Opener: return "첫인상  ×3";
                case Pouch: return "랜덤 캡슐";
                case Payback: return "되갚기";
                case Overtime: return "무작위 판정";
                default: return IsSeal(cause)?Roster.Seals[cause]:"기본 행동";
            }
        }
    }
}
