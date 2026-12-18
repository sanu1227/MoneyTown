using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Moment film;
        Frame review;
        float filmStart;
        static readonly string[] AwardLines={
            "상대가 아직도 신발 자국을 세고 있대.",
            "환자분, 다음 경기도 예약해 드릴까요?",
            "우리끼리 싸운 점수도 쳐 주는 거지?",
            "오늘 치료비는 전부 외상입니다.",
            "한 장 더 찍으면 국밥이 공짜래!"
        };

        void PlayFilm(int stage)
        {
            if(game==null || game.Phase!=Phase.Result || stage<0 || stage>=game.Moments.Count) return;
            film=game.Moments[stage];
            review=film.View(game.Players);
            filmStart=Clock;
            focus=0;
            lastSwing=lastShot=-1;
            ClearChoices(options);
        }

        void DrawFilm()
        {
            // The network updates the result normally. Only drawing uses a separate replay clock.
            float seconds=film.Hits.Count==1?2.3f:film.Hits.Count*1.35f;
            float progress=Mathf.Clamp01((Clock-filmStart)/seconds);
            float at=review.Since+Mathf.Lerp(HitBeat.LiveFinish,Frame.ReplayTicks-.01f,progress);
            screenView=review;
            try { Arena(at); }
            finally { screenView=null; }
            ui.Box(0,807,1600,6,Indigo);
            ui.Box(0,807,1600*progress,6,Sun);
            if(progress>=1) ui.Words("재생 끝",1086,825,184,54,22,Milk);
        }

        void Results()
        {
            var s=game;
            string trophy=s.Award(out int winner);
            int hero=s.Players[winner].Hero;
            bool waiting=network && room.Seats[me].Ready;
            ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.83f);
            ui.Box(0,0,1600,8,s.Won?Sun:Chili);
            ui.Badge(62,36,245,66,s.Won?Sun:Chili);
            ui.Words(s.Won?"장원 등극!":Roster.Rounds[s.Stage]+" 탈락",67,35,231,63,32,s.Won?Ink:White);
            ui.Words(s.Won?"잠깐, 전부 왼발이잖아!":"참가상은 신발 끈 한 가닥",337,23,665,86,53,White,TextAnchor.MiddleLeft,2);
            ui.Words(s.Won?"까랑   “오른발은 다음 장날!”":"까랑   “잠깐! 그거 당기면 다 풀려!”",
                72,110,777,47,28,Milk,TextAnchor.MiddleLeft,lettering:lettering);
            ui.Words("추첨 "+s.BasicCount+"번     /     최고 "+s.Best+"연쇄     /     남은 체력 "+s.Team,
                654,103,656,52,24,Aqua,TextAnchor.MiddleRight);
            ui.Art("Broadcast",0,1365,-12,203,183);

            // The patch on the left and the matching number on the right refer to the same record.
            ui.Box(58,176,481,380,Ink,18);
            ui.Box(58,168,477,378,Colors[hero],18);
            ui.Box(66,176,461,362,Milk,16);
            ui.Oval(296,377,231,34,Ink,0,.22f);
            ui.Actor(Roster.Art[hero],s.Won?2:3,288,388,231);
            ui.Badge(75,182,157,46,Ink);
            ui.Words("오늘의 선수",80,181,144,44,19,Sun);
            ui.Words(NameOf(winner),98,385,394,54,31,Ink);
            ui.Words(trophy,93,438,403,43,24,Indigo);
            string quote=s.Prize<0?"가만히 있었는데요?":AwardLines[s.Prize];
            ui.Words("“"+quote+"”",80,480,428,43,22,Ink,lettering:lettering);

            ui.Box(562,168,979,380,Ink,16,.97f);
            ui.Words("선수",608,186,210,47,22,Slate,TextAnchor.MiddleLeft);
            for(int j=0;j<5;j++) ui.Words(Roster.Stats[j],845+j*129,186,122,47,21,s.Prize==j?Sun:Slate);
            ui.Box(605,242,887,2,Indigo);
            float row=278f/s.Count;
            for(int i=0;i<s.Count;i++) {
                var p=s.Players[i];
                float y=250+i*row+(row-58)*.5f;
                if(i==winner) ui.Box(594,y,907,58,Indigo,10);
                ui.Box(607,y+10,8,38,Colors[p.Hero]);
                ui.Words((me==i?"나  ":"")+NameOf(i),630,y,209,56,24,me==i?Sun:White,TextAnchor.MiddleLeft);
                for(int j=0;j<5;j++) {
                    int value=p.Stat(j),color=value==0?Slate:j==2?0xff95a3:j==3?Aqua:White;
                    float x=845+j*129;
                    if(s.Prize==j && i==winner) { ui.Box(x+12,y+6,98,46,Sun,10); color=Ink; }
                    ui.Words(value.ToString(),x,y,122,55,25,color);
                }
            }

            Button("again",network?(waiting?"준비 취소":"재경기 준비"):"다시 한판",923,775,335,80,Sun,31);
            Button("exit",Hosting?ExitLabel:"처음으로",1276,775,243,80,White,27);
            Button("album",AlbumTitle,network?70:360,775,294,80,fresh!=0?Aqua:Milk,25);
            if(network) {
                int ready=0,online=0;
                foreach(var seat in room.Seats) if(seat.Online) { online++; if(seat.Ready) ready++; }
                ui.Words("재경기 준비  "+ready+" / "+online+"    ·    모두 준비하면 출발!",393,775,510,80,23,Milk,TextAnchor.MiddleLeft);
            } else {
                Button("redraft","선수 바꾸기",70,775,269,80,Milk,25);
                ui.Words("1~3   명장면 보기",684,777,224,74,22,Slate,TextAnchor.MiddleLeft);
            }
            if(HasCard) {
                int lines=new BingoView(s.Bingo).Total;
                Button("bingo","B    "+BingoTitle(lines),1031,31,302,68,lines>0?Sun:Milk,24);
            }
            for(int i=0;i<s.Moments.Count;i++) FilmCard(s.Moments[i],i);
        }

        void FilmCard(Moment clip,int index)
        {
            float x=64+index*498;
            bool hot=Area("film"+index,x,579,478,151);
            float y=hot?573:579;
            var hit=clip.Headline;
            int shade=hit.From<0?Sun:Colors[game.Players[hit.From].Hero];
            ui.Box(x+3,y+7,478,152,Ink,15);
            ui.Box(x,y,478,152,hot?Aqua:Milk,15);
            ui.Box(x+5,y+5,468,142,Ink,13);
            ui.Box(x+6,y+5,130,142,shade,13);
            if(hit.From<0) {
                string name=clip.Stage==2?"Tiger":"Rivals";
                ui.Actor(name,clip.Stage==2?1:clip.Stage*2+1,x+69,y+133,124);
            } else ui.Actor(Roster.Art[game.Players[hit.From].Hero],2,x+69,y+135,122);
            ui.Box(x+11,y+8,38,37,Ink,4);
            ui.Words((index+1).ToString(),x+12,y+6,36,38,22,Sun);
            string tag=clip.Hits.Count>1?clip.Hits.Count+"연쇄":hit.Double?"곱빼기":hit.Partner>=0?"합동기":"한 방";
            ui.Words(Roster.Rounds[clip.Stage]+" 명장면    /    "+tag,x+147,y+5,302,38,21,hot?Aqua:Sun,TextAnchor.MiddleLeft);
            string subject=hit.From<0?Roster.Beasts[clip.Stage]:NameOf(hit.From);
            string target=hit.To<0?Roster.Beasts[clip.Stage]:NameOf(hit.To);
            string caption=Roster.Describe(hit,subject,target,hit.Partner<0?null:NameOf(hit.Partner)).Replace("! ","!\n").Replace("  ›  ","\n");
            ui.Words(caption,x+147,y+38,282,64,22,White,TextAnchor.MiddleLeft);
            bool won=clip.Stage<game.Stage || game.Won;
            string prediction=roundForecasts[clip.Stage];
            ui.Box(x+143,y+104,294,36,won?Aqua:Chili,7);
            ui.Words((prediction==null?"":("예상 "+prediction+"    /    "))+(won?"승리":"패배"),
                x+150,y+103,276,36,21,won?Ink:White);
            ui.Words("›",x+423,y+36,44,62,44,Aqua);
        }
    }
}
