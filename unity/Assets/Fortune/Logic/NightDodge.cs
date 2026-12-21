using System;
using System.Globalization;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A teammate's second skill supplies the ball. The employee who actually
    // catches it supplies the jersey. The two departments can change the odds.
    public static class NightDodge
    {
        public const string Title="야간 피구";
        public const int Start=NightCharm.End+1, Count=64, End=Start+Count-1;
        public const int FirstLeg=2, Legs=2, Limit=6, Windup=25, Faces=10000000;
        public const int Return=0, Bank=1, Ref=2, Bench=3, Moon=4, Meteor=5;
        public static readonly int[] Loose={6000000,3000000,900000,99998,1,1};
        public static readonly int[] Paired={8000000,1000000,900000,99998,1,1};
        public static readonly string[] Balls={
            "폭죽 공","문어 알","철갑 공","수박 공",
            "고무 주먹","쌍둥이 공","번개 공","알람 공",
            "잔돈 공","미러볼","주사위 공","단체 공",
            "눈덩이","나사 공","비치볼","왕만두"
        };
        public static readonly string[] PowerText={
            "X+3","인원+2","6−X, 최소 1","회복을 받으면 7, 그 외 3",
            "피해를 받으면 2×X, 그 외 2","2×X, 최소 2","홀수 X면 8, 짝수면 2","턴+1, 최대 8",
            "변화 없으면 9, 그 외 X","홀수 턴 3, 짝수 턴 7","X가 1이나 6이면 10, 그 외 1","인원×2",
            "X+턴, 최대 8","인원+X","9−X","X가 3 이상이면 7, 그 외 4"
        };
        public static readonly string[] Throws={"강스파이크","품에 쏙","흉내 내기","발신자 반송"};
        public static readonly string[] Aim={"적에게 피해","받은 나를 회복","적에게 받은 효과 복사","준 친구에게 받은 효과 복사"};
        public static readonly string[] Names={"받아치기","벽 맞고","심판 오심","벤치 난입","달을 잡았다","운석 직격"};
        public static readonly string[] Rules={
            "작업복대로 던지기","적과 아군 목적지 교환","준 친구에게 위력+1 피해",
            "나 회복 · 전원 방어막 +2","나 회복 99 · 전원 방어막 +4","준 친구에게 피해 99 · 적 방어막 +4"
        };
        public static bool Is(int code) => code>=Start && code<=End;
        public static int Id(NightKit pitcher,NightKit catcher) =>
            pitcher.Items[3]/C.PerFamily*4+NightWork.Department(catcher.Items[8]/C.PerFamily);
        public static int Ball(int id) => id/4;
        public static int Coat(int id) => id%4;
        public static int Dept(int id) => NightWork.Department(Ball(id));
        public static bool Match(int id) => Dept(id)==Coat(id);
        public static string Label(int id) => Balls[Ball(id)];
        public static string Detail(int id) => Aim[Coat(id)]+" · "+PowerText[Ball(id)];
        public static string Outcome(int id,int result) => result==Return?Throws[Coat(id)]:Names[result];
        public static string Rate(int result,bool match) =>
            ((match?Paired:Loose)[result]/100000m).ToString("0.#####",CultureInfo.InvariantCulture)+"%";
        public static int Draw(int face,bool match)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            var odds=match?Paired:Loose;
            for(int i=0;i<odds.Length;i++) {
                face-=odds[i];
                if(face<0) return i;
            }
            throw new InvalidOperationException();
        }

        public static int Strength(int id,int seats,int turn,int change)
        {
            int x=Math.Min(Limit,Math.Abs(change));
            switch(Ball(id)) {
                case 0: return x+3;
                case 1: return seats+2;
                case 2: return Math.Max(1,6-x);
                case 3: return change>0?7:3;
                case 4: return change<0?2*x:2;
                case 5: return Math.Max(2,2*x);
                case 6: return (x&1)==1?8:2;
                case 7: return Math.Min(8,turn+1);
                case 8: return x==0?9:x;
                case 9: return (turn&1)==1?3:7;
                case 10:return x==1 || x==6?10:1;
                case 11:return seats*2;
                case 12:return Math.Min(8,x+turn);
                case 13:return x+seats;
                case 14:return 9-x;
                default:return x>=3?7:4;
            }
        }
        // A catch that left HP unchanged counts as a heal for the copy jerseys.
        // Backboard hits change sides only. A throw meant for the opposing
        // side comes back to the original pitcher, never an arbitrary employee.
        public static void Throw(int id,int result,int pitcher,int catcher,int seats,int turn,int change,out int to,out int raw)
        {
            if((uint)id>=Count || (uint)result>=Loose.Length || seats<2 || seats>4 || (uint)pitcher>=seats ||
                (uint)catcher>=seats || catcher==pitcher || turn<1 || turn>12000 || change< -80 || change>80)
                throw new ArgumentOutOfRangeException(nameof(id));
            int p=Strength(id,seats,turn,change);
            switch(result) {
                case Ref: to=pitcher; raw=-p-1; return;
                case Bench: to=catcher; raw=p; return;
                case Moon: to=catcher; raw=99; return;
                case Meteor: to=pitcher; raw=-99; return;
            }
            int coat=Coat(id);
            to=coat==1?catcher:coat==3?pitcher:-1;
            raw=coat==0 || coat>=2 && change<0?-p:p;
            if(result==Bank) to=to<0?pitcher:-1;
        }
        public static int Guard(int result) => result==Bench?2:result>=Moon?4:0;
    }
}
