using System;

namespace Sillyeok
{
    // Results of NightChecks --shifts/--special/--waiver 10000. These do
    // not read or seed a live match. Rows: 2, 3, 4 seats. Columns: Shift.Order.
    public enum SurveyRoute { Quick, Regular, Broadcast, Contract }

    public readonly struct ShiftSurvey
    {
        public const int Trials=10000;
        public readonly int Wins, Tenths;
        public int Seconds => (Tenths+5)/10;
        static readonly int[] Won={
             8053,  7219,  6053,  4791,  2601,   650,
             8149,  6906,  5846,  4784,  2889,   903,
             7978,  6563,  5698,  4750,  3091,  1140,
             8545,  7652,  6586,  5532,  3563,  1453,
             8412,  7195,  6263,  5311,  3574,  1445,
             7756,  6964,  6155,  5224,  3670,  1555,
             6196,  5983,  5690,  5397,  5020,  4745,
             6200,  5858,  5682,  5532,  5266,  5050,
             6554,  6157,  5910,  5842,  5561,  5285,
             5290,  5176,  5160,  5165,  5149,  5044,
             5261,  5221,  5137,  5067,  5133,  5097,
             5477,  5234,  5141,  5087,  5087,  5032
        };
        static readonly int[] Duration={
              919,   903,   873,   831,   718,   520,
             1131,  1113,  1079,  1037,   922,   701,
             1336,  1301,  1265,  1220,  1109,   883,
             7672,  7504,  7257,  7010,  6409,  5285,
             9262,  9019,  8814,  8601,  8023,  6828,
            10723, 10477, 10305, 10123,  9599,  8363,
             4963,  4853,  4761,  4690,  4486,  4045,
             5361,  5224,  5151,  5097,  4942,  4523,
             6782,  6472,  6366,  6264,  6029,  5461,
             5439,  5340,  5299,  5277,  5111,  4614,
             6133,  6045,  6013,  6012,  5882,  5429,
             7064,  6829,  6767,  6772,  6666,  6230
        };

        public ShiftSurvey(SurveyRoute route,int seats,int level)
        {
            if((uint)route>(uint)SurveyRoute.Contract) throw new ArgumentOutOfRangeException(nameof(route));
            if(seats<2 || seats>4) throw new ArgumentOutOfRangeException(nameof(seats));
            if(!Shift.Valid(level)) throw new ArgumentOutOfRangeException(nameof(level));
            int i=((int)route*3+seats-2)*Shift.Count+Array.IndexOf(Shift.Order,level);
            Wins=Won[i];
            Tenths=Duration[i];
        }
    }
}
