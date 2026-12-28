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
                    if(stageLights!=null) {
                        int vertices=stageLights.DrawnVertices;
                        maxVertices=Mathf.Max(maxVertices,vertices);
                        CheckThat(vertices<24000,"spark mesh budget "+vertices);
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
                        if(level<2) Shot("spark-level"+level);
                    }
                }
            }

            movieFrame=-1;
            CheckThat(cueCounts[FireworkCue]>=2 && cueCounts[BlackoutCue]>=1,"finishing sounds");
            cueCounts=null;
            CheckThat(ui.CutReady && portraits==2 && seenFaces==7,"solo / loss / duet closeups "+seenFaces+"/"+portraits);
            Debug.Log("FESTIVAL_SPARK_CLOSEUPS_OK pair="+portraits+" solo=1 loss=1");
            CheckThat(heroes==15 && finishes==3 && gear==1 && pairs>0 && aid>=2 && holds>0 &&
                frame==frames,"spark coverage "+heroes+"/"+finishes+"/"+gear+"/"+pairs+"/"+aid+"/"+holds+"/"+frame);
            CheckThat(Notes.Shifts==paid,"spark reel must leave shift count unchanged "+paid+"/"+Notes.Shifts);
            Debug.Log("FESTIVAL_SPARKS_OK frames="+frame+" heroes=4 gear=1 win=1 loss=1 pairs="+pairs+
                " heals="+aid+" replay="+holds+" maxVertices="+maxVertices);
            if(!record) yield break;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(peak>.02f && peak<1,"spark reel gain "+peak);
            SaveMix();
            Debug.Log("FESTIVAL_SPARKCLIP_OK frames="+frame+" scenes="+shots.Length+" peak="+peak.ToString("F4"));
        }
    }
}
#endif
