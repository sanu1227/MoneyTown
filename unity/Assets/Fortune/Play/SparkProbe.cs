#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Use the real draws from the gesture, review, pace and gear suites.
        // Capture the exact same exchange for still checks and a 60 Hz reel.
        IEnumerator CheckSparks(bool record)
        {
            const int step=MovieFps/Frame.Rate,frames=28*MovieFps;
            var end=new WaitForEndOfFrame();
            var defeats=new uint[6];
            var falls=new int[6];
            FindCrewCuts(defeats,falls);
            uint[] seeds={28,11,1,3,14,188,0,defeats[2],39667,37591};
            int[] start={116,116,116,116,258,258,16805,falls[2]-14,1025,2430};
            int[] duration={30,30,30,30,120,50,34,74,72,90};
            string[] shots={"hammer","music","pop","kick","relay","candy","gear","fall","disco","tiger"};
            int frame=0,heroes=0,finishes=0,aid=0,pairs=0,gear=0,maxVertices=0,holds=0;
            int paid=Notes.Shifts,portraits=0,seenFaces=0;
            PracticeRate=0;
            soloSpeed=shiftLevel=0;
            feedback=2;
            int rushes=0;
            fixedCamera=false;
            silent=false; effectsLevel=10;
            automatic=network=nightMode=bossTrial=false;
            showHands=recordingTurns=true;
            float[] melody=null,rhythm=null;
            if(record) BeginRecording(frames,out melody,out rhythm);
            cueCounts=new int[tones.Length];

            for(int cut=0;cut<seeds.Length;cut++) {
                bool gesture=cut<4;
                selected=me=gesture?cut:cut==4 || cut==7?0:2;
                nightMode=cut==6;
                var match=nightMode?ImpactNight(43):null;
                if(nightMode) {
                    ClearOdds();
                    local=null;
                    game=match.State;
                    Go(Page.Game);
                } else Practice(seeds[cut]);
                turnJournal.Reset();
                int seen=-1;
                for(int f=0;f<duration[cut]*step;f++,frame++) {
                    if(record) movieFrame=frame;
                    else if(f%step!=0) continue;
                    int target=start[cut]+f/step,limit=24500;
                    while(game.Now<target && --limit>0 && game.Phase!=Phase.Result) {
                        if(nightMode) {
                            if(game.Picking) for(int j=0;j<4;j++) match.Stamp(j,game.Turn.Id,5+j);
                            match.Tick();
                        } else if(gesture || cut==5) {
                            if(game.Picking) local.Stamp(game.Turn.Id,gesture?5+cut:5);
                            local.Tick();
                        } else StepPractice(local);
                    }
                    CheckThat(game.Now==target && limit>0,"spark timeline "+cut+" at "+target);
                    turnJournal.Observe(game);
                    displayAt=record?Clock-(f%step)/(float)MovieFps:Clock+90;
                    var before=new HitBeat(game,game.Now);
                    bool landing=before.Landed && !before.Recap && before.Hit.At+HitBeat.Flight==game.Now && f%step==0;
                    int cue=landing?ImpactCue(before):0;
                    int prior=cueCounts[cue];
                    yield return end;
                    var b=renderBeat;
                    var h=b.Hit;
                    int vertices=ui.SparkVertices;
                    maxVertices=Mathf.Max(maxVertices,vertices);
                    CheckThat(vertices<24000,"spark mesh budget "+vertices);
                    if(ui.Wakes>0) {
                        CheckThat(ui.Wakes<=2 && b.Landed && b.Damaging && b.Motion<2.3f,"rush silhouette timing");
                        rushes+=ui.Wakes;
                    }
                    if(stageLights!=null) {
                        if(!b.Landed)
                            CheckThat(!stageLights.Resolved && !visibleTurn.Hit(h.To) &&
                                (b.Recap || visibleTurn.Receiver< -1),"no early target "+cut+"/"+target);
                    }
                    if(landing && h!=null && h.Delta!=0) {
                        CheckThat(b.Landed && b.Hit==before.Hit && stageLights!=null && stageLights.Resolved &&
                            stageLights.DrawnVertices>160 && numberRect.width>0,"spark and digits on contact "+cut+"/"+target);
                        if(gesture && target==136) {
                            CheckThat(h.From==cut && h.To<0 && h.Delta==-4 && cueCounts[cue]==prior+1,"gesture sync "+cut);
                            CheckThat(ui.FlareReady && ui.FloorLit && ui.LitBodies>0,"lit stage and actor silhouettes");
                            heroes|=1<<cut;
                        }
                        if(h.Partner>=0) pairs++;
                        if(h.Delta>0) aid++;
                        if(nightMode && PartSource(h)==224) gear++;
                        if(b.Thrown) finishes|=h.To<0?1:2;
                        Debug.Log("FESTIVAL_SPARK_HIT cut="+cut+" frame="+frame+" tick="+target+" from="+h.From+
                            " to="+h.To+" delta="+h.Delta+" partner="+h.Partner+" vertices="+stageLights.DrawnVertices);
                    }
                    if(b.Recap && b.Thrown && b.Age>=0 && b.Age<8) holds++;
                    if(ui.CloseUps>0) {
                        CheckThat(b.Recap && b.Thrown && b.Age>=0 && b.Age<8.2f,"reaction only on the replay");
                        CheckThat(ui.CutClear(numberRect),"portrait must leave the amount clear "+cut+"/"+target);
                        seenFaces|=h.To>=0?1:ui.CloseUps==2?4:h.Partner<0?2:0;
                        portraits=Mathf.Max(portraits,ui.CloseUps);
                    }
                    if(record) {
                        Shot("shot"+frame.ToString("D4"));
                        WriteBed(melody,rhythm);
                        continue;
                    }
                    int age=h==null?-100:Mathf.RoundToInt(b.Age);
                    if(gesture && target==131) Shot("spark-"+shots[cut]+"-wind");
                    if(h==null || seen==target || h.At<start[cut]-2) continue;
                    bool still=gesture?age== -1 || age==0 || age==4 || age==8:
                        cut<=6?age==0 || age==3:
                        b.Thrown && (age==0 || age==3 || age==6 || age==9 || age==11);
                    if(!still) continue;
                    seen=target;
                    Shot("spark-"+shots[cut]+"-"+target);
                    if(cut!=0 || target!=136) continue;
                    var source=stageLights;
                    int tick=game.Now,team=game.Team,enemy=game.Enemy;
                    for(int level=0;level<3;level++) {
                        feedback=level;
                        yield return end;
                        CheckThat(level==2?stageLights==source && source.enabled:stageLights==null && !source.enabled,
                            "no sparks at low or off, restore pool on full");
                        CheckThat(game.Now==tick && game.Team==team && game.Enemy==enemy && renderBeat.Hit==h,
                            "feedback never re-rolls a hit");
                        CheckThat(ui.FloorLit==(level==2) && (ui.LitBodies>0)==(level==2),"reset pooled lights");
                        CheckThat(level==2?ui.SparkVertices==vertices && ui.Refracting && ui.Wakes==1:
                            ui.SparkVertices==0 && ui.Wakes==0,"reset projection and lens "+level+"/"+ui.Wakes);
                        if(level<2) Shot("spark-level"+level);
                    }
                    fixedCamera=true;
                    int count=cueCounts[cue];
                    yield return end;
                    CheckThat(ui.SparkVertices>160 && ui.Wakes==1 && ui.FloorLit && !ui.Refracting &&
                        arenaMotion==Vector2.zero && cueCounts[cue]==count && game.Now==tick,
                        "fixed camera keeps light, suppresses refraction and motion, no new hit");
                    fixedCamera=false;
                }
            }

            movieFrame=-1;
            CheckThat(cueCounts[FireworkCue]>=2 && cueCounts[BlackoutCue]>=1,"finishing sounds");
            cueCounts=null;
            CheckThat(ui.CutReady && portraits==2 && seenFaces==7,"solo / loss / duet closeups "+seenFaces+"/"+portraits);
            CheckThat(rushes>0,"model silhouettes during lunges");
            Debug.Log("FESTIVAL_SPARK_CLOSEUPS_OK pair="+portraits+" solo=1 loss=1 wakes="+rushes);
            CheckThat(heroes==15 && finishes==3 && gear==1 && pairs>0 && aid>=2 && holds>0 &&
                frame==frames,"spark coverage "+heroes+"/"+finishes+"/"+gear+"/"+pairs+"/"+aid+"/"+holds+"/"+frame);
            CheckThat(Notes.Shifts==paid,"spark reel must leave shift count unchanged "+paid+"/"+Notes.Shifts);
            Debug.Log("FESTIVAL_SPARKS_OK frames="+frame+" heroes=4 gear=1 win=1 loss=1 pairs="+pairs+
                " heals="+aid+" replay="+holds+" maxVertices="+maxVertices);
            if(!record) {
                yield return CheckSparkCast();
                yield return CheckGestureSparks();
                CheckThat(Notes.Shifts==paid,"portrait tests do not award progress");
                yield break;
            }
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(peak>.02f && peak<1,"spark reel gain "+peak);
            SaveMix();
            Debug.Log("FESTIVAL_SPARKCLIP_OK frames="+frame+" scenes="+shots.Length+" peak="+peak.ToString("F4"));
        }

        // Matched first blows. Each player draws the same -4 on the same
        // opponent for all four inputs; only the choreography should vary.
        IEnumerator CheckGestureSparks()
        {
            var end=new WaitForEndOfFrame();
            uint[] seeds={28,11,1,3};
            int[] times={135,136,140};
            int peak=0,contacts=0;
            for(int hero=0;hero<4;hero++) {
                int shapes=0;
                for(int v=5;v<=8;v++) {
                    selected=me=hero;
                    Practice(seeds[hero]);
                    turnJournal.Reset();
                    foreach(int i in times) {
                        int limit=300;
                        while(game.Now<i && --limit>0) {
                            if(game.Picking) local.Stamp(game.Turn.Id,v);
                            local.Tick();
                        }
                        CheckThat(game.Now==i,"gesture time");
                        turnJournal.Observe(game);
                        displayAt=Clock+90;
                        yield return end;
                        var b=renderBeat;
                        var h=b.Hit;
                        string key="motion-"+hero+"-"+v;
                        CheckThat(h!=null && h.At==134 && h.From==hero && h.Verb==v && h.Delta== -4 &&
                            h.To<0 && h.Partner<0 && stageLights!=null,"matched gesture "+key);
                        if(i<136) {
                            CheckThat(!b.Landed && stageLights.GestureId==0 && !stageLights.Resolved,
                                "no impact during flight "+key);
                            continue;
                        }
                        CheckThat(b.Landed && stageLights.GestureId==v && ui.SparkVertices<24000 &&
                            ui.FlareReady && ui.FloorLit && numberRect.width>0,"gesture contact "+key);
                        peak=Mathf.Max(peak,ui.SparkVertices);
                        if(i==136) {
                            Shot(key);
                            contacts++;
                            shapes|=1<<(v-5);
                        } else Shot(key+"-open");
                    }
                }
                CheckThat(shapes==15,"four gesture shapes "+hero);
            }
            Debug.Log("FESTIVAL_SPARK_MOVES_OK heroes=4 verbs=4 contacts="+contacts+" peak="+peak);
        }

        // Use real single-hit endings for every face in both portrait atlases.
        // No test-only pose, change of winner or substitution of an actor.
        IEnumerator CheckSparkCast()
        {
            var end=new WaitForEndOfFrame();
            int wins=0,falls=0;
            bool self=false;
            me=selected=0;
            for(uint seed=1;seed<=220 && (wins!=15 || falls!=15 || !self);seed++) {
                var trial=new PracticeRound(seed,0,turns:true);
                var state=trial.State;
                int guard=16000;
                while(state.Phase!=Phase.Result && --guard>0) {
                    StepPractice(trial);
                    if(state.Phase!=Phase.Replay || state.Now-state.Since!=35) continue;
                    var beat=new HitBeat(state,state.Now);
                    var h=beat.Hit;
                    if(!beat.Thrown || !beat.Recap || beat.Start!=beat.Index) continue;
                    bool win=h.To<0;
                    int lead=win?h.From:h.To;
                    if(lead<0 && (self || !beat.RivalBackfire)) continue;
                    if(win && h.Partner>=0) continue;
                    int hero=lead<0?-1:state.Players[lead].Hero;
                    int bit=hero<0?0:1<<hero;
                    if(((win?wins:falls)&bit)!=0) continue;
                    ClearOdds();
                    local=trial;
                    game=state;
                    Go(Page.Game);
                    turnJournal.Reset();
                    turnJournal.Observe(state);
                    displayAt=Clock+90;
                    yield return end;
                    string key=lead<0?"backfire":(win?"win":"loss")+hero;
                    CheckThat(renderBeat.Thrown && renderBeat.Hit==h && numberRect.width>0 &&
                        ui.CloseUps==(lead<0?0:1),"portrait for actual result "+key+" seed "+seed);
                    CheckThat(ui.CutClear(numberRect),"clear digits for "+key+" seed "+seed);
                    Shot("spark-cast-"+key);
                    if(lead<0) self=true;
                    else if(win) wins|=bit;
                    else falls|=bit;
                    if(bit==1) {
                        int tick=game.Now;
                        for(int level=0;level<=2;level++) {
                            feedback=level;
                            yield return end;
                            CheckThat(game.Now==tick && renderBeat.Hit==h &&
                                ui.CloseUps==(level==2?1:0) && (ui.SparkVertices>0)==(level==2),
                                "only full effects show a portrait, at the same time");
                        }
                    }
                    if(wins==15 && falls==15 && self) break;
                }
                CheckThat(guard>0,"portrait practice stopped");
            }
            CheckThat(wins==15 && falls==15 && self,"all reaction sheets "+wins+"/"+falls+"/"+self);
            Debug.Log("FESTIVAL_SPARK_CAST_OK wins=4 falls=4 uncredited=1");
        }
    }
}
#endif
