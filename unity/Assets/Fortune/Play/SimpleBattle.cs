using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Local presentation only. Looking at a hand or a replay never
        // overwrites the layout chosen for the rest of this session.
        bool detailedBattle;
        string bonusChance;
        bool SimpleFight => TurnFight && !detailedBattle && !HoldingHands;
        // The live last blow is already Phase.Replay. Keep the arena layout
        // without re-enabling turn controls or touching saved films.
        bool SimpleFinish => Replay && game.Turn!=null && !detailedBattle &&
            screenView==null && film==null && sample==null;
        bool CanSwitchView => TurnFight && !turnJournal.Pinned && !HoldingHands && !TicketsCovered;
        float TrayTop => SimpleFight?744:590;

        // One view key for the forecast, battle and result. H already opens
        // the traffic page on an expedition and can be a custom action key.
        bool ViewKeys(System.Func<KeyCode,bool> down)
        {
            if(!CanGuide || TicketsCovered) return false;
            bool toggle=down(KeyCode.Slash) || down(KeyCode.KeypadDivide) ||
                !OnNight && keys.Owner(KeyCode.H)<0 && down(KeyCode.H);
            if(!toggle && !down(KeyCode.Escape) && !down(KeyCode.JoystickButton1)) return false;
            if(toggle && CanSwitchView) Activate("turnDetails");
            else if(CanRead && CanFoldPreview && (toggle || fullPreview)) Activate("viewDraw");
            else if(CanFoldResult && (toggle || fullResult)) Activate("viewResult");
            else return false;
            return true;
        }

        void SwitchTurnView()
        {
            if(!CanSwitchView) return;
            detailedBattle=!detailedBattle;
            browseTurn=raisedTurn=-1;
            ResetPeek();
            ClearChoices(options);
            Tone(0);
        }

        void BattleViewButtons(bool simple)
        {
            Button("turnGuide","F2  확률표",1182,19,Replay && !OnNight?288:156,56,
                simple && !Replay && oddsTip?Aqua:Indigo,21);
            if(!simple)
                Button(OnNight?"nightSheet":"turnRecord",OnNight?"직원증":"기록",1051,19,122,56,Indigo,21);
            if(Replay && OnNight) Button("nightSheet","직원증",1344,19,126,56,Indigo,21);
            if(!Replay && !turnJournal.Pinned && !HoldingHands)
                Button("turnDetails",simple?"자세히":"간단히",1344,19,126,56,Indigo,21);
            if(sample!=null) Button("turnFilmList","목록",1476,19,106,56,Sun,20);
            else Button("pause","메뉴",1476,19,106,56,Indigo,21);
        }

        void SimpleTurn(HitBeat beat,float wind)
        {
            var t=game.Turn;
            ResetPeek();
            revealHands=false;
            hoveredHand=-1;
            seatLinks=0;
            resultTurn=t.Id;
            bonusChance=null;
            pastLink=t.Picking && t.Number>1 && CanReview && !turnJournal.Pinned;
            SimpleLesson(t);
            if(PinnedReview) {
                ReviewCurtain();
                if(turnJournal.Shares) SimpleShares(t);
                else {
                    Button("turnPhotoClose","Esc   닫기",1210,90,215,52,Indigo,22);
                    if(t.CutCount>0) Button("turnCut","F5   명장면",140,90,241,52,Indigo,22);
                    if(PeekTurn(t,visibleTurn)) ReviewPage(t);
                }
                ui.NextGroup();
                TicketTray(t);
                return;
            }

            SimpleMeters(beat);
            if(!t.Picking) ActionCallout(beat,wind,true);
            ui.NextGroup();
            if(t.Picking) TicketTray(t);
            else {
                if(t.Step==TurnStep.Spinning || t.Step==TurnStep.Showing) RevealStub(t);
                else SimpleActor(t,beat);
                if(automatic) Button("turnAuto","F3  자동 끄기",25,819,195,56,Sun,22);
            }
        }

        void SimpleMeters(HitBeat beat)
        {
            NightBar(21,18,398,58,false,beat);
            if(Street) SimpleGoal();
            else NightBar(438,18,727,58,true,beat);
            BattleViewButtons(true);
        }

        void LastExchange(HitBeat beat,float wind)
        {
            SimpleMeters(beat);
            bonusChance=null;
            if(!beat.Recap) {
                if(OnNight) NightContact(beat,wind);
                else if(beat.Caption) HitHeadline(beat);
                return;
            }

            // Frame already knows the winner while the projectile is flying.
            // The live meters and the verdict must wait for the same contact.
            if(beat.Landed) HitHeadline(beat);
            ui.NextGroup();
            bool settled=beat.Finisher && beat.Landed;
            string label="리플레이   "+(beat.Index-beat.Start+1)+" / "+(game.Hits.Count-beat.Start);
            float left=settled?461:669;
            ui.Badge(left,809,settled?678:262,72,Ink,14);
            ui.Badge(left+10,818,242,54,Milk,9);
            ui.Words(label,left+16,816,230,55,24,Ink);
            if(!settled) return;
            bool win=beat.Enemy==0;
            string result;
            if(OnNight) result=Trip.IsRehearsal?(win?"보스 연습 성공!":"보스 연습 종료"):StopScore(NightFinish.Read(game));
            else {
                string estimate=roundForecasts[game.Stage];
                result=Roster.Rounds[game.Stage]+(win?" 승리!":" 패배")+
                    (string.IsNullOrEmpty(estimate)?"":"    ·    예상 승률 "+estimate);
            }
            ui.Words(result,left+262,812,400,62,27,win?Sun:Coral);
        }

        void SimpleGoal()
        {
            var n=Trip;
            string goal=RoadGoal[(int)n.Goal];
            if(n.Parade!=0 || n.Booth!=0 || n.Detour!=0) {
                if(n.Parade!=0) ParadeProgress();
                else if(n.Booth!=0) BoothProgress();
                else DetourProgress();
                if(game.Picking) {
                    ui.Badge(557,85,486,48,Ink,9);
                    ui.Words(goal,574,85,452,46,23,Milk);
                }
                return;
            }
            int taken=C.Bits(clearedUnits&n.Objective),need=C.Bits(n.Objective);
            ui.Badge(438,17,727,61,Ink);
            ui.Badge(449,24,157,47,Sun,9);
            ui.Words(taken+" / "+need,459,22,137,49,28,Ink);
            ui.Words(goal,617,18,523,57,26,Milk);
        }

        // Reuse an existing control for the next hint. Hold the second hint
        // over a round boundary until there really is a result to inspect.
        bool RecordInstead => !showHands && sample==null && game.Turn.Number>1 && !turnJournal.Pinned;
        void SimpleLesson(TurnState t)
        {
            receiptTip=oddsTip=logTip=false;
            if(!CanPoint(t)) return;
            if(turnTip==1) {
                receiptTip=pastLink;
                logTip=RecordInstead;
                if(!receiptTip && !logTip) return;
            } else oddsTip=turnTip==2;
            shownTipTurn=t.Id;
        }

        string ReviewHelp(bool wait)
        {
            if(wait) return "동료가 고르는 중";
            if(automatic) return "자동 선택 멈춤";
            if(focusMouse) return "카드를 고르면 계속";
            if(!turnJournal.Shares) return "Enter로 목록";
            bool arrows=keys.Owner(KeyCode.UpArrow)<FightKeys.Attack && keys.Owner(KeyCode.DownArrow)<FightKeys.Attack;
            return arrows?"↑ ↓ 선택   Enter 보기":"Enter로 보기";
        }

        void SimplePrompt(TurnState t,bool wait,bool sending)
        {
            bool reviewing=PinnedReview;
            bool browsing=!wait && !reviewing && Browsing(t);
            float y=TrayTop;
            if(automatic) Button("turnAuto","F3  자동 끄기",25,y+20,266,54,Sun,25);
            else {
                string prompt=sending?"보내는 중…":wait?"선택 완료":reviewing?"다음 동작 선택":browsing?"Enter로 확정":"동작 하나 선택";
                ui.Words(prompt,18,y+17,286,59,33,wait?Aqua:Sun);
            }

            bool shortcut=pastLink || RecordInstead;
            if(shortcut) {
                string action=pastLink?"turnPast":OnNight?"nightSheet":"turnRecord";
                string label=pastLink?(receiptTip && !network?"지난 턴 결과 보기  ›":"지난 턴  ›"):OnNight?"직원증  ›":"기록  ›";
                Button(action,label,25,y+84,network?133:265,51,receiptTip || logTip?Aqua:Indigo,22);
            }
            if(network) {
                float left=Mathf.Clamp01(1-t.Waited/(float)(TurnTable.OnlineSeconds*Frame.Rate));
                int ink=t.Seconds<=3 && !wait && !automatic?Coral:Aqua;
                ui.Box(28,y+77,264,5,Slate,2,.45f);
                ui.Box(28,y+77,264*left,5,ink,2);
                string clock=t.Seconds+"초";
                string state=shortcut?t.Ready+"/"+game.Count+"   "+clock:ReadyCount(t)+"   ·   "+clock;
                ui.Words(state,shortcut?160:20,y+87,shortcut?133:278,46,23,ink);
            } else if(!shortcut) {
                string help=reviewing?ReviewHelp(wait):
                    sample!=null?"한 턴 시연":browsing?"← →  동작 바꾸기":"네 장 모두 확률은 같아";
                ui.Words(help,17,y+77,288,50,23,Milk);
            }
        }

        void SimpleActor(TurnState t,HitBeat beat)
        {
            var limit=new TurnLimit(game,beat);
            if(limit.Drawing) {
                // Let the final coin take the whole line.
                var offset=ui.ArenaOffset;
                ui.ArenaOffset+=new Vector2(133,79);
                TurnNumber(t,limit);
                RulingRail(limit);
                ui.ArenaOffset=offset;
                return;
            }
            var readout=visibleTurn;
            if(readout.Position<0) return;
            int who=readout.Owner;
            int ink=who<0?Coral:who==me?Sun:Aqua;
            string name=who<0?(Street?"적 무리":"상대"):who==me?"내":smallName[who];
            ui.Badge(520,808,560,73,Ink,12);
            ui.Badge(530,817,122,54,ink,9);
            ui.Words(limit.Warning?limit.Notice:t.Number+"턴",534,816,114,53,23,Ink);
            if(who>=0) ui.Portrait(true,game.Players[who].Hero,661,818,52,false);
            ui.Words(name+" 차례",who>=0?715:665,813,who>=0?206:256,59,26,Milk);
            // Only show the odds on the frame which actually carries that
            // headline. Do not borrow a roll from the next queued attack.
            int action=beat.ActionColumn(game);
            if(action>=0) {
                SetChances(game.Rule);
                bonusChance=OddsLabels[action]+" "+OddsValues[action];
            }
            if(bonusChance!=null) {
                ui.Box(920,821,146,46,Indigo,7);
                ui.Words(bonusChance,922,820,142,45,21,Aqua);
                return;
            }
            for(int i=0;i<t.Order.Length;i++) {
                bool current=i==readout.Position;
                float size=current?21:13;
                ui.Oval(985+25*(i-(t.Order.Length-1)*.5f),844,size,size,i<=readout.Position?ink:Slate,0,i<readout.Position?.5f:1);
            }
        }
    }
}
