#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int shownTeamDelta,shownFoeDelta;
        bool dangerVisible;
        UnityEngine.UI.Text readyCaption,netCaption,healthCaption;

        void RequireCharge(int charge)
        {
            CheckStripLabel(readyCaption,charge==game.Capacity?"합동기 준비!":"합동기");
            CheckStripLabel(healthCaption,healthCaption.text);
        }

        IEnumerator CheckMeters()
        {
            // Observe an ordinary practice session at launch and on impact,
            // including hits which alter both bars in different directions.
            var end=new WaitForEndOfFrame();
            int seen=0,calm=0,labels=0;
            string[] names={"even","chip","aid","penalty","bonus","ready","spent","low","hit","heal"};
            nightMode=true;
            bossTrial=network=false;
            selected=me=0; trialZone=-1; feedback=2;
            PracticeRate=0; showHands=true;
            for(uint seed=1;seed<=21 && seen!=1023;seed++) {
                if(seed<=5) {
                    if(seed%2==0) continue;
                    shiftLevel=(int)(seed%6);
                    local=new PracticeRound(seed,0,new NightRoutes(seed+2217).Next(),31,true,shiftLevel);
                    game=local.State;
                    carry=0;
                    lastPhase=lastShot=-1;
                    Go(Page.Game);
                } else {
                    nightMode=false; shiftLevel=0;
                    Practice(seed-5);
                }
                displayAt=Clock+600;
                int limit=50000;
                while(game.Phase!=Phase.Result && --limit>0 && seen!=1023) {
                    int team=game.Team,enemy=game.Enemy;
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || game.Between || h==null || h.At!=game.Now) continue;
                    int net=game.Team-team,mark=-1;
                    if(nightMode) {
                        if(net!=(h.To<0?0:h.Delta)) mark=h.Aid>0?net==0?0:net<0?1:2:net<0?3:4;
                    } else if(game.Charge==game.Capacity && h.ChargeBefore<game.Capacity) mark=5;
                    else if(h.Cause==Technique.Duet && h.ChargeBefore==game.Capacity && game.Charge==0) mark=6;
                    else if(game.Team>0 && game.Team*4<=game.MaxTeam) mark=7;
                    else if(h.Delta<0 && h.To<0) mark=8;
                    else if(h.Delta>0 && h.To>=0) mark=9;
                    if(mark<0 || (seen&(1<<mark))!=0) continue;
                    shownTeamDelta=shownFoeDelta=int.MinValue;
                    readyCaption=null;
                    yield return end;
                    CheckThat(shownTeamDelta==0 && (Street || shownFoeDelta==0) &&
                        new HitBeat(game,game.Now).Team==team && dangerVisible==(team>0 && team*4<=game.MaxTeam),
                        "bars hidden before impact "+mark);
                    RequireCharge(h.ChargeBefore);
                    CheckThat(netCaption==null,"no early team result");
                    StepPractice(local); StepPractice(local);
                    int now=game.Now;
                    for(int i=2;i>=0;i--) {
                        feedback=i;
                        shownTeamDelta=shownFoeDelta=int.MinValue;
                        readyCaption=null;
                        yield return end;
                        CheckThat(game.Now==now && game.Latest==h && shownTeamDelta==net &&
                            (Street || shownFoeDelta==game.Enemy-enemy) &&
                            dangerVisible==(game.Team>0 && game.Team*4<=game.MaxTeam),
                            "combined bars on contact "+mark+" setting "+i);
                        RequireCharge(game.Charge);
                        if(mark<5) CheckStripLabel(netCaption,Plus(net));
                        else CheckThat(netCaption==null,"no repeated damage number");
                        if(i==2) {
                            if(h.Aid>0 && headlineShown==h) {
                                CheckThat(hitLabels[2].Contains("회복 +"+h.Aid),"recovery note");
                                CheckFaces(h);
                                labels++;
                            }
                            Shot("meter-"+names[mark]);
                        } else calm++;
                    }
                    feedback=2;
                    seen|=1<<mark;
                }
            }
            CheckThat(seen==1023 && calm==20 && labels==3,"all meter contacts "+seen+" labels="+labels);
            Debug.Log("FESTIVAL_METERS_OK cases=10 reduced=20 notes="+labels);
        }
    }
}
#endif
