#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The older profile measures the live-action room path. This one
        // replays the shipped turn rules at the same logical speed each pass.
        IEnumerator ProfileLiveTurns()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            PracticeRate=0;
            CheckCounters();
            Debug.Log("FESTIVAL_PROFILE turns "+Screen.width+"x"+Screen.height+" "+SystemInfo.graphicsDeviceType+
                " CPU="+SystemInfo.processorType+" GPU="+SystemInfo.graphicsDeviceName);
            var end=new WaitForEndOfFrame();
            string[] fights={"quick","street","boss"};
            int[] expected={17,32,31};
            int saved=Notes.Shifts;
            network=false; feedback=2; selected=me=2; shiftLevel=soloSpeed=0;
            automatic=coaching=false; showHands=true;
            profiling=true;
            const int frames=540*MovieFps/Frame.Rate;
            for(perfPass=1;perfPass<=3;perfPass++) {
                for(int i=0;i<3;i++) {
                    ClearOdds();
                    nightMode=i!=0;
                    // The quick opening changed. Keep the benchmark workload
                    // at 17 contacts and a two-hit chain with a live deal.
                    local=i==0?new PracticeRound(3,me,turns:true):
                        i==1?PracticeRound.RegularStreet(57,me,24,31):
                        PracticeRound.BossTrial(52,me,new NightRoutes(153).Next(),31,true,0,fullRules:true);
                    game=local.State;
                    carry=0;
                    lastPhase=lastShot=-1;
                    Go(Page.Game);
                    while(game.Phase==Phase.Draw) local.Tick();
                    displayAt=Clock+90;
                    yield return end;
                    float until=Clock+15;
                    while(i==0 && openingWins<0 && Clock<until) yield return end;
                    CheckThat(game.Picking && TurnFight && (i==0?openingWins>=0:Trip.IsRehearsal && Trip.Boss==(i==2)),
                        "turn profile setup "+i);
                    int opening=game.Now;
                    if(i==0) {
                        yield return ProfileSection("choose",360);
                        Select("turnGuide"); yield return end;
                        CheckThat(turnGuide && guidePage==GuidePage.Summary,"chance guide");
                        yield return ProfileSection("guide",360);
                        Select("turnGuide"); yield return end;
                    } else if(i==1) {
                        Select("nightSeat"+me); yield return end;
                        Select("nightSlot1"); yield return end;
                        CheckThat(ReadingNight && nightTab==0 && nightSlot==1,"read a starting weapon");
                        yield return ProfileSection("gear",360);
                        Select("nightClose"); yield return end;
                    }
                    CheckThat(game.Picking && game.Now==opening,"no draw in a frozen scene");
                    int hits=0,chain=0,last=-1;
                    yield return ProfileSection(fights[i],frames,frame=>{
                        int part=frame%(MovieFps/Frame.Rate);
                        if(part==0) {
                            StepPractice(local);
                            var h=game.Latest;
                            if(h!=null && h.At!=last) {
                                hits++;
                                last=h.At;
                                chain=Mathf.Max(chain,1+h.Order);
                            }
                        }
                        displayAt=Clock-part/(float)MovieFps;
                    });
                    CheckThat(hits==expected[i] && chain==(i==0?2:4) && InFight,
                        "profile workload "+fights[i]+" hits="+hits+" chain="+chain);
                }
            }
            profiling=false;
            CheckThat(Notes.Shifts==saved,"profile saved a rehearsal");
            Debug.Log("FESTIVAL_PROFILE_OK turns passes=3 scenes=6 contacts=80 deepest=4 frames=17820");
        }
    }
}
#endif
