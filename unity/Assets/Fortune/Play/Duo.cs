namespace Sillyeok
{
    // A pair is identified by its two costumes. Seat order, nickname and the
    // draw are deliberately absent, including when we play an old highlight.
    internal static class Duo
    {
        public const int MalletBeat=0, PopSmash=1, AirHammer=2, PopBeat=3, AirBeat=4, PopGale=5, Count=6;

        static readonly string[] names={
            "쾅 하면 짠", "팝콘 대폭발", "로켓 망치", "팝콘 리듬", "에어 탬버린", "팝콘 돌풍"
        };
        static readonly string[] calls=System.Array.ConvertAll(names,n=>"합동  ·  "+n);

        public static int Find(int a,int b)
        {
            if((uint)a>=4 || (uint)b>=4) return -1;
            switch((1<<a)|(1<<b)) {
                case 3: return MalletBeat;
                case 5: return PopSmash;
                case 9: return AirHammer;
                case 6: return PopBeat;
                case 10: return AirBeat;
                case 12: return PopGale;
                default: return -1;
            }
        }
        public static string Name(int id) => (uint)id<Count?names[id]:Technique.Name(Technique.Duet);
        public static string Call(int id) => (uint)id<Count?calls[id]:Technique.Name(Technique.Duet);
    }
}
