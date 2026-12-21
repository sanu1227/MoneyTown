#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Text voteHint,resultTitle,resultTitleOdds;
        readonly Text[] resultForecast=new Text[3];
        readonly Text[,] scores=new Text[4,5];
        readonly Text[] resultTools=new Text[5];
        int resultToolCount;

        void CheckResultLinks()
        {
            int expected=0;
            void HasTool(string id,bool visible)
            {
                CheckThat(options.Exists(o=>o.Id==id && o.Active)==visible,"result shortcut "+id);
                if(visible) expected++;
            }
            HasTool("ending",true);
            HasTool("bingo",HasCard);
            HasTool("turnGuide",game.Turn!=null && !Invited);
            HasTool("turnCut",game.Turn!=null && !Invited && game.Turn.CutCount>0);
            HasTool("readSlip",RoundReceipt.Available(game));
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
            if(!OnNight) CheckResultLinks();
            for(int i=0;i<game.Count;i++)
                for(int j=0;j<(OnNight?4:5);j++) {
                    int stat=j==0?0:j==1?3:j==2?2:j==3?1:4;
                    CheckStripLabel(scores[i,j],game.Players[i].Stat(stat).ToString());
                }
        }

        // Real finished frames with a local stand-in for the lobby reports.
        // The network probe exercises the same split with separate processes.
        IEnumerator ResultChoices()
        {
            var end=new WaitForEndOfFrame();
            var names=new[]{"파도랜드단골","대관람차조종","팝콘만열통째","사탕먹고도망"};
            int polls=0,compared=0;
            for(int count=2;count<=4;count++) for(int type=0;type<2;type++) {
                nightMode=type==1;
                network=false;
                me=count-1;
                local=null;
                room=null;
                if(nightMode) game=HighlightRun(count);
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
                if(!nightMode) {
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
                            if(tool=="ending") Shot("result-story");
                        }
                    }
                    focus=0; yield return end;
                    CheckStripLabel(resultTitleOdds,path);
                }
                CheckScoreboard();
                network=true;
                room=new Report {Playing=true,CanRegroup=true,State=game,Seats=new Seat[count],Self=me};
                for(int i=0;i<count;i++)
                    room.Seats[i]=new Seat {Hero=game.Players[i].Hero,Name=names[i],Online=true,Ready=i<me};
                for(int stage=0;stage<6;stage++) {
                    if(stage==1) room.Seats[me].Lobby=true;
                    if(stage==2) { room.Seats[me].Lobby=false; room.Seats[me].Ready=true; room.Seats[0].Ready=false; }
                    if(stage==3) { room.Seats[0].Online=false; room.ReturnSeconds=19; }
                    if(stage==4) { room.ReturnSeconds=0; room.CanRegroup=false; }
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
                    if(count==4 && (stage==1 || stage==2 || stage==3)) Shot("result-"+mode+"-"+stage);
                    polls++;
                }
            }
            network=false; room=null;
            CheckThat(compared==7,"compare title and round chances "+compared);
            Debug.Log("FESTIVAL_SCORE_LINKS_OK tools=5 focus=5 overlap=0");
            Debug.Log("FESTIVAL_SCORE_ODDS_OK films="+compared);
            Debug.Log("FESTIVAL_SCORE_OK modes=2 sizes=3 states="+polls+" stats=5");
        }
    }
}
#endif
