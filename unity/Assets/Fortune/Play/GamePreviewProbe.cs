#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckPreviewNumbers()
        {
            VisibleLines("난이도");
            VisibleLines(Shift.Names[game.Turn.Level]);
            VisibleLines("팀 체력");
            VisibleLines(game.Team+" / "+game.MaxTeam);
            foreach(var label in GetComponentsInChildren<Text>()) {
                if(!label.isActiveAndEnabled) continue;
                string text=label.text;
                CheckThat(!text.Contains("승률") && !text.Contains("확률") && !text.Contains("예상 시간") &&
                    (network || !text.Contains("초 뒤 시작")),"avoid predictions on the briefing "+text);
            }
        }

        Text firstResultText;

        IEnumerator CheckFirstPicks()
        {
            var end=new WaitForEndOfFrame();
            int doors=0;
            for(int lesson=0;lesson<3;lesson++) {
                var t=game.Turn;
                int now=game.Now,id=t.Id;
                CheckThat(SimpleFight && t.Picking && shownTipTurn==id && coaching && turnTip==lesson,
                    "visible first choices "+lesson);
                if(lesson==0) {
                    VisibleLines(PickRule);
                    CheckThat(!receiptTip && !logTip && !oddsTip,"no secondary cue at first");
                } else if(lesson==1) {
                    CheckThat(receiptTip && !logTip && !oddsTip,"one history cue");
                    VisibleLines("Home   지난 턴");
                    Shot("brief-coach-review");
                    int first=MyCardChain();
                    CheckThat(first>=0 && momentIndex<0 && t.Hits[me+1]>0,"confirmed first card has a chain");
                    VisibleLines("내 휘두르기");
                    string result=MyCardChange(first,t.Hits[me+1],t.Team[me+1],t.Foe[me+1],out _);
                    CheckStripLabel(firstResultText,result);
                    var start=turnJournal.Health(first);
                    var last=turnJournal.Health(first+t.Hits[me+1]-1);
                    if(t.Team[me+1]!=0 && t.Foe[me+1]==0)
                        CheckStripLabel(firstResultText,"내 차례   팀 "+start.TeamBefore+" → "+last.TeamAfter);
                    if(t.Foe[me+1]!=0 && t.Team[me+1]==0)
                        CheckStripLabel(firstResultText,"내 차례   적 "+start.FoeBefore+" → "+last.FoeAfter);
                    int prior=resultTurn;
                    resultTurn--;
                    CheckThat(!ReviewAction("turnFirstCard") && !PinnedReview,"new hand rejects old coaching link");
                    resultTurn=prior;
                    SimpleClick("turnFirstCard");
                    yield return end;
                    CheckThat(PinnedReview && turnJournal.Selected==first && turnJournal.ChainOwner==me &&
                        turnJournal.ChainCount==t.Hits[me+1],"jump straight to the first manual chain");
                    CheckThat(turnJournal[first].Double && turnJournal[first].Verb==5 &&
                        !pictureNote.text.Contains("×2"),"the move and multiplier occupy one line");
                    CheckStripLabel(pictureTitle,"휘두르기 ×2");
                    Debug.Log("FESTIVAL_FIRST_MOVE_OK verb=5 doubled=1");
                    Shot("brief-first-photo");
                    CheckThat(ReviewKeys(k=>k==KeyCode.Escape),"return to next card");
                    yield return end;
                    CheckThat(ReviewKeys(k=>k==KeyCode.UpArrow) && turnJournal.Selected==first,"keyboard first result");
                    yield return end;
                    SimpleClick("turnPhotoClose");
                    yield return end;
                    CheckThat(!PinnedReview && !t.Chosen(me) && turnTip==1 && game.Now==now,"no vote or extra credit");
                    Debug.Log("FESTIVAL_FIRST_CARD_OK index="+first+" hits="+t.Hits[me+1]+" line="+result);
                    showHands=false;
                    yield return end;
                    CheckThat(!receiptTip && logTip && !pastLink && MyCardChain()<0 &&
                        !options.Exists(o=>o.Active && o.Id=="turnFirstCard"),"record cue when prior totals hidden");
                    SimpleClick("turnRecord");
                    yield return end;
                    CheckThat(ShowingHistory && !StampTurn(5),"read record instead of stamping");
                    VisibleLines(turnHelp);
                    VisibleLines(turnCheers);
                    Shot("brief-turn-record");
                    Select("turnRecord");
                    showHands=true;
                    yield return end;
                    CheckThat(!ShowingHistory && receiptTip,"recover previous suggestion");
                    doors++;
                } else {
                    CheckThat(oddsTip && !receiptTip && !logTip,"one probability cue");
                    Shot("brief-coach-odds");
                    SimpleClick("turnGuide");
                    yield return end;
                    CheckThat(turnGuide && !StampTurn(5),"read rules without choosing a move");
                    CheckSummaryRules();
                    CheckThat(game.Turn.Draws>=2 && summaryHint==null,"real history replaces first instruction");
                    Shot("brief-summary-history");
                    Activate("turnGuide");
                    yield return end;
                    CheckThat(!turnGuide && oddsTip,"return to probability cue");
                    doors++;
                }
                CheckThat(game.Now==now && turnTip==lesson && !t.Chosen(me),"no credit for opening details");
                SimpleClick(TurnButtons[lesson]);
                yield return end;
                CheckThat(t.Chosen(me) && (lesson==2?!coaching:turnTip==lesson+1),"credit manual selection "+lesson);
                if(lesson==2) break;
                for(int tick=0;tick<5000 && game.Phase!=Phase.Result && (!game.Picking || game.Turn.Id==id);tick++) {
                    local.Tick();
                    turnJournal.Observe(game);
                }
                yield return end;
            }
            ToggleCoach();
            CheckThat(coaching && turnTip==0,"T can restart the short guide");
            Debug.Log("FESTIVAL_BRIEF_LESSON_OK picks=3 tabs="+doors+" restart=1");
        }

        // Use the shipping buttons from title to title. Only shorten ticks
        // when no human decision is pending, and fix the test seed.
        IEnumerator CheckFirstRun()
        {
            var end=new WaitForEndOfFrame();
            ExitRoom();
            readStory=false;
            coaching=showHands=true;
            turnTip=0;
            ticketPointer=new Vector2(780,804);
            yield return end;
            PlayerPrefs.DeleteKey(TutorialKey);
            SimpleClick("solo");
            yield return end;
            CheckThat(tutorial==TutorialStep.Pick && tutorialFromSolo,"first solo tutorial");
            SimpleClick("turnSlam");
            yield return ReachLesson(TutorialStep.EnemyHit,false);
            SimpleClick("tutorialNext");
            yield return ReachLesson(TutorialStep.TeamHit,false);
            SimpleClick("tutorialNext");
            yield return ReachLesson(TutorialStep.Past,false);
            SimpleClick("tutorialNext");
            yield return end;
            SimpleClick("tutorialSolo");
            yield return end;
            CheckThat(page==Page.Opening && !Tutoring && !NeedsTutorial && coaching && turnTip==0,
                "tutorial leads to first story without consuming live coach");
            SimpleClick("continue");
            yield return end;
            CheckThat(page==Page.Draft,"story leads to staff");
            SimpleClick("hero2");
            yield return end;
            turnRunSeed=FindQuickResult(true);
            marathonTurns=true;
            SimpleClick("start");
            marathonTurns=false;
            displayAt=Clock+180;
            yield return end;
            CheckThat(ShortPreview && !OnNight && me==2,"new player preview");
            VisibleLines(SealReminder);
            int previews=0,picks=0,limit=24000;
            while(game.Phase!=Phase.Result && --limit>0) {
                if(game.Phase==Phase.Draw) {
                    yield return end;
                    CheckThat(ShortPreview && options[0].Id=="skip","next stage starts folded "+previews);
                    if(game.Stage==2) {
                        SimpleClick("viewDraw");
                        yield return end;
                        CheckThat(studyOdds && fullPreview,"read the final rule");
                        VisibleLines("결정타가 아니면 반대편이 피해만큼 회복합니다.");
                        VisibleLines("Space   전투 시작");
                        foreach(var text in GetComponentsInChildren<Text>())
                            CheckThat(!text.isActiveAndEnabled || text.text!="Space로 전투 시작","one start action");
                        Shot("brief-bite");
                        SimpleClick("viewDraw");
                        yield return end;
                    }
                    SimpleClick("skip");
                    previews++;
                    continue;
                }
                if(game.Picking && !game.Turn.Chosen(me)) {
                    yield return end;
                    SimpleCards();
                    SimpleClick(TurnButtons[picks%4]);
                    yield return end;
                    CheckThat(game.Turn.Chosen(me),"manual confirmation "+picks);
                    picks++;
                }
                local.Tick();
                turnJournal.Observe(game);
            }
            yield return end;
            CheckThat(limit>0 && picks>=3 && previews>1 && ShortResult && !coaching && game.Won,"first run result");
            SimpleClick("exit");
            yield return end;
            CheckThat(page==Page.Home && !network && game==null && !homeExtras,"home after full game");
            Debug.Log("FESTIVAL_BRIEF_PATH_OK stages="+previews+" choices="+picks+" exit=home");
        }

        IEnumerator CheckClinicPreview()
        {
            var end=new WaitForEndOfFrame();
            selected=0;
            nightMode=false;
            shiftLevel=0;
            Practice(8u);
            displayAt=Clock+180;
            while(game.Stage==0 && game.Phase!=Phase.Result && game.Now<15000) StepPractice(local);
            yield return end;
            CheckThat(ShortPreview && game.Rule==MarketRule.Clinic && game.Players[me].LastSeal==4,
                "natural double healing semifinal");
            VisibleLines("이번 경기   ·   양쪽 회복량 2배");
            VisibleLines("적을 회복시키면 팀 체력 8 회복");
            Shot("brief-clinic");
            SimpleClick("viewDraw");
            yield return end;
            VisibleLines("적을 회복시키면 팀 체력 8 회복");
            VisibleLines("동료를 때리면 맞은 동료 4 회복");
            VisibleLines("회복받으면 팀 체력 4 추가 회복");
            VisibleLines("회복되면 아무에게나 피해 4");
            CheckThat(Roster.Effects[4]=="적을 회복시키면 팀 체력 4 회복" &&
                Roster.EffectsFor(MarketRule.Clinic)[1]=="맞으면 팀 체력 4 회복" &&
                Roster.EffectsFor(MarketRule.Clinic)[0]==Roster.Effects[0],"damage and base effects unchanged");
            Shot("brief-clinic-full");
            ExitRoom();
            yield return end;
            Debug.Log("FESTIVAL_CLINIC_OK heals=4 unchanged=2 views=2");
        }

        const int PreviewRoute=3271;

        uint FullPreviewSeed()
        {
            // Some losses carry the team directly to the next boss. Find
            // an ordinary route that includes all eighteen streets as well.
            for(uint seed=1;seed<=100;seed++) {
                var trip=new PracticeRound(seed,selected,new NightRoutes(PreviewRoute).Next(),
                    Notes.Shelf,true,shiftLevel,specialShow,waiver:waiverTour);
                while(trip.State.Phase!=Phase.Result && trip.State.Now<75000) StepPractice(trip);
                if(trip.State.Phase==Phase.Result && trip.State.Night.Played==24) return seed;
            }
            throw new System.InvalidOperationException("no complete expedition");
        }

        IEnumerator CheckGiftBrief()
        {
            var end=new WaitForEndOfFrame();
            var mine=Trip.Kits[me];
            int now=game.Now;
            CheckThat(GiftHints.Length==NightCatalog.Families,"all gift families");
            int labels=VisibleLines("원하는 선물을 표시하세요. 실제 선물은 무작위입니다.");
            for(int i=1;i<=3;i++) {
                SimpleClick("nightWish"+i);
                yield return end;
                CheckThat(mine.Wish==i && game.Now==now,"mark gift "+i);
                VisibleLines("내 선택");
                VisibleLines(i+"    "+NightCatalog.Part[mine.Gifts[i-1]]);
                VisibleLines(GiftHint(mine.Gifts[i-1]));
            }
            SimpleClick("nightWish3");
            yield return end;
            CheckThat(mine.Wish==0 && VisibleLines()==labels,"undo gift");
            SimpleClick("nightWish2");
            yield return end;
            Shot("brief-wish");
            SimpleClick("viewDraw");
            yield return end;
            int expanded=VisibleLines("간단히");
            CheckThat(!ShortPreview && labels<expanded && mine.Wish==2,"details keep wish");
            SimpleTarget("nightWish2");
            Shot("brief-wish-more");
            SimpleClick("viewDraw");
            yield return end;
            CheckThat(ShortPreview && game.Now==now && mine.Wish==2,"gift preference preserved");
            CheckPreviewNumbers();
            Debug.Log("FESTIVAL_BRIEF_GIFT_OK simple="+labels+" full="+expanded+" wishes=3 undo=1");
        }

        // Measure the actual Korean font and compact card size in this build.
        // No test draws or changes to a player's kit are needed.
        void CheckBriefCopy(int example,bool opening)
        {
            var labels=GetComponentsInChildren<Text>();
            TextGenerationSettings Style(string value)
            {
                foreach(var label in labels) if(label.isActiveAndEnabled && label.text==value)
                    return label.GetGenerationSettings(label.rectTransform.rect.size);
                throw new System.InvalidOperationException("Missing equipment text "+value);
            }
            var name=Style(NightCatalog.Label(example));
            var sample=GearTip.For(example);
            var first=Style(opening?sample.First:NightCatalog.Info(example));
            var second=opening?Style(sample.Second):first;
            int count=0,min=99;
            using(var measure=new TextGenerator()) {
                void Fits(string line,TextGenerationSettings style,int limit,int lines)
                {
                    CheckThat(!string.IsNullOrWhiteSpace(line) && measure.Populate(line,style) &&
                        measure.characterCountVisible>=line.Length && measure.lineCount<=lines &&
                        measure.fontSizeUsedForBestFit>=limit,"compact card text "+line+" size "+measure.fontSizeUsedForBestFit);
                    min=Mathf.Min(min,measure.fontSizeUsedForBestFit);
                }
                void Card(int code)
                {
                    Fits(NightCatalog.Label(code),name,19,1);
                    if(opening) {
                        var tip=GearTip.For(code);
                        Fits(tip.First,first,19,1);
                        Fits(tip.Second,second,19,1);
                    } else Fits(NightCatalog.Info(code),first,18,3);
                    count++;
                }
                for(int code=0;code<NightCatalog.SuitBase;code++) {
                    if(code<NightCatalog.FormBase) {
                        bool starter=NightCatalog.Fits(1,code) || NightCatalog.Fits(2,code);
                        if(opening && !starter) continue;
                        if(!opening && (NightCatalog.Fits(0,code) || NightCatalog.Fits(1,code))) continue;
                    }
                    Card(code);
                }
                if(!opening) for(int code=NightRecipe.Start;code<=NightRecipe.End;code++) Card(code);
            }
            CheckThat(count==(opening?112:256),"all compact labels "+count);
            Debug.Log("FESTIVAL_BRIEF_TEXT_OK cards="+count+" min="+min);
        }

        IEnumerator CheckPreviewGear()
        {
            var end=new WaitForEndOfFrame();
            int now=game.Now;
            var kit=Trip.Kits[me];
            // Coming from the full roster must not redirect my two items to
            // the last teammate I inspected there.
            gearSeat=(me+1)%game.Count;
            for(int slot=1;slot<=2;slot++) {
                string key=slot==1?"nightGearWeapon":"nightGearSkill";
                int code=kit.CardCode(slot,Trip.Recipes);
                var rect=SimpleTarget(key);
                var tip=GearTip.For(code);
                ticketPointer=rect.center;
                yield return end;
                CheckPreviewNumbers();
                VisibleLines(NightCatalog.Label(code));
                if(tip.First!=null) { VisibleLines(tip.First); VisibleLines(tip.Second); }
                if(slot==1) {
                    CheckBriefCopy(code,true);
                    Shot("brief-weapon");
                }
                SimpleClick(key);
                yield return end;
                CheckThat(ReadingNight && nightSeat==me && nightSlot==slot && nightTab==0 &&
                    !options.Exists(o=>o.Id=="skip"),"my actual equipment "+slot);
                CheckThat(ReadSheetKeys(k=>k==KeyCode.Escape,k=>false),"close equipment");
                yield return end;
                CheckThat(!ReadingNight && ShortPreview && game.Now==now && rect==SimpleTarget(key),
                    "back to the same gear and draw");
            }
            ticketPointer=new Vector2(820,728);
            yield return end;
            // Keyboard users can go left from Start to the two adjacent
            // cards. Esc must not leave Enter pointing at Start afterwards.
            focus=options.FindIndex(o=>o.Id=="skip");
            CheckThat(focus>=0,"keyboard start");
            for(int slot=2;slot>=1;slot--) {
                string key=slot==2?"nightGearSkill":"nightGearWeapon";
                MoveChoice(-1);
                yield return end;
                CheckThat(!focusMouse && options[focus].Id==key,"left to "+key);
                VisibleLines(GearTip.For(kit.CardCode(slot,Trip.Recipes)).First);
                Confirm(options[focus].Id);
                yield return end;
                CheckThat(ReadingNight && nightSeat==me && nightSlot==slot &&
                    ReadSheetKeys(k=>k==KeyCode.Escape,k=>false),"read and close "+key);
                yield return end;
                CheckThat(!ReadingNight && ShortPreview && !focusMouse && options[focus].Id==key &&
                    game.Now==now,"return to "+key);
            }
            Debug.Log("FESTIVAL_BRIEF_GEAR_OK cards=2 keyboard=2 sameDraw=1");
        }

        IEnumerator CheckBossRecap()
        {
            var end=new WaitForEndOfFrame();
            int key=Trip.Key;
            while(Replay && game.Now<75000) {
                var beat=new HitBeat(game,game.Now);
                if(beat.Recap && beat.Finisher && beat.Landed) {
                    displayAt=Clock+90;
                    yield return end;
                    string outcome=StopScore(NightFinish.Read(game));
                    CheckLastExchange(beat,key,outcome);
                    if(Trip.Final) {
                        Shot("brief-bus-recap");
                        // A player who missed the forecast must still see the verdict.
                        var saved=prediction;
                        prediction=default;
                        yield return end;
                        CheckLastExchange(beat,key,outcome);
                        prediction=saved;
                    }
                    yield break;
                }
                StepPractice(local);
            }
            CheckThat(false,"boss replay contact "+key);
        }

        IEnumerator CheckFullTrip()
        {
            var end=new WaitForEndOfFrame();
            SimpleClick("solo");
            yield return end;
            SimpleClick("nightSwitch");
            yield return end;
            SimpleClick("hero2");
            yield return end;
            nightRoutes=new NightRoutes(PreviewRoute);
            turnRunSeed=FullPreviewSeed();
            marathonTurns=true;
            SimpleClick("start");
            marathonTurns=false;
            int stops=0,opened=0,drops=0,bosses=0,recaps=0;
            while(game.Phase!=Phase.Result && game.Now<75000 && stops<24) {
                var n=Trip;
                displayAt=Clock+90;
                int stop=n.Key;
                float until=Clock+30;
                do { yield return end; } while(prediction.Battles==0 && Clock<until);
                CheckThat(ShortPreview && stop==stops && options[0].Id=="skip","route "+stop);
                CheckPreviewNumbers();
                CheckExpeditionOdds();
                if(n.Boss) {
                    bosses++;
                    if(n.GiftRound) VisibleLines("승리 보상  승차권 1장    ·    전투 후 선물 교환");
                    else VisibleLines(n.Final?"이 보스를 쓰러뜨리면 최종 승리":"이기면 승차권 1장  ·  져도 다음 구역으로");
                    if(bosses==1) Shot("brief-boss-goal");
                }
                if(stop==0) {
                    CheckThat(!options.Exists(c=>c.Id=="nightPrevious"),"no previous battle before the first");
                    VisibleLines("무기와 스킬은 전투 중 자동으로 발동합니다.");
                    VisibleLines("내 무기");
                    VisibleLines("내 스킬");
                    Shot("brief-first");
                    yield return CheckPreviewGear();
                    CheckThat(!ViewKeys(k=>k==KeyCode.H) && ReadSheetKeys(k=>k==KeyCode.H,k=>false),
                        "open traffic shortcut");
                    yield return end;
                    CheckThat(ReadingNight && nightTab==8 && !ViewKeys(k=>k==KeyCode.Slash),"traffic above layout");
                    CheckThat(ReadSheetKeys(k=>k==KeyCode.H,k=>false),"close traffic");
                    yield return end;
                    CheckThat(ViewKeys(k=>k==KeyCode.Slash) && fullPreview,"view forecast details");
                    yield return end;
                    CheckThat(ViewKeys(k=>k==KeyCode.Escape) && ShortPreview,"back to forecast");
                    yield return end;
                } else if(stop==1) {
                    Shot("brief-second");
                    int now=game.Now;
                    CheckThat(PreviousStop()==0 && ReadSheetKeys(k=>k==KeyCode.Home,k=>false),
                        "open the previous battle between stops");
                    yield return end;
                    CheckThat(ReadingNight && nightTab==1 && stopKey==0 && game.Now==now,
                        "same route, last fight selected");
                    VisibleLines(StopHeadline(stopHistory[0]));
                    Shot("brief-previous");
                    Select("nightTab2"); yield return end;
                    SimpleClick("nightPrevious"); yield return end;
                    CheckThat(ReadingNight && nightTab==1 && stopKey==0,"empty log links back to the previous battle");
                    Select("nightClose"); yield return end;
                    CheckThat(ShortPreview && game.Now==now,"return to the same briefing without starting");
                }
                else if(n.GiftRound) yield return CheckGiftBrief();
                else if(n.Final) {
                    VisibleLines("승차권 "+n.Tickets+"장");
                    VisibleLines("승차권이 많을수록 보스가 자기 기술에 맞기 쉽습니다.");
                    Shot("brief-last");
                }
                if(stop>0 && options.Exists(o=>o.Id=="nightSeat"+me)) {
                    var item=SimpleTarget("nightSeat"+me);
                    ticketPointer=item.center;
                    yield return end;
                    CheckPreviewNumbers();
                    int dropped=DropSlot(stop),tick=game.Now;
                    if(drops==0) {
                        CheckBriefCopy(n.Kits[me].CardCode(dropped,n.Recipes),false);
                        Shot("brief-drop");
                    }
                    SimpleClick("nightSeat"+me);
                    yield return end;
                    CheckThat(ReadingNight && nightSeat==me && nightSlot==dropped,"inspect actual drop "+stop);
                    CheckThat(ReadSheetKeys(k=>k==KeyCode.Escape,k=>false),"close actual drop");
                    ticketPointer=new Vector2(820,728);
                    yield return end;
                    CheckThat(ShortPreview && game.Now==tick && SimpleTarget("nightSeat"+me)==item,
                        "inspect and return without advancing "+stop);
                    drops++;
                }
                SimpleClick("skip");
                yield return end;
                CheckThat(SimpleFight && game.Picking,"same controls at stop "+stop);
                while(InFight && game.Now<75000) StepPractice(local);
                CheckThat(Replay,"natural end "+stop);
                if(stop==0) {
                    while(Replay && game.Age<=HitBeat.Flight) StepPractice(local);
                    yield return end;
                }
                if(n.Boss) yield return end;
                if(n.GiftRound) {
                    int receiver=n.GiftFor(me);
                    NightAction("nightOpen");
                    CheckThat(!CanOpenGift && n.Kits[receiver].Unwrapped<0,"last blow cannot open a parcel");
                    while(Replay && game.Age<28) StepPractice(local);
                    yield return end;
                    Shot("brief-wrap");
                    CheckThat(CanOpenGift,"parcel has a visible button");
                    SimpleClick("nightOpen");
                    int prize=n.Kits[receiver].Unwrapped;
                    CheckThat(!CanOpenGift && prize>=0,"opened once");
                    NightAction("nightOpen");
                    CheckThat(n.Kits[receiver].Unwrapped==prize,"no second gift");
                    while(Replay && game.Age<100) StepPractice(local);
                    yield return end;
                    CheckThat(!options.Exists(c=>c.Id=="nightOpen"),"opened parcel button retired");
                    VisibleLines(Mathf.CeilToInt((n.Replay-game.Age)/(float)Frame.Rate)+"초 뒤 마지막 구역으로");
                    Shot("brief-unwrap");
                    foreach(var k in n.Kits) if(k.Unwrapped>=0) opened++;
                    CheckThat(opened==game.Count,"friends received gifts");
                } else if(n.Boss) {
                    yield return CheckBossRecap();
                    recaps++;
                }
                while(Replay && game.Now<75000) StepPractice(local);
                stops++;
            }
            yield return end;
            CheckThat(stops==24 && ShortResult && Trip.Final,"last bus summary");
            CheckThat(bosses==6,"five tickets and one final boss");
            CheckTripTicket();
            Debug.Log("FESTIVAL_BOSS_GOALS_OK ticket=5 bus=1");
            CheckThat(recaps==5,"four district recaps and the bus");
            Debug.Log("FESTIVAL_BOSS_REPLAY_OK compared="+recaps+" unseen=1");
            yield return CheckPeakLink();
            CheckThat(ViewKeys(k=>k==KeyCode.Slash) && !ShortResult,"view whole record");
            yield return end;
            CheckThat(ViewKeys(k=>k==KeyCode.KeypadDivide) && ShortResult,"fold whole record");
            yield return end;
            SimpleClick("exit");
            yield return end;
            CheckThat(page==Page.Home && game==null && !homeExtras,"leave expedition");
            CheckThat(drops>0,"at least one item inspected");
            Debug.Log("FESTIVAL_BRIEF_DROPS_OK slots="+drops);
            Debug.Log("FESTIVAL_BRIEF_ROUTE_OK stops="+stops+" gifts="+opened+" exit=home");
        }

        IEnumerator CheckBriefing()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            coaching=true;
            turnTip=0;
            selected=2;
            trialRoutes=new NightRoutes(17021);
            ticketPointer=new Vector2(820,728);
            for(int scene=0;scene<4;scene++) {
                nightMode=scene!=0;
                trialZone=scene==2?6:-1;
                bossTrial=scene==3;
                feedback=scene==2?0:2;
                Practice((uint)(188+scene*131));
                for(int i=0;i<30 && game.Phase==Phase.Draw;i++) local.Tick();
                displayAt=Clock+90;
                float until=Clock+30;
                do { yield return end; }
                while((scene==0?openingWins<0:prediction.Battles==0) && Clock<until);
                CheckThat(CanRead && ShortPreview && !detailedBattle,"opening layout "+scene);
                if(scene==0) CheckOdds();
                else CheckExpeditionOdds();
                CheckThat(options[0].Id=="skip" && !options.Exists(c=>c.Id=="oddsMore" || c.Id=="nightSheet"),
                    "start is first and deep pages stay folded");
                int initial=VisibleLines("난이도"),now=game.Now;
                if(scene==0 || scene==3) VisibleLines("상대 체력을 0으로 만드세요.");
                CheckPreviewNumbers();
                var guideArea=SimpleTarget("turnGuide");
                var toggleArea=SimpleTarget("viewDraw");
                Shot("brief-start"+scene);
                SimpleClick("viewDraw");
                yield return end;
                int full=VisibleLines("간단히");
                CheckThat(SimpleTarget("turnGuide")==guideArea && SimpleTarget("viewDraw")==toggleArea,
                    "buttons stay at the same coordinates when expanded");
                foreach(var line in GetComponentsInChildren<Text>())
                    CheckThat(!line.isActiveAndEnabled || (!line.text.Contains("승률") && !line.text.Contains("모의전") &&
                        !line.text.Contains("확률") && !line.text.Contains("초 뒤 시작")),"no forecast after expanding "+line.text);
                CheckThat(fullPreview && !ShortPreview && full>initial && game.Now==now,"expand without advancing "+scene);
                if(scene<2) Shot("brief-more"+scene);
                SimpleClick("viewDraw");
                yield return end;
                CheckThat(ShortPreview && VisibleLines()==initial && game.Now==now,"return to same public draw");
                SimpleClick("turnGuide");
                yield return end;
                CheckThat(turnGuide && !options.Exists(c=>c.Id=="skip"),"guide covers start");
                CheckSummaryRules();
                if(scene<2) Shot("brief-summary"+scene);
                Activate("turnGuide");
                yield return end;
                if(scene==0) {
                    Activate("oddsMore");
                    yield return end;
                    CheckThat(detailsOpen && !ShortPreview,"P shows rules");
                    VisibleLines("전투 규칙");
                    VisibleLines("이번 라운드 도장");
                    Shot("brief-rules");
                    Activate("oddsMore");
                    yield return end;
                    Activate("readMore");
                    yield return end;
                    CheckThat(allFirstStamps && !ShortPreview,"R expands starting seals");
                    Activate("readMore");
                    yield return end;
                } else if(scene==1) {
                    Activate("nightTeamGear");
                    yield return end;
                    CheckThat(teamGear && !ShortPreview,"V expands team equipment");
                    Activate("nightTeamGear");
                    yield return end;
                } else SimpleTarget("nightRoll");
                CheckThat(ShortPreview && game.Now==now,"reading keeps the draw");
                CheckPreviewNumbers();
                SimpleClick("skip");
                yield return end;
                CheckThat(SimpleFight && game.Picking && !detailedBattle,"start to four actions "+scene);
                SimpleCards();
                if(scene==0) yield return CheckFirstPicks();
                Debug.Log("FESTIVAL_BRIEF_LABELS scene="+scene+" simple="+initial+" full="+full);
            }
            yield return CheckFirstRun();
            yield return CheckFullTrip();
            yield return CheckClinicPreview();
            ticketPointer=null;
            Debug.Log("FESTIVAL_BRIEF_OK scenes=4 difficulty=4 health=4 predictions=0 starts=4");
        }
    }
}
#endif
