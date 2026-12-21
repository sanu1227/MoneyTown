namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // Natural routes. The first 25 cover each pendant, followed by
        // the two directions of reversal, refund and both pairs of tails.
        static readonly Stop[] CharmScenes={
            new Stop(5400000,7,5,3,true), // 솜사탕 · 정방향 · 4 → 5
            new Stop(5401801,5,1,0,true), // 세 칸 슬롯 · 정방향 · 4 → -6
            new Stop(5403602,8,5,0,true), // 공룡 태엽 · 정방향 · 4 → -6
            new Stop(5400128,7,3,0,true), // 목마 안장 · 정방향 · 1 → 7
            new Stop(5400129,7,5,0,true), // 말굽 자석 · 정방향 · 4 → -8
            new Stop(5403455,10,6,1,true), // 오리 튜브 · 정방향 · 3 → 9
            new Stop(5400131,14,3,1,true), // 심해 코일 · 정방향 · 4 → -4
            new Stop(5402432,11,1,0,true), // 선장 금화 · 정방향 · 4 → 5
            new Stop(5400658,13,4,0,true), // 고래 빙수 · 정방향 · 4 → 8
            new Stop(5400084,14,2,1,true), // 상어 지느러미 · 정방향 · 2 → -8
            new Stop(5401710,19,1,2,true), // 팝콘 뚜껑 · 정방향 · 3 → -12
            new Stop(5400611,16,3,0,true), // 서랍 열쇠 · 정방향 · 4 → 5
            new Stop(5403237,19,3,0,true), // 환불 도장 · 정방향 · 5 → 7
            new Stop(5400038,19,3,2,true), // 택배 상자 · 정방향 · 6 → -7
            new Stop(5405214,19,3,2,true), // 양념 집게 · 정방향 · 6 → -6
            new Stop(5405565,24,4,2,true), // 대역 거울 · 정방향 · 4 → -4
            new Stop(5400741,23,3,2,true), // 13호 방문 · 정방향 · 4 → -4
            new Stop(5403617,22,2,0,true), // 감독 슬레이트 · 정방향 · 4 → 8
            new Stop(5400118,21,3,3,true), // 뻐꾸기 시계 · 정방향 · 2 → -4
            new Stop(5400594,24,4,2,true), // 급속 얼음 · 정방향 · 4 → -5
            new Stop(5400020,29,4,2,true), // 짝짝이 조명 · 정방향 · 1 → -5
            new Stop(5402496,27,4,3,true), // 폭죽 심지 · 정방향 · 5 → -10
            new Stop(5401847,25,4,1,true), // 중계 카메라 · 정방향 · 5 → -5
            new Stop(5405398,25,7,1,true), // 앵콜 마이크 · 정방향 · 5 → 7
            new Stop(5402049,27,3,0,true), // 고무 날개 · 정방향 · 5 → -6
            new Stop(5404085,18,3,3,true), // 팝콘 뚜껑 · 뒤집힘 · 4 → 12
            new Stop(5409880,10,6,0,true), // 오리 튜브 · 뒤집힘 · 4 → -8
            new Stop(5403330,13,2,0,true), // 오리 튜브 · 할증 환불 · 6 → 6
            new Stop(5408755,13,12,1,true), // 오리 튜브 · 본체 등장 · 6 → -18
            new Stop(5403409,10,1,1,true), // 상어 지느러미 · 본체 등장 · 4 → -12
            new Stop(26617690,5,3,3,true), // 세 칸 슬롯 · 보스 퇴근 · 4 → -32
            new Stop(14307370,8,5,0,true), // 세 칸 슬롯 · 전원 야근 · 4 → -34
        };
        static readonly byte[] Pendants={0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,10,5,5,5,9,1,1};
        static readonly byte[] Rings={0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,0,1,2,3,4,5,6,7,8,10,5,5,10,6,4,1};
        static readonly byte[] CharmFaces={0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,1,2,3,3,4,5};
        const string PreviousWins="11111111111111111111111111111010";
        public static int CharmStart => DrinkStart+RefillScenes.Length;
        public bool Charm => Index>=CharmStart && Index<DodgeStart;
        public static int Pendant(int item) => Pendants[item];
        public static int Clasp(int item) => Rings[item];
        public static int CharmFace(int item) => CharmFaces[item];
        public static bool WonCharm(int item) => PreviousWins[item]=='1';
    }
}
