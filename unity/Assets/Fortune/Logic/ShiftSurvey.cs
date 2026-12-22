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
             8053,  7219,  6053,  4791,  2601,   650,
             8149,  6906,  5846,  4784,  2889,   903,
             7978,  6563,  5698,  4750,  3091,  1140,
             8539,  7660,  6602,  5552,  3560,  1466,
             8421,  7205,  6282,  5311,  3558,  1428,
             7767,  6944,  6120,  5205,  3628,  1568,
             6186,  5983,  5685,  5395,  5025,  4735,
             6165,  5838,  5683,  5541,  5270,  5027,
             6550,  6157,  5952,  5813,  5574,  5307,
             5282,  5186,  5168,  5168,  5157,  5045,
             5271,  5217,  5155,  5100,  5128,  5107,
             5526,  5189,  5168,  5055,  5104,  5051
        };
        static readonly int[] Duration={
              919,   903,   873,   831,   718,   520,
             1131,  1113,  1079,  1037,   922,   701,
             1336,  1301,  1265,  1220,  1109,   883,
             7673,  7503,  7255,  7010,  6409,  5284,
             9260,  9023,  8815,  8603,  8025,  6828,
            10722, 10476, 10310, 10119,  9606,  8360,
             4965,  4853,  4762,  4689,  4486,  4044,
             5364,  5230,  5152,  5099,  4943,  4525,
             6778,  6474,  6366,  6262,  6027,  5463,
             5439,  5340,  5298,  5276,  5110,  4614,
             6130,  6043,  6011,  6010,  5882,  5429,
             7064,  6827,  6766,  6774,  6665,  6233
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
