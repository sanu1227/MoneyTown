#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using T=Sillyeok.NightTandem;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckTandems(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(PracticeRate==0,"single-step the tandem simulation");
            int saved=feedback,visits=Notes.Shifts,acts=0,combinations=0,results=0,preview=0;
            bool muted=silent;
            int oldLevel=effectsLevel;
            var oldCounts=cueCounts;
            var calls=new int[T.Results];
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            for(int i=0;i<T.Results;i++) {
                float[] pcm=ReadMono(tones[FirstClapCue+i]);
                float peak=0;
                double sum=0,energy=0;
                foreach(float x in pcm) { sum+=x; energy+=x*x; peak=Mathf.Max(peak,Mathf.Abs(x)); }
                float rms=Mathf.Sqrt((float)(energy/pcm.Length));
                CheckThat(peak>.1f && peak<.95f && rms>.015f && rms<.23f &&
                    Mathf.Abs((float)(sum/pcm.Length))<.004f && pcm[0]==0 && pcm[pcm.Length-1]==0,"clapper "+i);
            }
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup3"); yield return end;
            Select("turnFilmTandems"); yield return end;
            CheckThat(tandemList && ReelPages==6 && CurrentReel.Count==24,"six tandem pages");
            for(int item=0;item<24;item++) {
                int index=TurnSample.TandemStart+item;
                if(item%4==0) {
                    Select("turnFilmArea"+item/4); yield return end;
                    Shot("duet-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"tandem ticket "+item);
                Select("turnFilmPick"+index); yield return end;
                int who=sample.Employee,start=game.Now,leg=Trip.Leg,mate=TurnSample.SceneMate(item);
                CheckThat(game.Picking && sample.Tandem && !sample.Transfer && Trip.Valid(game) &&
                    Trip.Tandems && !Trip.TandemAt(leg).Seen && T.Id(Trip.Kits[who],Trip.Kits[mate],leg)==TurnSample.ScenePair(item),
                    "tandem setup "+item);
                if(item==0) {
                    Trip.Tandems=false;
                    OpenWork(); yield return end;
                    CheckThat(!duetSheet && !options.Exists(c=>c.Id=="nightDuet") &&
                        !ReadSheetKeys(k=>k==KeyCode.J,k=>false) && Trip.Valid(game),"0.46 job card");
                    Select("nightClose"); yield return end;
                    Trip.Tandems=true;
                }
                CheckThat(ReadSheetKeys(k=>k==KeyCode.F6,k=>false),"open rehearsal "+item);
                yield return end;
                CheckThat(duetSheet && nightTab==4 && nightSeat==who && game.Now==start &&
                    !VisibleAct(leg).Seen && PreviewLeg==leg,"no scripted result "+item);
                if(item==1 || item==22) {
                    Shot("duet-plan"+item);
                    Select("nightSeat"+mate); yield return end;
                    CheckThat(nightSeat==mate && actLeg<0,"another lead");
                    Shot("duet-peer"+item);
                    Select("nightDuet"); yield return end;
                    CheckThat(!duetSheet && ReadSheetKeys(k=>k==KeyCode.J,k=>false) && duetSheet,"backstage");
                    yield return end;
                }
                Select("nightClose"); yield return end;
                feedback=item<5?item%3:2;
                Select(TurnButtons[index%4]);
                int guard=900,shown=0;
                bool casting=false;
                previewRoll=-1;
                while(!SampleFinished && --guard>0) {
                    local.Tick(); displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(!casting && Trip.CanPair(game) && game.Actor==who && game.Partner==mate &&
                        !game.Between && game.TargetAt-game.PhaseTicks==10) {
                        casting=true;
                        CheckThat(!Trip.TandemAt(leg).Seen && game.Now>start,"only pins before contact");
                        yield return end;
                        if(previewRoll!=game.Roll) Shot("duet-missing"+item);
                        CheckThat(previewRoll==game.Roll,"preview panel "+item+" preview="+previewRoll+" roll="+game.Roll);
                        if(item>=22) Shot("duet-call"+item);
                        preview++;
                    }
                    var a=Trip.TandemAt(leg);
                    var h=game.Latest;
                    if(!a.Matches(h)) continue;
                    if(game.Now==a.At) {
                        yield return end;
                        CheckThat(game.Now==a.At && !VisibleAct(leg).Seen && headlineShown!=h && BeforeLanding,
                            "tandem still in flight "+item+" tick="+game.Now+" hit="+a.At+" shown="+(headlineShown==h));
                    }
                    if(game.Now==a.At+1 && item>=22) { yield return end; Shot("duet-fly"+item); }
                    if(game.Now!=a.At+4) continue;
                    yield return end;
                    CheckThat(Trip.Valid(game) && a.Lead==who && a.Mate==mate && a.Id==TurnSample.ScenePair(item) &&
                        a.Result==TurnSample.SceneEffect(item) && a.Delta!=0 && VisibleAct(leg).Matches(h) &&
                        PlayName(h)==T.Names[a.Id] && headlineShown==h,"tandem contact "+item+" caption="+(headlineShown==h));
                    calls[a.Result]++;
                    CheckThat(cueCounts[FirstClapCue+a.Result]==calls[a.Result],"one clap "+item);
                    int after=h.To<0?Trip.Pack.Life[a.Unit-1]:game.Team;
                    CheckThat(a.Left==after && a.Prior>0 && a.Blocked==h.Blocked &&
                        a.Overflow==h.Overflow && a.Aid==h.Aid,"duet health "+item);
                    if(item==22) CheckThat(a.Raw==154 && a.Overflow==125 && a.Prior==51 && a.Left==80 &&
                        ActChange(a).Contains("초과 125"),"clinic on payday");
                    if(item==23) CheckThat(a.Raw==-77 && a.Prior==61 && a.Left==0,"cannon overkill");
                    combinations|=1<<a.Id; results|=1<<a.Result;
                    if(item<2 || item>=20) Shot("duet-hit"+item);
                    if(item==1 || item>=20) {
                        OpenWork(); yield return end;
                        CheckThat(duetSheet && actLeg==leg && VisibleAct(actLeg).Matches(h),"actual duo "+item);
                        Shot("duet-read"+item);
                        Select("nightActPreview"); yield return end;
                        CheckThat(actLeg<0 && nightSeat==who,"return to preview "+item);
                        Select("nightAct"+leg); yield return end;
                        CheckThat(actLeg==leg && VisibleAct(leg).Seen,"open receipt "+item);
                        Select("nightTab2"); yield return end;
                        Shot("duet-log"+item);
                        Select("nightClose"); yield return end;
                    }
                    shown++; acts++;
                }
                yield return end;
                CheckThat(guard>0 && shown==1 && Trip.Valid(game) && !Trip.Scored && Trip.PairLog.Length==1,"one act "+item);
                if(item<2 || item>=19) Shot("duet-result"+item);
                if(item==22) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==index && game.Picking && !Trip.TandemAt(leg).Seen,"tandem again");
                }
                if(item==23) {
                    Select("turnFilmNext"); yield return end;
                    index=TurnSample.TandemStart;
                    CheckThat(game.Picking && sample.Tandem && district==0 && sample.Index==index,"tandem loop");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && tandemList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to double bill "+item);
            }
            if(whole) {
                Select("turnFilmTape"); yield return end;
                Select("turnFilmGroup0"); yield return end;
                Select("turnFilmRare"); yield return end;
            } else { Select("turnFilmBack"); yield return end; }
            for(int i=0;i<T.Results;i++) CheckThat(cueCounts[FirstClapCue+i]==calls[i] && calls[i]>0,"contact sound "+i);
            feedback=saved; silent=muted; effectsLevel=oldLevel; cueCounts=oldCounts;
            CheckThat(Notes.Shifts==visits && acts==24 && combinations==65535 && results==63 && preview==24,
                "unscored combos "+acts+" previews="+preview+" sounds="+calls.Length);
            Debug.Log("FESTIVAL_TANDEMS_OK combos=16 outcomes=6 legacy=1 scenes="+acts+" previews="+preview+" sounds="+calls.Length);
        }
    }
}
#endif
