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
             8510,  7581,  6511,  5400,  3432,  1419,
             8361,  7181,  6287,  5266,  3414,  1342,
             7679,  6847,  6082,  5175,  3560,  1580,
             6211,  5985,  5666,  5389,  5021,  4752,
             6183,  5860,  5674,  5519,  5240,  5056,
             6546,  6132,  5905,  5837,  5575,  5338,
             5295,  5181,  5182,  5179,  5151,  5033,
             5262,  5265,  5210,  5093,  5131,  5095,
             5539,  5283,  5208,  5147,  5075,  5062
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7675,  7506,  7262,  6998,  6397,  5268,
             9255,  9017,  8805,  8601,  8013,  6806,
            10718, 10467, 10291, 10117,  9583,  8325,
             4964,  4853,  4763,  4694,  4488,  4042,
             5361,  5226,  5152,  5095,  4940,  4522,
             6737,  6459,  6344,  6249,  6024,  5453,
             5438,  5338,  5299,  5275,  5114,  4617,
             6130,  6042,  6012,  6010,  5880,  5432,
             7059,  6827,  6763,  6771,  6663,  6227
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
