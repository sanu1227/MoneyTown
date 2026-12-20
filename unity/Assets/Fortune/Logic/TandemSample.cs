namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // --tandem-cast uses the same streets, traits and rolls as practice.
        static readonly Stop[] DoubleBills={
            new Stop(4714985,15,3,3), // 쌍발 폭죽 · 대본대로 -11
            new Stop(4715807,12,8,3), // 적진 왕진 · 대본대로 10
            new Stop(4716485,15,5,2), // 불꽃 앙코르 · 대본대로 -13
            new Stop(4716135,15,4,2), // 포탄 특송 · 대본대로 -9
            new Stop(4714619,24,4,0), // 우정 테스트 · 대본대로 -10
            new Stop(4716719,24,3,2), // 둘이서 양호실 · 대본대로 16
            new Stop(4716562,17,7,3), // 관객 한 명 · 대본대로 18
            new Stop(4714981,11,3,2), // 옆자리 퀵 · 대본대로 12
            new Stop(4714048,28,3,2), // 박수 대신 폭탄 · 대본대로 -9
            new Stop(4714403,8,5,2), // 순회 진료 · 대본대로 16
            new Stop(4715467,22,4,1), // 더블 캐스팅 · 대본대로 24
            new Stop(4715036,16,3,1), // 찾아가는 공연 · 대본대로 -9
            new Stop(4714322,27,4,3), // 반송 대포 · 대본대로 -11
            new Stop(4716262,17,2,3), // 수상한 문병 · 대본대로 19
            new Stop(4715278,8,5,3), // 복불복 콘서트 · 대본대로 24
            new Stop(4716363,18,4,2), // 주소 불명 · 대본대로 -8
            new Stop(4714424,29,3,2), // 더블 캐스팅 · 반대로 24
            new Stop(4714363,18,3,2), // 수상한 문병 · 반대로 -11
            new Stop(4716396,26,7,1), // 수상한 문병 · 두 배 24
            new Stop(4716496,26,3,0), // 복불복 콘서트 · 두 배 -26
            new Stop(4714086,16,8,0), // 우정 테스트 · 배역 교환 8
            new Stop(4715437,17,5,1), // 찾아가는 공연 · 배역 교환 -11
            new Stop(4802078,8,6,1), // 수상한 문병 · 회장님 카드 29
            new Stop(4805663,8,4,2), // 수상한 문병 · 진짜 대포 -61
        };
        static readonly byte[] Partners={2,0,0,3,3,1,1,0,3,1,2,3,2,2,2,0,1,0,2,2,3,2,0,3};
        public static int SceneMate(int item) => Partners[item];
        static readonly int[] GuestCombos={10,13,13,14,4,11,13,13};
        public static int TandemStart => TransferStart+LastTrams.Length;
        public bool Tandem => Index>=TandemStart && Index<BonusStart;
        public static int ScenePair(int item) => item<16?item:GuestCombos[item-16];
        public static int SceneEffect(int item) => item<16?0:item<22?1+(item-16)/2:item-18;
    }
}
