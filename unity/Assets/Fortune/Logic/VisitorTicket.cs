using System;

namespace Sillyeok
{
    // 191..196 used to be plain tickets. Each has exactly 50,000 copies
    // on the gold wheel. Read one of their 100 equally frequent prints,
    // never redraw the wheel or consume another card's random stream.
    public static class VisitorTicket
    {
        public const int Envelope=191, Guests=6, Cases=4, Faces=100;
        public const int First=ClauseTicket.Last+1, Count=Guests*Cases, Last=First+Count-1, All=(1<<Count)-1;
        public const double SpecialRate=ClauseTicket.SpecialRate+(double)Guests/TurnTable.Tickets;
        public static readonly int[] Weights={60,30,9,1};
        public static readonly string[] Visitors={"감튀 갈매기","튜브 카피바라","팝콘 너구리","사진사 고양이","가수 푸들","막차 아귀"};
        public static readonly string[] Names={
            "한 입만","내 거 내놔","소금 반 통","통째로 꿀꺽",
            "둥둥 낮잠","튜브 뒤집기","인명 구조","온천 개장",
            "무료 리필","안 터진 옥수수","끝없는 통","전자레인지 폭발",
            "따라 해 봐","필름 반전","눈 감았어","단체 사진",
            "음계 연습","삑사리","주고받기","고막 주의",
            "문 닫힙니다","무임승차","홀짝 검표","종점입니다"
        };
        public static readonly string[] Rules={
            "맨 앞은 적에게 피해 7 · 뒤는 자신에게 피해 2",
            "맨 앞은 적을 9 회복 · 뒤는 적에게 피해 3",
            "한 명씩 반반 · 적 또는 자신에게 피해 8",
            "직원마다 남은 적 체력만큼 적 공격 · 최대 80",
            "모든 직원의 위력 절반 · 소수점 올림",
            "직원 카드의 피해와 회복을 서로 반대로",
            "팀 체력 절반 이하면 자신을 10 회복 · 아니면 적에게 피해 3",
            "팀 체력 전부 회복 · 직원도 모두 자신을 8 회복",
            "직원의 회복 위력 두 배 · 공격은 그대로",
            "직원 카드마다 반반 · 위력 1 또는 원래의 3배",
            "앞에서부터 적에게 피해 2, 4, 8, 16",
            "직원마다 자신에게 피해 40",
            "맨 앞은 원래대로 · 뒤는 앞사람이 더 살린 쪽 +6 · 같으면 팀",
            "직원이 겨눈 쪽만 반대로 · 적 대신 나, 팀 대신 적",
            "맨 앞은 원래대로 · 뒤는 앞사람이 더 깎은 쪽 −7 · 같으면 적",
            "적 또는 맨 앞 직원 중 한쪽을 뽑아 모두 피해 20씩 · 반반",
            "앞에서부터 적에게 피해 1, 2, 3, 4",
            "맨 뒤만 자신에게 피해 8 · 앞은 적에게 피해 4",
            "첫째 셋째는 자신을 6 회복 · 둘째 넷째는 적에게 피해 6",
            "맨 뒤가 적에게 피해 80 · 앞은 자신을 4 회복",
            "첫 직원 위력 두 배 · 마지막은 절반",
            "합동기 0 · 맨 앞만 자신에게 피해 6",
            "팀 체력이 홀수면 자신을 7 회복 · 짝수면 적에게 피해 7",
            "카드마다 반반 · 적 또는 자신에게 피해 80"
        };
        public static readonly string[] Lines={
            "한 입만. 내 부리 크기로.","떨어진 건 내가 먹는댔잖아!","설탕인 줄 알았지?","종이까지 먹을 줄은 몰랐어.",
            "파도야, 조금만 살살…","잠깐, 하늘이 왜 밑에 있지?","일단 튜브 잡고 얘기해.","물 온도 딱 좋네. 좀 쉬었다 가.",
            "음료도 두 잔 주시죠.","이게 다 내 이빨인 줄 알았네.","통 바닥이 어딨어?","뚜껑에 구멍 내랬잖아!",
            "좋았어! 방금 거 한 번만 더.","손님, 렌즈가 이쪽인데요.","눈 뜰 때까지 찍을게요.","다들 한 곳만 봐 주세요. 거기!",
            "낮은 음부터 갑니다.","아무도 못 들었지?","내가 부르면 받아 줘!","맨 뒤 손님! 마이크 드려요!",
            "뛰지 마세요! 일단 뛰세요!","첫 손님, 차표 좀 봅시다.","가만, 한 명이 더 탔는데?","이번 역은… 어? 선로가 없네!"
        };

        public static bool Is(int stub) => (uint)(stub-First)<Count;
        public static bool Reserved(int stub) => (uint)(stub-Envelope)<Guests;
        public static int Guest(int stub) => (stub-First)/Cases;
        public static int Act(int stub) => (stub-First)%Cases;
        public static string Number(int stub) => (Envelope+Guest(stub))+"-"+(char)('A'+Act(stub));
        public static string Rate(int stub) => (Weights[Act(stub)]/200.0).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+"%";

        public static int Ticket(int stub,int face)
        {
            if(!Reserved(stub) || (uint)face>=Faces) throw new ArgumentOutOfRangeException();
            int code=First+Cases*(stub-Envelope);
            for(int i=0;i<Cases;i++) {
                if(face<Weights[i]) return code+i;
                face-=Weights[i];
            }
            throw new InvalidOperationException("visitor weights");
        }
        internal static int Deal(int stub,int roll) => Reserved(stub)?Ticket(stub,roll/TurnTable.Tickets%Faces):stub;

        // The first employee collects the order. The rival retains its normal
        // move at the end, including signature attacks and stage mechanics.
        internal static void Open(Frame s,DrawBag tricks)
        {
            var t=s.Turn;
            TurnTable.PlaceRival(t,true);
            t.Star=t.Order[0];
            switch(t.Stub-First) {
                case 7: s.Team=s.MaxTeam; break;
                case 15: t.PhotoSide=tricks.Pick(2)+1; break;
                case 21: s.Charge=0; break;
            }
        }

        static int Half(int value) => Math.Sign(value)*((Math.Abs(value)+1)/2);
        // A photo sees the previous employee's completed chain, including
        // shields, overflow and friendly fire. The picture is never recursive.
        internal static void Card(Frame s,DrawBag bag,ref int target,ref int value)
        {
            var t=s.Turn;
            int i=t.Position, me=s.Actor;
            bool first=i==0, last=i==s.Count-1;
            switch(t.Stub-First) {
                case 0: target=first?-1:me; value=first?-7:-2; break;
                case 1: target=-1; value=first?9:-3; break;
                case 2: target=bag.Pick(2)==0?-1:me; value=-8; break;
                case 3: target=-1; value=-Math.Min(80,s.Enemy); break;
                case 4: value=Half(value); break;
                case 5: value=-value; break;
                case 6:
                    bool save=2*s.Team<=s.MaxTeam;
                    target=save?me:-1; value=save?10:-3; break;
                case 7: target=me; value=8; break;
                case 8: if(value>0) value*=2; break;
                case 9: value=bag.Pick(2)==0?Math.Sign(value):value*3; break;
                case 10: target=-1; value=-(2<<i); break;
                case 11: target=me; value=-40; break;
                case 12: case 14:
                    if(first) break;
                    int prev=t.Order[i-1]+1;
                    bool heal=t.Stub==First+12;
                    if(heal) target=Math.Max(0,t.Team[prev])>=Math.Max(0,t.Foe[prev])?me:-1;
                    else target=Math.Min(0,t.Team[prev])<Math.Min(0,t.Foe[prev])?me:-1;
                    value=heal?6:-7;
                    break;
                case 13: target=target<0?me:-1; break;
                case 15: target=t.PhotoSide==1?-1:t.Star; value=-20; break;
                case 16: target=-1; value=-1-i; break;
                case 17: target=last?me:-1; value=last?-8:-4; break;
                case 18: target=i%2==0?me:-1; value=i%2==0?6:-6; break;
                case 19: target=last?-1:me; value=last?-80:4; break;
                case 20: if(first) value*=2; else if(last) value=Half(value); break;
                case 21: if(first) { target=me; value=-6; } break;
                case 22: target=s.Team%2!=0?me:-1; value=target<0?-7:7; break;
                case 23: target=bag.Pick(2)==0?-1:me; value=-80; break;
            }
        }
    }

    public sealed partial class NightState
    {
        public bool Visitors;
    }
}
