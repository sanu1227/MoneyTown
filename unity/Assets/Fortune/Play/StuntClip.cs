#if FESTIVAL_PROBE
using System;
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Skip dead time between contacts, never force an actor, target or
        // ticket. Each cut runs from a real mount to its matching strip.
        IEnumerator RecordStunts()
        {
            var end=new WaitForEndOfFrame();
            const int capacity=3600;
            BeginRecording(capacity,out var melody,out var rhythm);
            selected=2;
            cueCounts=new int[tones.Length];
            int hits=0,comics=0,heard=0;
            int[] acts={1,7,11,13,19,21};
            Select("nightHome"); yield return end;
            Select("turnFilm"); yield return end;
            Select("turnFilmGroup2"); yield return end;
            Select("turnFilmStunts"); yield return end;
            movieFrame=0;
            void Capture()
            {
                CheckThat(movieFrame<capacity && !menu,"stunt showcase interrupted");
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
                movieFrame++;
            }
            for(int frame=0;frame<110;frame++) { yield return end; Capture(); }
            foreach(int id in acts) {
                PlaySample(TurnSample.Count+id);
                CheckThat(StampTurn(5+id%4),"film pick");
                int guard=700;
                while(!Trip.Mounted(game) && --guard>0 && !SampleFinished) local.Tick();
                CheckThat(guard>0 && Trip.Mounted(game) && Trip.StuntId==id,"natural take "+id);
                int start=movieFrame;
                bool hit=false;
                for(int frame=0;frame<165;frame++) {
                    if(frame>0 && frame%3==0 && !SampleFinished) local.Tick();
                    displayAt=Clock-(frame%3)/(float)MovieFps;
                    if(!hit && Trip.Arrived) {
                        hit=true; hits++;
                        Debug.Log("FESTIVAL_BOARDING_FRAME id="+id+" start="+start+" hit="+movieFrame+
                            " seat="+Trip.StuntBy+" to="+Trip.StuntTo+" change="+Trip.StuntDelta);
                    }
                    yield return end;
                    CheckThat(Trip.IsRehearsal && Trip.Valid(game),"rehearsal frame "+id);
                    Capture();
                }
                CheckThat(hit && cueCounts[FirstRideCue+id/4]==1,"one live cue per boarding "+id);
                heard++;
                while(!SampleFinished && --guard>0) local.Tick();
                yield return end;
                CheckThat(guard>0 && game.Turn.CutCount>0 && game.Turn.Cuts[0].Ride==id+1,"matching strip");
                Select("turnCut"); yield return end;
                CheckThat(ComicOpen,"open boarding strip");
                comics++;
                for(int frame=0;frame<204;frame++) {
                    comicAt=Clock-frame/(float)MovieFps;
                    yield return end; Capture();
                }
                Select("turnCutBack"); yield return end;
                Select("turnFilmList"); yield return end;
            }
            for(int frame=0;frame<96;frame++) { yield return end; Capture(); }
            int frames=movieFrame;
            movieFrame=-1;
            cueCounts=null;
            CheckThat(hits==6 && comics==6 && heard==6 && Notes.Shifts==0 && Stamps.Gold==0,"stunt showcase");
            Array.Resize(ref mix,frames*(Hz/MovieFps)*2);
            float peak=0;
            foreach(float v in mix) peak=Mathf.Max(peak,Mathf.Abs(v));
            CheckThat(peak>.02f && peak<1,"stunt mix "+peak);
            SaveMix();
            Debug.Log("FESTIVAL_STUNTCLIP_OK frames="+frames+" rides="+hits+" comics="+comics+
                " sounds="+heard+" peak="+peak.ToString("F4"));
        }
    }
}
#endif
