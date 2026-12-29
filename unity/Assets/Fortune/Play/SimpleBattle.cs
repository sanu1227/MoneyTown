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
        int momentIndex=-1;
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
#if FESTIVAL_PROBE
            orderCaption=orderGesture=beforeResponse=null;
#endif
            pastLink=t.Picking && t.Number>1 && CanReview && !turnJournal.Pinned;
            SimpleLesson(t);
            if(PinnedReview) {
                ReviewCurtain();
                if(PlayingPhoto) DrawPlayback(t);
                else if(turnJournal.Shares) SimpleShares(t);
                else if(turnJournal.Selected>=0) ContactPicture(t);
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
            else LastMoment();
            ui.NextGroup();
            if(t.Picking) TicketTray(t);
            else {
                // The normal reveal lasts just four ticks. Carry the same
                // first seat straight into the windup instead of flashing it.
                if(t.Step==TurnStep.Spinning) {
                    RevealStub(t);
                    ShowCrewPicks(t);
                } else if(t.Step==TurnStep.Showing &&
                    (t.Kind!=Surprise.Normal || GoldTicket.Applies(t))) RevealStub(t);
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

        // The live finisher and the rewind share Phase.Replay. The frame
        // starts exactly when the health bars rewind, never at take-off.
        void ReplayFrame()
        {
            for(int i=0;i<2;i++) {
                ui.Box(0,i==0?0:890,1600,10,Ink);
                ui.Box(i==0?0:1590,0,10,900,Ink);
                ui.Box(0,i==0?1:894,1600,5,Sun);
                ui.Box(i==0?1:1594,0,5,900,Sun);
            }
        }

        void ReplayTag(HitBeat beat)
        {
            ui.Badge(24,88,295,57,Sun,11);
            for(int i=0;i<2;i++) {
                var tip=new Vector2(46+i*15,117);
                ui.Line(tip,tip+new Vector2(12,-11),6,Ink);
                ui.Line(tip,tip+new Vector2(12,11),6,Ink);
            }
            string label="리플레이   "+(beat.Index-beat.Start+1)+" / "+(game.Hits.Count-beat.Start);
            ui.Words(label,78,87,225,56,28,Ink);
        }

        void LastExchange(HitBeat beat,float wind)
        {
            SimpleMeters(beat);
            bonusChance=null;
            if(!beat.Recap) {
                if(OnNight) NightContact(beat,wind);
                else if(beat.Caption) HitHeadline(beat);
                else if(!beat.Landed) ShowPlunger(beat,wind);
                string answer=TurnBanter.Retort(game.Turn,beat,out int speaker);
                if(answer!=null) {
                    ui.Badge(452,809,696,72,Ink,14);
                    ui.Portrait(false,game.Players[speaker].Hero,472,818,54,false);
                    ui.Words(CardBoast(game.Turn,speaker),534,813,295,62,26,Milk);
                    AnswerTicket(844,answer,283);
                }
                return;
            }

            // Frame already knows the winner while the projectile is flying.
            // The live meters and the verdict must wait for the same contact.
            if(beat.Landed) HitHeadline(beat);
            ui.NextGroup();
            ReplayTag(beat);
            if(!beat.Finisher || !beat.Landed) return;
            bool win=beat.Enemy==0;
            string result,forecast;
            if(OnNight) {
                result=Trip.IsRehearsal?(win?"보스 연습 성공!":"보스 연습 종료"):StopScore(NightFinish.Read(game));
                forecast=BossForecast();
            } else {
                result=Roster.Rounds[game.Stage]+(win?" 승리!":" 패배");
                forecast=roundForecasts[game.Stage];
            }
            if(!string.IsNullOrEmpty(forecast)) result+="    ·    예상 승률 "+forecast;
            ui.Badge(542,808,516,72,Ink,14);
            ui.Words(result,555,812,490,62,29,win?Sun:Coral);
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
            if(PlayingPhoto) return "Enter로 사진 복귀";
            if(!turnJournal.Shares) return "Enter로 차례별";
            bool arrows=keys.Owner(KeyCode.UpArrow)<FightKeys.Attack && keys.Owner(KeyCode.DownArrow)<FightKeys.Attack;
            return arrows?"↑ ↓ 선택   Enter 보기":"Enter로 보기";
        }

        void SimplePrompt(TurnState t,bool wait,bool sending)
        {
            bool reviewing=PinnedReview;
            bool browsing=!wait && !reviewing && Browsing(t);
            bool shortcut=pastLink || RecordInstead;
            bool explain=!shortcut && !automatic && !wait && !reviewing && sample==null;
            float y=TrayTop;
            if(automatic) Button("turnAuto","F3  자동 끄기",25,y+20,266,54,Sun,25);
            else {
                bool pointing=focusMouse && raisedTurn==t.Id && (uint)raisedCard<4;
                string prompt=sending?"보내는 중…":wait?"선택 완료":reviewing?"다음 동작 선택":
                    browsing?"Enter로 확정":pointing?"클릭으로 확정":"동작 하나 선택";
                ui.Words(prompt,18,y+(explain?7:17),286,explain?51:59,33,wait?Aqua:Sun);
            }

            if(explain) ui.Words(PickRule,15,y+54,292,41,25,Milk);
            if(shortcut) {
                string action=pastLink?"turnPast":OnNight?"nightSheet":"turnRecord";
                string past=network?"지난 턴  ›":receiptTip?"지난 턴 결과 보기  ›":
                    momentIndex>=0?"지난 턴 전체  ›":"지난 턴  ›";
                string label=pastLink?past:OnNight?"직원증  ›":"기록  ›";
                Button(action,label,25,y+84,network?133:265,51,receiptTip || logTip?Aqua:Indigo,22);
            }
            if(network) {
                float left=Mathf.Clamp01(1-t.Waited/(float)(TurnTable.OnlineSeconds*Frame.Rate));
                int ink=t.Seconds<=3 && !wait && !automatic?Coral:Aqua;
                float bar=y+(explain?98:77);
                ui.Box(28,bar,264,5,Slate,2,.45f);
                ui.Box(28,bar,264*left,5,ink,2);
                string clock=t.Seconds+"초";
                string state=shortcut?t.Ready+"/"+game.Count+"   "+clock:ReadyCount(t)+"   ·   "+clock;
                ui.Words(state,shortcut?160:20,bar+6,shortcut?133:278,46,23,ink);
            } else if(!shortcut) {
                string help=reviewing?ReviewHelp(wait):
                    sample!=null?"한 턴 시연":browsing?"← →  동작 바꾸기":"네 장 모두 확률은 같아";
                ui.Words(help,17,y+(explain?94:77),288,50,explain?21:23,explain?Aqua:Milk);
            }
        }

        // Keep the objective line on stages that need it, and avoid a
        // fraction-of-a-second flash between automatic draws.
        bool ShowMoment => SimpleFight && pastLink && !automatic &&
            (!Street || Trip.Parade==0 && Trip.Booth==0 && Trip.Detour==0);

        string MomentCaption(int index)
        {
            var hit=turnJournal[index];
            int partner=turnJournal.PartnerAt(index);
            string actor=HandName(hit.From);
            // The comic may feature a completely different hit from this
            // turn. Only quote the matching, manually chosen card.
            if(hit.Blunder && hit.Order==0 && RecentCut(game)) {
                var cut=game.Turn.Cuts[0];
                if(!cut.Auto && cut.Irony && cut.At==hit.At && cut.From==hit.From &&
                    cut.To==hit.To && cut.Speak==hit.From && cut.Verb==hit.Verb)
                    actor+=" “"+Outtake.Boasts[cut.Verb-5]+"”";
            }
            if(partner>=0) actor+=" + "+HandName(partner);
            if(hit.Blunder) {
                if(hit.To<0) return actor+"    적한테 힐!  "+Plus(hit.Delta);
                if(hit.From==hit.To && partner<0) return actor+"    셀프 펀치!  "+hit.Delta;
                return actor+"  →  "+HandName(hit.To)+"    오발!  "+hit.Delta;
            }
            if(hit.To>=0) {
                var hp=turnJournal.Health(index);
                return actor+"    팀 회복  "+hp.TeamBefore+" → "+hp.TeamAfter;
            }
            string tag=partner>=0?"함께":hit.Order>=2?(hit.Order+1)+"연쇄":"한 방에";
            return actor+"    "+tag+"    적 "+hit.Delta;
        }

        // The instructor only follows up a confirmed, manual card. The previous
        // lineup owns a chain even if another employee intercepted its attack.
        int TaughtChain()
        {
            var t=game.Turn;
            if(!ShowMoment || !receiptTip || !CanPoint(t) || firstPickTurn<0 ||
                sentTurn!=firstPickTurn || t.Id!=firstPickTurn+1 || (uint)postedCard>=4)
                return -1;
            return turnJournal.StartOf(game,me,t.Hits[me+1]);
        }

        string TaughtChange(int first,int hits,int team,int enemy,out int ink)
        {
            ink=Milk;
            if(team==0 && enemy==0) {
                var balance=TurnBalance.Read(turnJournal,game,me,hits);
                return balance.Label+(balance.Paired?"  "+balance.Lead+" "+balance.Tail+" = 0":"");
            }
            if(team!=0 && enemy!=0) return "우리 팀 "+Plus(team)+"   적 "+Plus(enemy);
            ink=team<0 || enemy>0?Coral:Aqua;
            if(hits==1) {
                var h=turnJournal[first];
                if(h.From==me && h.To>=0 && h.Delta==team && team!=0) {
                    if(team>0) return "우리 팀 회복  "+Plus(team);
                    return (h.To==me?"내가 맞음":HandName(h.To)+" 오발")+"  "+team;
                }
                if(h.To<0 && enemy!=0) return (enemy<0?"적 피해  ":"적 회복  ")+Plus(enemy);
            }
            return "합계   "+(team!=0?"우리 팀 "+Plus(team):"적 "+Plus(enemy));
        }

        void FirstCardResult(int first)
        {
            var t=game.Turn;
            int slot=me+1,hits=t.Hits[slot];
            string line=TaughtChange(first,hits,t.Team[slot],t.Foe[slot],out int ink);
            bool hot=Area("turnFirstCard",424,89,752,62) && focusMouse;
            if(hot) ui.Box(419,84,762,72,Sun,12);
            ui.Badge(424,89,752,62,Ink,12);
            ui.Box(435,95,207,50,Sun,8);
            ui.Crew(game.Players[me].Hero,StubPoses[postedCard],466,143,48,false,0,0,White);
            ui.Words("내 "+Gestures[postedCard],493,94,141,50,24,Ink);
            ui.Words("›",645,92,44,50,34,Sun);
            ui.Words(line,692,94,310,50,26,ink);
#if FESTIVAL_PROBE
            firstResultText=ui.LastDropText;
#endif
            ui.Box(1012,95,151,50,hot?Sun:Milk,8);
            bool key=!focusMouse && keys.Owner(KeyCode.UpArrow)<FightKeys.Attack;
            ui.Words(hits+"타 보기  "+(key?"↑":"›"),1016,94,143,50,23,Ink);
        }

        void LastMoment()
        {
            momentIndex=ShowMoment?turnJournal.Highlight(game):-1;
            if(momentIndex<0) {
                int first=TaughtChain();
                if(first>=0) FirstCardResult(first);
                return;
            }
            string line=MomentCaption(momentIndex);
            float width=Mathf.Clamp(208+line.Length*21,541,880);
            float x=800-width*.5f;
            bool hot=Area("turnMoment",x,89,width,56) && focusMouse;
            int tone=ResultInk(turnJournal[momentIndex]);
            if(hot) ui.Box(x-4,85,width+8,69,Sun,12);
            ui.Badge(x,89,width,56,Ink,12);
            ui.Box(x+11,95,118,44,tone,7);
            ui.Words("사진 보기",x+16,93,108,45,22,Ink);
            ui.Words(line,x+140,90,width-187,51,25,Milk);
#if FESTIVAL_PROBE
            momentCaption=ui.LastDropText;
#endif
            if(!focusMouse && keys.Owner(KeyCode.UpArrow)<FightKeys.Attack) {
                ui.Box(x+width-47,96,37,36,Milk,5);
                ui.Words("↑",x+width-47,93,37,39,26,Ink);
            } else ui.Words("›",x+width-46,88,37,53,34,hot?Sun:tone);
        }

        // Keep the queue and its owner in place. Only the right half changes
        // from the card to the last result and the person responding to it.
        string EarlierResult(Impact prior,out int tint,bool full=false)
        {
            int team=HitBeat.TeamDelta(game,prior),foe=prior.To<0?prior.Delta:0;
            tint=Slate;
            if(foe!=0 && team!=0) return "팀 "+Plus(team)+"  적 "+Plus(foe);
            if(foe!=0) {
                tint=foe>0?Coral:Aqua;
                return "적 "+Plus(foe);
            }
            if(team!=0) {
                tint=team<0?Coral:Aqua;
                string seat=prior.To<0 || prior.Delta!=team?"팀":prior.To==me?"나":
                    full && !RoleName(turnName[prior.To])?turnName[prior.To]:smallName[prior.To];
                return seat+" "+Plus(team);
            }
            if(Cancelled(prior)) return "상쇄";
            if(prior.Blocked>0) return "방어";
            return prior.Overflow>0?"체력 가득":"변화 없음";
        }

        // A long nickname used to be cut twice on the same line. Move the
        // space to the receipt only when it already names the responder.
        bool ReceiptIdentifiesActor(Impact prior,int actor,int cause) =>
            network && !OnNight && Technique.IsSeal(cause) && actor>=0 && actor!=me &&
            actor==prior.To && prior.Delta!=0 && HitBeat.TeamDelta(game,prior)==prior.Delta;

        static readonly string[] ReplyVerbs={"반격","응급처치","과충전","나눔","보상","사과"};
        string NextActor(int actor,int cause,bool named=false)
        {
            string name=actor<0?"적":actor==me?"내":smallName[actor];
            if(!OnNight && Technique.IsSeal(cause)) return named?ReplyVerbs[cause]:name+" "+ReplyVerbs[cause];
            if(cause==Technique.Payback) return name+" 되갚기";
            if(cause==Technique.Echo) return "DJ 쿵 2타";
            if(cause==Technique.Bloom) return "별사탕 전달";
            if(cause==Technique.Pouch) return name+" 캡슐 던지기";
            return name+" 추가 행동";
        }

        void ResponseLine(float x,Impact prior,int cause,HitBeat beat)
        {
            int actor=visibleTurn.Actor;
            bool named=ReceiptIdentifiesActor(prior,actor,cause);
            string result=EarlierResult(prior,out int tone,named);
            float shift=named?64:0;
            bool seal=!OnNight && Technique.IsSeal(cause);
            float push=feedback==2 && !visibleTurn.Preparing && beat.Landed?Hop(beat.Motion/4):0;
            ui.Box(x+3,819,194+shift,50,Indigo,8);
            ui.Words("직전",x+7,817,56,52,21,Milk);
            ui.Words(result,x+63,816,129+shift,54,25,tone);
#if FESTIVAL_PROBE
            beforeResponse=ui.LastDropText;
#endif
            x+=shift;
            ui.Words("›",x+197+4*push,809,39,60,37,Sun);
            if(seal) ui.Seal(cause,new Vector2(x+261,844),41+4*push);
            ui.Words(NextActor(actor,cause,named),x+(seal?285:239),812,(seal?187:233)-shift,61,26,actor<0?Coral:actor==me?Sun:Aqua);
#if FESTIVAL_PROBE
            orderCaption=ui.LastDropText;
#endif
        }

        // Show the locked gestures together only while the draw is running.
        // The two portraits of an assist must not reveal a future partner.
        void ShowCrewPicks(TurnState t)
        {
            // Two-player rooms keep up to six letters of a nickname. In a
            // full room the auto-play button still needs the first 220 px.
            float cell=game.Count==2?314:278;
            float left=800-game.Count*cell*.5f;
            ui.Badge(left-10,806,game.Count*cell+20,76,Ink,14);
            for(int i=0;i<game.Count;i++) {
                float x=left+cell*i;
                bool mine=i==me,timeout=(t.TimedOut&(1<<i))!=0;
                ui.Box(x+3,815,cell-6,58,mine?Sun:Indigo,8);
                ui.Portrait(true,game.Players[i].Hero,x+9,818,51,false);
                ui.Words(mine?"나":smallName[i],x+61,814,cell-173,58,22,mine?Ink:Aqua);
                ui.Words(timeout?"자동":Gestures[t.Picks[i]-5],x+cell-110,814,99,58,23,mine?Ink:Milk);
            }
        }

        void AnswerTicket(float x,string reply,float width)
        {
            ui.Box(x,817,width,54,Coral,10);
            ui.Words(reply,x+7,815,width-14,55,29,Ink,lettering:lettering);
        }

        string CardBoast(TurnState t,int seat) =>
            smallName[seat]+"  “"+Outtake.Boasts[t.Picks[seat]-5]+"”";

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
            int position=t.Step==TurnStep.Showing?0:visibleTurn.Position;
            if(position<0) return;
            int who=t.Order[position];
            int ink=who<0?Coral:who==me?Sun:Aqua;
            string name=who<0?(Street?"적 무리":"상대"):who==me?"내":smallName[who];
            // Only show the odds on the frame which actually carries that
            // headline. Do not borrow a roll from the next queued attack.
            int action=beat.ActionColumn(game);
            if(action>=0) {
                SetChances(game.Rule);
                bonusChance=OddsLabels[action]+" "+OddsValues[action];
            }
            // Keep the original seat highlighted throughout its chain.
            // Reserve the whole name and gesture before the hit. The odds
            // extend to the right, without pushing the ticket sideways.
            var prior=visibleTurn.Preceding(game,beat,out int response);
            int speaker=-1;
            string answer=prior==null?TurnBanter.Retort(t,beat,out speaker):null;
            string line=answer??(prior==null && who>=0?TurnBanter.Line(t,who):null);
            float left=326+(5-t.Order.Length)*30;
            float x=left+146+60*t.Order.Length;
            float right=x+326+(line==null?0:236)+(bonusChance==null && prior==null?0:160);
            ui.Badge(left,806,right-left,76,Ink,14);
            ui.Box(left+12,817,122,54,ink,9);
            ui.Words(limit.Warning?limit.Notice:t.Number+"턴",left+16,816,114,53,23,Ink);
            for(int i=0;i<t.Order.Length;i++)
                SimpleOrderSlot(t.Order[i],i-position,left+171+i*60);
            if(prior!=null) {
                ResponseLine(x,prior,response,beat);
                return;
            }
            // Bring the promise and the comeback together. A failed dodge
            // belongs to the target, who may not be the active seat.
            ui.Words(answer!=null?CardBoast(t,speaker):name+" 차례",x,812,
                answer!=null || who<0?306:178,61,answer!=null?26:27,Milk);
#if FESTIVAL_PROBE
            orderCaption=ui.LastDropText;
#endif
            if(answer!=null) AnswerTicket(x+322,answer,224);
            else if(who>=0) {
                string gesture=(t.TimedOut&(1<<who))!=0?"자동 선택":Gestures[t.Picks[who]-5];
                ui.Box(x+180,819,132,50,who==me?Sun:Milk,8);
                ui.Words(gesture,x+186,818,120,49,24,Ink);
#if FESTIVAL_PROBE
                orderGesture=ui.LastDropText;
#endif
                if(line!=null) ui.Words("“"+line+"”",x+320,815,229,55,25,Milk);
            }
            if(bonusChance!=null) {
                ui.Box(right-165,821,151,46,Indigo,7);
                ui.Words(bonusChance,right-162,820,145,45,21,Aqua);
            }
        }

        void SimpleOrderSlot(int seat,int offset,float cx)
        {
            const float cy=844;
            bool active=offset==0,mine=seat==me,done=offset<0;
            float side=active?54:mine?50:46;
            int accent=seat<0?Coral:mine?Sun:Aqua;
            if(active) {
                ui.Oval(cx,cy,60,60,Milk);
                ui.Pointer(cx,810,30,21,Ink);
                ui.Pointer(cx,805,21,13,accent);
            }
            ui.Oval(cx,cy,side,side,accent);
            if(seat<0) {
                if(Street) ui.Words("적",cx-19,cy-20,38,38,24,Ink);
                else EnemyFace(HitPortrait(seat,-1),cx,cy,side,false);
            } else {
                ui.Portrait(true,game.Players[seat].Hero,cx-side*.5f,cy-side*.5f,side,false);
                if(mine && !active) ui.Words("나",cx-(done?26:19),cy+7,38,28,21,Sun,border:2);
            }
            if(done) {
                ui.Oval(cx,cy,side,side,Ink,0,.35f);
                var mark=new Vector2(cx+15,cy+15);
                ui.Oval(mark.x,mark.y,26,26,Ink);
                ui.Line(mark+new Vector2(-8,-1),mark+new Vector2(-2,5),4,Aqua);
                ui.Line(mark+new Vector2(-2,5),mark+new Vector2(8,-6),4,Aqua);
            }
        }
    }
}
