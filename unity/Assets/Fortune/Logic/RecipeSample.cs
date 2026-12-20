namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // Reproduce with --recipe-cast 65000. Each entry names an actual
        // practice seed, zone, turn and employee. Nothing replaces the roll.
        static readonly Stop[] Orders={
            new Stop(1560723,10,8,0), // 수취인 폭발
            new Stop(1560817,24,4,1), // 도화선 잇기
            new Stop(1561462,29,2,2), // 돌려 차기
            new Stop(1560087,14,9,3), // 오리 청소반
            new Stop(1560569,16,11,3), // 점장 대행
            new Stop(1560046,13,9,1), // 줄 서세요
            new Stop(1560149,16,7,2), // 보관증 분실
            new Stop(1560045,12,4,3), // 두 줄 안전띠
            new Stop(1560112,19,7,0), // 비상 탈출구
            new Stop(1560714,21,5,1), // 주소지 두 곳
            new Stop(1562454,21,5,1), // 반 알씩
            new Stop(1561310,17,2,3), // 복약 설명서
            new Stop(1563210,17,7,0), // 보복 운전
            new Stop(1562930,17,5,1), // 범퍼 녹화본
            new Stop(1560627,14,5,2), // 후진 경고음
            new Stop(1561763,10,8,3), // 점장 대역
            new Stop(1560175,22,2,0), // 증명사진 두 장
            new Stop(1561008,15,3,1), // 사진사 교대
            new Stop(1561189,16,9,2), // 번개 환승
            new Stop(1560811,18,6,3), // 접지 불량
            new Stop(1561806,13,12,0), // 피뢰침 택배
            new Stop(1560400,27,8,1), // 선불 할부
            new Stop(1560686,13,5,2), // 픽업 마감
            new Stop(1560149,16,7,3), // 내일 도착
            new Stop(1560079,26,6,0), // 이중 환불
            new Stop(1560688,15,6,1), // 위로 쿠폰
            new Stop(1560055,22,6,2), // 거스름돈 폭탄
            new Stop(1560086,13,3,3), // 관객 난입
            new Stop(1560281,28,5,0), // 앞줄 독점
            new Stop(1561905,12,12,0), // 앵콜 떼창
            new Stop(1560346,13,6,2), // 세 번 긁기
            new Stop(1560166,13,8,3), // 꽝 없는 추첨
            new Stop(1560886,13,12,0), // 동전 세우기
            new Stop(1560289,16,6,1), // 공동 명의
            new Stop(1560361,28,7,2), // 친구 몰아주기
            new Stop(1562391,18,4,0), // 보상 사탕
            new Stop(1560038,25,7,0), // 빙판 직배송
            new Stop(1560622,29,11,1), // 냉동실 이사
            new Stop(1560682,29,7,2), // 얼음 깨기
            new Stop(1560047,14,3,3), // 극성 오류
            new Stop(1560108,15,6,0), // 고철 회수
            new Stop(1560783,10,11,1), // 견인료 청구
            new Stop(1561651,18,5,2), // 자유 이용권
            new Stop(1563692,19,13,3), // 바람 몰아주기
            new Stop(1563374,21,2,0), // 무임승차
            new Stop(1560334,21,5,1), // 단짠 반반
            new Stop(1561205,12,13,2), // 설탕 코팅
            new Stop(1560071,18,8,3), // 주방장 특선
            new Stop(1565543,28,3,0,true), // 동전 세우기 · 적
            new Stop(1571348,28,5,2,true), // 동전 세우기 · 나
            new Stop(1567464,25,2,2,true), // 세 번 긁기 · 적
            new Stop(1565958,25,6,2,true), // 세 번 긁기 · 나
            new Stop(1565170,26,3,1,true), // 복약 설명서 · 적
            new Stop(1568844,29,1,2,true), // 복약 설명서 · 팀
        };
        public static int MenuStart => HabitStart+Habits.Length;
        public bool Menu => Index>=MenuStart && Index<MaskStart;
        public static int Dish(int item) => item<NightRecipe.Count?item:item<50?32:item<52?30:11;
        public Impact MenuHit {
            get {
                if(!Menu) return null;
                var hits=State.Hits;
                int drawn=NightRecipe.Start+Dish(Index-MenuStart)+1;
                for(int i=hits.Count-1;i>=0;i--) {
                    var h=hits[i];
                    if(h.Drawn==drawn && h.From==Employee) return h;
                }
                return null;
            }
        }
    }
}
