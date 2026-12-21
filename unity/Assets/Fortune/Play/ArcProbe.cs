#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Sample the drawn torsos, including the falling body, against each
        // spectator's face. This is a readability estimate, not a hit box.
        static float FallingMargin(Figure flyer,Figure other,bool rival)
        {
            var head=other.Ground-Vector2.up*(other.Lift+other.Size*.68f);
            var centre=flyer.Ground-Vector2.up*(flyer.Lift+flyer.Size*.52f);
            return Vector2.Distance(head,centre)-other.Size*.205f-flyer.Size*(rival?.30f:.245f);
        }

        IEnumerator CheckLandingSpace()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; local=null; network=false; showHands=true;
            int contacts=0,frames=0,friends=0,rivals=0,recaps=0,deep=0,overlap=0,pics=0;
            float worst=0;
            int recent=-1,hidden=0,stepped=0,proof=0;
            float longest=0,fastest=0;
            Vector2[] previous=new Vector2[4];
            for(int run=0;run<192;run++) {
                uint seed=(uint)(run==0?32:6451+run*519);
                me=run==0?2:run%4;
                bossTrial=nightMode=run>=144; trialZone=-1;
                int level=run==0?0:run%Shift.Count;
                var match=nightMode?PracticeRound.BossTrial(seed,me,new NightRoutes(seed+257).Next(),31,true,level,fullRules:true):
                    new PracticeRound(seed,me,turns:true,level:level);
                game=match.State; Go(Page.Game); displayAt=Clock+600;
                int guard=14000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    StepPractice(match);
                    if(!Replay || game.Latest==null) continue;
                    var beat=new HitBeat(game,game.Now);
                    if(!beat.Thrown || beat.Age>12) continue;
                    int to=beat.Hit.To;
                    if(!beat.Recap && beat.Age==0) contacts++;
                    if(beat.Recap) recaps++;
                    for(int fx=2;fx>=0;fx--) {
                        feedback=fx;
                        PoseExchange(beat,game.Now,0,out _,out _,out _);
                        KeepInside();
                        frames++;
                        var target=Body(to);
                        if(run==0 && game.Stage==1 && !beat.Recap && beat.Age==6 && feedback==2) {
                            yield return end;
                            Shot("arc-bori");
                        }
                        for(int i=0;i<game.Count;i++) {
                            if(i==to || i==beat.Hit.From || i==beat.Hit.Partner) continue;
                            var old=cast[i];
                            old.Ground-=arcStep[i];
                            float before=FallingMargin(target,old,to<0);
                            if(before<0) hidden++;
                            float move=arcStep[i].magnitude;
                            if(move>0) stepped++;
                            longest=Mathf.Max(move,longest);
                            if(feedback==0) CheckThat(move==0,"no automatic step when reduced");
                            if(feedback==2) {
                                if(beat.Age>1) fastest=Mathf.Max(fastest,Vector2.Distance(arcStep[i],previous[i]));
                                previous[i]=arcStep[i];
                            }
                            float gap=FallingMargin(target,cast[i],to<0);
                            if(feedback==2 && before< -26 && run!=recent && proof<5) {
                                recent=run;
                                yield return end;
                                Shot("arc-step-"+proof++);
                            }
                            if(gap>=0) continue;
                            overlap++;
                            if(to<0) rivals++; else friends++;
                            if(gap< -15) deep++;
                            worst=Mathf.Min(worst,gap);
                            if(gap< -26 && pics<3 && feedback==2) {
                                recent=run;
                                yield return end;
                                Shot("arc-"+pics++);
                            }
                        }
                    }
                    feedback=2;
                }
                CheckThat(guard>0,"end launch "+run);
            }
            Debug.Log("FESTIVAL_ARC_CHECK games=192 contacts="+contacts+" frames="+frames+" replay="+recaps+
                " friends="+friends+" rivals="+rivals+" overlaps="+overlap+" deep="+deep+" worst="+worst+
                " before="+hidden+" steps="+stepped+" longest="+longest+" fastest="+fastest);
            CheckThat(frames>50000 && contacts>350 && recaps>11000 && hidden>35 && stepped>0,"landing coverage");
            CheckThat(overlap==0 && fastest<70 && longest<165,"keep spectator faces clear during throws");
        }
    }
}
#endif
