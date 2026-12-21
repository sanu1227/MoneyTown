namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // First district, natural openers. The last four include the same
        // ice with and without a guard and both one-in-a-million outcomes.
        static readonly Stop[] RefillScenes={
            new Stop(5300234,4,1,2), // 폭죽 체리 · 기본 맛 · 4 → -6, 합동기 0
            new Stop(5307331,1,4,1), // 호출 오렌지 · 기본 맛 · 4 → 5, 합동기 1
            new Stop(5309746,1,2,3), // 방탄 밀크 · 기본 맛 · 4 → 4, 합동기 2
            new Stop(5307277,2,2,3), // 쌍화 레몬 · 기본 맛 · 4 → 8, 합동기 0
            new Stop(5301412,2,1,3), // 되쏘는 자몽 · 기본 맛 · 8 → -8, 합동기 1
            new Stop(5304542,2,2,3), // 쌍둥이 배 · 기본 맛 · 8 → 9, 합동기 1
            new Stop(5313814,4,1,0), // 찌릿 포도 · 기본 맛 · 3 → -6, 합동기 -1
            new Stop(5301676,1,2,1), // 예약 빙수 · 기본 맛 · 8 → 3, 합동기 2
            new Stop(5304629,4,1,1), // 반품 사이다 · 기본 맛 · 4 → 7, 합동기 0
            new Stop(5300271,1,1,3), // 앙코르 소다 · 기본 맛 · 4 → -4, 합동기 1
            new Stop(5300260,0,1,3), // 홀짝 수박 · 기본 맛 · 4 → -7, 합동기 0
            new Stop(5301529,4,2,2), // 우정 딸기 · 기본 맛 · 7 → 8, 합동기 1
            new Stop(5300313,3,2,3), // 살얼음 매실 · 기본 맛 · 4 → -3, 합동기 0
            new Stop(5300954,4,1,1), // 철분 자두 · 기본 맛 · 8 → -8, 합동기 2
            new Stop(5300530,0,1,0), // 풍선껌 라임 · 기본 맛 · 2 → -1, 합동기 3
            new Stop(5309897,2,2,0), // 마감 식혜 · 기본 맛 · 2 → 6, 합동기 2
            new Stop(5309598,3,4,3), // 우정 딸기 · 컵 발동 · 4 → 16, 합동기 1
            new Stop(5305188,3,4,2), // 우정 딸기 · 컵 발동 · 8 → 8, 합동기 1
            new Stop(5303089,4,1,1), // 마감 식혜 · 컵 발동 · 8 → -6, 합동기 2
            new Stop(5309757,2,1,2), // 찌릿 포도 · 컵 발동 · 4 → -8, 합동기 -1
            new Stop(5300306,1,1,2), // 찌릿 포도 · 얼음만 가득 · 2 → -1, 합동기 2
            new Stop(5300495,0,1,2), // 호출 오렌지 · 얼음만 가득 · 8 → 0, 합동기 2
            new Stop(341186685,1,3,1), // 찌릿 포도 · 공짜 분수 · 4 → 33, 합동기 4
            new Stop(37854668,0,1,2), // 철분 자두 · 배관 파열 · 4 → -80, 합동기 -5
        };
        static readonly byte[] Drinks={3,6,9,15,19,21,24,31,35,38,42,47,50,55,56,61,44,45,62,27,24,4,24,55};
        public static int DrinkStart => RescueStart+ResponderScenes.Length;
        public bool Drink => Cup || Index>=DrinkStart && Index<CharmStart;
        public static int OrderId(int item) => Drinks[item];
        public static int FlavorRoll(int item) => item<16?NightFizz.Regular:item<20?NightFizz.Lid:
            item<22?NightFizz.Ice:item==22?NightFizz.Fountain:NightFizz.Rupture;
    }
}
