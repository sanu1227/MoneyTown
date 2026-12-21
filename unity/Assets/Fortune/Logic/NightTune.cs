using System;
using System.Globalization;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Tune the EXISTING machine contact once. The first performer's hat and
    // the other performer's second trait have independent jobs. A factory
    // result must leave both the machine's target and its sign untouched.
    public static class NightTune
    {
        public const string Title="야매 수리";
        public const int Start=NightKick.End+1, End=Start+33;
        public const int FirstLeg=3, Legs=3, Pairs=64, Count=Pairs*5, Faces=1000000000;
        public const int Stock=0, Hat=1, Crew=2, Machine=3, Cross=4, Warranty=5, Evict=6, Fired=7, Outcomes=8;
        public const int Windup=18;

        // Half of the calls leave the machine intact. Only the technician's
        // department changes the odds. One in a million enters the last row.
        static readonly int[,] Weights={
            {500000000,150000000,180000000,100000000,69999000,998,1,1},
            {500000000,220000000,160000000, 50000000,69999000,998,1,1},
            {500000000,200000000,130000000,120000000,49999000,998,1,1},
            {500000000,180000000,120000000,150000000,49999000,998,1,1}
        };
        public static readonly string[] Jobs={"순정","모자 개조","출장 수리","기계 폭주","역접속","무상 교체","보스 반품","전원 반품"};
        static readonly string[] Parts={
            "불꽃 용접","천장 선풍기","안전 제일","살균 모드",
            "후진 주의","즉석 인화","벼락 충전","시간제 요금",
            "교환 완료","앵콜 요청","동전 투입","커플 할인",
            "급속 냉각","나사 하나 남음","저공 비행","야식 배달",
            "고압 세척","긴급 처치","순회공연","착불 수리",
            "캔 무한 리필","복사 백 장","전액 환불","강풍 주의보","은박지 투입",
            "역접속","무상 교체","보스 반품","전원 반품"
        };
        static readonly string[] Rules={
            "보스 피해 X+2","보스 표적이면 나에게, 아니면 보스에게 원래 부호로 X",
            "내 회복 X+1","동료 회복 X+2",
            "원래 표적에 반대 부호로 X+1","원래 표적에 같은 부호로 X×2",
            "나에게 피해 X · 합동기 가득","보스 피해 X+턴 수 (최대 10)",
            "내가 표적이면 동료에게, 아니면 나에게 회복 X",
            "홀수 턴 보스 피해, 짝수 턴 동료 회복 X+1","보스 피해 1 · 합동기 +X",
            "동료 회복 X · 합동기 +2",
            "원래 표적에게 피해 X+1","원래 표적에 같은 부호로 1 · 합동기 +X",
            "보스 피해 X×2 · 합동기 0","내 회복 X×2 · 합동기 0",
            "보스 피해 X+3","동료 회복 X+3","원래 표적에 같은 부호로 X · 합동기 +2",
            "보스 피해 X · 합동기 +1",
            "원래 표적에 회복 X×3","원래 표적에 같은 부호로 X×3",
            "원래 표적에 반대 부호로 X×3","보스 표적이면 동료에게, 아니면 보스에게 피해 X×2",
            "나에게 피해 X×2 · 합동기 가득",
            "원래 표적에 반대 부호로 X","동료 회복 12 · 합동기 가득",
            "보스 피해 99 · 합동기 가득","나에게 피해 99 · 합동기 0"
        };
        public static bool Is(int code) => code>=Start && code<=End;
        public static bool Available(int leg) => leg>=FirstLeg && leg<FirstLeg+Legs;
        public static int Id(int machine,NightKit lead,NightKit mate) =>
            machine*Pairs+lead.Items[7]/C.PerFamily*4+NightWork.Department(mate.Items[5]/C.PerFamily);
        public static int Device(int id) => id/Pairs;
        public static int Head(int id) => id%Pairs/4;
        public static int Dept(int id) => id%4;
        public static bool Aligned(int id) => NightWork.Department(Head(id))==Dept(id);
        public static int Power(int id) => (Device(id)==4?4:2)+(Aligned(id)?2:0);
        public static string Cap(int id) => C.Part[Head(id)*C.PerFamily+C.Kind(7)];
        public static int Code(int id,int result)
        {
            switch(result) {
                case Stock:return Start+29+Device(id);
                case Hat:return Start+Head(id);
                case Crew:return Start+16+Dept(id);
                case Machine:return Start+20+Device(id);
                default:return Start+25+result-Cross;
            }
        }
        public static string Label(int code) => code<Start+29?Parts[code-Start]:C.Machine[code-Start-29];
        public static string Detail(int code) => code<Start+29?Rules[code-Start]:C.MachineRule[code-Start-29];
        public static string Outcome(int id,int result) => Label(Code(id,result));
        public static string Rule(int id,int result) => Detail(Code(id,result));
        public static int Weight(int id,int result) => Weights[Dept(id),result];
        public static string Rate(int id,int result) =>
            (Weight(id,result)/10000000m).ToString("0.#######",CultureInfo.InvariantCulture)+"%";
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

        // Every call gets one target and one signed amount, then passes
        // through the regular magnet, guard, overflow and recovery rules.
        public static void Apply(int id,int result,int owner,int mate,int turn,int input,int raw,
            out int to,out int amount,out int charge)
        {
            if((uint)id>=Count || (uint)result>=Outcomes || (uint)owner>=4 || (uint)mate>=4 ||
                owner==mate || turn<1 || turn>12000 || input< -1 || input>3 ||
                (Device(id)==4?raw!=4 && raw!=-4:raw!=2 && (raw!=-2 || Device(id)==0))) throw new ArgumentOutOfRangeException();
            int x=Power(id), sign=Math.Sign(raw);
            to=input; amount=raw; charge=0;
            switch(Code(id,result)-Start) {
                case 0: to=-1; amount=-(x+2); break;
                case 1: to=input<0?owner:-1; amount=sign*x; break;
                case 2: to=owner; amount=x+1; break;
                case 3: to=mate; amount=x+2; break;
                case 4: amount=-sign*(x+1); break;
                case 5: amount=sign*x*2; break;
                case 6: to=owner; amount=-x; charge=99; break;
                case 7: to=-1; amount=-Math.Min(10,x+turn); break;
                case 8: to=input==owner?mate:owner; amount=x; break;
                case 9: to=turn%2==1?-1:mate; amount=(to<0?-1:1)*(x+1); break;
                case 10: to=-1; amount=-1; charge=x; break;
                case 11: to=mate; amount=x; charge=2; break;
                case 12: amount=-(x+1); break;
                case 13: amount=sign; charge=x; break;
                case 14: to=-1; amount=-x*2; charge=-99; break;
                case 15: to=owner; amount=x*2; charge=-99; break;
                case 16: to=-1; amount=-(x+3); break;
                case 17: to=mate; amount=x+3; break;
                case 18: amount=sign*x; charge=2; break;
                case 19: to=-1; amount=-x; charge=1; break;
                case 20: amount=x*3; break;
                case 21: amount=sign*x*3; break;
                case 22: amount=-sign*x*3; break;
                case 23: to=input<0?mate:-1; amount=-x*2; break;
                case 24: to=owner; amount=-x*2; charge=99; break;
                case 25: amount=-sign*x; break;
                case 26: to=mate; amount=12; charge=99; break;
                case 27: to=-1; amount=-99; charge=99; break;
                case 28: to=owner; amount=-99; charge=-99; break;
            }
        }
    }
}
