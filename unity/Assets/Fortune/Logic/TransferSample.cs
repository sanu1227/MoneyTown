namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // --transfer-cast. The character, deck and ticket all come from
        // the original run. Stop names use the 0-based passenger index.
        static readonly Stop[] LastTrams={
            new Stop(4070044,26,6,2,true), // 첫 스킬 5
            new Stop(4142786,26,4,0,true), // 둘째 스킬 5
            new Stop(4070087,26,6,1,true), // 두 장 동승 4
            new Stop(4070050,29,5,3,true), // 친구 새치기 -4
            new Stop(4241046,28,4,3,true), // 적 강제 하차 -40
            new Stop(4192713,27,5,1,true), // 내가 내렸네 -39
        };
        public static int TransferStart => RibbonStart+ParcelsWithRibbon.Length;
        public bool Transfer => Index>=TransferStart && Index<TandemStart;
    }
}
