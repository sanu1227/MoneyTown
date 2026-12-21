using System;
using System.Globalization;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A torn admission ticket replaces one existing closing surcharge.
    // The fee's target brings a weapon. A different seat uses their first
    // passive to scratch the other half. The ticket has no input of its own.
    public static class NightScratch
    {
        public const int Start=NightTune.End+1, End=Start+22;
        public const int Count=64, Faces=1000000000, Windup=30, Outcomes=8;
        public const int Blank=0, Left=1, Right=2, Pair=3, Stamp=4, Expired=5, Pass=6, Contract=7;
        public const string Title="반쪽 복권";
        public static readonly int[] RightChance={60,40,55,45};
        public static readonly string[] Marks={"빈칸 둘","왼쪽 별","오른쪽 별","별 둘","도장 둘","지난주","평생권","근로계약"};
        static readonly string[] Names={
            "둘 다 꽝","반값 할인","친구 독박",
            "폭죽 백 발","경품 인형","모범 사원","얼음주머니",
            "일당 두 배","복사 한 장","충전 쿠폰","예약 당길게",
            "현금 환불","한 곡 더","동전 한 줌","단짝 세트",
            "냉동 간식","경품 자석","풍선 다발","마감 도시락",
            "보스도 직원","지난주 당첨","평생 이용권","평생 근로권"
        };
        static readonly string[] Rules={
            "원래 할증을 낸다","할증의 절반을 낸다. 홀수면 올림","동료가 할증 두 배를 낸다",
            "보스 피해 X+2","동료 회복 X, 합동기 +1","내 회복 X+1","동료 회복 X+2",
            "보스 피해 할증×2","내 회복 X×2","보스 피해 1, 합동기 가득","보스 피해 X+턴 수 (최대 9)",
            "내 회복 X+할증","보스 피해 X, 합동기 +1","보스 피해 X×2","동료 회복 X×2",
            "홀수 턴은 보스 피해 X, 짝수 턴은 내 회복 X","동료 회복 1, 합동기 +X","보스 피해 X+1","내 회복 X, 합동기 +2",
            "보스가 할증 두 배를 낸다","보스 회복 12, 합동기 0","보스 피해 99, 합동기 가득","내 피해 99, 합동기 0"
        };
        public static bool Is(int code) => code>=Start && code<=End;
        public static int Id(NightKit owner,NightKit mate) =>
            owner.Items[1]/C.PerFamily*4+NightWork.Department(mate.Items[4]/C.PerFamily);
        public static int Dept(int id) => id%4;
        public static int Weapon(int id) => id/4;
        public static bool Aligned(int id) => NightWork.Department(Weapon(id))==Dept(id);
        public static int Power(int id) => Aligned(id)?4:2;
        public static int Code(int id,int result) => Start+(result<Pair?result:result==Pair?Pair+Weapon(id):result+15);
        public static string Label(int code) => Names[code-Start];
        public static string Detail(int code) => Rules[code-Start];
        public static string Outcome(int id,int result) => Label(Code(id,result));
        public static string Rule(int id,int result) => Detail(Code(id,result));

        // 99% ordinary slips, with independent left and right stars. The
        // other 1% is misprinted and does not participate in the star draw.
        public static int Weight(int id,int result)
        {
            if((uint)id>=Count || (uint)result>=Outcomes) throw new ArgumentOutOfRangeException();
            if(result<=Pair) {
                int p=RightChance[Dept(id)];
                return 4950000*((result&2)==0?100-p:p);
            }
            return result==Stamp?9000000:result==Expired?999998:1;
        }
        public static string Rate(int id,int result) =>
            (Weight(id,result)/10000000m).ToString("0.#######",CultureInfo.InvariantCulture)+"%";
        public static int Draw(int id,int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            for(int i=0;i<Outcomes;i++) {
                int weight=Weight(id,i);
                if(face<weight) return i;
                face-=weight;
            }
            throw new InvalidOperationException();
        }
        // Apply difficulty to the rolled fee once, with the usual incoming
        // hit rules, after computing these amounts and before damage modifiers.
        public static void Apply(int id,int result,int owner,int mate,int fee,int turn,
            out int to,out int amount,out int charge)
        {
            if((uint)id>=Count || (uint)result>=Outcomes || fee<2 || fee>4 || (uint)owner>=fee ||
                (uint)mate>=fee || owner==mate || turn<1 || turn>12000) throw new ArgumentOutOfRangeException();
            int x=Power(id);
            to=owner; charge=0;
            switch(Code(id,result)-Start) {
                case 0: amount=-fee;break;
                case 1: amount=-((fee+1)/2);break;
                case 2: to=mate;amount=-2*fee;break;
                case 3: to=-1;amount=-(x+2);break;
                case 4: to=mate;amount=x;charge=1;break;
                case 5: amount=x+1;break;
                case 6: to=mate;amount=x+2;break;
                case 7: to=-1;amount=-2*fee;break;
                case 8: amount=x*2;break;
                case 9: to=-1;amount=-1;charge=99;break;
                case 10: to=-1;amount=-Math.Min(9,x+turn);break;
                case 11: amount=x+fee;break;
                case 12: to=-1;amount=-x;charge=1;break;
                case 13: to=-1;amount=-x*2;break;
                case 14: to=mate;amount=x*2;break;
                case 15: if((turn&1)==1) {to=-1;amount=-x;} else amount=x;break;
                case 16: to=mate;amount=1;charge=x;break;
                case 17: to=-1;amount=-(x+1);break;
                case 18: amount=x;charge=2;break;
                case 19: to=-1;amount=-2*fee;break;
                case 20: to=-1;amount=12;charge=-99;break;
                case 21: to=-1;amount=-99;charge=99;break;
                default: amount=-99;charge=-99;break;
            }
        }
    }
}
