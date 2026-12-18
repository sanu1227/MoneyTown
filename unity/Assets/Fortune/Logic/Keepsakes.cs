namespace Sillyeok
{
    public static class Keepsakes
    {
        public const int Count=9;
        public static readonly string[] Names={
            "첫 장사","북을 울려라","범 잡는 날","금 간 우정","범장원 주치의",
            "통 큰 실수","꼬리에 꼬리","한 끗 차이","매듭의 달인"
        };
        public static readonly string[] Clues={
            "엽전통을 꺾고 예선 통과","둥둥장군을 꺾고 준결승 통과","범장원을 꺾고 장원 등극",
            "내가 한 판에 준\n아군 피해 20 이상","내가 범장원의 체력을 회복",
            "내 곱빼기 복권으로\n아군 피해 또는 상대 회복","우리 팀 경기에서 4연쇄 달성",
            "팀 체력 10% 이하로 우승","한 판에서 내 도장 10번 발동"
        };

        public static int Earned(Frame game,int seat)
        {
            if(game==null || game.Phase!=Phase.Result || game.Players==null || seat<0 || seat>=game.Count) return 0;
            var me=game.Players[seat];
            int flags=0;
            if(game.Stage>=1) flags|=1;
            if(game.Stage>=2) flags|=2;
            if(game.Won) flags|=4;
            if(me.Friendly>=20) flags|=8;
            if(me.HealedTiger) flags|=16;
            if(me.DoubleBlunder) flags|=32;
            if(game.Best==4) flags|=64;
            if(game.Won && game.Team>0 && game.Team*10<=game.MaxTeam) flags|=128;
            if(me.Triggers>=10) flags|=256;
            return flags;
        }

        public static int Total(int flags)
        {
            int n=0;
            for(int i=0;i<Count;i++) if((flags&(1<<i))!=0) n++;
            return n;
        }
    }
}
