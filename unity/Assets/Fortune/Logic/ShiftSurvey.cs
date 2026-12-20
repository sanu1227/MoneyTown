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
             8321,  7372,  6139,  4842,  3195,  1229,
             8317,  6965,  5929,  4761,  3079,  1233,
             7622,  6588,  5764,  4870,  3264,  1435,
             6129,  5920,  5623,  5326,  4967,  4699,
             6121,  5894,  5644,  5471,  5246,  5005,
             6499,  6069,  5895,  5747,  5477,  5330,
             5327,  5218,  5180,  5140,  5115,  5038,
             5274,  5230,  5186,  5125,  5115,  5091,
             5501,  5221,  5219,  5165,  5143,  5092
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7695,  7517,  7260,  6977,  6352,  5223,
             9274,  9021,  8790,  8578,  7971,  6744,
            10742, 10465, 10285, 10104,  9538,  8261,
             4961,  4855,  4760,  4688,  4479,  4039,
             5354,  5226,  5150,  5093,  4935,  4518,
             6738,  6451,  6333,  6235,  6015,  5435,
             5439,  5342,  5294,  5274,  5111,  4611,
             6129,  6041,  6008,  6006,  5875,  5426,
             7053,  6817,  6764,  6760,  6664,  6227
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
