using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void TutorialEntry()
        {
            const float x=23,y=679,w=253,h=78;
            bool hot=Area("tutorial",x,y,w,h);
            if(hot) ui.Box(x-6,y-5,w+12,h+11,Aqua,14);
            ui.Badge(x,y,w,h,hot?Sun:Aqua,14);
            ui.Box(x+9,y+6,53,h-12,Ink,10);
            ui.Words("T",x+10,y,50,h-3,25,hot?Sun:Aqua);
            ui.Words("튜토리얼",x+63,y-1,w-76,h-3,32,Ink);
        }

        void TutorialPrompt(TurnState t,bool wait)
        {
            bool browsing=Browsing(t);
            bool hover=raisedTurn==t.Id && (uint)raisedCard<4;
            string prompt=wait?"선택 완료":browsing?"Enter로 선택":hover?"클릭해서 선택":"카드 한 장 선택";
            ui.Words(prompt,13,761,305,59,33,Sun);
            ui.Words(wait?"동료 선택 중":browsing?"← →  동작 바꾸기":"클릭 또는 표시된 키",12,821,306,50,24,Milk);
        }

        void TutorialHud(HitBeat beat,float wind)
        {
            var t=game.Turn;
            if(tutorial==TutorialStep.Summary) {
                ui.Box(0,0,1600,900,Ink,0,.78f);
                ui.NextGroup();
                SimpleShares(t);
                Button("tutorialSolo","솔로 플레이",811,700,356,86,Milk,34);
                Button("tutorialHome","메인 메뉴",433,700,332,86,Milk,31);
                return;
            }

            bool enemy=tutorial==TutorialStep.EnemyHit,team=tutorial==TutorialStep.TeamHit;
            if(enemy) ui.Box(431,11,741,76,Sun,16);
            if(team) ui.Box(14,11,412,76,Sun,16);
            NightBar(21,18,398,58,false,beat);
            NightBar(438,18,727,58,true,beat);
            ui.Badge(1183,17,172,60,Sun,10);
            ui.Words("튜토리얼",1194,16,150,60,25,Ink);
            Button("tutorialExit",tutorialFromSolo?"Esc  건너뛰기":"Esc  나가기",1361,17,219,60,Indigo,23);

            if(tutorial==TutorialStep.Pick) {
                ui.Badge(393,101,814,112,Ink,18);
                ui.Words("건우로 한 턴을 연습해 보세요",415,106,770,54,34,Sun);
                ui.Words("동작을 고르면 대상과 효과는 무작위로 정해져요.",415,162,770,39,24,Milk);
                ui.NextGroup();
                TicketTray(t);
                return;
            }
            if(enemy || team) {
                var hit=beat.Hit;
                int after=enemy?beat.Enemy:beat.Team;
                float center=enemy?800:220;
                ui.Pointer(center,88,36,21,Ink,true);
                ui.Badge(center-193,103,386,69,Ink,12);
                ui.Words((enemy?"적":"팀")+" 체력    "+(after-hit.Delta)+" → "+after,center-181,102,362,69,31,Sun);
                ui.NextGroup();
                TutorialFooter();
                string action=Gestures[hit.Verb-5];
                string line=enemy?action+(hit.Verb==7?"으로 ":"로 ")+NameOf(hit.To)+"을 맞혔어요.":
                    NameOf(hit.To)+"가 "+NameOf(hit.From)+"의 "+action+"에 맞았어요.";
                string help=enemy?"적의 체력을 먼저 0으로 만들면 이겨요.":
                    "네 명이 체력을 함께 써요. 동료한테 맞아도 팀 체력이 줄어요.";
                ui.Words(line,72,760,1090,59,35,Sun,Left);
                ui.Words(help,74,821,1090,54,27,Milk,Left);
                Button("tutorialNext","Enter   계속",1214,783,309,84,Sun,30);
                return;
            }
            if(tutorial==TutorialStep.Past) {
                ui.NextGroup();
                TutorialFooter();
                Button("tutorialNext",showHands?"Home   지난 턴":"결과 보기",25,791,290,75,Sun,28);
                ui.Words("한 턴이 끝났어요",367,761,1150,59,35,Sun,Left);
                ui.Words("누가 피해를 받고 누가 회복했는지 확인해 보세요.",369,820,1150,54,27,Milk,Left);
                return;
            }

            // Use the live order and effects while the other actors play.
            effectLabel=null;
            if(t.Picking) { ui.NextGroup(); TicketTray(t); return; }
            ActionCallout(beat,wind,true);
            ui.NextGroup();
            if(t.Step==TurnStep.Spinning) ShowCrewPicks(t);
            else {
                ui.Badge(485,736,630,55,Ink,10);
                ui.Words("카드를 고르면 왼쪽부터 자동으로 움직여요",499,735,602,55,25,Milk);
                SimpleActor(t,beat);
            }
        }

        string TutorialChange(int index)
        {
            var hit=turnJournal[index];
            return NameOf(hit.To)+(hit.Delta<0?" 피해 ":" 회복 ")+Mathf.Abs(hit.Delta);
        }

        // The live table gives a total per turn, including any chain hits.
        // Show the targets alongside that same total in the fixed example.
        void TutorialRow(int first,int hits,int team,int enemy,float y)
        {
            if(hits>0 && first>=0 && first+hits<=turnJournal.Count) {
                string changes=TutorialChange(first);
                for(int i=1;i<hits;i++) changes+="   ·   "+TutorialChange(first+i);
                ui.Words(changes,608,y,403,63,24,Milk,Left);
            }
            bool foe=enemy!=0;
            ShareDelta(foe?"적":"우리 팀",foe?enemy:team,foe,1046,y,default,true);
        }

        void TutorialFooter()
        {
            ui.Box(0,744,1600,156,Ink,0,.97f);
            ui.Box(0,744,1600,4,Sun);
        }
    }
}
