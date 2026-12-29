#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        UnityEngine.UI.Text printedDraw,printedRate;

        IEnumerator CheckDrawLabels()
        {
            var end=new WaitForEndOfFrame();
            nightMode=bossTrial=false;
            trialZone=-1;
            shiftLevel=0;
            int seen=0,masked=0,flights=0,full=0,pair=0;
            for(uint seed=1;seed<=60 && (seen!=4095 || full==0 || pair==0 || masked!=7);seed++) {
                feedback=(int)(seed%3);
                selected=(int)seed%4;
                Practice(seed);
                displayAt=Clock+180;
                int limit=20000;
                while(game.Phase!=Phase.Result && --limit>0) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || game.Now-h.At!=HitBeat.Flight-1) continue;
                    var t=game.Turn;
                    int skip=t.Kind!=Surprise.Normal || t.Gilded!=0?1:h.Order!=0?2:h.From<0?4:0;
                    if(skip!=0) {
                        if((masked&skip)!=0) continue;
                        StepPractice(local); yield return end;
                        CheckThat(!printedDraw && !printedRate,"no basic rate on event, follow-up or rival "+skip);
                        masked|=skip;
                        continue;
                    }
                    int kind=h.To<0?h.Delta<0?0:3:h.Delta<0?1:2;
                    int table=game.Rule==MarketRule.Knot?1:game.Rule==MarketRule.Tonic?2:0;
                    int bit=1<<(table*4+kind);
                    if((seen&bit)!=0 && (full!=0 || h.Delta!=0) && (pair!=0 || h.Partner<0)) continue;
                    yield return end;
                    CheckThat(!printedDraw && !printedRate,"do not show category before arrival");
                    flights++;
                    StepPractice(local); yield return end;
                    int percent=(table==0?"6211":table==1?"4411":"5122")[kind]-'0';
                    CheckStripLabel(printedDraw,OddsLabels[kind]);
                    CheckStripLabel(printedRate,percent*10+"%");
                    CheckThat(h==headlineShown && printedRate.cachedTextGenerator.fontSizeUsedForBestFit>=24 &&
                        printedDraw.cachedTextGenerator.fontSizeUsedForBestFit>=22,"legible draw on contact");
                    if((seen&bit)==0) Shot("draw-"+table+"-"+kind);
                    if(h.Delta==0 && full++==0) Shot("draw-full");
                    if(h.Partner>=0 && pair++==0) Shot("draw-pair");
                    seen|=bit;
                }
                CheckThat(limit>0,"draw label sample ends");
            }
            feedback=2;
            CheckThat(seen==4095 && full>0 && pair>0 && masked==7,"draw label coverage "+seen+"/"+masked);
            Debug.Log("FESTIVAL_DRAW_LABELS_OK tables=3 outcomes=12 hidden=3 full="+full+" pairs="+pair+" flights="+flights);
        }

        Vector2? ticketPointer;
        float? previewAge;
        int stampUnderFoot=-1;
        void CheckPreviewFeet()
        {
            int samples=0,soles=0,reveal=0;
            for(int hero=0;hero<4;hero++) for(int card=0;card<4;card++)
            foreach(bool left in new[]{true,false}) foreach(float size in new[]{98f,160f}) {
                float previous=-1;
                for(int step=0;step<=TurnTable.Spin*4;step++) {
                    float at=step*.25f;
                    float age=RevealAge(card,at/TurnTable.Spin);
                    CheckThat(age>previous && age<=12,"draw always plays forward");
                    previous=age;
                    var f=new Figure {Left=left,Size=size,Ground=new Vector2(800,500)};
                    PreviewGesture(ref f,hero,card,age);
                    if(step==0) CheckThat(f.Pose==4,"start on the rear foot");
                    if(at==3) CheckThat(f.Pose==StubPoses[card],"match the ticket at the punch");
                    if(at==TurnTable.Spin) CheckThat(f.Pose==0 && f.Tilt==0 && f.Lift==0 &&
                        f.Ground==new Vector2(800,500),"arrive back at rest");
                    reveal++;
                }
                for(int n=0;n<=48;n++) {
                    float tick=n*.25f;
                    var f=new Figure { Left=left, Size=size, Ground=new Vector2(800,500) };
                    PreviewGesture(ref f,hero,card,tick);
                    float reach=(left?-1:1)*(f.Ground.x-800)/size;
                    CheckThat(Mathf.Abs(reach)<.23f && f.Lift<size*.36f,"short rehearsal");
                    if(tick==CardPoseAt(card)) CheckThat(f.Pose==StubPoses[card],"ticket pose "+card);
                    if(card==2 && tick==5) CheckThat(reach>.12f,"run towards centre");
                    if(card==1 && tick==5) CheckThat(f.Lift>=.22f*size,"jump off ground");
                    if(tick>=12) CheckThat(f.Pose==0 && reach==0 && f.Lift==0 && f.Tilt==0,"return home");
                    if(f.Pose!=1 && Mathf.Abs(f.Tilt)>.001f) {
                        var map=new PoseMap(f,hero);
                        var points=Marks(hero,f.Drawing);
                        float shoe=Mathf.Max(map.Offset(points.Back).y,map.Offset(points.Front).y)-f.Lift;
                        bool air=card==3 && tick>2 && tick<6;
                        CheckThat(air?shoe<0:Mathf.Abs(shoe)<.01f,"rehearsal sole "+hero+"/"+card+" at "+tick);
                        if(!air) soles++;
                    }
                    samples++;
                }
            }
            Debug.Log("FESTIVAL_PREVIEW_FEET_OK samples="+samples+" planted="+soles);
            Debug.Log("FESTIVAL_CREW_REVEAL_OK samples="+reveal+" poses=4 crew=4");
        }

        IEnumerator CheckPreviewReturn(int scene,int card)
        {
            var end=new WaitForEndOfFrame();
            previewAge=1;
            yield return end;
            CheckThat(cast[me].Pose==4 && stampUnderFoot<0,"prepare before gesture");
            previewAge=CardPoseAt(card);
            yield return end;
            CheckThat(cast[me].Pose==StubPoses[card] && stampUnderFoot==card,"own gesture and print "+scene+"/"+card);
            if(scene==0) Shot("try-"+card);
            if(card==1) {
                CheckThat(cast[me].Lift>20,"visible jump");
                previewAge=9;
                yield return end;
                CheckThat(cast[me].Pose==4 && cast[me].Lift<10 && stampUnderFoot==1,"jump landing");
                if(scene==0) Shot("try-land");
            }
            previewAge=200;
            yield return end;
            CheckThat(cast[me].Pose==0 && cast[me].Tilt==0 && cast[me].Lift==0 && raisedCard==card && stampUnderFoot<0 &&
                !visibleTurn.Active(me) && litReceiver<0,"idle after local gesture "+scene+"/"+card+
                " pose="+cast[me].Pose+" tilt="+cast[me].Tilt+" lift="+cast[me].Lift);
            feedback=1;
            previewAge=3;
            yield return end;
            CheckThat(cast[me].Pose==StubPoses[card] && cast[me].Tilt==0 && cast[me].Lift==0 && stampUnderFoot<0,"reduced key pose");
            previewAge=12;
            yield return end;
            CheckThat(cast[me].Pose==0 && cast[me].Tilt==0 && cast[me].Lift==0,"reduced recovery");
            feedback=2;
            previewAge=null;
        }

        int lessonFrame,introSeats,readySeats;
        UnityEngine.UI.Text pickPrompt,pastLabel,trayClock,trayNote,trayTask;
        int entryFlags;
        UnityEngine.UI.Text entryQuote,stubQuote;
        readonly UnityEngine.UI.Text[] entryKeys=new UnityEngine.UI.Text[4], entryActions=new UnityEngine.UI.Text[4];

        void CheckOpeningLabels(int locked=-1)
        {
            CheckThat(entryFlags==15,"four plain gesture cards");
            for(int i=0;i<4;i++) {
                CheckThat(entryActions[i].text==Gestures[i] &&
                    entryActions[i].cachedTextGenerator.fontSizeUsedForBestFit>=29,"large action "+i);
                CheckThat(entryKeys[i].text==(i==locked?"확정":TurnKey(i)) &&
                    entryKeys[i].cachedTextGenerator.fontSizeUsedForBestFit>=19,"current key "+i);
            }
        }

        IEnumerator CheckOpeningPreview(TurnState t)
        {
            var end=new WaitForEndOfFrame();
            int now=game.Now,inputs=game.Players[me].Inputs,ready=t.Ready;
            var original=new FightKeys();
            original.CopyFrom(keys);
            for(int preset=0;preset<2;preset++) {
                keys.Reset(preset==1);
                browseTurn=-1;
                focusMouse=false;
                for(int card=0;card<4;card++) {
                    CheckThat(BrowseTickets(k=>k==KeyCode.RightArrow),"first preview keys");
                    previewAge=CardPoseAt(card);
                    yield return end;
                    CheckOpeningLabels();
                    CheckTicketPrompt("Enter로 확정","← →  동작 바꾸기","네 장 모두 확률은 같아");
                    CheckThat(raisedCard==card && cast[me].Pose==StubPoses[card] && entryQuote &&
                        entryQuote.text=="“"+Outtake.Boasts[card]+"”" &&
                        entryQuote.cachedTextGenerator.fontSizeUsedForBestFit>=21,"one local quote "+card);
                    if(preset==0 && card==3) Shot("lesson-preview");
                }
            }
            previewAge=null;
            keys.CopyFrom(original);
            browseTurn=-1;
            focusMouse=true;
            ticketPointer=options.Find(c=>c.Id==TurnButtons[1]).Bounds.center;
            yield return end;
            CheckTicketPrompt("클릭으로 확정","← →  키보드로 보기","네 장 모두 확률은 같아");
            CheckThat(raisedCard==1 && !t.Chosen(me),"mouse preview preserves the first hint");
            Shot("lesson-mouse");
            ticketPointer=null;
            focusMouse=false;
            yield return end;
            CheckThat(!entryQuote && !t.Chosen(me) && game.Now==now && t.Ready==ready &&
                game.Players[me].Inputs==inputs,"leave preview without revealing or changing the draw");
            Debug.Log("FESTIVAL_FIRST_TICKETS_OK layouts=2 keys=8 previews=8");
        }

        void CheckPrivateTicket(int locked)
        {
            CheckOpeningLabels(locked);
            int seen=0;
            foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                if(!label.isActiveAndEnabled) continue;
                for(int i=0;i<4;i++) if(label.text=="“"+Outtake.Boasts[i]+"”") {
                    CheckThat(locked==i && label==entryQuote,"only my own locked line is visible");
                    seen++;
                }
            }
            CheckThat(seen==(locked<0?0:1),"keep the first gesture private until reveal");
        }

        void CheckEntrySeats(TurnState t)
        {
            int locks=0;
            for(int seat=0;seat<game.Count;seat++) if(t.Chosen(seat)) locks|=1<<seat;
            CheckStripLabel(trayNote,"네 장 모두 확률은 같아");
            CheckStripLabel(pickQueueText,network?"준비  "+t.Ready+" / "+game.Count+"명":"왼쪽부터 차례로 행동해");
            if(!network) CheckStripLabel(trayClock,"클릭 또는 표시된 키");
            CheckThat(trayNote.cachedTextGenerator.fontSizeUsedForBestFit>=22 &&
                trayClock.cachedTextGenerator.fontSizeUsedForBestFit>=20,"first choice and odds together");
            CheckThat(pickPrompt && pickPrompt.text=="동작 하나 선택" &&
                pickPrompt.cachedTextGenerator.fontSizeUsedForBestFit>=29 &&
                !pastLabel && introSeats==(1<<game.Count)-1 && readySeats==locks,"first pick and ready seats");
        }
        UnityEngine.UI.Text lessonText,replayCaption,pickQueueText;

        UnityEngine.UI.Text firstStampText,sameSealText;
        int firstStampMask;

        IEnumerator CheckSealSeats()
        {
            var end=new WaitForEndOfFrame();
            for(int seal=0;seal<Roster.Seals.Length;seal++) {
                selected=seal%4;
                uint seed=1;
                while(seed<128 && new PracticeRound(seed,selected,turns:true,level:shiftLevel)
                    .State.Players[selected].LastSeal!=seal) seed++;
                CheckThat(seed<128,"find first seal "+seal);
                Practice(seed);
                while(game.Age<Reading.Settled) local.Tick();
                yield return end;
                CheckThat(FirstPreview && !allFirstStamps && me==selected &&
                    PreviewSeat(0)==me && firstStampMask==15 && firstStampText &&
                    firstStampText.text==Roster.Effects[seal] &&
                    firstStampText.cachedTextGenerator.fontSizeUsedForBestFit>=22,"seal on chosen employee "+seal);
                int last=-1;
                for(int slot=1;slot<4;slot++) {
                    int seat=PreviewSeat(slot);
                    CheckThat(seat>last && seat<4 && seat!=me,"stable seat order");
                    last=seat;
                }
                if(seal==5) Shot("lesson-long");
                Select("readMore"); yield return end;
                CheckThat(allFirstStamps && !studyOdds,"show crew effects");
            }
            ToggleCoach();
            Practice(188);
            PracticeRate=48;
            for(int n=0;n<60 && game.Phase==Phase.Draw;n++) yield return end;
            PracticeRate=0;
            CheckThat(!FirstPreview && !allFirstStamps && game.Phase==Phase.Fight,"timed start with coach off");
            ToggleCoach();
        }

        IEnumerator CheckFirstPreview()
        {
            var end=new WaitForEndOfFrame();
            int limit=100;
            PracticeRate=96;
            while(game.Age<Reading.Settled && --limit>0) yield return end;
            for(int i=0;i<6;i++) yield return end;
            PracticeRate=0;
            CheckThat(FirstPreview && !studyOdds && game.Age==Reading.Settled && !game.Picking &&
                firstStampMask==(1<<game.Count)-1 && firstStampText &&
                firstStampText.text==Roster.Effects[game.Players[me].LastSeal] &&
                firstStampText.cachedTextGenerator.fontSizeUsedForBestFit>=22,"hold the first seal");
            CheckThat(options[0].Id=="skip" && options[0].Active &&
                options[0].Bounds.Contains(new Vector2(1401,847)),"first start focus and click target");
            int now=game.Now;
            float until=Clock+15;
            while(openingWins<0 && Clock<until) yield return end;
            CheckThat(openingWins>=0 && titleWins>=0 && game.Now==now && FirstPreview,"forecast at rest");
            Shot("lesson-first");
            Select("oddsMore"); yield return end;
            CheckThat(detailsOpen && !studyOdds && game.Now==now && Roster.Seals.Length==6 &&
                sameSealText && sameSealText.text==SealReminder && !sameSealText.text.Contains("%") &&
                sameSealText.cachedTextGenerator.fontSizeUsedForBestFit>=22,"detail preserves first view");
            Shot("lesson-detail");
            Select("oddsMore"); yield return end;
            Select("readMore"); yield return end;
            CheckThat(FirstPreview && allFirstStamps && !studyOdds && game.Now==now,"only expand the stamps");
            Shot("lesson-all");
            Select("readMore"); yield return end;
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && !studyOdds && !allFirstStamps && game.Now==now,"first odds sheet");
            ToggleTurnGuide(); yield return end;
            CheckThat(FirstPreview && !turnGuide && !studyOdds && game.Now==now,"back to first seal");
            ToggleCoach();
            CheckThat(!FirstPreview,"off restores the usual draw");
            ReadLonger();
            ToggleCoach(); yield return end;
            CheckThat(studyOdds && !FirstPreview && game.Now==now,"manual pause survives coach toggle");
            Select("readMore"); yield return end;
            CheckThat(FirstPreview && !studyOdds && game.Now==now,"on permits reading at the same point");
            Confirm(options[0].Id);
            CheckThat(game.Phase==Phase.Fight && game.Hits.Count==0 && !FirstPreview && !studyOdds,
                "one confirmation exits before the first action");
            Debug.Log("FESTIVAL_FIRST_SEAL_OK seats="+game.Count+" tick="+now);
        }

        IEnumerator CheckFirstTotals()
        {
            var end=new WaitForEndOfFrame();
            var seeds=new uint[]{17,21,34,54,106};
            var labels=new[]{"팀 체력 가득","적 -4 · 팀 -2","적 -4 · 팀 +2","적 +4 · 팀 +4","팀 -4 +4 = 0"};
            int original=shiftLevel;
            shiftLevel=0;
            for(int n=0;n<seeds.Length;n++) {
                selected=(int)(seeds[n]%4);
                Practice(seeds[n]);
                displayAt=Clock+90;
                int limit=4000;
                while(!game.Picking && --limit>0) local.Tick();
                yield return end;
                CheckThat(limit>0 && turnTip==0 && pickPrompt,"opening action");
                Select(TurnButtons[0]);
                yield return end;
                CheckThat(turnTip==1,"first stamp earns receipt guide");
                while((!game.Picking || game.Turn.Number==1) && --limit>0) {
                    local.Tick();
                    turnJournal.Observe(game);
                }
                yield return end;
                CheckThat(limit>0 && receiptTip && lessonFrame==me && game.Picking &&
                    !game.Turn.Chosen(me),"a completed turn, before the next choice");
                CheckStripLabel(lessonText,"내 차례   "+labels[n]);
                CheckThat(lessonText.cachedTextGenerator.fontSizeUsedForBestFit>=19,"first totals readable "+n);
                Shot("lesson-total-"+n);
                if(n==4) {
                    turnJournal.Reset();
                    yield return end;
                    CheckStripLabel(lessonText,"내 차례   체력 합계 0");
                }
                ToggleCoach();
                ToggleCoach();
            }
            shiftLevel=original;
            Debug.Log("FESTIVAL_FIRST_TOTALS_OK both=3 capped=1 cancelled=1 incomplete=1");
        }

        // The second tip should still lead somewhere when receipts are
        // hidden. Check both the input mode and the chosen key on screen.
        IEnumerator CheckHiddenTip()
        {
            var end=new WaitForEndOfFrame();
            var oldKeys=new FightKeys();
            oldKeys.CopyFrom(keys);
            int now=game.Now,ready=game.Turn.Ready;
            bool oldHands=showHands;
            try {
                showHands=false;
                var choices=new[]{KeyCode.Tab,KeyCode.RightControl,KeyCode.Mouse4};
                var captions=new[]{"Tab 길게","오른쪽 Ctrl 한 번","마우스 5 길게"};
                for(int i=0;i<choices.Length;i++) {
                    keys.Reset(false);
                    keys.ToggleHistory=i==1;
                    CheckThat(keys.Assign(FightKeys.History,choices[i]),"accessible history binding");
                    ControlHints();
                    yield return end;
                    CheckThat(logTip && !receiptTip && !pastLabel && lessonFrame==-1 && !oddsTip &&
                        game.Now==now && game.Turn.Ready==ready && turnTip==1,"no hidden result or new action");
                    CheckStripLabel(lessonText,captions[i]+(OnNight?"  ·  직원증":"  ·  전투 기록"));
                    CheckThat(lessonText.cachedTextGenerator.fontSizeUsedForBestFit>=19,"readable log shortcut");
                    if(i==1) Shot(OnNight?"lesson-pass-key":"lesson-log-key");
                }
            } finally {
                keys.CopyFrom(oldKeys);
                ControlHints();
                showHands=oldHands;
            }
            yield return end;
        }

        IEnumerator CheckShiftTip()
        {
            var end=new WaitForEndOfFrame();
            int priorLevel=shiftLevel,priorZone=trialZone,priorSign=trialSign;
            bool priorBoss=bossTrial;
            nightMode=true; bossTrial=false; trialZone=16; trialSign=0; selected=2; shiftLevel=0;
            Practice(50);
            displayAt=Clock+135;
            yield return end;
            Select("skip"); yield return end;
            CheckThat(turnTip==0 && game.Picking,"fresh street advice");
            Select(TurnButtons[0]);
            yield return end;
            int guard=4000;
            while((!game.Picking || game.Turn.Number==1) && --guard>0) {
                StepPractice(local);
                turnJournal.Observe(game);
                handRecall.Observe(game);
            }
            yield return end;
            CheckThat(guard>0 && receiptTip && turnTip==1,"ordinary street result");
            yield return CheckHiddenTip();
            int before=game.Now,ready=game.Turn.Ready;
            testHoldHands=true;
            yield return end;
            CheckThat(revealHands && logTip && !receiptTip && !pastLabel && lessonFrame==-1,
                "held hand explains how to see the previous result");
            CheckStripLabel(lessonText,"Shift 놓으면 지난 턴");
            Shot("lesson-hand-key");
            testHoldHands=null;
            yield return end;
            CheckThat(!revealHands && receiptTip && !logTip && lessonFrame==me &&
                game.Now==before && game.Turn.Ready==ready && turnTip==1,"release returns to same lesson");
            ToggleCoach();
            ToggleCoach();
            nightMode=false; bossTrial=priorBoss; trialZone=priorZone; trialSign=priorSign; shiftLevel=priorLevel;
            Debug.Log("FESTIVAL_LOG_TIPS_OK quick=3 night=3 shift=1 resume=1");
        }

        IEnumerator CheckTurnLesson()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            nightMode=false; feedback=2; selected=2;
            bool original=coaching,oldHands=showHands;
            showHands=true;
            int signals=0;
            if(coaching) ToggleCoach();
            ToggleCoach();
            yield return CheckFirstTotals();
            yield return CheckShiftTip();
            yield return CheckSealSeats();
            selected=2;
            Practice(188);
            displayAt=Clock+90;
            yield return end;
            yield return CheckFirstPreview();
            for(int pass=0;pass<=TurnTipCount;pass++) {
                int limit=5000;
                while(game.Phase!=Phase.Result && !game.Picking && --limit>0) local.Tick();
                yield return end;
                var t=game.Turn;
                CheckThat(t.Picking && shownTipTurn==t.Id && coaching && turnTip==Mathf.Max(0,pass-1),
                    "one inline lesson "+pass+" / "+turnTip+" at "+t.Id);
                if(pass==0) {
                    CheckEntrySeats(t);
                    for(int j=0;j<4*Frame.Rate && t.Ready<game.Count-1;j++) local.Tick();
                    yield return end;
                    CheckThat(t.Ready==game.Count-1 && !t.Chosen(me),"other seats first");
                    CheckEntrySeats(t);
                    yield return CheckOpeningPreview(t);
                    int now=game.Now;
                    showHands=false; yield return end;
                    CheckThat(!pastLabel && introSeats==0 && !entryQuote && entryFlags==15 &&
                        game.Now==now && !t.Chosen(me),"explicit trait setting");
                    showHands=true; yield return end;
                }
                if(pass==2) {
                    CheckThat(!pickPrompt && introSeats==0 && pastLabel && pastLabel.text.Contains("지난 턴") &&
                        pastLabel.cachedTextGenerator.fontSizeUsedForBestFit>=19 &&
                        receiptTip && !oddsTip && lessonFrame==me && lessonText &&
                        t.Hits[me+1]==3 && t.Team[me+1]==2 && t.Foe[me+1]==0 &&
                        lessonText.text=="내 차례 합계   팀 +2" &&
                        lessonText.cachedTextGenerator.fontSizeUsedForBestFit>=19,"own result explanation");
                    var cut=options.Find(c=>c.Id=="turnCut");
                    CheckThat(cut.Active && cut.Bounds.Contains(new Vector2(770,167)) &&
                        options.FindAll(c=>c.Id=="turnCut").Count==1 && replayCaption &&
                        replayCaption.cachedTextGenerator.fontSizeUsedForBestFit>=19 &&
                        replayCaption.text.Contains("적만 칠게!") && replayCaption.text.EndsWith("피해 4"),
                        "one readable replay link");
                    int now=game.Now;
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen && comicIndex==0 && comicTurn==t.Id && !t.Chosen(me),"replay previous joke");
                    Select("turnCutBack"); yield return end;
                    CheckThat(!ComicOpen && game.Now==now && turnTip==1 && !t.Chosen(me),"return without picking");
                    Select("turnRecap"); yield return end;
                    Select("turnAuto"); yield return end;
                    CheckThat(PinnedReview && automatic && !t.Chosen(me),"pause the solo automatic ticket");
                    CheckTicketPrompt("다음 동작 선택","자동 선택 잠시 멈춤","지난 턴 보는 중");
                    Shot("prompt-recap");
                    Select("turnAuto"); yield return end;
                    Select("turnRecap"); yield return end;
                    CheckThat(!PinnedReview && !automatic && !t.Chosen(me) && turnTip==1 &&
                        game.Now==now,"read without advancing the hand or lesson");
                    yield return CheckHiddenTip();
                    CheckThat(receiptTip && !logTip && game.Now==now && !t.Chosen(me),"restore visible tip");
                    signals++;
                }
                if(pass==3) {
                    CheckThat(oddsTip && !receiptTip && lessonText && lessonText.text.StartsWith("F2") &&
                        lessonFrame<0,"odds hint");
                    int now=game.Now;
                    Select("turnGuide"); yield return end;
                    CheckThat(turnGuide && turnTip==2 && !t.Chosen(me) && game.Now==now,"read before stamping");
                    ToggleTurnGuide(); yield return end;
                    CheckThat(!turnGuide && oddsTip && shownTipTurn==t.Id,"odds hint restored");
                    signals++;
                }
                Shot("lesson"+pass);
                if(pass==0) {
                    automatic=true;
                    pickingAt=Clock-1;
                    AdvanceTurns();
                    automatic=false;
                } else {
                    Select(TurnButtons[pass-1]);
                    CheckThat(!StampTurn(8),"no second pick for an extra lesson");
                }
                yield return end;
                CheckThat(t.Chosen(me) && (pass<TurnTipCount?coaching && turnTip==pass:!coaching),
                    "credit only manual stamp "+pass);
                while(t.Picking && --limit>0) local.Tick();
                CheckThat(limit>0,"lesson spin");
            }
            ToggleCoach();
            CheckThat(coaching && turnTip==0 && manualTipTurn==-1,"can replay turn tips");
            if(!original) ToggleCoach();
            showHands=oldHands;
            CheckThat(signals==2,"both guidance cues");
            Debug.Log("FESTIVAL_TURN_TIPS_OK manual=3 auto=1 replay=1 cues=2");
        }

        void CheckPaceKeys(int scene)
        {
            var t=game.Turn;
            int before=game.Players[me].Inputs, ready=t.Ready;
            bool Step(KeyCode code,int want) => PaceKeys(k=>k==code) && soloSpeed==want &&
                t.Ready==ready && !t.Chosen(me) && game.Players[me].Inputs==before && game.Picking;
            CheckThat(soloSpeed==0 && Step(KeyCode.Minus,0) && Step(KeyCode.Equals,1) &&
                Step(KeyCode.KeypadPlus,2) && Step(KeyCode.Plus,2) && Step(KeyCode.KeypadMinus,1) &&
                Step(KeyCode.Minus,0) && !PaceKeys(k=>k==KeyCode.Plus || k==KeyCode.Minus) &&
                !PaceKeys(k=>k==KeyCode.J) && soloSpeed==0,"solo speed keys never stamp a move");
            Debug.Log("FESTIVAL_PACE_KEYS_OK scene="+scene);
        }

        void CheckStubLine(int card,bool locked=false)
        {
            CheckOpeningLabels(locked?card:-1);
            if(IntroQuickPick(game.Turn)) {
                CheckThat(!stubQuote && entryQuote,"one line below my own portrait");
                return;
            }
            CheckThat(!entryQuote && stubQuote && stubQuote.text==Outtake.Boasts[card] &&
                stubQuote.cachedTextGenerator.lineCount==1 && stubQuote.cachedTextGenerator.fontSizeUsedForBestFit>=18,
                "only my own ticket has a line "+card);
        }

        void CheckTicketPrompt(string action,string help,string note=null)
        {
            CheckStripLabel(trayTask,action);
            CheckStripLabel(trayClock,help);
            if(note!=null) CheckStripLabel(trayNote,note);
            CheckThat(trayTask.cachedTextGenerator.fontSizeUsedForBestFit>=29,"large ticket prompt "+action);
        }

        // Simulate the local interval before the server acknowledges a pick.
        // Never issue a command or change the public picks for this check.
        IEnumerator CheckPendingStamp(int scene)
        {
            var end=new WaitForEndOfFrame();
            var t=game.Turn;
            int sent=sentTurn,oldCard=postedCard,prior=t.Ready,inputs=game.Players[me].Inputs;
            float priorTime=sentAt;
            sentTurn=t.Id;
            for(int card=0;card<4;card++) {
                postedCard=card;
                sentAt=Clock;
                yield return end;
                CheckThat(!t.Chosen(me) && t.Ready==prior && !StampTurn(8) &&
                    options.FindAll(c=>c.Active && System.Array.IndexOf(TurnButtons,c.Id)>=0).Count==0,
                    "a stamp in transit does not confirm or accept a second input");
                CheckStripLabel(trayTask,"보내는 중…");
                for(int i=0;i<4;i++) CheckStripLabel(entryKeys[i],i==card?"내 선택":TurnKey(i));
            }
            sentAt=Clock-1;
            yield return end;
            CheckThat(!t.Chosen(me) && t.Ready==prior && game.Players[me].Inputs==inputs &&
                options.FindAll(c=>c.Active && System.Array.IndexOf(TurnButtons,c.Id)>=0).Count==4,
                "late reply restores the original input");
            CheckOpeningLabels();
            sentTurn=sent;
            postedCard=oldCard;
            sentAt=priorTime;
            Debug.Log("FESTIVAL_TICKET_PROMPT_OK scene="+scene+" hover=4 keys=4 pending=4 retry=1 auto=1");
        }

        IEnumerator CheckTicketPose(int scene)
        {
            var end=new WaitForEndOfFrame();
            var t=game.Turn;
            if(scene==0) CheckPreviewFeet();
            CheckPaceKeys(scene);
            int inputs=game.Players[me].Inputs,now=game.Now,ready=t.Ready;
            var before=new FightKeys();
            before.CopyFrom(keys);
            keys.Reset(true);
            bool Press(KeyCode k) => BrowseTickets(x=>x==k);
            focusMouse=true;
            CheckThat(Press(KeyCode.RightArrow) && browseCard==0 && Press(KeyCode.LeftArrow) && browseCard==3 &&
                !t.Chosen(me) && inputs==game.Players[me].Inputs && t.Ready==ready,"movement preset previews while paused");
            for(int slot=FightKeys.Attack;slot<FightKeys.Count;slot++) {
                keys.Reset(true);
                CheckThat(keys.Assign(slot,KeyCode.LeftArrow,true) && !Press(KeyCode.LeftArrow) &&
                    !Press(KeyCode.RightArrow) && !Browsing(t),"other arrow action takes priority "+slot);
            }
            keys.Reset(false);
            int[] originals=new int[game.Count];
            for(int i=0;i<originals.Length;i++) originals[i]=cast[i].Pose;
            for(int card=0;card<4;card++) {
                focusMouse=true;
                ticketPointer=options.Find(c=>c.Id==TurnButtons[card]).Bounds.center;
                previewAge=CardPoseAt(card);
                yield return end;
                CheckTicketPrompt("클릭으로 확정","← →  키보드로 보기",Gestures[card]+" 미리 보기");
                if(card==2) Shot("prompt-hover-"+scene);
                CheckThat(raisedCard==card && cast[me].Pose==StubPoses[card] && !visibleTurn.Active(me),"my own ticket "+card);
                yield return CheckPreviewReturn(scene,card);
                for(int i=0;i<game.Count;i++)
                    if(i!=me) CheckThat(cast[i].Pose==originals[i],"no advance peek "+i);
                CheckThat(t.Ready==ready && game.Now==now && inputs==game.Players[me].Inputs &&
                    !t.Chosen(me) && game.Hits.Count==0,"hover is free");
            }
            ticketPointer=new Vector2(642,649); // gap between the first two stubs
            yield return end;
            CheckThat(raisedCard<0 && cast[me].Pose==0,"release over gap");
            yield return CheckPendingStamp(scene);
            ticketPointer=null;
            previousMouse=ui.Pointer();
            focusMouse=true;
            CheckThat(Press(KeyCode.LeftArrow) && browseCard==3 && !focusMouse,"left starts at far end");
            for(int j=0;j<4;j++) {
                CheckThat(Press(KeyCode.RightArrow) && browseCard==j,"browse including wrap");
                previewAge=CardPoseAt(j);
                yield return end;
                CheckThat(raisedCard==j && t.Ready==ready && !t.Chosen(me) && cast[me].Pose==StubPoses[j],"key pose "+j);
                CheckTicketPrompt("Enter로 확정","← →  동작 바꾸기",Gestures[j]+" 미리 보기");
                CheckStubLine(j);
                if(scene==2 || j==scene) Shot("preview-"+scene+"-"+j);
            }
            feedback=0;
            yield return end;
            CheckThat(cast[me].Pose==StubPoses[3] && cast[me].Tilt==0 && cast[me].Lift==0,"static preview");
            previewAge=null;
            feedback=2;
            if(scene==1) {
                testHoldHands=true;
                yield return end;
                CheckThat(raisedCard<0 && !stubQuote && !t.Chosen(me),"hand held above preview");
                testHoldHands=null;
            }
            menu=true;
            ui.Begin(); PaintPage();
            CheckThat(raisedCard<0 && !t.Chosen(me),"menu clears preview");
            menu=false;
            focusMouse=true;
            previousMouse=ui.Pointer();
            CheckThat(Press(KeyCode.RightArrow) && Press(KeyCode.RightArrow) && browseCard==1,"browse after dismiss");
            CheckThat(Press(scene==0?KeyCode.Return:scene==1?KeyCode.KeypadEnter:KeyCode.JoystickButton0) &&
                t.Picks[me]==6 && !Press(KeyCode.RightArrow) && !StampTurn(7),"keep first punch");
            yield return end;
            CheckThat(raisedCard==1 && game.Players[me].Inputs==inputs+1 && game.Now==now,"punched once");
            CheckTicketPrompt("선택 완료","모두 고르면 시작");
            CheckStubLine(1,true);
            Shot("punch-"+scene);
            // Follow the same name as the tray drops, independent of camera
            // and perspective shifts of the employee's feet.
            int flips=0,samples=0;
            float drift=0;
            var previous=new Vector2[game.Count];
            void TraceLabels()
            {
                for(int i=0;i<game.Count;i++) {
                    Vector2 next=nameplates[i].center-spots[i];
                    if(samples>0) {
                        if((previous[i].y>0)!=(next.y>0)) flips++;
                        drift=Mathf.Max(drift,Vector2.Distance(previous[i],next));
                    }
                    previous[i]=next;
                }
                samples++;
            }
            TraceLabels();
            keys.CopyFrom(before);
            int remaining=40;
            while(t.Picking && --remaining>0) local.Tick();
            CheckThat(t.Step==TurnStep.Spinning && t.Ready==game.Count,"all stamped");
            int roll=game.Roll;
            for(int tick=0;tick<3;tick++) {
                yield return end;
                CheckThat(raisedCard<0 && t.Stub==0 && game.Roll==roll && game.Now==t.At+tick,
                    "only the stamped gestures are public");
                if(tick==0) for(int i=0;i<game.Count;i++) {
                    var f=cast[i];
                    CheckThat(f.Pose==4 && f.Lift==0 && f.Tilt==0,
                        "feet planted at the first punch "+scene+"/"+i+" lift="+f.Lift+" tilt="+f.Tilt);
                }
                TraceLabels();
                if(tick==0 || tick==2) Shot("reveal-crew-"+scene+"-"+tick);
                local.Tick();
            }
            yield return end;
            CheckThat(t.Step==TurnStep.Spinning && game.Hits.Count==0 && t.Stub==0 && raisedCard<0,"still a sealed ticket");
            CheckThat(!ChoosingOption && !Press(KeyCode.Return),"repeated Enter cannot open controls during spin");
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && ChoosingOption && stampUnderFoot<0,"keyboard navigation inside odds guide");
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && !ChoosingOption && stampUnderFoot==1,"resume with no background button focused");
            for(int i=0;i<game.Count;i++) CheckThat(cast[i].Pose==StubPoses[t.Picks[i]-5],"show pose at draw "+i);
            TraceLabels();
            Shot("draw-"+scene);
            for(int tick=4;tick<TurnTable.Spin;tick++) {
                local.Tick();
                yield return end;
                CheckThat(game.Now==t.At+tick && t.Step==TurnStep.Spinning && game.Roll==roll &&
                    t.Stub==0 && game.Hits.Count==0,"same sealed ticket during recovery");
                TraceLabels();
                if(tick==6) Shot("reveal-crew-"+scene+"-"+tick);
            }
            CheckThat(game.Players[me].Inputs==inputs+1 && t.Picks[me]==6,"one real input through the reveal");
            Debug.Log("FESTIVAL_REVEAL_TAGS scene="+scene+" samples="+samples+" flips="+flips+" peak="+drift);
            CheckThat(samples==TurnTable.Spin+1 && flips==0 && drift<80,
                "no side change or jump while opening the tickets "+scene+"/"+drift);
            Debug.Log("FESTIVAL_TICKETS_OK scene="+scene+" hover=4 arrows=4 stamped=1 players="+game.Count);
        }
    }
}
#endif
