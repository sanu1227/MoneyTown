#if FESTIVAL_PROBE
using System;
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A fixed capture clock for two ordinary playable rehearsals. Every
        // visible hit, map effect, cue and comic is read from the live match.
        IEnumerator RecordGold()
        {
            var end=new WaitForEndOfFrame();
            const int capacity=6000;
            BeginRecording(capacity,out var melody,out var rhythm);
            selected=2;
            cueCounts=new int[tones.Length];
            int hits=0,comics=0;
            int[] scenes={TurnSample.GoldStart+3,TurnSample.GoldStart+1};
            Select("nightHome"); yield return end;
            Select("turnFilm"); yield return end;
            Select("turnFilmGold"); yield return end;
            movieFrame=0;
            void Capture()
            {
                CheckThat(movieFrame<capacity && !menu,"film capacity or interruption");
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
                movieFrame++;
            }
            for(int i=0;i<123;i++) { yield return end; Capture(); }
            for(int i=0;i<scenes.Length;i++) {
                PlaySample(scenes[i]);
                for(int hold=0;hold<(i==0?66:39);hold++) { yield return end; Capture(); }
                CheckThat(StampTurn(i==0?8:7),"film gestures");
                int at=0;
                while(!SampleFinished) {
                    if(at%3==0) local.Tick();
                    displayAt=Clock-(at%3)/(float)MovieFps;
                    if(at%3==0 && game.Latest?.At==game.Now) hits++;
                    yield return end;
                    CheckThat(Trip.Valid(game) && Trip.IsRehearsal,"valid rehearsal");
                    Capture();
                    at++;
                }
                CheckThat(TurnSample.Matches(scenes[i],game.Turn.Stub),"gold film ticket");
                for(int hold=0;hold<115;hold++) { yield return end; Capture(); }
                if(i==1) {
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen,"last hit has a comic");
                    comics++;
                    for(int frame=0;frame<253;frame++) {
                        comicAt=Clock-frame/(float)MovieFps;
                        yield return end; Capture();
                    }
                    Select("turnCutBack"); yield return end;
                }
                if(i==0) { Select("turnFilmList"); yield return end; }
            }
            int frames=movieFrame;
            movieFrame=-1;
            int cues=cueCounts[RevealCue+(int)Surprise.Gold];
            cueCounts=null;
            CheckThat(cues==2 && hits>=2 && Notes.Shifts==0 && Stamps.Gold==0,"sound and receipt "+cues+" "+hits);
            Array.Resize(ref mix,frames*(Hz/MovieFps)*2);
            float peak=0;
            foreach(float v in mix) peak=Mathf.Max(peak,Mathf.Abs(v));
            CheckThat(peak>.02f && peak<1,"gold mix "+peak);
            SaveMix();
            Debug.Log("FESTIVAL_GOLDCLIP_OK frames="+frames+" gold="+cues+" strips="+comics+
                " hits="+hits+" peak="+peak.ToString("F4"));
        }
    }
}
#endif
