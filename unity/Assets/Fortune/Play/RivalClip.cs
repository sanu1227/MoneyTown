#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Nine unmodified campaign excerpts, two seconds each. Seek by
        // stepping the same match used for play. Never inject a hit or a cue.
        IEnumerator RecordRivals()
        {
            var end=new WaitForEndOfFrame();
            uint[] seeds={102,97,100,98,97,99,98,98,97};
            int[] ticks={3347,228,19457,4566,724,8534,7033,18440,2196};
            int scenes=ticks.Length, start=Notes.Shifts;
            const int cut=2*MovieFps, step=MovieFps/Frame.Rate, lead=12;
            int frames=scenes*cut;
            BeginRecording(frames,out var melody,out var rhythm);
            me=selected=2; nightMode=true; automatic=false; showHands=true;
            network=false; local=null; soloSpeed=0; recordingTurns=true;
            cueCounts=new int[tones.Length];
            int seen=0;
            for(int j=0;j<scenes;j++) {
                uint seed=seeds[j];
                var match=Match.ForNight(seed,new[]{0,1,2,3},new NightRoutes(750+seed).Next(),31).WithTurns(true,0);
                game=match.State;
                Go(Page.Game);
                turnJournal.Reset();
                int t=ticks[j];
                int cue=-1,count=-1;
                for(int f=0;f<cut;f++) {
                    movieFrame=j*cut+f;
                    int target=t-lead+f/step;
                    while(game.Now<target) {
                        CheckThat(game.Phase!=Phase.Result,"missing rival clip "+j);
                        if(game.Picking) for(int i=0;i<4;i++) match.Stamp(i,game.Turn.Id,5+i);
                        match.Tick();
                    }
                    turnJournal.Observe(game);
                    displayAt=Clock-(f%step)/(float)MovieFps;
                    if(f==lead*step) {
                        var beat=new HitBeat(game,game.Now);
                        var h=game.Latest;
                        var kind=NightMaterial(beat);
                        CheckThat(h!=null && h.At==t && h.From<0 && h.To>=0 && h.Delta<0 &&
                            (j==scenes-1?IsFareOrScratch(h) && kind==MaterialHit.Ticket:(int)kind==j),
                            "material cut "+j+" got "+kind);
                        cue=ImpactCue(beat);
                        count=cueCounts[cue];
                        seen|=1<<j;
                    }
                    yield return end;
                    if(cue>=0 && f/step<=lead+5) {
                        int expected=f/step<lead+2?0:1;
                        CheckThat(cueCounts[cue]==count+expected,"rival audio frame "+f+" in cut "+j);
                    }
                    CheckThat(!menu && !turnGuide && game.Phase!=Phase.Result,"uninterrupted rival clip "+j);
                    Shot("shot"+movieFrame.ToString("D4"));
                    WriteBed(melody,rhythm);
                }
            }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(peak>.02f && peak<1,"rival mix peak "+peak);
            CheckThat(seen==511,"rival cut mask "+seen);
            CheckThat(Notes.Shifts==start,"clip recorded shifts "+start+" -> "+Notes.Shifts);
            SaveMix();
            Debug.Log("FESTIVAL_RIVALCLIP_OK frames="+frames+" materials=8 fare=1 synced=9 peak="+peak.ToString("F4"));
        }
    }
}
#endif
