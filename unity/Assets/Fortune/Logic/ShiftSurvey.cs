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
             8487,  7573,  6515,  5342,  3450,  1399,
             8353,  7209,  6354,  5254,  3462,  1375,
             7677,  6856,  6045,  5149,  3509,  1547,
             6200,  5971,  5664,  5378,  5019,  4753,
             6179,  5897,  5691,  5529,  5315,  5037,
             6551,  6165,  5921,  5774,  5518,  5370,
             5319,  5184,  5199,  5152,  5095,  5052,
             5287,  5242,  5185,  5085,  5132,  5119,
             5541,  5229,  5221,  5184,  5114,  5063
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7683,  7506,  7264,  7001,  6393,  5265,
             9251,  9012,  8800,  8596,  8013,  6806,
            10719, 10463, 10293, 10115,  9582,  8322,
             4967,  4855,  4765,  4695,  4487,  4042,
             5363,  5233,  5151,  5100,  4938,  4519,
             6745,  6453,  6340,  6244,  6018,  5446,
             5440,  5343,  5297,  5276,  5115,  4614,
             6128,  6041,  6011,  6009,  5878,  5427,
             7059,  6822,  6764,  6765,  6664,  6233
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
