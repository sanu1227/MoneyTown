using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void Results()
        {
            var s=game;
            string trophy=s.Award(out int winner);
            int hero=s.Players[winner].Hero;
            string title=s.Won?"장원 등극! 그런데… 전부 왼발이잖아!":Roster.Rounds[s.Stage]+" 탈락! 참가상은 신발 끈 한 가닥";
            string ending=s.Won?"까랑  “오른발은 다음 장날!”   휘영은 조용히 친구들 끈을 다시 묶었다.":
                "깡쇠가 끈을 네 토막 내기 직전, 까랑이 외쳤다.  “재경기 접수합니다!”";
            Title("장원전  /  결산",title,ending);
            ui.Box(70,282,480,423,Colors[hero],23);
            ui.Box(80,293,460,400,Milk,19);
            ui.Oval(317,549,271,37,Ink,0,.2f);
            ui.Actor(Roster.Art[hero],s.Won?2:3,305,561,295);
            ui.Badge(93,313,163,50,Ink);
            ui.Words("오늘의 선수",100,315,146,47,20,Sun);
            ui.Words(NameOf(winner),99,550,414,66,34,Ink);
            ui.Words(trophy,98,608,422,55,22,Indigo);
            ui.Box(583,282,941,421,Ink,19,.94f);
            ui.Words("끈 하나     /     "+s.BasicCount+"번 추첨     ·     최고 "+s.Best+"연쇄     ·     남은 체력 "+s.Team,
                618,296,871,59,26,Sun,TextAnchor.MiddleLeft);
            ui.Box(616,361,865,2,Slate);
            ui.Words("선수",617,371,221,50,21,Slate,TextAnchor.MiddleLeft);
            string[] labels={"상대 피해","상대 회복","아군 피해","아군 회복","도장 발동"};
            for(int j=0;j<5;j++) ui.Words(labels[j],830+j*131,371,128,50,20,Slate);
            for(int i=0;i<s.Count;i++) {
                var p=s.Players[i];
                float y=419+i*65;
                ui.Box(615,y+11,8,37,Colors[p.Hero]);
                ui.Words((me==i?"나  ":"")+NameOf(i),635,y,188,58,24,me==i?Sun:White,TextAnchor.MiddleLeft);
                ui.Words(p.Dealt.ToString(),830,y,128,58,25);
                ui.Words(p.EnemyHeal.ToString(),961,y,128,58,25,p.EnemyHeal>0?Sun:Slate);
                ui.Words(p.Friendly.ToString(),1092,y,128,58,25,p.Friendly>0?0xff95a3:Slate);
                ui.Words(p.Saved.ToString(),1223,y,128,58,25,p.Saved>0?Aqua:Slate);
                ui.Words(p.Triggers.ToString(),1354,y,128,58,25);
            }
            bool waiting=network && room.Seats[me].Ready;
            if(network) {
                int ready=0,online=0;
                foreach(var seat in room.Seats) if(seat.Online) { online++; if(seat.Ready) ready++; }
                ui.Words("재경기 준비  "+ready+" / "+online+"     ·     두 명 이상 모두 준비하면 시작!",87,751,790,84,24,Milk,TextAnchor.MiddleLeft);
            } else {
                ui.Words("“"+Roster.Blunders[hero]+"”",87,751,790,84,27,Aqua,TextAnchor.MiddleLeft);
            }
            Button("again",network?(waiting?"준비 취소":"재경기 준비"):"다시 한판",902,751,342,85,Sun,31);
            Button("exit","처음으로",1267,751,249,85,White,27);
        }
    }
}
