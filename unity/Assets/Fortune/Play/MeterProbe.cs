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
        int shownMeterPair,linkedSeats,chargeCuts;
        UnityEngine.UI.Text chargeExtra,chargeAmount;

        void RequireCharge(int charge)
        {
            string expected=charge==game.Capacity?"자동 합동기":"합동기";
            if(visibleTurn.Partner>=0 && !renderBeat.Landed && renderBeat.Hit?.Partner>=0 && charge==game.Capacity)
                expected=Duo.Name(DuoId(visibleTurn.Actor,visibleTurn.Partner));
            CheckStripLabel(readyCaption,expected);
            CheckStripLabel(healthCaption,healthCaption.text);
        }

        IEnumerator CheckPairMeter()
        {
            var end=new WaitForEndOfFrame();
            int prior=soloSpeed;
            selected=shiftLevel=0;
            nightMode=bossTrial=false;
            int launched=0,done=0,queued=0,overlap=0;
            for(int speed=0;speed<=2;speed++) {
                soloSpeed=speed;
                feedback=2-speed;
                int seen=0;
                for(uint seed=1;seed<40 && (seen!=63 || queued==0 || overlap==0);seed++) {
                    Practice(seed);
                    displayAt=Clock+180;
                    int limit=15000;
                    while(game.Phase!=Phase.Result && --limit>0 && (seen!=63 || queued==0 || overlap==0)) {
                        StepPractice(local);
                        if(!InFight || game.Charge!=game.Capacity) continue;
                        if(game.Picking && queued==0) {
                            yield return end;
                            CheckStripLabel(readyCaption,"자동 합동기");
                            CheckThat(shownMeterPair<0 && linkedSeats==0 && chargeExtra==null && chargeCuts==0,
                                "no partner or previous charge before a turn");
                            Shot("pair-ready");
                            queued++;
                        }
                        if(game.Cause!=Technique.Duet || game.Partner<0 || game.Between) continue;
                        var prev=game.Latest;
                        if(overlap==0 && prev!=null && prev.At>=game.Turn.At && game.Now-prev.At==3) {
                            yield return end;
                            CheckThat(shownMeterPair<0 && linkedSeats==0 && visibleTurn.Actor==prev.From,
                                "no pair over a previous caption");
                            overlap++;
                        }
                        if(game.TargetAt-game.PhaseTicks!=7) continue;
                        int id=DuoId(game.Actor,game.Partner);
                        if(id<0 || (seen&(1<<id))!=0) continue;
                        int seats=(1<<game.Actor)|(1<<game.Partner);
                        for(int frame=0;frame<3;frame++) {
                            if(frame==1) for(int j=0;j<7;j++) StepPractice(local);
                            if(frame==2) StepPractice(local);
                            yield return end;
                            CheckThat(shownMeterPair==id && linkedSeats==seats && visibleTurn.Receiver< -1 &&
                                visibleTurn.Preparing==(frame==0),"only the two partners until landing "+id+"/"+frame);
                            CheckStripLabel(readyCaption,Duo.Name(id));
                            if(frame==0 && speed==0) Shot("pair-meter-"+id);
                            launched++;
                        }
                        StepPractice(local);
                        yield return end;
                        CheckThat(shownMeterPair<0 && linkedSeats==0 && renderBeat.Landed &&
                            renderBeat.Hit.Partner>=0 && visibleTurn.Receiver==renderBeat.Hit.To,
                            "pair name retires on landing "+id);
                        CheckStripLabel(readyCaption,"합동기");
                        done++;
                        seen|=1<<id;
                    }
                    CheckThat(limit>0,"duet search finished");
                }
                CheckThat(seen==63,"six duets "+seen);
            }
            soloSpeed=prior;
            feedback=2;
            CheckThat(queued==1 && overlap==1 && launched==54 && done==18,"duet meter coverage");
            Debug.Log("FESTIVAL_DUET_METER_OK pairs=6 speeds=3 lead=54 landed=18 queued=1 overlap=1");
        }

        void StartMeterRound(uint seed,bool expedition,int level=0)
        {
            nightMode=expedition;
            shiftLevel=level;
            if(expedition) {
                local=new PracticeRound(seed,0,new NightRoutes(seed+2217).Next(),31,true,level);
                game=local.State;
                carry=0;
                lastPhase=lastShot=-1;
                Go(Page.Game);
            } else Practice(seed);
            displayAt=Clock+600;
        }

        // Follow real turns, including a friendly hit when only one slot
        // is free and a three-slot jump in the expedition.
        IEnumerator CheckExtraCharge()
        {
            var end=new WaitForEndOfFrame();
            string[] names={"plain","gift","self","friend","cap","road","extra","three"};
            int found=0;
            for(int run=0;run<4;run++) {
                bool road=run==3;
                StartMeterRound(road?1u:(uint)(run+1),road);
                int limit=18000;
                while(--limit>0 && game.Phase!=Phase.Result && found!=255) {
                    int previous=game.Charge;
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || game.Between || h==null || h.At!=game.Now || h.From<0) continue;
                    int gained=game.Charge-previous;
                    int key=-1;
                    if(road) {
                        if(gained==2) key=h.Blunder?5:6;
                        else if(gained==3 && h.Blunder) key=7;
                    } else if(gained==1 && !h.Blunder) key=0;
                    else if(gained==2 && h.Blunder) key=h.To<0?1:h.From==h.To?2:3;
                    else if(gained==1 && h.Blunder && game.Charge==game.Capacity) key=4;
                    if(key<0 || (found&(1<<key))!=0) continue;
                    string label=names[key];
                    yield return end;
                    CheckThat(h.ChargeBefore==previous && renderBeat.Charge==previous &&
                        chargeExtra==null && chargeCuts==0,"charge stays put in flight "+label);
                    CheckStripLabel(chargeAmount,previous+" / "+game.Capacity);
                    StepPractice(local);
                    StepPractice(local);
                    int expected=key==0?0:gained;
                    for(int level=2;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        CheckThat(renderBeat.Landed && renderBeat.Hit==h && game.Charge==previous+gained &&
                            chargeCuts==expected,"lit slots "+label+" at "+level);
                        if(expected==0) CheckThat(chargeExtra==null,"ordinary charge stays quiet");
                        else CheckStripLabel(chargeExtra,Plus(expected));
                        CheckStripLabel(chargeAmount,game.Charge+(expected==0?" / ":"/")+game.Capacity);
                        if(level==2) Shot("charge-"+label);
                    }
                    feedback=2;
                    found|=1<<key;
                    if(!road && found==31) break;
                }
            }
            CheckThat(found==255,"all extra charge scenes "+found);
            Debug.Log("FESTIVAL_EXTRA_CHARGE_OK quick=5 expedition=3 settings=3 early=0 capped=1");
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
                if(seed<=5 && seed%2==0) continue;
                if(seed<=5) StartMeterRound(seed,true,(int)(seed%6));
                else StartMeterRound(seed-5,false);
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
            yield return CheckExtraCharge();
            yield return CheckPairMeter();
        }
    }
}
#endif
