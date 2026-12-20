#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Run the real street picker, a re-deal and every playable detour.
        // Never set life, edit the ticket deck or force a particular result.
        IEnumerator CheckDetours()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            CheckNightArt();
            Select("nightHome"); yield return end;
            Select("nightPickRoad"); yield return end;
            Select("nightDetours"); yield return end;
            Select("nightNext"); yield return end;
            Select("nightZone1"); yield return end;
            CheckThat(journalTab==2 && signChoice==1 && journalItem==6 && journalPage==1,"detour picker");
            Shot("detour-picker");
            int battles=0,contact=0,changes=0,passed=0;
            for(int sign=1;sign<=NightDetour.Count;sign++) {
                Select("nightSign"+sign); yield return end;
                Select("nightPractice"); yield return end;
                CheckThat(page==Page.Draft && trialZone==6 && trialSign==sign,"chosen sign "+sign);
                if(sign==1) {
                    Select("back"); yield return end;
                    CheckThat(page==Page.Journal && signChoice==sign && trialSign==0,"picker back");
                    Select("nightPractice"); yield return end;
                    Select("hero2"); yield return end;
                    Shot("detour-draft");
                }
                Select("start"); yield return end;
                CheckThat(OnNight && Trip.IsStreetTrial && Trip.Detour==sign && studyOdds && Trip.CanReroll,"practice "+sign);
                string id=Trip.Id;
                Select("nightRoll"); yield return end;
                CheckThat(Trip.Id!=id && Trip.Zone==6 && Trip.Detour==sign,"re-deal "+sign);
                for(int zone=0;zone<30;zone++) {
                    trialZone=zone;
                    Practice((uint)(37+zone*19+sign));
                    displayAt=Clock+180;
                    var n=Trip;
                    bool still=zone==sign*5;
                    yield return end;
                    for(int seat=0;seat<game.Count;seat++) {
                        var f=cast[seat];
                        CheckThat(Mathf.Abs(f.Ground.x-game.Players[seat].X)<1,"settled staff "+zone+"/"+seat);
                        for(int i=0;i<n.Front;i++) {
                            var u=cast[BossSlot+i];
                            CheckThat((f.Ground-u.Ground).magnitude>126,"covered staff "+zone+"/"+i);
                        }
                    }
                    CheckThat(n.Detour==sign && n.Zone==zone && n.LastFight && n.Wins==2 && n.Valid(game) &&
                        n.Key==zone/5*4+2 && studyOdds && Street,"third road "+zone+"/"+sign);
                    if(still) {
                        float deadline=Clock+18;
                        while(prediction.Battles==0 && Clock<deadline) yield return end;
                        CheckExpeditionOdds();
                        for(int i=0;i<n.Front;i++)
                            CheckThat(unitOpacity[i]>.99f && streetHP[i]==n.UnitHP(i),"paused lineup "+sign);
                        Shot("detour-entry"+sign);
                        Select("nightMore"); yield return end;
                        CheckThat(nightMore && studyOdds,"details");
                        Shot("detour-details"+sign);
                        Select("nightMore"); yield return end;
                        Select("nightSheet"); yield return end;
                        Select("nightTab1"); yield return end;
                        CheckThat(RouteOutcome(n.Key)==-1,"unsettled stamp "+zone);
                        if(sign==1) Shot("detour-route");
                        Select("nightClose"); yield return end;
                    }
                    Select("skip"); yield return end;
                    CheckThat(InFight && game.Picking && n.Valid(game),"roll ready "+zone+"/"+sign);
                    CheckStreetSigns(zone);
                    if(still) Shot("detour-start"+sign);
                    bool checkedStrike=false;
                    while(InFight && game.Now<75000) {
                        StepPractice(local);
                        if(!InFight || game.Latest==null || game.Latest.At!=game.Now) continue;
                        var c=n.Pack.Trail[game.Hits.Count-1];
                        if(c.To<0 || game.Latest.Delta>=0) continue;
                        if(checkedStrike && !(sign==3 && c.To==5)) continue;
                        displayAt=Clock+180;
                        yield return end;
                        CheckThat(shownScore==n.SignBefore && n.Valid(game),"score in flight "+zone+"/"+sign);
                        contact++;
                        if(n.SignBefore!=n.SignScore) changes++;
                        for(int k=0;k<HitBeat.Flight && InFight;k++) StepPractice(local);
                        yield return end;
                        CheckThat(shownScore==n.SignScore && n.Valid(game),"score on impact "+zone+"/"+sign);
                        if(still) {
                            if(!checkedStrike) Shot("detour-hit"+sign);
                            if(sign==3 && c.To==5) Shot("detour-tail");
                        }
                        checkedStrike=true;
                    }
                    CheckThat(Replay && n.Valid(game),"detour replay "+zone+"/"+sign);
                    if(still) {
                        while(Replay && game.Age<9) StepPractice(local);
                        yield return end;
                        Shot("detour-replay"+sign);
                    }
                    while(Replay && game.Now<75000) StepPractice(local);
                    yield return end;
                    CheckThat(game.Phase==Phase.Result && n.Valid(game) && Notes.Shifts==0 && Notes.Found==0 &&
                        !journal.Settle(game,me) && (game.Won?1:0)==RouteOutcome(n.Key),"trial writes "+zone+"/"+sign);
                    if(still) Shot("detour-end"+sign);
                    battles++;
                    if(game.Won) passed++;
                }
                Select("again"); yield return end;
                CheckThat(Trip.Zone==29 && Trip.Detour==sign && studyOdds,"practice again");
                Select("nightReturn"); yield return end;
                CheckThat(page==Page.Journal && trialZone<0 && trialSign==0 && signChoice==sign,"picker survives return");
            }
            Select("nightDetours"); yield return end;
            Select("nightPractice"); yield return end;
            Select("start"); yield return end;
            CheckThat(Trip.Zone==6 && Trip.Round==0 && Trip.Detour==0 && !Trip.Detours,"restore ordinary streets");
            Select("nightReturn"); yield return end;
            Select("nightHome"); yield return end;
            CheckThat(page==Page.NightHome && Notes.Shifts==0 && contact>=120 && changes>=40,"detour coverage "+contact+" "+changes);
            Debug.Log("FESTIVAL_DETOURS_OK zones=30 variants=5 battles="+battles+" writes=0 impact="+contact+
                " changes="+changes+" passed="+passed);
        }
    }
}
#endif
