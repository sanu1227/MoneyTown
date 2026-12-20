namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // Reproduce with --ribbon-cast. Each row plays through the entire
        // expedition with real gifts before showing its final boss turn.
        static readonly Stop[] ParcelsWithRibbon={
            // Ultimate 1
            new Stop(2950066,27,1,0,true), // 심지 추가 · 정상 배송
            new Stop(2950348,27,1,0,true), // 촛불 케이크 · 정상 배송
            new Stop(2950502,28,1,3,true), // 불꽃놀이 연장 · 정상 배송
            new Stop(2950450,28,1,3,true), // 역화 주의 · 정상 배송
            // Ultimate 2
            new Stop(2950314,28,1,2,true), // 포탑 과열 · 정상 배송
            new Stop(2950241,29,2,3,true), // 정비 간식 · 정상 배송
            new Stop(2950521,29,3,3,true), // 두 대 출동 · 정상 배송
            new Stop(2950625,29,2,1,true), // 로봇 반란 · 정상 배송
            // Ultimate 3
            new Stop(2950162,28,1,2,true), // 불타는 펜스 · 정상 배송
            new Stop(2950837,26,4,0,true), // 쿠션 증정 · 정상 배송
            new Stop(2951171,27,2,3,true), // 이중 잠금 · 정상 배송
            new Stop(2950255,25,1,1,true), // 입구와 출구 · 정상 배송
            // Ultimate 4
            new Stop(2951335,25,3,1,true), // 화끈한 파스 · 정상 배송
            new Stop(2950768,27,3,0,true), // 생크림 처방 · 정상 배송
            new Stop(2951464,25,4,3,true), // 두 배 용량 · 정상 배송
            new Stop(2950533,28,2,0,true), // 약 봉투 바뀜 · 정상 배송
            // Ultimate 5
            new Stop(2950044,28,1,1,true), // 보복 폭죽 · 정상 배송
            new Stop(2950619,29,2,3,true), // 사과 선물 · 정상 배송
            new Stop(2950021,28,2,1,true), // 경적 두 번 · 정상 배송
            new Stop(2950143,25,2,1,true), // 후진 주차 · 정상 배송
            // Ultimate 6
            new Stop(2950200,29,2,3,true), // 필름 소각 · 정상 배송
            new Stop(2951040,29,2,3,true), // 보정 한 스푼 · 정상 배송
            new Stop(2950675,27,3,3,true), // 사진 두 장 · 정상 배송
            new Stop(2950257,29,2,2,true), // 좌우 반전 · 정상 배송
            // Ultimate 7
            new Stop(2950210,29,4,0,true), // 탄 냄새 · 정상 배송
            new Stop(2950493,26,4,2,true), // 충전 완료 · 정상 배송
            new Stop(2950221,29,3,2,true), // 앰프 합선 · 정상 배송
            new Stop(2950203,26,2,0,true), // 극이 반대 · 정상 배송
            // Ultimate 8
            new Stop(2950357,29,2,3,true), // 속달 폭탄 · 정상 배송
            new Stop(2950444,27,2,2,true), // 아침 배달 · 정상 배송
            new Stop(2950377,28,1,1,true), // 오늘 두 건 · 정상 배송
            new Stop(2951283,25,1,0,true), // 수취인 불명 · 정상 배송
            // Ultimate 9
            new Stop(2950083,27,2,3,true), // 영수증 소각 · 정상 배송
            new Stop(2950415,28,2,0,true), // 위로금 · 정상 배송
            new Stop(2951030,29,1,3,true), // 할인 중복 · 정상 배송
            new Stop(2950333,29,1,1,true), // 결제 취소 · 정상 배송
            // Ultimate 10
            new Stop(2950256,28,1,2,true), // 무대 특수 효과 · 정상 배송
            new Stop(2950882,28,1,1,true), // 축하 케이크 · 정상 배송
            new Stop(2950067,29,1,2,true), // 볼륨 최대로 · 정상 배송
            new Stop(2951369,26,1,0,true), // 거꾸로 재생 · 정상 배송
            // Ultimate 11
            new Stop(2951247,25,1,1,true), // 꽝도 꽝 · 정상 배송
            new Stop(2950249,26,5,2,true), // 참가상 · 정상 배송
            new Stop(2950003,29,2,1,true), // 판돈 두 배 · 정상 배송
            new Stop(2950092,29,2,3,true), // 앞면의 뒷면 · 정상 배송
            // Ultimate 12
            new Stop(2950844,29,1,0,true), // 우정 테스트 · 정상 배송
            new Stop(2950356,29,4,0,true), // 간식 당번 · 정상 배송
            new Stop(2950187,25,2,3,true), // 단체 함성 · 정상 배송
            new Stop(2950236,29,1,2,true), // 서로 바꿔 · 정상 배송
            // Ultimate 13
            new Stop(2951315,26,3,1,true), // 해동 버튼 · 정상 배송
            new Stop(2951078,27,2,2,true), // 아이스크림 · 정상 배송
            new Stop(2950304,25,1,1,true), // 추가 눈보라 · 정상 배송
            new Stop(2950111,27,4,2,true), // 냉장고 뒷면 · 정상 배송
            // Ultimate 14
            new Stop(2950956,28,2,3,true), // 쇳가루 불꽃 · 정상 배송
            new Stop(2951104,27,3,3,true), // 붙이는 밴드 · 정상 배송
            new Stop(2950327,29,2,2,true), // 스피커 자석 · 정상 배송
            new Stop(2950312,26,1,2,true), // 밀고 당기기 · 정상 배송
            // Ultimate 15
            new Stop(2950025,29,2,1,true), // 불붙은 풍선 · 정상 배송
            new Stop(2950638,27,2,3,true), // 구름 한 입 · 정상 배송
            new Stop(2950271,28,2,0,true), // 공기 주입 · 정상 배송
            new Stop(2950002,25,2,1,true), // 역풍 주의 · 정상 배송
            // Ultimate 16
            new Stop(2950561,29,2,3,true), // 불맛 추가 · 정상 배송
            new Stop(2950987,29,1,1,true), // 휘핑 추가 · 정상 배송
            new Stop(2950544,29,1,1,true), // 곱빼기 · 정상 배송
            new Stop(2950103,27,2,0,true), // 옆 테이블 주문 · 정상 배송
            // Same pair, four delivery outcomes
            new Stop(2951096,29,3,3,true), // 간식 당번 · 정상 배송
            new Stop(2950755,25,1,1,true), // 간식 당번 · 반대로 붙임
            new Stop(3773966,29,2,2,true), // 간식 당번 · 유급 휴가
            new Stop(3312223,28,2,3,true), // 간식 당번 · 주말 출근
        };
        public static int RibbonStart => MaskStart+Costumes.Length;
        public bool Ribbon => Index>=RibbonStart && Index<TransferStart;
        public const int Friendship=11;
        public static int RibbonId(int entry) => entry<NightRibbon.Count?entry:
            Friendship*NightRibbon.Colors+NightWork.Department(Friendship);
        public static int RibbonResult(int entry) => entry<NightRibbon.Count?NightRibbon.Straight:entry-NightRibbon.Count;
    }
}
