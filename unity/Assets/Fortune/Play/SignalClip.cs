#if FESTIVAL_PROBE
using System;
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator RecordSignals(bool clauses=false)
        {
            var end=new WaitForEndOfFrame();
            const int capacity=6000;
            BeginRecording(capacity,out var melody,out var rhythm);
            selected=2; feedback=2;
            cueCounts=new int[tones.Length];
            int hits=0;
            Select("nightHome"); yield return end;
            Select("turnFilm"); yield return end;
            Select("turnFilmGroup1"); yield return end;
            Select(clauses?"turnFilmClauses":"turnFilmSignals"); yield return end;
            movieFrame=0;
            void Capture()
            {
                CheckThat(movieFrame<capacity && !menu,"broadcast film capacity");
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
                movieFrame++;
            }
            for(int i=0;i<120;i++) { yield return end; Capture(); }
            foreach(int episode in clauses?new[]{6,7,9}:new[]{5,4,11}) {
                int index=(clauses?TurnSample.ClauseStart:TurnSample.SignalStart)+episode;
                Select("turnFilmPick"+index); yield return end;
                int start=movieFrame;
                for(int hold=0;hold<47;hold++) { yield return end; Capture(); }
                CheckThat(StampTurn(5+episode%4),"show pick");
                int at=0,begin=0,first=-1,last=-1;
                while(!SampleFinished) {
                    if(at%3==0) local.Tick();
                    displayAt=Clock-(at%3)/(float)MovieFps;
                    if(at%3==0 && game.Turn.Step==TurnStep.Showing && game.Turn.At==game.Now) begin=movieFrame;
                    if(at%3==0 && game.Latest?.At==game.Now) {
                        if(first==-1) first=movieFrame;
                        last=movieFrame; hits++;
                    }
                    yield return end;
                    CheckThat(Trip.Valid(game) && Trip.IsRehearsal && !Trip.Party && !Trip.Waiver,"real show frame");
                    Capture();
                    at++;
                }
                CheckThat(TurnSample.Matches(index,game.Turn.Stub) && first>begin && begin>start,"broadcast draw");
                Debug.Log((clauses?"FESTIVAL_CONTRACT_FRAME id=":"FESTIVAL_BROADCAST_FRAME id=")+episode+" start="+start+" begin="+begin+
                    " first="+first+" last="+last+" end="+movieFrame+" team="+game.Team+" foe="+game.Enemy);
                for(int i=0;i<124;i++) { yield return end; Capture(); }
                if(clauses && episode==9) {
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen && game.Turn.Cuts[0].Joke==Gag.Clause,"copy gag");
                    for(int hold=0;hold<182;hold++) {
                        comicAt=Clock-hold/(float)MovieFps;
                        yield return end;
                        Capture();
                    }
                    Select("turnCutBack"); yield return end;
                }
                Select("turnFilmList"); yield return end;
            }
            int frames=movieFrame;
            movieFrame=-1;
            int cues=cueCounts[RevealCue+(int)(clauses?Surprise.Clause:Surprise.Signal)];
            if(clauses) CheckThat(cueCounts[FirstStampCue+3]>=2 && cueCounts[FirstStampCue+4]>=2,"contract hit cues");
            else CheckThat(cueCounts[FirstSignalCue+2]>=2 && cueCounts[FirstSignalCue+5]>=2,"show hit cues");
            cueCounts=null;
            CheckThat(cues==3 && hits>=8 && Notes.Shifts==0 && Stamps.Broadcasts==0 && Stamps.Clauses==0,"broadcast audio and book");
            Array.Resize(ref mix,frames*(Hz/MovieFps)*2);
            float peak=0;
            foreach(float v in mix) peak=Mathf.Max(peak,Mathf.Abs(v));
            CheckThat(peak>.02f && peak<1,"broadcast mix "+peak);
            SaveMix();
            Debug.Log((clauses?"FESTIVAL_CLAUSECLIP_OK frames=":"FESTIVAL_SIGNALCLIP_OK frames=")+frames+" episodes="+cues+" hits="+hits+" peak="+peak.ToString("F4"));
        }
    }
}
#endif
