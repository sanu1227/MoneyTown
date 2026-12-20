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
             8361,  7393,  6104,  4884,  3006,  1197,
             8264,  6985,  5845,  4859,  3080,  1155,
             7641,  6580,  5714,  4777,  3186,  1413,
             6112,  5850,  5604,  5384,  5083,  4768,
             6155,  5860,  5638,  5474,  5256,  5004,
             6506,  6123,  5912,  5761,  5442,  5251,
             5258,  5186,  5229,  5229,  5068,  5042,
             5344,  5187,  5191,  5096,  5099,  5087,
             5569,  5259,  5221,  5130,  5103,  5048
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7781,  7607,  7349,  7058,  6408,  5256,
             9469,  9205,  8971,  8745,  8112,  6846,
            11043, 10766, 10577, 10374,  9802,  8470,
             5009,  4895,  4802,  4727,  4498,  4038,
             5412,  5286,  5210,  5144,  4974,  4544,
             6876,  6562,  6455,  6339,  6106,  5493,
             5536,  5433,  5381,  5357,  5181,  4653,
             6324,  6215,  6187,  6177,  6034,  5536,
             7360,  7111,  7043,  7045,  6921,  6439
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
