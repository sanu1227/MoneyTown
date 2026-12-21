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
             8561,  7664,  6544,  5497,  3516,  1487,
             8369,  7228,  6344,  5334,  3542,  1441,
             7738,  6938,  6161,  5302,  3553,  1601,
             6208,  5983,  5685,  5379,  5020,  4752,
             6178,  5866,  5672,  5534,  5252,  5064,
             6548,  6142,  5901,  5835,  5584,  5336,
             5299,  5181,  5181,  5180,  5153,  5035,
             5266,  5267,  5209,  5095,  5134,  5095,
             5538,  5287,  5210,  5146,  5077,  5062
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7660,  7496,  7253,  6989,  6393,  5270,
             9250,  9008,  8797,  8596,  8011,  6810,
            10706, 10460, 10287, 10109,  9582,  8332,
             4963,  4852,  4763,  4693,  4488,  4042,
             5361,  5226,  5153,  5095,  4940,  4522,
             6737,  6458,  6345,  6249,  6024,  5453,
             5438,  5338,  5299,  5275,  5114,  4617,
             6130,  6042,  6012,  6010,  5880,  5432,
             7059,  6828,  6763,  6771,  6663,  6227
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
