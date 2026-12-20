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
             8328,  7403,  6181,  4836,  3190,  1216,
             8297,  6972,  5924,  4794,  3070,  1213,
             7656,  6589,  5734,  4829,  3205,  1410,
             6132,  5927,  5622,  5323,  4972,  4699,
             6118,  5887,  5652,  5473,  5241,  5002,
             6480,  6077,  5915,  5766,  5506,  5311,
             5321,  5237,  5175,  5131,  5110,  5042,
             5269,  5229,  5168,  5113,  5100,  5115,
             5531,  5219,  5218,  5155,  5118,  5070
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7694,  7517,  7260,  6976,  6351,  5222,
             9273,  9022,  8788,  8576,  7969,  6743,
            10747, 10462, 10284, 10102,  9539,  8258,
             4959,  4856,  4758,  4688,  4479,  4038,
             5351,  5224,  5147,  5091,  4934,  4517,
             6736,  6451,  6330,  6231,  6013,  5435,
             5439,  5342,  5294,  5274,  5111,  4611,
             6128,  6040,  6009,  6006,  5873,  5424,
             7055,  6816,  6766,  6760,  6661,  6222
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
