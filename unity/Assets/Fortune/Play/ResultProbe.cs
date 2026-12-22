#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Text voteHint,resultTitle,resultTitleOdds;
        Text scoreHint,scorePerson,scoreRound,scoreGo,slipQuote;
        readonly Text[] resultForecast=new Text[3];
        readonly Text[,] scores=new Text[4,5];
        readonly Text[] resultTools=new Text[5];
        int resultToolCount;

        readonly Text[] scoreNames=new Text[4];
        Text nightOutcomeTitle,nightRemaining,nightEndOdds,nightTotal,endCaption;

        void CheckNightOutcome()
        {
            var n=Trip;
            CheckThat(n.Final && !n.IsRehearsal && game.Won==(game.Enemy==0),"final boss decides the result");
            CheckStripLabel(nightOutcomeTitle,game.Won?"마지막 보스전 승리":"마지막 보스전 패배");
            string hp=game.Won?"팀 체력 "+game.Team:"보스 체력 "+game.Enemy;
            CheckStripLabel(nightRemaining,NightCatalog.Stage[n.Enemy]+"   ·   "+hp+" 남음");
            CheckStripLabel(nightTotal,"전체   "+n.Played+"전 "+NightCatalog.Bits(n.Victories)+"승     ·     승차권 "+n.Tickets+"장");
            if(!nightPhoto) CheckStripLabel(endCaption,NightBook.Endings[game.Won?n.Tickets==5?6:1+n.Zone%5:0]);
            for(int i=0;i<game.Count;i++) {
                bool voted=network && EndChoice(room.Seats[i])!=null;
                string label=(i==me?"나 · ":"")+NameOf(i)+(ShowPeaks && !voted?"   ›":"");
                CheckStripLabel(scoreNames[i],label);
            }
            var odds=stopEstimates[n.Key];
            if(odds.Battles==0) CheckThat(nightEndOdds==null,"never infer odds from a finished game");
            else CheckStripLabel(nightEndOdds,"보스전 예상 승률   "+ForecastText(odds));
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
                if(!night) CheckThat(scoreGo.text=="클릭   ·   영수증 전체 보기","row pointer prompt");
                focusMouse=false;
                previousMouse=ui.Pointer();
                yield return end;
                CheckBackAt(id);
                CheckScoreboard();
                if(!night) {
                    CheckStripLabel(scorePerson,NameOf(seat));
                    CheckStripLabel(scoreRound,Roster.Rounds[game.Stage]+" 영수증");
                    CheckStripLabel(scoreGo,"Enter   ·   영수증 전체 보기");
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
                    // Joining after the match cannot reconstruct the last preview.
                    CheckScoreboard();
                    CheckThat(nightEndOdds==null && final!=null && game.Won==(count==4),
                        "late arrival and final preview "+count);
                    if(count==2) CheckThat(Trip.Tickets==5 && !game.Won,"loss with five tickets");
                    if(count==4) CheckThat(Trip.Tickets<5 && game.Won,"win without all tickets");
                    Shot("result-arrival"+count);
                    endOdds=final.Simulate();
                    stopEstimates[Trip.Key]=endOdds;
                    yield return end;
                    CheckScoreboard();
                    CheckThat(nightEndOdds!=null && endOdds.Battles==Match.NightOdds.Samples,"original preview");
                    Shot("result-final"+count);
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
                    CheckThat(openingWins>=0 && resultTitle!=null,"settled forecast");
                    CheckStripLabel(resultTitle,game.Won?"호랑이 베개 획득!":Roster.Beasts[game.Stage]+"에게 졌어");
                    string path="최종 우승 확률   "+titleForecasts[0];
                    for(int i=1;i<=game.Stage;i++) path+="  ›  "+titleForecasts[i];
                    CheckStripLabel(resultTitleOdds,path);
                    for(int stage=0;stage<=game.Stage;stage++) {
                        CheckThat(!string.IsNullOrEmpty(roundForecasts[stage]),"forecast for stage "+stage);
                        CheckStripLabel(resultForecast[stage],"승률 "+roundForecasts[stage]+"    /    "+
                            (stage<game.Stage || game.Won?"승리":"패배"));
                    }
                    if(count>=3) Shot("result-"+mode);
                    for(int i=0;i<game.Moments.Count;i++) {
                        focus=options.FindIndex(x=>x.Id=="film"+i);
                        focusMouse=false;
                        CheckThat(focus>=0,"film for title chance");
                        yield return end;
                        int stage=game.Moments[i].Stage;
                        CheckStripLabel(resultTitleOdds,Roster.Rounds[stage]+" 직전 우승 확률   "+titleForecasts[stage]);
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
                    CheckStripLabel(resultTitleOdds,path);
                    CheckStripLabel(scoreRound,"오늘의 직원");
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
                    if(nightMode && stage==3) stopEstimates[Trip.Key]=default;
                    if(stage==5) { room.Seats[0].Online=true; room.Seats[0].Ready=true; }
                    renderedResult=null;
                    yield return end;
                    string hint=stage==0?"나만 고르면 돼":stage==1?"선택이 갈렸어\n내 선택은 대기실":
                        stage==2?names[0]+"\n선택 대기 중":stage==3?"친구 복귀 대기\n19초 남음":
                        stage==4 && count==2?"친구를 기다리는 중":"재경기 준비 완료";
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
            }
            network=false; room=null;
            CheckThat(returnedRows==36 && returnedTools==12,"score focus coverage");
            Debug.Log("FESTIVAL_SCORE_RETURN_OK rows="+returnedRows+" tools="+returnedTools);
            CheckThat(compared==7,"compare title and round chances "+compared);
            Debug.Log("FESTIVAL_NIGHT_SCORE_OK previews=3 arrivals=3 wins=1 losses=2 overlap=0");
            Debug.Log("FESTIVAL_SCORE_LINKS_OK tools=5 focus=5 overlap=0");
            Debug.Log("FESTIVAL_SCORE_ODDS_OK films="+compared);
            Debug.Log("FESTIVAL_SCORE_OK modes=2 sizes=3 states="+polls+" stats=5");
        }
    }
}
#endif
