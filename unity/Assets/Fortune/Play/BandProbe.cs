#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Rect guardStamp;
        Vector2 guardCorrection;
        int guardSamples;
        float maxGuardShift;

        void CheckGuardStamp()
        {
            var box=guardStamp;
            if(box.width==0) return;
            guardSamples++;
            maxGuardShift=Mathf.Max(maxGuardShift,guardCorrection.magnitude);
            CheckThat(box.xMin>=0 && box.xMax<=1600 && box.yMin>=201 && box.yMax<=GaugeLimit+.01f,
                "guard stamp at screen edge");
            CheckThat(!box.Overlaps(numberRect),"guard stamp over main damage");
            for(int i=0;i<game.Count;i++)
                CheckThat(!box.Overlaps(GaugeBody(i)),"guard stamp over employee "+i);
            for(int i=0;i<Trip.Units;i++)
                if((visibleUnits&(1<<i))!=0 && unitOpacity[i]>.08f)
                    CheckThat(!box.Overlaps(GaugeBody(BossSlot+i)),"guard stamp over enemy "+i);
            for(int i=0;i<roadSignCount;i++) {
                var other=roadSigns[i];
                if(other.width==box.width && (other.center-box.center).sqrMagnitude<.001f) continue;
                CheckThat(!box.Overlaps(other),"guard over sign "+box+" "+other);
            }
        }

        IEnumerator CheckBands()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; feedback=2; selected=2;
            guardSamples=0; maxGuardShift=0;
            Select("nightHome"); yield return end;
            Select("shiftMenu"); yield return end;
            Shot("bandMenu");
            CheckThat(!options.Exists(c=>c.Id=="shift5"),"no manual override");
            Select("shiftMenu"); yield return end;
            Select("turnFilm"); yield return end;
            Select("turnFilmGroup2"); yield return end;
            Select("turnFilmBands"); yield return end;
            Shot("bands");
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            int[] expected=new int[7];
            for(int i=0;i<12;i++) {
                Select("turnFilmPick"+(TurnSample.BandStart+i)); yield return end;
                CheckThat(sample.Band && HasBands && Trip.OnDuty && Trip.Valid(game) &&
                    Trip.Band.Assigned && !Trip.Band.Used,"band pick "+i);
                Shot("bandPick"+i);
                Select("turnBands"); yield return end;
                CheckThat(turnGuide && bandGuide,"band menu "+i);
                Shot("bandGuide"+i);
                Select("turnGuide"); yield return end;
                Select(TurnButtons[i%4]);
                // Step exact ticks, including the last one in flight. A slow
                // capture must not add a partial tick from the wall clock.
                displayAt=Clock+600;
                int cap=900;
                while(!SampleFinished && --cap>0) {
                    local.Tick();
                    if(Trip.Band.Used) {
                        int age=game.Now-Trip.Band.At;
                        if(age==1 || age==3 || age==6 || age==9 || age==13) {
                            yield return end;
                            CheckThat((guardStamp.width>0)==(age>=HitBeat.Flight && NightBand.Guards(game.Turn.Level)),
                                "guard visibility at sample "+i+" age="+age+" show="+(Present-Trip.Band.At));
                            CheckGuardStamp();
                        }
                        if(age==6) Shot("bandHit"+i);
                        if(age==13) Shot("bandLand"+i);
                    }
                }
                yield return end;
                CheckThat(cap>0 && Trip.Valid(game) && Trip.Band.Used && game.Turn.CutCount==1 &&
                    game.Turn.Cuts[0].Joke==Gag.Foreman && Notes.Shifts==0,"band finish "+i);
                Shot("bandResult"+i);
                int j=BandSound(game.Turn.Level,Trip.Band.Face);
                expected[j]++;
                CheckThat(cueCounts[FirstBandCue+j]==expected[j],"band cue "+j+" in "+i+" got "+cueCounts[FirstBandCue+j]);
                Select("turnCut"); yield return end;
                CheckThat(ComicOpen,"band comic "+i);
                comicAt=Clock-3; yield return end;
                Shot("bandComic"+i);
                Select("turnCutBack"); yield return end;
                Select("turnFilmList"); yield return end;
            }
            for(int i=0;i<expected.Length;i++) CheckThat(expected[i]>0,"sound "+i);
            cueCounts=null;
            Select("turnFilmBack"); yield return end;
            CheckThat(page==Page.NightHome,"return to adventure");
            probeDifficulty=()=>NightBand.Inferno;
            Select("nightSolo"); yield return end;
            Select("start"); yield return end;
            probeDifficulty=null;
            CheckThat(OnNight && HasBands && Trip.Scored && game.Turn.Level==NightBand.Inferno,"live armbands");
            int count=0,applied=0,guard=92000,key=-1;
            while(game.Phase!=Phase.Result && --guard>0) {
                if(game.Phase==Phase.Draw && Trip.Key!=key) {
                    key=Trip.Key;
                    if(Trip.OnDuty) {
                        count++;
                        yield return end;
                        int limit=600;
                        while(prediction.Battles==0 && --limit>0) yield return end;
                        CheckThat(limit>0 && prediction.Battles>0 && Trip.Valid(game) && Trip.Band.Assigned,"holder "+key);
                        Shot("bandStreet"+Trip.Leg);
                        Select("turnBands"); yield return end;
                        CheckThat(turnGuide && bandGuide,"before street");
                        Shot("bandHistory"+Trip.Leg);
                        Select("turnGuide"); yield return end;
                    }
                }
                if(Trip.OnDuty && Trip.Band.Used && game.Now-Trip.Band.At==5) {
                    applied++; yield return end;
                    Shot("bandBoom"+Trip.Leg);
                }
                StepPractice(local);
            }
            yield return end;
            CheckThat(guard>0 && Trip.Valid(game) && Trip.Bands.Length==6 && count<=6 && applied<=count,
                "full shift "+count+"/"+applied);
            Select("turnGuide"); yield return end;
            Select("turnBands"); yield return end;
            CheckThat(turnGuide && bandGuide,"after tour");
            Shot("bandEnd");
            Select("turnGuide"); yield return end;
            CheckThat(guardSamples==16,"four stages of each guard "+guardSamples);
            Debug.Log("FESTIVAL_GUARD_CUTS_OK samples="+guardSamples+" maxShift="+maxGuardShift);
            Debug.Log("FESTIVAL_BANDS_OK scenes=12 cues=7 seen="+count+" activated="+applied);
        }
    }
}
#endif
