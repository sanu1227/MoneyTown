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
             8304,  7371,  6084,  4840,  3139,  1193,
             8265,  6947,  5912,  4841,  3088,  1242,
             7617,  6619,  5773,  4908,  3252,  1407,
             6130,  5929,  5636,  5311,  4947,  4705,
             6135,  5862,  5666,  5478,  5272,  5010,
             6498,  6106,  5872,  5746,  5483,  5331,
             5319,  5187,  5190,  5144,  5094,  5052,
             5264,  5249,  5183,  5087,  5127,  5118,
             5523,  5229,  5208,  5178,  5108,  5062
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7695,  7522,  7257,  6978,  6354,  5223,
             9278,  9022,  8794,  8585,  7970,  6748,
            10735, 10466, 10290, 10105,  9536,  8268,
             4961,  4853,  4763,  4690,  4481,  4039,
             5356,  5226,  5149,  5098,  4935,  4517,
             6738,  6449,  6339,  6239,  6014,  5438,
             5440,  5343,  5296,  5275,  5115,  4613,
             6128,  6040,  6010,  6008,  5878,  5427,
             7052,  6821,  6762,  6763,  6663,  6232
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
