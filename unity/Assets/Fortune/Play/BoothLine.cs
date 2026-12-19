namespace Sillyeok
{
    // Role and situation select a Korean line. Do not retain nicknames,
    // add dialogue to a room report, or touch the random draw.
    internal readonly struct BoothLine
    {
        // Seat, or -1 for the attendant in this venue.
        public readonly int Speaker;
        public readonly string Text;

        BoothLine(int seat,string text) { Speaker=seat; Text=text; }

        // Rows are the hitter, columns the one who got hit. A player
        // hitting themselves gets a separate line on the diagonal.
        static readonly string[,] Friend={
            { "내가 친 거 맞아?", "귀가 아직 울려!", "통 찌그러졌어!", "망치 좀 내려놔." },
            { "그거 쇠로 됐냐?", "내 귀가 더 아파.", "통 옆에선 치지 마.", "내가 북이야?" },
            { "딱딱한 게 섞였어!", "귀에 팝콘 꼈어.", "내가 다 뒤집어썼네.", "날개에 버터 묻었어." },
            { "발톱 좀 깎아.", "나 방금 날았어!", "내 꼭지 밟았어!", "내 발이네." }
        };
        static readonly string[] Defense={
            "좋아. 손목은 풀렸네.", "방금 건 박자 센 거야.", "팝콘은 안 쏟았지?", "친구야, 숙였어야지."
        };

        // Stage, then the hero who handed the rival a sweet.
        static readonly string[,] Gift={
            { "환불 버튼인데?", "그건 내 간식이야!", "표까지 먹진 마.", "입구가 거기였어?" },
            { "시동 걸어 줬네.", "신청곡은 아닌데!", "추가 요금은 빼 줘.", "또 타긴 싫은데." },
            { "야, 솜이 더 찼어.", "한 입만 먹으랬지!", "사탕값은 따로야.", "먹었으면 따라와." }
        };
        static readonly string[] Thanks={ "환불은 안 돼요.", "한 곡 더 틀까요?", "나 더 있어도 돼?" };
        static readonly string[] TwoGifts={ "두 분 다 단골이시네.", "둘 다 내 팬이야?", "둘 다 우리 집 올래?" };
        static readonly string[] Both={ "둘이서 나 하나를?", "양쪽 귀가 다 울려.", "둘 다 벌금 한 장.", "사과도 둘이 해." };
        static readonly string[] Caught={ "셋에 놓는다며!", "우리 둘이 한 팀 맞지?", "나도 한패야!", "같이 뛴다며!" };

        static readonly string[] Capsule={ "가져도 돼?", "내가 왜 열었을까.", "이게 경품이야?!" };
        static readonly string[] Return={ "서비스 고마워요!", "어, 이제 퉁이네." };
        static readonly string[] Seal={ "반사가 왜 이쪽으로?", "어디서 탄내 안 나?" };

        public static BoothLine Read(Frame s,HitBeat beat)
        {
            if(!beat.Landed || !beat.Hit.Blunder) return default;
            var h=beat.Hit;
            int hero=s.Players[h.From].Hero;
            if(h.Cause==Technique.Pouch)
                return new BoothLine(h.To,Capsule[h.To<0?0:h.To==h.From?1:2]);
            if(h.Cause==Technique.Payback)
                return h.To<0?new BoothLine(-1,Return[0]):new BoothLine(h.From,Return[1]);
            if(h.Cause==0 || h.Cause==2)
                return new BoothLine(h.To,Seal[h.Cause==0?0:1]);
            if(h.To<0) {
                if(h.Partner>=0) return new BoothLine(-1,TwoGifts[s.Stage]);
                // Only fields saved in a single highlight. Late join, pause
                // and rewind all produce the same line as the original hit.
                int variant=(h.Root+h.Order+hero)&3;
                if(variant==0) return new BoothLine(-1,Thanks[s.Stage]);
                return new BoothLine(h.From,variant==1?Roster.Blunders[hero]:Gift[s.Stage,hero]);
            }
            int victim=s.Players[h.To].Hero;
            if(h.Partner>=0)
                return new BoothLine(h.To,h.To==h.Partner || h.To==h.From?Caught[victim]:Both[victim]);
            if(h.From!=h.To && ((h.Root+hero)&3)==0) return new BoothLine(h.From,Defense[hero]);
            return new BoothLine(h.To,Friend[hero,victim]);
        }
    }
}
