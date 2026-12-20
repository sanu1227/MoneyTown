namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // Real 5th district openings, including both one-in-100,000 results.
        // Names on the listing are checked against the full replay on all seats.
        static readonly Stop[] ResponderScenes={
            new Stop(5101399,24,2,3), // 사과 폭죽 · 1 → -4
            new Stop(5102375,20,1,1), // 접착 오리 · -4 → 4
            new Stop(5105412,22,4,0), // 현장 단속 · -3 → -6
            new Stop(5101893,23,1,2), // 메뉴판 파스 · -3 → 5
            new Stop(5100871,21,2,2), // 견인 범퍼 · -4 → -8
            new Stop(5104120,20,2,1), // 삭제 요청 · -3 → 3
            new Stop(5100977,22,1,1), // 누전 차단 · -4 → -2
            new Stop(5102338,23,3,2), // 주인 찾아요 · -3 → 3
            new Stop(5100059,24,2,0), // 이중 환급 · -8 → 12
            new Stop(5101809,24,2,2), // 관객 몰이 · -2 → -8
            new Stop(5101913,23,1,1), // 홀짝 보험 · -2 → 7
            new Stop(5101143,23,1,3), // 품앗이 · -3 → 8
            new Stop(5101317,22,6,2), // 냉각 팩 · -3 → 5
            new Stop(5103515,20,2,2), // 반송 자석 · 4 → 6
            new Stop(5100389,24,2,0), // 안전 쿠션 · -4 → 6
            new Stop(5102181,21,4,1), // 맵기 조절 · 1 → -6
            new Stop(5101523,23,1,1), // 긴급 축포 · -2 → -8
            new Stop(5101715,20,1,3), // 구급차 출동 · -4 → 12
            new Stop(5104021,21,4,0), // 장면 되감기 · -4 → 16
            new Stop(5100083,23,1,3), // 착불 반송 · -2 → -8
            new Stop(5102971,21,1,1), // 사고 재방송 · -8 → -12
            new Stop(5106302,22,1,0), // 사고 재방송 · 2 → 4
            new Stop(17317975,20,2,1), // 산재 승인 · -2 → 19
            new Stop(6663900,20,1,1), // 자비 부담 · -1 → -79
        };
        static readonly byte[] Uniforms={2,4,10,12,19,23,27,31,32,38,40,44,51,55,59,62,28,21,58,27,15,35,60,17};
        static readonly byte[] Callers={1,0,1,0,3,3,2,0,1,0,0,2,3,0,3,0,3,1,3,1,2,1,3,3};
        public static int RescueStart => BonusStart+Coupons.Length;
        public bool Rescue => Index>=RescueStart && Index<DrinkStart;
        public static int Uniform(int item) => Uniforms[item];
        public static int Caller(int item) => Callers[item];
        public static int Response(int item) => item<16?NightRescue.Regular:item<20?NightRescue.Weapon:
            item<22?NightRescue.Again:item==22?NightRescue.Approved:NightRescue.Deducted;
    }
}
