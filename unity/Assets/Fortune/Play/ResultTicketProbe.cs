#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        uint FindQuickResult(bool win)
        {
            for(uint seed=1;seed<100;seed++) {
                var run=new PracticeRound(seed,selected,turns:true,level:shiftLevel);
                while(run.State.Phase!=Phase.Result && run.State.Now<11000) StepPractice(run);
                if(run.State.Won==win && Moment.Finish(run.State)!=null) return seed;
            }
            CheckThat(false,"natural finish "+win);
            return 1;
        }

        IEnumerator CheckTicketRoom()
        {
            var end=new WaitForEndOfFrame();
            network=true;
            room=new Report {Playing=true,CanRegroup=true,State=game,Seats=new Seat[game.Count],Self=me};
            for(int i=0;i<game.Count;i++)
                room.Seats[i]=new Seat {Name="파도랜드단골",Online=true,Hero=game.Players[i].Hero,
                    Lobby=i==me,Ready=i!=me};
            reportAt=Clock;
            renderedResult=null;
            yield return end;
            CheckResultBounds();
            SimpleTarget("again");
            SimpleTarget("regroup");
            CheckThat(ShortResult && options[0].Id=="again" && voteHint.text=="선택이 갈렸어\n내 선택은 대기실",
                "both votes on the summary");
            Shot(OnNight?"endcard-room-night":"endcard-room");
            room.CanRegroup=false;
            renderedResult=null;
            yield return end;
            CheckThat(!options.Exists(o=>o.Id=="regroup") && voteHint.text=="나만 고르면 돼","legacy rematch");
            network=false;
            room=null;
            renderedResult=null;
            yield return end;
        }

        IEnumerator CheckResultTicket()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            selected=2;
            trialRoutes=new NightRoutes(17021);
            ticketPointer=new Vector2(32,117);
            int played=0;
            for(int scene=0;scene<5;scene++) {
                nightMode=scene>=2;
                trialZone=scene==3?5:-1;
                bossTrial=scene==4;
                Practice(scene<2?FindQuickResult(scene==0):(uint)(311+scene));
                yield return end;
                int settled=0;
                bool impact=false,replay=false;
                while(game.Phase!=Phase.Result && game.Now<75000) {
                    StepPractice(local);
                    if(game.Phase==Phase.Replay && (scene!=2 || Trip.Boss) && !replay) {
                        var beat=new HitBeat(game,game.Now);
                        if(beat.Finisher && beat.Landed && (beat.Recap || !impact)) {
                            impact=true;
                            replay=beat.Recap;
                            displayAt=Clock+45;
                            yield return end;
                            Shot((replay?"endcard-finish":"endcard-impact")+scene);
                            Debug.Log("FESTIVAL_ENDCARD_CONTACT scene="+scene+" replay="+replay+" lines="+VisibleLines());
                        }
                    }
                    if(OnNight && Trip.Scored && Trip.Settled>settled) {
                        settled=Trip.Settled;
                        yield return end;
                    }
                }
                yield return end;
                int now=game.Now;
                CheckThat(ShortResult && !detailedBattle && options[0].Id=="again" && options.Count<=5,
                    "rematch first, optional tools folded "+scene);
                int shortLines=VisibleLines("전체 기록  ›");
                CheckResultBounds();
                Shot("endcard-short"+scene);
                if(scene<2) {
                    CheckThat(DescribeFinish(out var title,out var line,out _),"last hit for replay");
                    VisibleLines(title);
                    VisibleLines(line);
                    SimpleClick("lastPlay");
                    yield return end;
                    CheckThat(PlayingFinish && !CanFoldResult,"finish replay owns input");
                    Activate("return");
                    yield return end;
                    CheckThat(film==null && ShortResult && options[focus].Id=="lastPlay","return to the ticket");
                    played++;
                } else if(!Trip.IsRehearsal) {
                    SimpleClick("nightPhoto");
                    yield return end;
                    CheckThat(nightPhoto && ShortResult,"view group photo");
                    Shot("endcard-photo");
                    SimpleClick("nightPhoto");
                    yield return end;
                }
                SimpleClick("viewResult");
                yield return end;
                int rows=VisibleLines("간단히");
                CheckThat(fullResult && rows>shortLines && options[0].Id=="again","full stats reachable");
                SimpleTarget("turnGuide");
                SimpleTarget(OnNight?"nightSheet":"album");
                if(scene==1 || scene==2) Shot("endcard-full"+scene);
                SimpleClick("viewResult");
                yield return end;
                CheckThat(ShortResult && game.Now==now && !detailedBattle,"same result after expanding");
                if(scene==0 || scene==2) yield return CheckTicketRoom();
                Debug.Log("FESTIVAL_ENDCARD_LABELS scene="+scene+" simple="+shortLines+" full="+rows);
            }
            SimpleClick("again");
            yield return end;
            CheckThat(ShortPreview && Trip.IsRehearsal && !fullResult,"fresh preview after rematch");
            ticketPointer=null;
            Debug.Log("FESTIVAL_ENDCARD_OK results=5 replays="+played+" rematch=1 votes=4");
        }
    }
}
#endif
