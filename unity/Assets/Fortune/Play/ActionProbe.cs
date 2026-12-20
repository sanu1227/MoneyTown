#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Impact headlineShown;

        IEnumerator CheckGuideTabs()
        {
            var end=new WaitForEndOfFrame();
            int tick=game.Now;
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && guidePage==GuidePage.Main && options[0].Id=="turnGuide","main tab / close first");
            bool expedition=OnNight;
            CheckThat(options.Count==(expedition?6:3),"only supported guide tabs");
            Shot(expedition?"tabs":"tabs-quick");
            string[] links={"turnBlack","turnGold","turnSignals","turnClauses","turnBands"};
            for(int i=0;i<(expedition?links.Length:2);i++) {
                Select(links[i]); yield return end;
                CheckThat(turnGuide && (int)guidePage==i+1 && options.Exists(c=>c.Id=="turnBase" && c.Active),"direct jump "+i);
                if(expedition) Shot("tabs-"+i);
            }
            Select("turnBase"); yield return end;
            CheckThat(guidePage==GuidePage.Main && game.Now==tick,"one click back to basic, same tick");
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && game.Now==tick,"close guide");
        }

        IEnumerator CheckActions()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            selected=2;
            trialRoutes=new NightRoutes(17021);
            int stamps=0,arrivals=0,visible=0;
            bool heal=false,misfire=false,duet=false,echo=false,gift=false,trigger=false;
            int lines=0;
            for(int scene=0;scene<3;scene++) {
                nightMode=scene!=0;
                trialZone=scene==1?6:-1;
                bossTrial=scene==2;
                feedback=2;
                Practice((uint)(188+scene*131));
                // Freeze interpolation as well as simulation while stepping through the two-tick flight.
                displayAt=Clock+90;
                yield return end;
                for(int step=0;step<300 && game.Phase==Phase.Draw;step++) {
                    StepPractice(local);
                    if(step!=30) continue;
                    float until=Clock+12;
                    do { yield return end; }
                    while((scene==0?openingWins<0:prediction.Battles==0) && Clock<until);
                    if(scene==0) CheckOdds();
                    else CheckExpeditionOdds();
                    Shot("forecast"+scene);
                    if(scene<2) yield return CheckGuideTabs();
                }
                yield return end;
                CheckThat(game.Picking && !visibleTurn.Preparing && visibleTurn.Position<0,"no target on hand");
                Shot("pick"+scene);
                int observed=0;
                for(int tick=0;InFight && tick<5000 && observed<32;tick++) {
                    var old=game.Latest;
                    StepPractice(local);
                    if(!InFight) break;
                    var t=game.Turn;
                    if(t.Step==TurnStep.Acting && game.Latest==null && game.TargetAt-game.PhaseTicks==6) {
                        yield return end;
                        CheckThat(visibleTurn.Preparing && visibleTurn.Actor==game.Actor && visibleTurn.Receiver< -1,"first actor");
                        Shot("wind"+scene); stamps++;
                    }
                    if(game.Latest!=old && game.Latest!=null && game.Latest.Cause!=Technique.Overtime) {
                        yield return end;
                        if(observed==0) Shot("air"+scene);
                        CheckThat(headlineShown==null,"no headline in flight");
                        CheckThat(Present==game.Now && !visibleTurn.Preparing && visibleTurn.Receiver< -1 &&
                            visibleTurn.Actor==game.Latest.From,"hidden until contact scene="+scene+" frame="+game.Now+" render="+Present+
                            " shot="+game.Latest.At+" actual="+visibleTurn.Actor+"/"+visibleTurn.Receiver+" expected="+game.Latest.From+
                            " prep="+visibleTurn.Preparing+" phase="+t.Step+" rate="+PracticeRate);
                        arrivals++;
                    }
                    var h=game.Latest;
                    if(h==null || t.Picking || game.Now-h.At!=4 || h.Cause==Technique.Overtime) continue;
                    yield return end;
                    CheckThat(visibleTurn.Actor==h.From && visibleTurn.Partner==h.Partner &&
                        visibleTurn.Hit(h.To),"one visible contact");
                    if(headlineShown!=null) {
                        CheckThat(headlineShown==h,"source and result of this hit");
                        if(!trigger && OnNight && StrikeValue(h)=="발동") {
                            CheckThat(ContactSignal(h)==FloorSignal.Trigger,"status trigger distinct from block");
                            Shot("trigger");
                            trigger=true;
                        }
                        int swing=h.To<0?-h.Delta:h.Delta;
                        CheckThat(ResultInk(h)==(swing>0?Board.Aqua:swing<0?Coral:Board.Slate),"color by team outcome");
                        lines++;
                        if(!gift && h.To<0 && h.Delta>0) { Shot("gift"); gift=true; }
                    } else CheckThat(scene>0,"all quick hits have headlines");
                    if(observed<3) Shot("impact"+scene+"-"+observed);
                    if(!heal && h.Delta>0) { Shot("heal"); heal=true; }
                    if(!misfire && h.From!=h.To && h.To>=0 && h.Blunder) { Shot("misfire"); misfire=true; }
                    if(!echo && h.Order>0 && h.From!=visibleTurn.Owner) { Shot("chain"); echo=true; }
                    if(!duet && h.Partner>=0) { Shot("assist"); duet=true; }
                    if(observed==0) {
                        feedback=0;
                        yield return end;
                        CheckThat(visibleTurn.Actor==h.From && visibleTurn.Hit(h.To),"stable in reduced motion");
                        Shot("stillFocus"+scene);
                        feedback=2;
                    }
                    observed++; visible++;
                }
            }
            CheckThat(stamps==3 && arrivals==visible && visible>=12 && echo && heal && misfire && duet && gift && trigger && lines>=32,"mix of actions "+stamps+" "+arrivals+"/"+visible+" "+echo+" "+heal+" "+misfire+" "+duet);
            Debug.Log("FESTIVAL_ACTIONS_OK scenes=3 windups="+stamps+" contacts="+visible+" reduced=3 lines="+lines+" gift="+gift+" trigger="+trigger);
        }
    }
}
#endif
