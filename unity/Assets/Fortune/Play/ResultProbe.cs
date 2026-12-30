#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Text voteHint,resultTitle,resultRoundSummary,resultStrike,resultStub;
        Text scoreHint,scorePerson,scoreRound,scoreGo,slipQuote;
        readonly Text[] resultRound=new Text[3];
        readonly Text[,] scores=new Text[4,5];
        readonly Text[] resultTools=new Text[5];
        int resultToolCount;

        readonly Text[] scoreNames=new Text[4];
        Text nightOutcomeTitle,nightRemaining,nightLastHit,nightEndLevel,nightTotal,endCaption;

        void CheckNoForecasts()
        {
            foreach(var t in GetComponentsInChildren<Text>()) {
                if(!t.isActiveAndEnabled || t.color.a<.5f || string.IsNullOrEmpty(t.text)) continue;
                CheckThat(!t.text.Contains("승률") && !t.text.Contains("확률") && !t.text.Contains("계산 중") &&
                    !t.text.Contains("탈출률") && !t.text.Contains("%"),"no predictions on results "+t.text);
            }
        }

        void CheckNightOutcome()
        {
            var n=Trip;
            CheckThat(n.Final && !n.IsRehearsal && game.Won==(game.Enemy==0),"final boss decides the result");
            CheckStripLabel(nightOutcomeTitle,game.Won?"최종 보스전 승리":"최종 보스전 패배");
            string hp=game.Won?"팀 체력 "+game.Team:"보스 체력 "+game.Enemy;
            CheckStripLabel(nightRemaining,hp+" 남음");
            CheckStripLabel(nightLastHit,FinalBossLine());
            // A misfire can repeat the same long nickname as both partner and target.
            const string misfire="합동기 오발!   나 + 파도랜드단골 → 파도랜드단골   ·   팀 체력 14 → 0";
            using(var measure=new TextGenerator()) {
                var settings=nightLastHit.GetGenerationSettings(nightLastHit.rectTransform.rect.size);
                CheckThat(measure.Populate(misfire,settings) && measure.lineCount==1 &&
                    measure.characterCountVisible>=misfire.Length && measure.fontSizeUsedForBestFit>=19,
                    "long partner and target in final hit "+measure.fontSizeUsedForBestFit);
            }
            CheckStripLabel(nightTotal,"전체   "+n.Played+"전 "+NightCatalog.Bits(n.Victories)+"승     ·     승차권 "+n.Tickets+"장");
            if(!nightPhoto) CheckStripLabel(endCaption,NightBook.Endings[game.Won?n.Tickets==5?6:1+n.Zone%5:0]);
            for(int i=0;i<game.Count;i++) {
                bool voted=network && EndChoice(room.Seats[i])!=null;
                string label=(i==me?"나 · ":"")+NameOf(i)+(ShowPeaks && !voted?"   ›":"");
                CheckStripLabel(scoreNames[i],label);
            }
            CheckStripLabel(nightEndLevel,"모험   ·   "+Shift.Names[game.Turn?.Level??0]);
            CheckNoForecasts();
        }

        void CheckResultLinks()
        {
            int expected=0;
            void HasTool(string id,bool visible)
            {
                CheckThat(options.Exists(o=>o.Id==id && o.Active)==visible,"result shortcut "+id);
                if(visible) expected++;
            }
            if(OnNight) {
                HasTool("nightCarry",Trip.Carries);
                HasTool("turnGuide",game.Turn!=null);
                HasTool("turnCut",game.Turn!=null && game.Turn.CutCount>0);
            } else {
                HasTool("ending",true);
                HasTool("bingo",HasCard);
                HasTool("turnGuide",game.Turn!=null && !Invited);
                HasTool("turnCut",game.Turn!=null && !Invited && game.Turn.CutCount>0);
                HasTool("readSlip",RoundReceipt.Available(game));
            }
            CheckThat(resultToolCount==expected,"result tools "+resultToolCount+"/"+expected);
            for(int i=0;i<resultToolCount;i++) CheckStripLabel(resultTools[i],resultTools[i].text);
            CheckResultBounds();
        }

        void CheckResultBounds()
        {
            for(int i=0;i<options.Count;i++) {
                var a=options[i];
                CheckThat(a.Bounds.xMin>=0 && a.Bounds.xMax<=1600 && a.Bounds.yMin>=0 &&
                    a.Bounds.yMax<=900 && a.Bounds.height>=48,"button size "+a.Id);
                for(int j=i+1;j<options.Count;j++)
                    CheckThat(!a.Bounds.Overlaps(options[j].Bounds),"button overlap "+a.Id+"/"+options[j].Id);
            }
        }

        void CheckScoreboard()
        {
            CheckThat(options.Count>0 && options[0].Id=="again" && options[0].Active &&
                options.Exists(x=>x.Id=="exit"),"stable first Enter on results");
            if(OnNight) CheckNightOutcome();
            else for(int i=0;i<game.Count;i++) CheckStripLabel(scoreNames[i],(me==i?"나 · ":"")+NameOf(i));
            CheckResultLinks();
            for(int i=0;i<game.Count;i++)
                for(int j=0;j<(OnNight?4:5);j++) {
                    int stat=j==0?0:j==1?3:j==2?2:j==3?1:4;
                    CheckStripLabel(scores[i,j],game.Players[i].Stat(stat).ToString());
                }
        }

        void CheckBackAt(string id)
        {
            CheckThat(!focusMouse && (uint)focus<options.Count && options[focus].Active &&
                options[focus].Id==id,"return to "+id+" after dismissing detail");
        }

        IEnumerator CheckResultRows(bool online)
        {
            var end=new WaitForEndOfFrame();
            string before=Wire.Encode(game);
            int seats=game.Count;
            bool night=OnNight;
            for(int seat=0;seat<seats;seat++) {
                string id=night?"nightPeak"+seat:"slipWho"+(seat+1);
                var row=options.Find(c=>c.Id==id);
                CheckThat(row!=null && row.Active,"score row "+id);
                // Aim at the final stat, away from the name and marker.
                var aim=new Vector2(night?1450:1446,row.Bounds.center.y);
                CheckThat(row.Bounds.Contains(aim),"last stat belongs to the same row "+id);
                focusMouse=true;
                previousMouse=aim;
                // Paint before Actions polls the real pointer. The next frame
                // checks that keyboard focus lights the same row.
                ui.Begin();
                PaintPage();
                CheckThat(options[focus].Id==id,"pointer at "+id);
                if(!night) CheckThat(scoreGo.text=="클릭   ·   전투 기록 보기","row pointer prompt");
                focusMouse=false;
                previousMouse=ui.Pointer();
                yield return end;
                CheckBackAt(id);
                CheckScoreboard();
                if(!night) {
                    CheckStripLabel(scorePerson,NameOf(seat));
                    CheckStripLabel(scoreRound,Roster.Rounds[game.Stage]+" 기록");
                    CheckStripLabel(scoreGo,"Enter   ·   전투 기록 보기");
                    CheckStripLabel(scoreHint,scoreHint.text);
                }
                string preview=night?null:scoreHint.text;
                if(seats==4 && seat==1) Shot("result-"+(night?"peak":"row")+(online?"-room":""));
                CheckThat(ClickOption(aim),"select from a number");
                yield return end;
                if(night) {
                    CheckThat(peakSeat==seat && options[0].Id=="nightPeakBack" && options[focus].Id=="nightPeakBack","selected highlight");
                    if(!online && seat==0) {
                        Select("nightSheet"); yield return end;
                        CheckThat(nightSheet && nightSeat==seat,"selected employee on sheet");
                        Select("nightClose"); yield return end;
                        CheckBackAt("nightSheet");
                    }
                    Select("nightPeakBack");
                } else {
                    CheckThat(receiptOpen && receiptSeat==seat && receiptStage==game.Stage,"selected receipt");
                    CheckThat(slipQuote && preview=="“"+slipQuote.text+"”","preview matches the receipt");
                    CheckStripLabel(slipQuote,slipQuote.text);
                    if(seats==4 && seat==1) Shot("result-receipt"+(online?"-room":""));
                    if(!online && seat==0) {
                        Select("oddsMore"); yield return end;
                        CheckThat(detailsOpen,"team simulation from a receipt");
                        Select("oddsMore"); yield return end;
                        CheckBackAt("oddsMore");
                        Select("slipWho"+seats); yield return end;
                        CheckThat(receiptSeat==seats-1,"switch employee within receipt");
                    }
                    Select("closeSlip");
                }
                yield return end;
                CheckBackAt(id);
                CheckScoreboard();
                if(seat<seats-1) {
                    MoveChoice(1);
                    string next=night?"nightPeak"+(seat+1):"slipWho"+(seat+2);
                    CheckBackAt(next);
                }
                returnedRows++;
            }
            if(!online && seats==4) {
                var tools=night?new[]{"nightSheet","nightCarry","turnGuide","turnCut"}:
                    new[]{"readSlip","bingo","album","ending","turnGuide","turnCut","film0","film2"};
                foreach(string id in tools) {
                    Select(id); yield return end;
                    string close=id=="readSlip"?"closeSlip":id=="bingo"?"closeBingo":id=="album"?"closeAlbum":
                        id=="ending"?"closeEnding":id=="turnGuide"?"turnGuide":
                        id=="turnCut"?"turnCutBack":night?"nightClose":"return";
                    Select(close); yield return end;
                    CheckBackAt(id);
                    CheckScoreboard();
                    returnedTools++;
                }
            }
            CheckThat(Wire.Encode(game)==before,"viewing results never rewrites the record");
            focus=0;
            yield return end;
        }

        IEnumerator CheckFinishReplay(string label)
        {
            var end=new WaitForEndOfFrame();
            var last=game.Latest;
            int count=last.Order+1;
            var button=options.Find(o=>o.Id=="lastPlay");
            CheckThat(button!=null && button.Active && ClickOption(button.Bounds.center),"open deciding play");
            yield return end;
            CheckThat(PlayingFinish && film.Hits.Count==count && markedHit==count-1 &&
                pausedAt<0 && options.Exists(o=>o.Id=="offerShow")==(network && room.CanShareFinish) &&
                options.Exists(o=>o.Id=="storeFilm"),"replay final chain locally "+label);
            var clip=SavedPlay.Take(game,me,film,markedHit);
            CheckThat(clip!=null && clip.Valid() && clip.Scene.Hits[clip.Mark].At==last.At,
                "deciding hit can be kept "+label);
            for(int i=0;i<count;i++) {
                Select("beat"+i);
                yield return end;
                var b=new HitBeat(review,FilmTick);
                CheckThat(b.Landed && b.Hit.Root==last.Root && b.Hit.Order==i &&
                    b.Finisher==(i==count-1) && b.Hit.At==game.Hits[game.Hits.Count-count+i].At,
                    "play actual deciding chain "+label+"/"+i);
            }
            Shot("lastplay-"+label);
            if(last.Cause==Technique.Overtime) {
                int code=BlackTicket.Ends(game.Turn.Stub)?game.Turn.Stub:Moment.Timeout;
                string who=code==BlackTicket.Fired?"단체 해고":code==BlackTicket.Finish?"칼퇴 승인":"무작위 판정";
                CheckThat(shownRuling==(feedback==0?int.MinValue:code) &&
                    (feedback==0 || !numberRect.Contains(rulingPoint)),"match replay mark "+label);
                CheckThat(clip.Verdict==code && Caption(last).Lead==who &&
                    Caption(last).Description.StartsWith(who) &&
                    Caption(last).Link.StartsWith(last.To<0?"상대 체력":"팀 체력"),"no fictional attacker "+label);
                Select("newspaper");
                yield return end;
                CheckThat(news && cutsForPrint.Length==1 && cutsForPrint[0].Sender==who &&
                    cutsForPrint[0].Verdict==code && cutsForPrint[0].Headline.StartsWith(who),"same verdict in paper "+label);
                Shot("lastprint-"+label);
                Select("newsBack");
                yield return end;
            }
            bool listen=last.Cause==Technique.Overtime && !network;
            int[] counts=cueCounts;
            int level=effectsLevel;
            bool muted=silent;
            // A long frame can already contain the contact after Repeat.
            // Start counting before it and inspect the beat actually drawn.
            if(listen) {
                cueCounts=new int[tones.Length];
                silent=false; effectsLevel=7;
            }
            Select("repeat");
            yield return end;
            CheckThat(PlayingFinish && markedHit==count-1 && pausedAt<0,"repeat last play");
            if(listen) {
                int cue=VerdictCue(clip.Verdict);
                float until=Clock+4;
                while(true) {
                    var beat=renderBeat;
                    CheckThat(beat.Recap && beat.Hit==review.Latest && cueCounts[cue]==(beat.Landed?1:0),
                        "sync ruling to replay "+label+" age="+beat.Age+" count="+cueCounts[cue]);
                    if(FilmProgress>=.36f || Clock>=until) break;
                    yield return end;
                }
                CheckThat(cueCounts[cue]==1 && lastSwing==-1,"no employee swing at the draw "+label);
                for(int k=Rush;k<FinishSound;k++) CheckThat(cueCounts[k]==0,"no weapon sound at the draw");
                Debug.Log("FESTIVAL_RULING_PLAY verdict="+clip.Verdict+" swing=0 contact=1");
                cueCounts=counts;
                silent=muted; effectsLevel=level;
            }
            Select("return");
            yield return end;
            CheckThat(film==null && !bingoOpen,"back to scoreboard");
            CheckBackAt("lastPlay");
        }

        IEnumerator CheckDecidingHits()
        {
            // Real quick matches. No replacement of an event, a pick or the
            // highlight chosen by the game. The first one ends on turn one.
            var cases=new (uint seed,string title,string label,string ticket)[]{
                (0x31415927u,"아군 오발","보리  →  해나   -1","눈치 게임"),
                (1,"준결승 탈락","DJ 쿵  →  건우   -1","체력 압류"),
                (2,"과충전 발동","해나  →  보리   -4",null),
                (3,"우승","솜대장 자폭  ·  적 체력 3 → 0",null),
                (6,"우승","시후 + 건우  →  솜대장   -3",null),
                (8,"합동기 오발","건우 + 시후  →  시후   -6",null),
                (12,"랜덤 캡슐 폭발","건우  →  해나   -8",null),
                (15,"결승 탈락","보리 자폭  ·  팀 체력 1 → 0","체력 압류"),
                (177,"무작위 판정","시간 종료로 팀 체력 0","철벽 서비스"),
                (3571,"우승","특수 효과로 상대 체력 0","칼퇴 승인"),
                (10300,"즉시 탈락","특수 효과로 팀 체력 0","단체 해고"),
                (6360062,"우승","시후  →  솜대장   -8","놀이공원 인수"),
                (1070173,"합동기 오발","시후 + 건우  →  건우   -12","단체 감봉"),
                (2929798,"우승","보리  →  솜대장   -20","퇴근 버튼"),
                (2439804,"아군 오발","건우  →  보리   -9","보스 대역")
            };
            var end=new WaitForEndOfFrame();
            int separate=0,roomChecks=0;
            network=nightMode=bossTrial=false;
            me=selected=0;
            local=null;
            room=null;
            foreach(var item in cases) {
                var p=new PracticeRound(item.seed,0,turns:true);
                game=p.State;
                int guard=32000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    if(game.Picking && !game.Turn.Chosen(0)) p.Stamp(game.Turn.Id,5);
                    p.Tick();
                }
                CheckThat(guard>0 && game.Latest!=null,"completed quick match "+item.seed);
                if(game.Moments[game.Stage].Headline.At!=game.Latest.At) separate++;
                string before=Wire.Encode(game);
                ClearOdds();
                lastPhase=-1;
                Go(Page.Game);
                yield return end;
                if(item.seed==0x31415927u || item.seed==8 || item.seed==10300 || item.seed==6360062) {
                    float until=Clock+12;
                    while((openingWins<0 || System.Array.Exists(pendingOdds,job=>job!=null)) && Clock<until) yield return end;
                    CheckThat(openingWins>=0,"final predictions settled "+item.seed);
                    yield return end;
                }
                CheckNoForecasts();
                CheckStripLabel(resultTitle,item.title);
                CheckStripLabel(resultStrike,item.label);
                if(item.ticket==null) CheckThat(resultStub==null,"no probability on a regular draw");
                else CheckStripLabel(resultStub,item.ticket);
                CheckScoreboard();
                Shot("verdict-"+item.seed);
                yield return CheckFinishReplay(item.seed.ToString());
                focus=0; focusMouse=false;
                if(item.seed==8 || item.seed==15) {
                    bool pair=item.seed==8;
                    network=true;
                    room=new Report {Playing=true,CanRegroup=true,State=game,Seats=new Seat[4],Self=0};
                    var names=new[]{"파도랜드단골","대관람차조종","팝콘만열통째","사탕먹고도망"};
                    for(int i=0;i<4;i++)
                        room.Seats[i]=new Seat {Hero=game.Players[i].Hero,Name=names[i],Online=true};
                    renderedResult=null;
                    yield return end;
                    CheckStripLabel(resultStrike,pair?"파도랜드단골 + 사탕먹고도망  →  사탕먹고도망   -6":
                        "팝콘만열통째 자폭  ·  팀 체력 1 → 0");
                    if(!pair) CheckThat(resultStrike.cachedTextGenerator.fontSizeUsedForBestFit>=19,
                        "readable self-hit with a full nickname");
                    CheckScoreboard();
                    Shot(pair?"verdict-duet":"verdict-self");
                    yield return CheckFinishReplay(pair?"duet":"self");
                    roomChecks++;
                    for(int i=0;i<4;i++) room.Seats[i].Name+="야간조원";
                    renderedResult=null;
                    yield return end;
                    CheckStripLabel(resultStrike,item.label);
                    network=false; room=null;
                }
                CheckThat(Wire.Encode(game)==before,"verdict changed the match "+item.seed);
            }
            CheckThat(separate>0,"deciding blow differs from the moment");
            CheckThat(roomChecks==2,"one duet and one self-hit in a room");
            Debug.Log("FESTIVAL_LAST_PLAY_OK cases="+cases.Length+" room="+roomChecks+" rewind=1 shelf=1");
            Debug.Log("FESTIVAL_VERDICT_OK cases="+cases.Length+" rooms="+(2*roomChecks)+
                " instant=2 gold=4 distinct="+separate);
        }

        IEnumerator CheckResultAlone()
        {
            var end=new WaitForEndOfFrame();
            foreach(var p in room.Seats) { p.Online=false; p.Ready=p.Lobby=false; }
            var mine=room.Seats[me];
            mine.Online=true;
            room.ReturnSeconds=0;
            room.CanRegroup=true;
            focus=0; focusMouse=false; renderedResult=null;
            yield return end;
            CheckThat(!options[0].Active && options[focus].Id=="regroup" && options[focus].Active,
                "last player can return to the lobby with Enter");
            CheckResultBounds();
            focus=options.FindIndex(c=>c.Id=="exit");
            yield return end;
            CheckThat(options[focus].Id=="exit","keep other active selection");
            room.CanRegroup=false;
            focus=0; renderedResult=null;
            yield return end;
            CheckThat(options[focus].Id=="again" && options[focus].Active,"legacy return to lobby");
            VisibleLines("대기실로");
            if(me!=0) {
                room.CanRegroup=true;
                mine.Ready=true;
                var other=room.Seats[0];
                other.Online=true;
                foreach(string name in new[]{mine.Name,"나"}) {
                    other.Name=name;
                    renderedResult=null;
                    yield return end;
                    CheckThat(voteHint.text=="1P "+Roster.Names[other.Hero]+"\n선택 대기 중","disambiguate last voter");
                }
            }
        }

        int returnedRows,returnedTools;

        // Real finished frames with a local stand-in for the lobby reports.
        // The network probe exercises the same split with separate processes.
        IEnumerator ResultChoices()
        {
            var end=new WaitForEndOfFrame();
            var names=new[]{"파도랜드단골","대관람차조종","팝콘만열통째","사탕먹고도망"};
            returnedRows=returnedTools=0;
            int polls=0,compared=0;
            for(int count=2;count<=4;count++) for(int type=0;type<2;type++) {
                nightMode=type==1;
                network=false;
                me=count-1;
                local=null;
                room=null;
                Match.NightOdds final=null;
                if(nightMode) game=HighlightRun(count,count==2?411u:count==3?405u:0u,out final);
                else {
                    var actors=new int[count];
                    for(int i=0;i<count;i++) actors[i]=i;
                    bool win=count!=3;
                    for(uint seed=71;seed<128;seed++) {
                        var m=new Match(seed,actors).WithTurns();
                        game=m.State;
                        while(game.Phase!=Phase.Result && game.Now<24000) {
                            if(game.Picking) for(int i=0;i<count;i++) m.Stamp(i,game.Turn.Id,5+i);
                            m.Tick();
                        }
                        if(game.Phase==Phase.Result && game.Won==win &&
                            (win || game.Stage==0)) break;
                    }
                    CheckThat(game.Phase==Phase.Result && game.Won==win &&
                        (win || game.Stage==0),"early loss and championship");
                }
                ClearOdds();
                lastPhase=-1;
                Go(Page.Game);
                yield return end;
                string mode=(nightMode?"night":"quick")+count;
                var endOdds=default(Match.NightOdds.Result);
                if(nightMode) {
                    // Joining directly into the result must work without a local preview.
                    CheckScoreboard();
                    CheckThat(nightEndLevel!=null && final!=null && game.Won==(count==4),
                        "late arrival and final preview "+count);
                    if(count==2) CheckThat(Trip.Tickets==5 && !game.Won,"loss with five tickets");
                    if(count==4) CheckThat(Trip.Tickets<5 && game.Won,"win without all tickets");
                    Shot("result-arrival"+count);
                    // Reopen the same result without a local preview.
                    // The compact and detailed versions must agree even at five tickets.
                    int finishedAt=game.Now,paid=nightPaid;
                    Select("viewResult");
                    yield return end;
                    CheckTripTicket();
                    Shot("result-bus"+count);
                    Select("viewResult");
                    yield return end;
                    CheckThat(!ShortResult && game.Now==finishedAt && nightPaid==paid && nightEndLevel!=null,
                        "same run and rewards after reading the boss result");
                    CheckScoreboard();
                    Debug.Log("FESTIVAL_BUS_RESULT seats="+count+" tickets="+Trip.Tickets+" won="+game.Won);
                    endOdds=final.Simulate();
                    prediction=endOdds;
                    yield return end;
                    CheckScoreboard();
                    CheckThat(nightEndLevel!=null && endOdds.Battles==Match.NightOdds.Samples,"original preview");
                    Shot("result-final"+count);
                    Select("viewResult");
                    yield return end;
                    CheckTripTicket();
                    Shot("result-ticket"+count);
                    if(count==4) {
                        // Extreme QA forecasts must not move the earned badge or reveal a percentage.
                        int award=nightUnlock;
                        nightUnlock=14;
                        foreach(int wins in new[]{1,Match.NightOdds.Samples}) {
                            prediction=new Match.NightOdds.Result(wins,0,Match.NightOdds.Samples,0);
                            yield return end;
                            CheckTripTicket();
                            VisibleLines("명찰 획득!    "+NightCatalog.Badge[14]);
                        }
                        nightUnlock=award;
                        prediction=endOdds;
                        yield return end;
                        CheckTripTicket();
                        Debug.Log("FESTIVAL_BUS_LIMITS_OK small=1 perfect=1 restored=1");
                    }
                    Select("viewResult");
                    yield return end;
                    CheckScoreboard();
                    CheckThat(!ShortResult && game.Now==finishedAt && nightPaid==paid,
                        "no clock or payout change while comparing forecasts");
                    Debug.Log("FESTIVAL_BUS_SUMMARY seats="+count+" forecasts=0");
                    if(count==4) {
                        foreach(var id in new[]{"nightCarry","turnGuide","turnCut"}) {
                            if(!options.Exists(x=>x.Id==id)) continue;
                            focus=options.FindIndex(x=>x.Id==id);
                            yield return end;
                            CheckScoreboard();
                            int highlighted=0;
                            for(int i=0;i<resultToolCount;i++) {
                                Color32 c=resultTools[i].color;
                                if(((c.r<<16)|(c.g<<8)|c.b)==Board.Ink) highlighted++;
                            }
                            CheckThat(highlighted==1,"night focus "+id);
                        }
                        focus=0;
                    }
                } else {
                    float until=Clock+12;
                    while((openingWins<0 || System.Array.Exists(pendingOdds,job=>job!=null)) && Clock<until) yield return end;
                    CheckThat(openingWins>=0 && resultTitle!=null,"result stable when QA simulation completes");
                    CheckStripLabel(resultTitle,game.Won?"우승":Roster.Rounds[game.Stage]+" 탈락");
                    string path=count==3?"예선 패":"예선 승   ·   준결승 승   ·   결승 승";
                    CheckStripLabel(resultRoundSummary,path);
                    CheckThat(resultRoundSummary.cachedTextGenerator.fontSizeUsedForBestFit>=18,"round results readable");
                    CheckNoForecasts();
                    for(int stage=0;stage<=game.Stage;stage++)
                        CheckStripLabel(resultRound[stage],stage<game.Stage || game.Won?"승리":"패배");
                    if(count>=3) Shot("result-"+mode);
                    for(int i=0;i<game.Moments.Count;i++) {
                        focus=options.FindIndex(x=>x.Id=="film"+i);
                        focusMouse=false;
                        CheckThat(focus>=0,"round highlight");
                        yield return end;
                        int stage=game.Moments[i].Stage;
                        CheckStripLabel(resultRoundSummary,Roster.Rounds[stage]+"   ·   "+Roster.Rules[game.Starts[stage].Rule]);
                        CheckNoForecasts();
                        if(count==4 && stage==1) Shot("result-focused");
                        compared++;
                    }
                    if(count==4) {
                        foreach(string tool in new[]{"ending","bingo","readSlip","turnGuide","turnCut"}) {
                            focus=options.FindIndex(x=>x.Id==tool);
                            CheckThat(focus>=0,"quick tool "+tool);
                            yield return end;
                            CheckScoreboard();
                            int dark=0;
                            for(int j=0;j<resultToolCount;j++) {
                                Color32 tint=resultTools[j].color;
                                if(((tint.r<<16)|(tint.g<<8)|tint.b)==Board.Ink) dark++;
                            }
                            CheckThat(dark==1,"only selected result link changes "+tool);
                            if(tool=="readSlip") CheckStripLabel(scorePerson,NameOf(me));
                            if(tool=="ending") Shot("result-story");
                        }
                    }
                    focus=0; yield return end;
                    CheckStripLabel(resultRoundSummary,path);
                    CheckStripLabel(scoreRound,"하이라이트");
                    game.Award(out int featured);
                    CheckStripLabel(scorePerson,NameOf(featured));
                }
                CheckScoreboard();
                yield return CheckResultRows(false);
                network=true;
                room=new Report {Playing=true,CanRegroup=true,State=game,Seats=new Seat[count],Self=me};
                for(int i=0;i<count;i++)
                    room.Seats[i]=new Seat {Hero=game.Players[i].Hero,Name=names[i],Online=true,Ready=i<me};
                for(int stage=0;stage<6;stage++) {
                    if(stage==1) room.Seats[me].Lobby=true;
                    if(stage==2) { room.Seats[me].Lobby=false; room.Seats[me].Ready=true; room.Seats[0].Ready=false; }
                    if(stage==3) { room.Seats[0].Online=false; room.ReturnSeconds=19; }
                    if(stage==4) { room.ReturnSeconds=0; room.CanRegroup=false; }
                    if(nightMode && stage==3) prediction=default;
                    if(stage==5) { room.Seats[0].Online=true; room.Seats[0].Ready=true; }
                    renderedResult=null;
                    yield return end;
                    string hint=stage==0?"선택해 주세요":stage==1?"선택이 다릅니다\n내 선택  ·  대기실":
                        stage==2?names[0]+"\n선택 대기 중":stage==3?"재접속 대기 중":
                        stage==4 && count==2?"대기실에서\n친구 초대 가능":"재경기 준비 완료";
                    CheckThat(voteHint && voteHint.text==hint && voteHint.cachedTextGenerator.lineCount<=2 &&
                        voteHint.cachedTextGenerator.fontSizeUsedForBestFit>=18 &&
                        voteHint.cachedTextGenerator.characterCountVisible>=hint.Length &&
                        options.Exists(x=>x.Id=="regroup")==room.CanRegroup,"results "+mode+" "+stage+" "+
                        (voteHint?voteHint.text:"empty"));
                    CheckScoreboard();
                    if((count==4 || nightMode) && (stage==1 || stage==2 || stage==3)) Shot("result-"+mode+"-"+stage);
                    if(stage==1) yield return CheckResultRows(true);
                    polls++;
                }
                yield return CheckResultAlone();
            }
            network=false; room=null;
            CheckThat(returnedRows==36 && returnedTools==12,"score focus coverage");
            Debug.Log("FESTIVAL_SCORE_RETURN_OK rows="+returnedRows+" tools="+returnedTools);
            CheckThat(compared==7,"rounds and rules "+compared);
            Debug.Log("FESTIVAL_NIGHT_SCORE_OK levels=3 arrivals=3 wins=1 losses=2 overlap=0");
            Debug.Log("FESTIVAL_SCORE_LINKS_OK tools=5 focus=5 overlap=0");
            Debug.Log("FESTIVAL_SCORE_ROUNDS_OK films="+compared);
            Debug.Log("FESTIVAL_SCORE_OK modes=2 sizes=3 states="+polls+" stats=5");
            yield return CheckDecidingHits();
        }
    }
}
#endif
