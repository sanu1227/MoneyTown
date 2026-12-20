#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A drill can support refills while its three streets remain the
        // ordinary objectives. Inspect the active setups, not protocol flags.
        void CheckRegularReturn()
        {
            CheckThat(Trip.Zone==6 && Trip.Round==0 && Trip.IsStreetTrial && !Trip.SingleStreet &&
                Trip.Parade==0 && Trip.Booth==0 && Trip.Detour==0 && Trip.Drinks && !Trip.Scored &&
                trialSign==0 && trialBooth==0 && trialParade==0 && Trip.Valid(game),"return to regular route");
            int full=0;
            for(int zone=0;zone<10;zone++) {
                int mask=0;
                for(int attempt=0;attempt<8 && mask!=7;attempt++) {
                    var p=PracticeRound.RegularStreet((uint)(830664+zone*193+attempt),me,zone,Notes.Shelf,0);
                    var s=p.State; var n=s.Night;
                    int guard=16000;
                    while(s.Phase!=Phase.Result && --guard>0) {
                        if(s.Phase==Phase.Draw && (mask&(1<<n.Round))==0) {
                            CheckThat(n.Zone==zone && n.Round<3 && !n.SingleStreet && n.IsStreetTrial &&
                                n.Parade==0 && n.Booth==0 && n.Detour==0 && n.Drinks && n.Valid(s),
                                "ordinary path "+zone+" / "+n.Round);
                            mask|=1<<n.Round;
                        }
                        StepPractice(p);
                    }
                    CheckThat(guard>0 && !n.Scored && n.Valid(s),"ordinary drill finish "+zone);
                }
                if(mask==7) full++;
            }
            CheckThat(full==10,"ordinary street coverage");
            Debug.Log("FESTIVAL_ORDINARY_OK zones="+full+" streets=30 writes=0");
        }

        IEnumerator CheckParadePlay()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; automatic=false; showHands=true;
            int initial=shiftLevel;
            CheckNightArt();
            Select("nightHome"); yield return end;
            Select("nightPickRoad"); yield return end;
            Shot("march-shelf");
            foreach(var button in new[]{"nightBooths","nightParades","nightDetours","nightParades"}) {
                Select(button); yield return end;
                CheckThat(PickingAttraction && journalItem%4==AttractionColumn &&
                    paradeChoice+boothChoice+signChoice==1,"switch to "+button);
            }
            Select("nightSign6"); yield return end;
            Select("nightNext"); yield return end;
            Select("nightZone1"); yield return end;
            CheckThat(journalPage==1 && journalItem==4 && paradeChoice==6 && journalTab==2,"first street");
            Shot("march-picker");
            int battles=0,wins=0,exits=0,arrivals=0,levels=0,faces=0,changes=0,examples=0;
            int[] targets={0,2,7,12,16,22,26};
            bool healed=false,misfire=false;
            for(int id=1;id<=NightParade.Count;id++) {
                Select("nightSign"+id); yield return end;
                Select("nightPractice"); yield return end;
                CheckThat(page==Page.Draft && trialZone==6 && trialParade==id &&
                    trialSign==0 && trialBooth==0,"begin parade "+id);
                if(id==1) {
                    Select("back"); yield return end;
                    CheckThat(page==Page.Journal && paradeChoice==1 && trialParade==0,"back to parade");
                    Select("nightPractice"); yield return end;
                    Select("hero2"); yield return end;
                }
                Select("start"); yield return end;
                CheckThat(OnNight && studyOdds && Trip.Parade==id && Trip.SingleStreet && Trip.CanReroll,"practice "+id);
                var old=Trip.Id;
                Select("nightRoll"); yield return end;
                CheckThat(Trip.Id!=old && Trip.Parade==id && Trip.Zone==6,"reroll "+id);
                for(int zone=0;zone<30;zone++) {
                    trialZone=zone;
                    bool still=targets[id]==zone;
                    shiftLevel=still?0:(zone+id)%Shift.Count;
                    levels|=1<<shiftLevel;
                    feedback=still?2:(zone+id)%3;
                    Practice((uint)(37+zone*19+id));
                    displayAt=Clock+180;
                    var n=Trip;
                    string where=zone+"/"+id;
                    yield return end;
                    CheckThat(n.Valid(game) && n.SingleStreet && n.Parade==id && n.Zone==zone &&
                        n.LastFight && n.Round==0 && n.Wins==0 && studyOdds && Street &&
                        PracticeChance(n)==NightParade.Percent[id],"practice opening "+where);
                    if(still) {
                        float until=Clock+15;
                        while(prediction.Battles==0 && Clock<until) yield return end;
                        CheckExpeditionOdds();
                        Shot("march-entry"+id);
                        Select("nightMore"); yield return end;
                        CheckThat(nightMore && studyOdds,"details");
                        Shot("march-odds"+id);
                        Select("nightMore"); yield return end;
                        Select("nightSheet"); yield return end;
                        Select("nightTab1"); yield return end;
                        CheckThat(RouteOutcome(n.Key)==-1 && n.GoalAt(n.Leg,0)==n.Goal,"before parade stamp");
                        if(id==6) Shot("march-route");
                        Select("nightClose"); yield return end;
                    }
                    Select("skip"); yield return end;
                    CheckThat(InFight && game.Picking && n.Valid(game),"first hand "+where);
                    CheckStreetSigns(zone);
                    CheckBoothSpacing(zone,true);
                    faces+=n.Front;
                    if(still) Shot("march-hand"+id);
                    bool looked=false;
                    while(InFight && game.Now<75000) {
                        int hp=game.Team,foe=game.Enemy;
                        StepPractice(local);
                        var h=game.Latest;
                        if(h==null || h.At!=game.Now) continue;
                        var c=n.Pack.Trail[game.Hits.Count-1];
                        bool car=id==3 && c.Spill!=0;
                        bool change=n.SignBefore!=n.SignScore;
                        bool heal=id==2 && h.To<0 && h.Delta>0 && !healed;
                        bool mistake=id==6 && h.From==h.To && h.From>=0 && h.Blunder && !misfire && Replay;
                        if(!change && !car || looked && !heal && !mistake) continue;
                        displayAt=Clock+180;
                        yield return end;
                        var before=new HitBeat(game,Present);
                        CheckThat(!before.Landed && shownScore==n.SignBefore && before.Team==hp &&
                            before.Enemy==foe && n.Valid(game),"before impact "+where);
                        for(int k=0;k<HitBeat.Flight && (InFight || Replay);k++) StepPractice(local);
                        yield return end;
                        var after=new HitBeat(game,Present);
                        CheckThat(after.Landed && shownScore==n.SignScore && after.Enemy==game.Enemy &&
                            ParadePoints==n.Progress(n.Pack.Gone,n.SignScore),"after impact "+where);
                        arrivals++;
                        if(change) changes++;
                        if(still && !looked || heal || mistake) {
                            for(int k=0;k<3 && (InFight || Replay);k++) StepPractice(local);
                            yield return end;
                            if(still && !looked) { Shot("march-hit"+id); examples|=1<<id; }
                            if(heal) { Shot("march-heal"); healed=true; }
                            if(mistake) { Shot("march-self"); misfire=true; }
                        }
                        looked=true;
                    }
                    CheckThat(Replay && n.Valid(game),"parade replay "+where);
                    var finish=NightFinish.Read(game);
                    if(finish.Escaped) {
                        CheckThat(finish.FinishedJob(n) && ParadeResult(finish)!="" &&
                            !StopNote(finish).Contains("칸을 당겼어"),"objective finish "+where);
                        exits++;
                    }
                    while(Replay && game.Now-game.Since<11) StepPractice(local);
                    if(still) { yield return end; Shot("march-clear"+id); }
                    while(Replay && game.Now<75000) StepPractice(local);
                    yield return end;
                    CheckThat(game.Phase==Phase.Result && n.Valid(game) && Notes.Shifts==0 && Notes.Found==0 &&
                        !journal.Settle(game,me) && RouteOutcome(n.Key)==(game.Won?1:0),"no journal writes "+where);
                    if(still) Shot("march-end"+id);
                    if(game.Won) wins++;
                    battles++;
                }
                shiftLevel=initial;
                Select("again"); yield return end;
                CheckThat(Trip.Parade==id && Trip.Zone==29 && studyOdds,"replay");
                Select("nightReturn"); yield return end;
                CheckThat(page==Page.Journal && trialZone<0 && trialParade==0 && paradeChoice==id,"retain selection");
            }
            Select("nightParades"); yield return end;
            Select("nightPractice"); yield return end;
            Select("start"); yield return end;
            CheckRegularReturn();
            CheckThat(battles==180 && levels==63 && examples==126 && faces==630 && changes>100 &&
                arrivals>138 && exits>60 && healed && misfire,"parade coverage "+
                battles+"/"+levels+"/"+examples+"/"+faces+"/"+arrivals+"/"+changes+"/"+healed+"/"+misfire);
            Debug.Log("FESTIVAL_PARADES_OK zones=30 variants=6 battles="+battles+" writes=0 levels="+levels+
                " contacts="+arrivals+" changed="+changes+" passed="+wins+" escape="+exits+" faces="+faces);
        }
    }
}
#endif
