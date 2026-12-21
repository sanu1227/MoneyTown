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
             8493,  7566,  6490,  5352,  3451,  1417,
             8348,  7208,  6280,  5284,  3429,  1352,
             7697,  6823,  6060,  5165,  3550,  1576,
             6207,  5987,  5652,  5402,  5011,  4757,
             6175,  5858,  5665,  5533,  5253,  5049,
             6542,  6142,  5910,  5812,  5561,  5358,
             5304,  5191,  5180,  5173,  5140,  5018,
             5276,  5273,  5207,  5098,  5117,  5090,
             5543,  5259,  5210,  5146,  5090,  5083
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7679,  7504,  7264,  7000,  6397,  5266,
             9261,  9018,  8807,  8600,  8015,  6807,
            10722, 10470, 10294, 10117,  9585,  8325,
             4965,  4853,  4766,  4694,  4487,  4042,
             5363,  5227,  5152,  5095,  4940,  4521,
             6739,  6461,  6344,  6249,  6024,  5452,
             5441,  5340,  5300,  5277,  5114,  4617,
             6133,  6044,  6014,  6012,  5880,  5431,
             7061,  6829,  6765,  6773,  6665,  6228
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
