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
             8388,  7417,  6105,  4966,  3022,  1186,
             8256,  7016,  5897,  4925,  3082,  1196,
             7614,  6557,  5790,  4801,  3226,  1360,
             6118,  5872,  5622,  5389,  5078,  4766,
             6168,  5855,  5653,  5484,  5268,  4995,
             6529,  6138,  5921,  5762,  5439,  5247,
             5260,  5188,  5231,  5228,  5068,  5042,
             5355,  5189,  5191,  5095,  5099,  5087,
             5559,  5260,  5221,  5127,  5101,  5049
        };
        static readonly int[] Duration={
              920,   905,   875,   833,   721,   522,
             1130,  1112,  1079,  1037,   924,   702,
             1341,  1304,  1269,  1224,  1116,   888,
             7764,  7593,  7339,  7045,  6397,  5250,
             9449,  9185,  8955,  8723,  8096,  6836,
            11017, 10744, 10551, 10350,  9777,  8453,
             5006,  4894,  4799,  4724,  4498,  4038,
             5410,  5281,  5207,  5142,  4973,  4543,
             6874,  6557,  6452,  6335,  6103,  5491,
             5536,  5433,  5381,  5357,  5180,  4653,
             6323,  6215,  6187,  6177,  6034,  5536,
             7359,  7110,  7043,  7045,  6921,  6439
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
