namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // --bonus-cast records ordinary deals. Pick a live boss turn, then
        // let the same combat resolver draw the coupon in front of the player.
        static readonly Stop[] Coupons={
            new Stop(5010046,29,6,0,true), // 폭죽 한 통 · 머리 · 정상 배송 -3
            new Stop(5010024,27,8,1,true), // 적군 간식 · 머리 · 정상 배송 3
            new Stop(5010343,29,5,2,true), // 또 때려요? · 머리 · 정상 배송 5
            new Stop(5010543,25,2,2,true), // 무상 수리 · 머리 · 정상 배송 5
            new Stop(5010157,28,6,1,true), // 자체 폭발 · 머리 · 정상 배송 -3
            new Stop(5010067,28,5,0,true), // 직원 간식 · 머리 · 정상 배송 3
            new Stop(5010121,25,4,0,true), // 셀프 복사 · 머리 · 정상 배송 -4
            new Stop(5010200,28,1,1,true), // 반품 접수 · 머리 · 정상 배송 -5
            new Stop(5011533,28,1,1,true), // 덤으로 한 방 · 머리 · 정상 배송 -3
            new Stop(5010026,29,2,3,true), // 약 한 봉지 · 머리 · 정상 배송 3
            new Stop(5011089,25,2,2,true), // 복사본 · 머리 · 정상 배송 -5
            new Stop(5010118,25,3,1,true), // 취소 도장 · 머리 · 정상 배송 4
            new Stop(5010129,27,4,3,true), // 옆자리 뇌관 · 머리 · 정상 배송 -3
            new Stop(5010082,29,4,0,true), // 간식 나눔 · 머리 · 정상 배송 3
            new Stop(5010111,29,2,0,true), // 쌍둥이 표 · 머리 · 정상 배송 -4
            new Stop(5010954,28,2,1,true), // 대리 반품 · 머리 · 정상 배송 5
            new Stop(5010017,26,2,0,true), // 폭죽 한 통 · 작업복 · 정상 배송 -3
            new Stop(5010009,26,6,3,true), // 적군 간식 · 작업복 · 정상 배송 3
            new Stop(5010099,27,5,0,true), // 또 때려요? · 작업복 · 정상 배송 5
            new Stop(5010675,28,2,1,true), // 무상 수리 · 작업복 · 정상 배송 5
            new Stop(5010560,29,5,3,true), // 자체 폭발 · 작업복 · 정상 배송 -3
            new Stop(5010326,27,3,1,true), // 직원 간식 · 작업복 · 정상 배송 3
            new Stop(5011807,26,4,3,true), // 셀프 복사 · 작업복 · 정상 배송 5
            new Stop(5010586,29,5,2,true), // 반품 접수 · 작업복 · 정상 배송 4
            new Stop(5010128,25,5,2,true), // 덤으로 한 방 · 작업복 · 정상 배송 -3
            new Stop(5010000,28,3,3,true), // 약 한 봉지 · 작업복 · 정상 배송 3
            new Stop(5011532,26,5,0,true), // 복사본 · 작업복 · 정상 배송 5
            new Stop(5010032,26,2,1,true), // 취소 도장 · 작업복 · 정상 배송 5
            new Stop(5010008,28,2,1,true), // 옆자리 뇌관 · 작업복 · 정상 배송 -3
            new Stop(5010204,26,4,3,true), // 간식 나눔 · 작업복 · 정상 배송 3
            new Stop(5010302,26,4,3,true), // 쌍둥이 표 · 작업복 · 정상 배송 -5
            new Stop(5010745,28,5,1,true), // 대리 반품 · 작업복 · 정상 배송 5
            new Stop(5010081,29,5,1,true), // 폭죽 한 통 · 신발 · 정상 배송 -3
            new Stop(5010105,26,2,2,true), // 적군 간식 · 신발 · 정상 배송 3
            new Stop(5010021,27,4,1,true), // 또 때려요? · 신발 · 정상 배송 -5
            new Stop(5010385,26,3,1,true), // 무상 수리 · 신발 · 정상 배송 5
            new Stop(5012050,27,3,2,true), // 자체 폭발 · 신발 · 정상 배송 -3
            new Stop(5010100,25,2,0,true), // 직원 간식 · 신발 · 정상 배송 3
            new Stop(5010073,27,4,0,true), // 셀프 복사 · 신발 · 정상 배송 5
            new Stop(5011514,29,1,2,true), // 반품 접수 · 신발 · 정상 배송 5
            new Stop(5010012,27,4,1,true), // 덤으로 한 방 · 신발 · 정상 배송 -3
            new Stop(5010020,28,4,3,true), // 약 한 봉지 · 신발 · 정상 배송 3
            new Stop(5011232,25,11,1,true), // 복사본 · 신발 · 정상 배송 -5
            new Stop(5011974,25,2,0,true), // 취소 도장 · 신발 · 정상 배송 -5
            new Stop(5010072,26,2,0,true), // 옆자리 뇌관 · 신발 · 정상 배송 -3
            new Stop(5010071,25,5,1,true), // 간식 나눔 · 신발 · 정상 배송 3
            new Stop(5010494,26,1,2,true), // 쌍둥이 표 · 신발 · 정상 배송 -5
            new Stop(5011134,27,3,1,true), // 대리 반품 · 신발 · 정상 배송 4
            new Stop(5010115,25,4,2,true), // 무상 수리 · 머리 · 주소 변경 5
            new Stop(5010544,29,6,0,true), // 쌍둥이 표 · 작업복 · 품목 교환 -5
            new Stop(5010900,28,1,1,true), // 셀프 복사 · 신발 · 하나 더 -10
            new Stop(5010902,27,4,1,true), // 취소 도장 · 머리 · 도매가 -49
            new Stop(5010424,26,3,2,true), // 반품 접수 · 작업복 · 도매가 -50
            new Stop(5010379,25,4,1,true), // 무상 수리 · 신발 · 도매가 -40
            new Stop(5152381,28,3,2,true), // 또 때려요? · 머리 · 재고 정리 -68
            new Stop(5061345,28,6,2,true), // 약 한 봉지 · 머리 · 전액 환불 42
        };
        static readonly byte[] SpecialItems={3,30,38,11,23,35,2,9};
        public static int BonusStart => TandemStart+DoubleBills.Length;
        public bool Bonus => Index>=BonusStart && Index<RescueStart;
        public static int BonusItem(int item) => item<NightBonus.Count?item:SpecialItems[item-NightBonus.Count];
        public static int BonusOutcome(int item) => item<48?NightBonus.Plain:item<51?NightBonus.Exchange:
            item<54?NightBonus.Wholesale:item==54?NightBonus.Sellout:NightBonus.Refund;
    }
}
