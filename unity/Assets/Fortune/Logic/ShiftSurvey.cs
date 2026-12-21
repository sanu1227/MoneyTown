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
             8049,  7239,  6073,  4813,  2651,   658,
             8082,  6868,  5864,  4761,  2878,   886,
             7873,  6481,  5636,  4761,  3146,  1151,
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
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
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
