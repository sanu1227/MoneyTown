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
            string prompt=wait?"선택 완료":browsing?"Enter로 확정":hover?"클릭으로 확정":"동작 하나 선택";
            string help=wait?"동료 선택 중":browsing && FreeArrows?"← →  동작 바꾸기":
                hover && FreeArrows?"← →  미리 보기":"클릭 또는 표시된 키";
            ui.Words(prompt,13,761,305,59,33,Sun);
            ui.Words(help,12,821,306,50,24,Milk);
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
                ui.Words("건우의 동작을 골라 보세요",415,106,770,54,34,Sun);
                ui.Words("동작만 달라요. 누가 맞거나 회복할지는 무작위예요.",415,162,770,39,24,Milk);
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
                    "네 명이 체력을 함께 써요. 동료에게 맞아도 줄어요.";
                ui.Words(line,72,760,1090,59,35,Sun,Left);
                ui.Words(help,74,821,1090,54,27,Milk,Left);
                Button("tutorialNext","Enter   계속",1214,783,309,84,Sun,30);
                return;
            }
            if(tutorial==TutorialStep.Past) {
                ui.NextGroup();
                TutorialFooter();
                ui.Words("한 턴이 끝났어요",72,760,1090,59,35,Sun,Left);
                string hint=!showHands?"실전에서는 ‘기록’에서 전투 내역을 볼 수 있어요.":
                    keys.Owner(KeyCode.Home)<0?"실전에서는 ‘지난 턴’을 누르거나 Home 키로 다시 볼 수 있어요.":
                    "실전에서는 ‘지난 턴’을 누르면 결과를 볼 수 있어요.";
                ui.Words(hint,74,821,1090,54,27,Milk,Left);
                Button("tutorialNext",showHands?"Enter   지난 턴":"Enter   기록",1214,783,309,84,Sun,28);
                return;
            }

            // Use the live order and effects while the other actors play.
            effectLabel=null;
            if(t.Picking) { ui.NextGroup(); TicketTray(t); return; }
            ActionCallout(beat,wind,true);
            ui.NextGroup();
            if(t.Step==TurnStep.Spinning) ShowCrewPicks(t);
            else {
                bool aid=tutorial==TutorialStep.Remaining && game.Hits.Count<=3;
                ui.Badge(485,736,630,55,Ink,10);
                ui.Words(aid?"건우의 도장   ·   맞으면 팀 체력 +2":"아래 순서대로 한 명씩 움직여요",
                    499,735,602,55,25,aid?Aqua:Milk);
                SimpleActor(t,beat);
            }
        }

        // The first guest's stamp fires during someone else's turn. Its
        // actor and target belong on their own line, just as on contact.
        void TutorialRow(int index,float y)
        {
            var hit=turnJournal[index];
            int owner=hit.From;
            int color=owner<0?Coral:Colors[game.Players[owner].Hero];
            bool stamp=hit.Order>0 && Technique.IsSeal(hit.Cause);
            ui.Box(329,y,943,65,Indigo,6);
            ui.Box(340,y+6,6,53,color,2);
            SharePortrait(391,y+32,owner,index,color);
            string name=stamp?ShareName(owner)+" 도장":owner==me?"나 · "+ShareName(owner):ShareName(owner);
            ui.Words(name,438,y+1,194,62,25,stamp?Sun:Milk,Left);
            ShareContact(hit,stamp?Roster.Seals[hit.Cause]+"   ›   ":"",635,y,398,Milk);
            bool foe=hit.To<0;
            ShareDelta(foe?"적":"우리 팀",hit.Delta,foe,1046,y,default,true);
        }

        void TutorialFooter()
        {
            ui.Box(0,744,1600,156,Ink,0,.97f);
            ui.Box(0,744,1600,4,Sun);
        }
    }
}
