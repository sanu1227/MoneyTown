#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Play a whole turn and reopen one person's action on the existing
        // result screen. No replacement rolls, patched damage or camera cuts.
        IEnumerator RecordReview()
        {
            const int seed=188,hero=2,step=MovieFps/Frame.Rate;
            var end=new WaitForEndOfFrame();
            recordingTurns=showHands=true;
            selected=hero;
            soloSpeed=shiftLevel=0;
            automatic=nightMode=false;
            keys.Reset(false);
            ControlHints();
            int paid=Notes.Shifts;
            // Size the audio buffer from an independent round. Wait for
            // each of the other employees to stamp at their real tick.
            var timing=new PracticeRound(seed,hero,turns:true,level:0);
            var clock=timing.State;
            for(int i=0;i<300 && clock.Phase==Phase.Draw;i++) StepPractice(timing);
            int first=clock.Turn.Id;
            CheckThat(clock.Picking && timing.Stamp(first,5),"first gesture for timing");
            int ticks=0;
            while(clock.Turn.Id==first && ticks<600 && clock.Phase==Phase.Fight) {
                StepPractice(timing);
                ticks++;
            }
            CheckThat(clock.Picking && clock.Turn.Id==first+1 && clock.Turn.Hits[1]==3,
                "opening chain in the next hand");
            const int stamp=MovieFps;
            int dealt=stamp+ticks*step,rows=dealt+72,still=rows+84,motion=still+90;
            int finish=motion+Mathf.CeilToInt(3*PhotoSpan*MovieFps),close=finish+72;
            int pick=close+66,frames=pick+20;
            BeginRecording(frames,out var melody,out var rhythm);
            Practice(seed);
            for(int i=0;i<300 && game.Phase==Phase.Draw;i++) StepPractice(local);
            CheckThat(game.Picking && game.Turn.Id==first && SimpleFight,"ready for first turn");
            ticketPointer=new Vector2(650,671);
            cueCounts=new int[tones.Length];
            int Cues() {
                int count=0;
                foreach(int n in cueCounts) count+=n;
                return count;
            }
            int seen=0,replayed=0,origin=-1,liveHits=0;
            var live=new Impact[3];
            var teams=new int[3];
            var foes=new int[3];
            for(movieFrame=0;movieFrame<frames;movieFrame++) {
                int f=movieFrame;
                if(f==16) ticketPointer=SimpleTarget(TurnButtons[0]).center;
                if(f==stamp) {
                    SimpleClick(TurnButtons[0]);
                    CheckThat(game.Turn.Picks[me]==5,"first stamp");
                    ticketPointer=new Vector2(660,704);
                }
                if((stamp<f && f<=dealt || pick<f) && f%step==0) {
                    StepPractice(local);
                    turnJournal.Observe(game);
                }
                displayAt=Clock-(f%step)/(float)MovieFps;
                if(f==rows-23) ticketPointer=SimpleTarget("turnPast").center;
                if(f==rows) SimpleClick("turnPast");
                if(f==still-27) ticketPointer=SimpleTarget(ShareIds[1]).center;
                if(f==still) {
                    SimpleClick(ShareIds[1]);
                    origin=turnJournal.Selected;
                    CheckThat(origin>=0 && turnJournal.ChainCount==3,"first action from the row");
                    ticketPointer=new Vector2(638,701);
                }
                if(f==motion-30) ticketPointer=SimpleTarget("turnPlay").center;
                if(f==motion) {
                    SimpleClick("turnPlay");
                    ticketPointer=new Vector2(658,685);
                    CheckThat(PlayingPhoto && reelSize==3 && reelFirst==origin,"reel matches the row");
                }
                if(f==close) CheckThat(ReviewKeys(k=>k==KeyCode.Escape),"leave photo");
                if(f==pick-30) ticketPointer=SimpleTarget(TurnButtons[1]).center;
                if(f==pick) SimpleClick(TurnButtons[1]);
                int soundsBefore=Cues();
                yield return end;
                CheckThat(SimpleFight && !menu && !turnGuide && !network,"continuous record at "+f);
                if(f>=stamp && f<dealt && renderBeat.Hit!=null && renderBeat.Landed &&
                    renderBeat.Index==liveHits) {
                    liveHits++;
                    var h=renderBeat.Hit;
                    if(visibleTurn.Owner==0) {
                        CheckThat(h.Order==seen && seen<3 && Cues()>soundsBefore,"live cue at "+f);
                        if(seen>0) {
                            CheckThat(healCrossing<OpponentY-cast[BossSlot].Size-36 || healCrossing>OpponentY+58,
                                "heal must pass the rival without entering the body at "+healCrossing);
                            Debug.Log("FESTIVAL_LIVE_HEAL_CLEAR frame="+f+" y="+Mathf.RoundToInt(healCrossing));
                            CheckStripLabel(orderCaption,seen==1?"건우 사과":"시후 나눔");
                            CheckStripLabel(beforeResponse,seen==1?"시후 -2":"시후 +2");
                        }
                        live[seen]=h; teams[seen]=renderBeat.Team; foes[seen]=renderBeat.Enemy;
                        Debug.Log("FESTIVAL_REVIEW_LIVE frame="+f+" from="+h.From+" to="+h.To+" delta="+h.Delta);
                        seen++;
                    }
                }
                if(f>=dealt && f<pick)
                    CheckThat(!game.Turn.Chosen(me) && game.Now==clock.Now && game.Team==clock.Team &&
                        game.Enemy==clock.Enemy && game.Turn.Id==first+1,"inspection never submits or cooks the result");
                if(f>=motion && f<finish) {
                    var b=samplePlayback;
                    int index=b.Index-origin;
                    CheckThat(PlayingPhoto && index>=0 && index<seen,"complete reel at "+f);
                    if(b.Landed && index==replayed) {
                        var h=live[index];
                        float expected=(index*PhotoSpan+PhotoLanding)*MovieFps;
                        CheckThat(Mathf.Abs(f-motion-expected)<=1.01f && b.Hit.At==h.At &&
                            b.Hit.From==h.From && b.Hit.To==h.To && b.Hit.Delta==h.Delta &&
                            b.Team==teams[index] && b.Enemy==foes[index] && reelSound==b.Index &&
                            Cues()>soundsBefore,"same hit, HP and cue on the contact frame "+f);
                        Debug.Log("FESTIVAL_REVIEW_SLOW frame="+f+" from="+h.From+" to="+h.To+" delta="+h.Delta);
                        replayed++;
                    }
                }
                if(f==finish) CheckThat(!PlayingPhoto && PinnedReview && turnJournal.Selected==origin,
                    "natural end returns to original hit");
                Shot("shot"+f.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            cueCounts=null;
            ticketPointer=null;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(seen==3 && seen==replayed && live[0].Blunder && live[2].Delta>0 &&
                game.Turn.Picks[me]==6 && paid==Notes.Shifts && peak>.02f && peak<1,
                "same accident and recovery, one next pick, clean sound, no award");
            SaveMix();
            Debug.Log("FESTIVAL_REVIEWCLIP_OK frames="+frames+" live=3 slow=3 extra=0 picks=2 peak="+peak.ToString("F4"));
        }
    }
}
#endif
