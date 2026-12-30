#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Text sampledWarning,sampledVerdict,sampledCertain;
        readonly Text[] sampledHalf=new Text[2];

        void CheckWheel(bool active)
        {
            if(!active) {
                CheckThat(sampledVerdict==null && sampledCertain==null &&
                    sampledHalf[0]==null && sampledHalf[1]==null,"no early coin");
                return;
            }
            CheckThat(sampledCertain==null && sampledWarning==null,"one time call");
            CheckStripLabel(sampledVerdict,"무작위 판정");
            CheckStripLabel(sampledHalf[0],"승리");
            CheckStripLabel(sampledHalf[1],"패배");
            CheckThat(sampledHalf[0].color==sampledHalf[1].color &&
                sampledHalf[0].rectTransform.position.x<sampledHalf[1].rectTransform.position.x,
                "equal coin faces");
        }

        IEnumerator CheckLastCall()
        {
            var end=new WaitForEndOfFrame();
            var route=new NightRoutes(1719);
            me=2; nightMode=true; local=null; network=false;
            bool called=false,paused=false,chain=false,pending=false,recap=false;
            int won=0,lost=0,frames=0,shots=0;
            int original=feedback;
            for(int run=0;run<120;run++) {
                if(run%6==4) continue;
                uint seed=unchecked((uint)(60220+run*4+4)*2654435761u);
                var match=Match.ForNight(seed,new[]{0,1,2,3},route.Next(),31).WithTurns(true,run%6);
                game=match.State;
                Go(Page.Game);
                turnJournal.Reset();
                displayAt=Clock+115;
                bool sampleCoin=false;
                int guard=80000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    var t=game.Turn;
                    int left=Frame.Limit-game.PhaseTicks;
                    if(InFight && left<=TurnLimit.Lead*Frame.Rate) {
                        var limit=new TurnLimit(game,new HitBeat(game,game.Now));
                        if(limit.Warning && (!called || !paused && game.Picking ||
                            !chain && left<=0 && !limit.Pending || !pending && limit.Pending)) {
                            displayAt=Clock+115;
                            yield return end;
                            CheckStripLabel(sampledWarning,limit.Notice);
                            CheckWheel(false);
                            if(!called) {
                                CheckThat(limit.Seconds>0 && limit.Notice==limit.Seconds+"초 뒤 판정","named ruling countdown");
                                called=true; Shot("last-alert");
                            }
                            if(limit.Pending) { pending=true; Shot("last-bridge"); }
                            if(left<=0 && !limit.Pending) { chain=true; Shot("last-chain"); }
                            if(game.Picking) {
                                int old=game.PhaseTicks;
                                for(int i=0;i<41;i++) match.Tick();
                                yield return end;
                                CheckStripLabel(sampledWarning,limit.Notice);
                                CheckThat(game.PhaseTicks==old && game.Picking && t.Waited==41,"separate pick clock");
                                Shot("last-pick"); paused=true;
                            }
                        }
                        if(limit.Toss && game.TargetAt-game.PhaseTicks==15) {
                            sampleCoin=true;
                            displayAt=Clock+115;
                            for(int i=0;i<3;i++) {
                                feedback=i;
                                yield return end;
                                CheckWheel(true);
                                CheckThat(game.Cause==Technique.Overtime && !game.Picking &&
                                    visibleTurn.Position<0,"coin is not an employee turn");
                                if(shots==0) Shot("last-call"+i);
                                frames++;
                            }
                            shots++;
                        }
                    }
                    if(game.Picking) for(int i=0;i<4;i++) match.Stamp(i,t.Id,5+i);
                    match.Tick();
                    if(sampleCoin && game.Phase==Phase.Replay) {
                        CheckThat(game.Latest.Cause==Technique.Overtime,"coin lands");
                        if(game.Enemy==0) won++; else lost++;
                        if(!recap && Trip.Boss) {
                            while(Replay && game.Age<HitBeat.LiveFinish) match.Tick();
                            displayAt=Clock+115;
                            yield return end;
                            CheckThat(renderBeat.Recap && renderBeat.Finisher && !renderBeat.Landed,
                                "replay before the toss");
                            VisibleLines("시간 종료   ·   무작위 판정");
                            Shot("last-timeout");
                            while(Replay && !new HitBeat(game,game.Now).Landed) match.Tick();
                            yield return end;
                            CheckThat(renderBeat.Landed && renderBeat.Recap,"ruling settles on contact");
                            VisibleLines(StopScore(NightFinish.Read(game)));
                            Shot("last-verdict");
                            recap=true;
                        }
                        sampleCoin=false;
                    }
                    if(called && paused && chain && pending && recap && won>0 && lost>0) break;
                }
                CheckThat(guard>0,"late game search");
                if(called && paused && chain && pending && recap && won>0 && lost>0) break;
                if(run%4==3) yield return end;
            }
            CheckThat(called && paused && chain && pending && recap && won>0 && lost>0,"clock coverage");
            feedback=original;
            int certain=0;
            var priorCounts=cueCounts;
            int priorLevel=effectsLevel;
            bool priorMute=silent;
            silent=false; effectsLevel=7;
            cueCounts=new int[tones.Length];
            foreach(int ticket in new[]{BlackTicket.Finish,BlackTicket.Fired}) {
                var clip=new TurnSample(TurnSample.BlackStart+ticket-BlackTicket.First,me);
                game=clip.State;
                Go(Page.Game);
                int guard=900;
                while(game.Cause!=Technique.Overtime && --guard>0) StepPractice(clip.Round);
                CheckThat(guard>0 && game.Turn.Stub==ticket,"natural instant ticket");
                for(int i=0;i<15;i++) clip.Round.Tick();
                displayAt=Clock+115;
                yield return end;
                CheckThat(sampledHalf[0]==null && sampledHalf[1]==null && sampledWarning==null,"no coin after verdict");
                CheckStripLabel(sampledVerdict,TurnTable.Name(game,ticket));
                CheckStripLabel(sampledCertain,ticket==BlackTicket.Finish?"이번 경기 즉시 승리":"이번 경기 즉시 패배");
                Shot("last-signed"+ticket);
                while(!Replay && --guard>0) StepPractice(clip.Round);
                CheckThat(guard>0 && game.Latest?.Cause==Technique.Overtime,"instant ruling lands");
                int at=game.Latest.At;
                int cue=VerdictCue(ticket),hits=cueCounts[cue];
                for(int age=0;age<=13;age++) {
                    while(game.Now<at+age) clip.Round.Tick();
                    if(age!=0 && age!=1 && age!=3 && age!=6 && age!=13) continue;
                    string before=Wire.Encode(game);
                    for(int level=2;level>=(age==3?0:2);level--) {
                        feedback=level;
                        yield return end;
                        CheckThat(cueCounts[cue]==hits+(age>=HitBeat.Flight?1:0),
                            "one verdict at contact "+ticket+"/"+age);
                        bool visible=age>=1 && age<13 && level>0;
                        CheckThat(shownRuling==(visible?ticket:int.MinValue) && before==Wire.Encode(game),
                            "same instant ticket and clock "+ticket+"/"+age+"/"+level);
                        if(visible && age>=3)
                            CheckThat(!numberRect.Contains(rulingPoint),"stamp clear of HP");
                        if(age==1 || age==3 || age==6) Shot("ruling-"+ticket+"-"+age+"-"+level);
                    }
                }
                feedback=original;
                certain++;
            }
            CheckThat(cueCounts[CoinDropCue]==0 && cueCounts[VerdictPunchCue]==0,"never toss for an instant win");
            cueCounts=priorCounts;
            silent=priorMute; effectsLevel=priorLevel;
            Debug.Log("FESTIVAL_LAST_CALL_OK stop=1 pending=1 follow=1 tickets="+certain+" wins="+won+" losses="+lost+" views="+frames);
        }
    }
}
#endif
