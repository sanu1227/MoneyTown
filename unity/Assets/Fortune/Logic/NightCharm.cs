using System;
using System.Globalization;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Every district except the last leaves one mascot behind. The employee
    // who actually paid the next boss's surcharge supplies the clasp.
    public static class NightCharm
    {
        public const string Title="보스 키링";
        public const int Start=NightFizz.End+1, Count=25, End=Start+Count-1, Rings=16;
        public const int Faces=10000000, Windup=26, MaxFee=8;
        public const int Forward=0, Reverse=1, Refund=2, Giant=3, Dismiss=4, Overtime=5;
        public static readonly int[] Win={7000000,2000000,990000,9998,1,1};
        public static readonly int[] Loss={5000000,4000000,990000,9998,1,1};
        public static readonly string[] FacesText={"정방향","뒤집힘","할증 환불","본체 등장","보스 퇴근","전원 야근"};
        public static readonly string[] Rules={
            "소품 효과 그대로","회복과 피해 반전","받은 할증만큼 회복",
            "전 보스에게 이겼으면 적, 졌으면 내게 피해 X×3","적에게 피해 99","내게 피해 99"
        };
        public static readonly string[] Names={
            "솜사탕","세 칸 슬롯","공룡 태엽","목마 안장","말굽 자석",
            "오리 튜브","심해 코일","선장 금화","고래 빙수","상어 지느러미",
            "팝콘 뚜껑","서랍 열쇠","환불 도장","택배 상자","양념 집게",
            "대역 거울","13호 방문","감독 슬레이트","뻐꾸기 시계","급속 얼음",
            "짝짝이 조명","폭죽 심지","중계 카메라","앵콜 마이크","고무 날개"
        };
        public static readonly string[] Effects={
            "나 회복 X+1","홀수 턴 적 피해 6, 짝수 턴 나 회복 3","적 피해 턴×2, 최대 6",
            "적 피해 4 → 나 회복 4 → 다음 동료 회복 4 순환","적 피해 X+2",
            "다음 동료 회복 9−X","적 피해 X, 최소 3","나 회복 인원+1",
            "다음 동료 회복 2×X","적 피해 2×인원",
            "적 피해 2×X, 최대 6","홀수 턴 나 회복 5, 짝수 턴 적 피해 5","나 회복 X+2",
            "세 번째 턴마다 적 피해 7, 나머지 다음 동료 회복 2","적 피해 X, 짝수 턴엔 2 추가",
            "적 피해 X","홀수 X면 나 회복 4, 짝수 X면 적 피해 4","다음 동료 회복 인원+X",
            "세 턴마다 적 피해 1, 2, 4 순환","적 피해 인원+1",
            "첫 턴 나 회복 6, 그 뒤 적 피해 3","적 피해 턴+X, 최대 7","적 피해 X의 절반 올림+2",
            "다음 동료 회복 턴+2, 최대 7","적 피해 3, X가 4 이상이면 6"
        };
        public static readonly string[] Engravings={
            "적에게 불씨","다음 내 차례에 포탑","내 방어막 +2","회복이면 3 추가",
            "피해면 2 추가","같은 효과 최대 3 추가","적에게 전하","적에게 피해 2 예약",
            "뒤집히면 나 회복 X","합동기 +2","홀수 턴 위력 두 배","다음 동료 방어막 +3",
            "적에게 서리","적에게 자석","적에게 풍선 하나","내게 설탕"
        };
        public static bool Is(int code) => code>=Start && code<=End;
        public static int Art(int zone) => zone*4+3;
        public static int Ring(NightKit k) => k.Items[4]<0?-1:k.Items[4]/C.PerFamily;
        public static string Rate(bool won,int result) =>
            ((won?Win:Loss)[result]/100000m).ToString("0.#####",CultureInfo.InvariantCulture)+"%";
        public static int Draw(int face,bool won)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            var weights=won?Win:Loss;
            for(int i=0;i<weights.Length;i++) {
                if(face<weights[i]) return i;
                face-=weights[i];
            }
            throw new InvalidOperationException();
        }

        public static void Cast(int zone,int ring,int result,bool won,int owner,int seats,int turn,int paid,
            out int to,out int raw)
        {
            if((uint)zone>=Count || (uint)ring>=Rings || (uint)result>=Win.Length ||
                seats<2 || seats>4 || (uint)owner>=seats || turn<1 || paid<1 || paid>20*seats)
                throw new ArgumentOutOfRangeException();
            int x=Math.Min(MaxFee,paid),next=(owner+1)%seats;
            to=owner;
            if(result==Refund) { raw=paid; return; }
            if(result==Giant) { if(won) to=-1; raw=-3*x; return; }
            if(result>=Dismiss) { if(result==Dismiss) to=-1; raw=-99; return; }
            bool odd=(turn&1)!=0;
            int cycle=(turn-1)%3;
            int t=Math.Min(turn,7);
            to=-1;
            switch(zone) {
                case 0: to=owner; raw=x+1; break;
                case 1: if(!odd) to=owner; raw=odd?-6:3; break;
                case 2: raw=-Math.Min(6,t*2); break;
                case 3: to=cycle==0?-1:cycle==1?owner:next; raw=cycle==0?-4:4; break;
                case 4: raw=-x-2; break;
                case 5: to=next; raw=9-x; break;
                case 6: raw=-Math.Max(3,x); break;
                case 7: to=owner; raw=seats+1; break;
                case 8: to=next; raw=2*x; break;
                case 9: raw=-2*seats; break;
                case 10: raw=-Math.Min(6,2*x); break;
                case 11: if(odd) to=owner; raw=odd?5:-5; break;
                case 12: to=owner; raw=x+2; break;
                case 13: if(cycle!=2) to=next; raw=cycle==2?-7:2; break;
                case 14: raw=-x-(odd?0:2); break;
                case 15: raw=-x; break;
                case 16: if((x&1)!=0) to=owner; raw=to<0?-4:4; break;
                case 17: to=next; raw=seats+x; break;
                case 18: raw=-(1<<cycle); break;
                case 19: raw=-seats-1; break;
                case 20: if(turn==1) to=owner; raw=turn==1?6:-3; break;
                case 21: raw=-Math.Min(7,t+x); break;
                case 22: raw=-(x+1)/2-2; break;
                case 23: to=next; raw=Math.Min(7,t+2); break;
                default: raw=x>=4?-6:-3; break;
            }
            if(result==Reverse) raw=-raw;
            if(ring==3 && raw>0) raw+=3;
            else if(ring==4 && raw<0) raw-=2;
            else if(ring==5) raw+=Math.Sign(raw)*Math.Min(3,Math.Abs(raw));
            else if(ring==8 && result==Reverse) { to=owner; raw=x; }
            else if(ring==10 && odd) raw*=2;
        }
    }
}
