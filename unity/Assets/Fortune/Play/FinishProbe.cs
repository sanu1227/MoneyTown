#if FESTIVAL_PROBE
using System;
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Find an actual win on a heal. No prearranged contacts or
        // modified rolls. This same match supplies the live and late UI.
        static Match StopRun()
        {
            var maps=new NightRoutes(123456);
            for(uint seed=1801;seed<2401;seed++) {
                var m=Match.ForNight(seed,new[]{2,1,3,0},maps.Next(),31).WithTurns(false,4);
                var s=m.State;
                while(s.Phase!=Phase.Result && s.Now<75000) {
                    m.NextNightBeat();
                    if(s.Phase==Phase.Replay && s.Night.Goal==StreetGoal.Tug && s.Latest.Delta>0 &&
                        s.Enemy==0 && s.Night.Key>1) return m;
                }
            }
            throw new InvalidOperationException("No tug finish");
        }

        IEnumerator CheckRatedStops()
        {
            var end=new WaitForEndOfFrame();
            int won=-1,lost=-1;
            for(int key=0;key<24;key++) if(Trip.WinnerAt(key)>=0) {
                CheckThat(HasStop(key) && stopHistory[key].Won==(Trip.WinnerAt(key)==1),"played fight "+key);
                if(Trip.WinnerAt(key)==1) {
                    if(won<0 || stopHistory[won].Team>stopHistory[key].Team) won=key;
                } else if(lost<0 || stopHistory[lost].Left>stopHistory[key].Left) lost=key;
            }
            ClosestStops(out int win,out int loss,out int saved);
            CheckThat(win==won && loss==lost && saved==Trip.Played && saved>0,"rank finished fights");
            foreach(bool pickWin in new[]{true,false}) {
                int key=pickWin?win:loss;
                string id=pickWin?"nightStopWin":"nightStopLoss";
                CheckThat(options.Exists(c=>c.Id==id && c.Active)==(key>=0),"rank button tracks a result");
                if(key<0) continue;
                Select(id); yield return end;
                CheckThat(stopKey==key && options[focus].Id=="nightStop"+key &&
                    RouteOutcome(key)==(pickWin?1:0),"rank click "+id);
                Select("nightStopBack"); yield return end;
                KeyCode hot=pickWin?KeyCode.Comma:KeyCode.Period;
                CheckThat(ReadSheetKeys(k=>k==hot,k=>false) && stopKey==key,"rank shortcut "+hot);
                yield return end;
                var labels=GetComponentsInChildren<UnityEngine.UI.Text>();
                var result=stopHistory[key];
                string fight=(key/4+1)+"구역 "+(result.Boss?"보스":(key%4+1)+"길");
                string text=(pickWin?",   ":".   ")+fight+(pickWin?"   승리  ›":"   패배  ›");
                CheckThat(!Array.Exists(labels,t=>t.isActiveAndEnabled && t.text.Contains("승률")),"route has no forecasts");
                CheckThat(Array.Exists(labels,t=>t.isActiveAndEnabled && t.text==text &&
                    t.cachedTextGenerator.lineCount==1 && t.cachedTextGenerator.fontSizeUsedForBestFit>=19),
                    "shortcut names the historical fight "+text);
                string hp=pickWin || result.Boss?(pickWin?result.Team:result.Left).ToString():
                    result.Left>0?"남은 적 체력  "+result.Left:"모두 소탕!";
                CheckThat(Array.Exists(labels,t=>t.isActiveAndEnabled && t.text==hp && t.cachedTextGenerator.lineCount==1),
                    "remaining health stays in the selected record "+hp);
                stopAt=Clock-1; yield return end;
                Shot(pickWin?"stop-comeback":"stop-upset");
            }
            Debug.Log("FESTIVAL_RANKED_OK saved="+saved+" win="+win+" loss="+loss);
        }

        IEnumerator CheckClosestTies()
        {
            var end=new WaitForEndOfFrame();
            int a=-1,b=-1;
            for(int key=0;key<24;key++) if(HasStop(key) && stopHistory[key].Won) {
                if(a<0) a=key;
                else { b=key; break; }
            }
            CheckThat(a>=0 && b>a,"two wins for ranking");
            ClosestStops(out _,out _,out int loaded);
            CheckThat(loaded==Trip.Played && options.Exists(c=>c.Id=="nightStopWin" && c.Active),
                "rejoined player can browse all finishes without local forecasts");
            var rows=(NightFinish[])stopHistory.Clone();
            for(int i=0;i<rows.Length;i++) if(i!=a && i!=b) stopHistory[i]=default;
            stopHistory[a].Team=2;
            stopHistory[b].Team=1;
            yield return end;
            ClosestStops(out int win,out int loss,out int seen);
            CheckThat(win==b && loss<0 && seen==2 && !options.Exists(c=>c.Id=="nightStopLoss" && c.Active),
                "missing rows ignored and smaller margin wins");
            Select("nightStopWin"); yield return end;
            CheckThat(stopKey==b,"one HP remaining");
            stopHistory[b].Team=2;
            Select("nightStopWin"); yield return end;
            CheckThat(stopKey==a,"tie keeps earliest win");
            Array.Copy(rows,stopHistory,rows.Length);
            Select("nightStopBack"); yield return end;
        }

        IEnumerator CheckFinishes()
        {
            var end=new WaitForEndOfFrame();
            var m=StopRun();
            network=false; local=null; nightMode=true; me=2;
            game=m.State; carry=0;
            Go(Page.Game); yield return end;
            int tug=Trip.Key;
            CheckThat(BeforeLanding && RouteOutcome(tug)<0 && !HasStop(tug),"hide final contact in flight");
            ClosestStops(out int pendingWin,out int pendingLoss,out int seenBefore);
            CheckThat(pendingWin<0 && pendingLoss<0 && seenBefore==0,"hide ranks before landing");
            Select("nightSheet"); yield return end;
            Select("nightTab1"); yield return end;
            CheckThat(!options.Exists(x=>x.Id=="nightStop"+tug),"no early button");
            Select("nightClose"); yield return end;
            while(game.Age<16) m.Tick();
            yield return end;
            var r=stopHistory[tug];
            CheckThat(HasStop(tug) && r.Won && r.Escaped && r.Hit.To>=0 && r.Hit.Delta>0 && r.Score==4 &&
                r.Prior==3 && StopNote(r).Contains("팀 회복"),"heal wins tug");
            Shot("stop-live");
            Select("nightSheet"); yield return end;
            Select("nightTab1"); yield return end;
            CheckThat(!HasStop(0) && !options.Exists(o=>o.Id=="nightStop0"),"never invent earlier footage");
            Select("nightStop"+tug); yield return end;
            CheckThat(stopKey==tug,"selected live street");
            Shot("stop-local");
            Select("nightClose"); yield return end;
            while(game.Phase!=Phase.Result && game.Now<75000) m.NextNightBeat();
            // A returning client connected directly to the results screen.
            ResetStops();
            yield return end;
            CheckNightOutcome();
            CheckThat(nightEndLevel!=null,"difficulty on a direct result rejoin");
            int paid=Notes.Completed;
            var n=Trip;
            CheckThat(stopsReceived && n.Valid(game) && n.Finishes.Length==n.Played &&
                stopHistory[tug].Equals(r) && HasStop(0),"full manifest on rejoin");
            Select("nightRoute"); yield return end;
            CheckThat(stopKey==23 && nightSheet && nightTab==1,"last boss");
            var last=stopHistory[23];
            if(Ruling(last) && !BlackTicket.Ends(last.Hit.Ticket))
                CheckThat(StopMove(last)=="시간 종료    ·    무작위 판정","explain the timeout");
            Shot("stop-result");
            Select("nightStopNext"); yield return end;
            CheckThat(stopKey==0,"wrap to first");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.LeftBracket,k=>false) && stopKey==23,"keyboard back");
            Select("nightStopBack"); yield return end;
            CheckThat(stopKey<0,"return to machine and crash odds");
            Shot("stop-odds");
            yield return CheckClosestTies();
            int seen=0;
            for(int key=0;key<24;key++) {
                bool played=n.WinnerAt(key)>=0;
                CheckThat(HasStop(key)==played && options.Exists(o=>o.Id=="nightStop"+key)==played,"visit "+key);
                if(!played) continue;
                Select("nightStop"+key); yield return end;
                var row=stopHistory[key]; seen++;
                CheckThat(stopKey==key && row.Key==key && StopHeadline(row).Length>0 &&
                    StopMove(row).Length>0 && StopScore(row).Length>0,"accessible row "+key);
                if(key==tug) { stopAt=Clock-1; yield return end; Shot("stop-tug"); }
            }
            Select("nightClose"); yield return end;
            CheckThat(Notes.Completed==paid && seen==n.Played,"view without extra payout");
            n.Finishes=null;
            ResetStops(); yield return end;
            Select("nightRoute"); yield return end;
            CheckThat(n.Valid(game) && !stopsReceived && !HasStop(0) && HasStop(23) &&
                !options.Exists(o=>o.Id=="nightStop0"),"legacy local report");
            Shot("stop-legacy");
            Select("nightClose"); yield return end;

            var maps=new NightRoutes(402075);
            int splash=0,skipped=0,blunder=0,incident=0,ticket=0;
            for(uint seed=341;seed<501 && (splash*skipped*blunder*incident*ticket)==0;seed++) {
                var match=Match.ForNight(seed,new[]{1,2},maps.Next(),31).WithTurns(false,5,party:true);
                var s=match.State;
                while(s.Phase!=Phase.Result && s.Now<75000) {
                    match.NextNightBeat();
                    if(s.Phase!=Phase.Replay || ticket>0 || !s.Night.Boss || s.Night.Final || s.Enemy!=0) continue;
                    game=s; me=0; carry=0;
                    Go(Page.Game); yield return end;
                    CheckThat(PendingWin && TicketDisplay==s.Night.Tickets-1 && !HasStop(s.Night.Key) &&
                        StampAt(s.Night.Leg)==RouteStamp.Here && !HasStop(23),"hold ticket until impact");
                    match.Tick(); match.Tick(); yield return end;
                    CheckThat(TicketDisplay==s.Night.Tickets && StampAt(s.Night.Leg)==RouteStamp.Ticket &&
                        HasStop(s.Night.Key),"ticket on contact");
                    ticket=1;
                }
                game=s; me=0; Go(Page.Game); yield return end;
                Select("nightRoute"); yield return end;
                CheckThat(!HasStop(tug) || stopHistory[tug].Equals(Array.Find(Trip.Finishes,q=>q.Key==tug)),
                    "no souvenir from previous crew");
                foreach(var row in Trip.Finishes) {
                    if(row.Hit.Spill>0 && splash==0) {
                        Select("nightStop"+row.Key); yield return end;
                        CheckThat(StopHeadline(row).Contains("마리") && StopNote(row).Contains("각 -1"),"multi");
                        Shot("stop-splash"); splash=1;
                    }
                    if(row.Hit.Ticket>0 && incident==0) {
                        Select("nightStop"+row.Key); yield return end;
                        CheckThat(PeakEvent(row.Hit).Length>0,"ticket context");
                        Shot("stop-ticket"); incident=1;
                    }
                    if(row.From>=0 && !row.Won && blunder==0) {
                        Select("nightStop"+row.Key); yield return end;
                        Shot("stop-friendly"); blunder=1;
                    }
                    if(row.Key%4<2 && !row.Won && skipped==0) {
                        Select("nightStop"+row.Key); yield return end;
                        CheckThat(!HasStop(row.Key+1) && !options.Exists(o=>o.Id=="nightStop"+(row.Key+1)) &&
                            ReadSheetKeys(k=>k==KeyCode.RightBracket,k=>false) && stopKey==row.Key/4*4+3,"skip missed streets");
                        yield return end;
                        Shot("stop-skip"); skipped=1;
                    }
                }
                Select("nightClose"); yield return end;
            }
            CheckThat(ticket*skipped*splash*blunder*incident==1,"ticket, skip, splash, friendly and incident");
            yield return CheckLandingSpace();
            Debug.Log("FESTIVAL_FINISHES_OK joined=1 legacy=1 tug=1 skipped=1 splash=1 friendly=1 early=0 ticket=1 played="+seen);
        }
    }
}
#endif
