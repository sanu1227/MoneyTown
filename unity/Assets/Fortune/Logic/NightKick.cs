using System;
using System.Globalization;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A single stray shoe after an otherwise finished knockout. Shoes set
    // the power, the third trait's department sets the landing distribution.
    public static class NightKick
    {
        public const string Title="퇴근 슛";
        public const int Start=NightDodge.End+1, Count=64, End=Start+Count-1;
        public const int FirstLeg=4, Legs=2, Windup=28, Faces=100000000;
        public const int Aisle=0, Toe=1, Store=2, Office=3, Lost=4, Orbit=5, Rider=6, Outcomes=7;
        public static readonly string[] Names={
            "적 한복판","내 발등","매점 간식","부서 복귀","분실물 센터","지구 한 바퀴","주인 발사"
        };
        public static readonly string[] Distance={"10 m","1 m","100 m","1 km","10 km","4만 km","0 m"};
        public static readonly string[] Paths={"직선 슛","구호 물자","공중제비","문 앞 배송"};
        public static readonly string[] OfficeNames={"대포 반송","구급 상자","앙코르 공연","착불 배송"};
        public static readonly string[] DepartmentRules={
            "적에게 피해 X×3","나에게 회복 X×3","홀수 턴 적 피해, 짝수 턴 나 회복 X×2","다음 동료 회복 X · 합동기 가득"
        };
        public static readonly string[] Rules={
            "적에게 피해 X","나에게 피해 X","다음 동료 회복 X","부서마다 다른 효과",
            "적이 신발을 주워 회복 X×4","우리 팀 회복 99 · 합동기 가득","신발은 남고 나만 날아가 · 피해 99 · 합동기 0"
        };
        // Entries sum to 100 million per department. Never derive odds from
        // rounded percentages shown on screen.
        static readonly int[,] Weights={
            {75000000,10000000, 5000000,9990000,9998,1,1},
            {40000000,10000000,40000000,9990000,9998,1,1},
            {50000000,30000000,10000000,9990000,9998,1,1},
            {55000000,15000000,20000000,9990000,9998,1,1}
        };
        public static readonly string[] PowerText={
            "첫 타 +1","턴 수 +1","쓰러진 적 번호 +2","첫 타 절반 올림 +3",
            "홀수 턴 3 · 짝수 턴 6","첫 턴 7 · 이후 4","첫 타가 4 이상이면 7 · 아니면 3","8에서 턴 수 빼기",
            "첫 타 피해 그대로","같은 부서 8 · 다르면 3","홀수 번째 적 7 · 짝수 2","같은 부서 4 · 다르면 6",
            "턴 수 ×2","첫 타가 1이면 8 · 아니면 4","8에서 적 번호 빼기","위력 5"
        };
        public static bool Is(int code) => code>=Start && code<=End;
        public static bool Available(int leg) => leg>=FirstLeg && leg<FirstLeg+Legs;
        public static int Id(NightKit k) => k.Items[9]/C.PerFamily*4+NightWork.Department(k.Items[6]/C.PerFamily);
        public static int Shoe(int id) => id/4;
        public static int Dept(int id) => id%4;
        public static string Label(int id) => C.Part[Shoe(id)*C.PerFamily+C.Kind(9)];
        public static string Detail(int id) => Paths[Dept(id)]+" · "+PowerText[Shoe(id)]+" (1~8)";
        public static string Outcome(int id,int result) => result==Office?OfficeNames[Dept(id)]:Names[result];
        public static string Rule(int id,int result) => result==Office?DepartmentRules[Dept(id)]:Rules[result];
        public static int Weight(int id,int result) => Weights[Dept(id),result];
        public static string Rate(int id,int result) =>
            (Weight(id,result)/1000000m).ToString("0.######",CultureInfo.InvariantCulture)+"%";
        public static int Draw(int id,int face)
        {
            if((uint)id>=Count || (uint)face>=Faces) throw new ArgumentOutOfRangeException();
            for(int i=0;i<Outcomes;i++) {
                int weight=Weight(id,i);
                if(face<weight) return i;
                face-=weight;
            }
            throw new InvalidOperationException();
        }
        public static int Power(int id,int turn,int fallen,int hit)
        {
            if((uint)id>=Count || turn<1 || turn>12000 || fallen<1 || fallen>6 || hit<1 || hit>80)
                throw new ArgumentOutOfRangeException();
            bool match=NightWork.Department(Shoe(id))==Dept(id);
            int x;
            switch(Shoe(id)) {
                case 0:x=hit+1;break;
                case 1:x=turn+1;break;
                case 2:x=fallen+2;break;
                case 3:x=(hit+1)/2+3;break;
                case 4:x=(turn&1)==0?6:3;break;
                case 5:x=turn==1?7:4;break;
                case 6:x=hit>=4?7:3;break;
                case 7:x=8-turn;break;
                case 8:x=hit;break;
                case 9:x=match?8:3;break;
                case 10:x=(fallen&1)!=0?7:2;break;
                case 11:x=match?4:6;break;
                case 12:x=turn*2;break;
                case 13:x=hit==1?8:4;break;
                case 14:x=8-fallen;break;
                default:x=5;break;
            }
            return Math.Min(8,Math.Max(1,x));
        }
        public static int Meter(int id,int result) => result==Orbit || result==Office && Dept(id)==3?1:result==Rider?-1:0;
        public static void Shoot(int id,int result,int owner,int seats,int turn,int fallen,int hit,out int to,out int raw)
        {
            if((uint)result>=Outcomes || seats<2 || seats>4 || (uint)owner>=seats)
                throw new ArgumentOutOfRangeException();
            int x=Power(id,turn,fallen,hit),next=(owner+1)%seats;
            to=-1;
            switch(result) {
                case Aisle:raw=-x;return;
                case Toe:to=owner;raw=-x;return;
                case Store:to=next;raw=x;return;
                case Lost:raw=4*x;return;
                case Orbit:to=owner;raw=99;return;
                case Rider:to=owner;raw=-99;return;
            }
            switch(Dept(id)) {
                case 0:raw=-3*x;return;
                case 1:to=owner;raw=3*x;return;
                case 2:
                    if((turn&1)==0) { to=owner; raw=2*x; }
                    else raw=-2*x;
                    return;
                default:to=next;raw=x;return;
            }
        }
    }
}
