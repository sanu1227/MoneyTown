#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckBoothSpacing(int zone,bool tray)
        {
            string cause=zone+" "+Trip.Goal+" "+(tray?"hand":"intro");
            for(int k=0;k<game.Count+Trip.Front;k++) {
                var f=cast[k<game.Count?k:BossSlot+k-game.Count];
                float x=f.Ground.x;
                if(Trip.Goal==StreetGoal.Darts)
                    CheckThat(Mathf.Abs(x-DartCabinetX)>f.Size*.45f+84,"dart overlaps "+cause+" "+k);
                if(Trip.Goal==StreetGoal.Tug)
                    CheckThat(Mathf.Abs(x-800)>f.Size*.44f+174,"flag overlaps "+cause+" "+k);
                if(!tray || k<game.Count) continue;
                var gauge=UnitGauge(k-game.Count);
                for(int j=0;j<Trip.Front;j++) {
                    if(k-game.Count==j) continue;
                    var other=cast[BossSlot+j];
                    float edge=other.Size*.37f;
                    var face=new Rect(other.Ground.x-edge,other.Ground.y-other.Lift-other.Size*.9f,
                        2*edge,other.Size*.54f);
                    CheckThat(!gauge.Overlaps(face),"gauge covers face "+cause+" "+j);
                }
            }
        }

        UnityEngine.UI.Text dartStep,dartPath;

        float boothReadout,clawSwing;

        // Use the actual claw position, sun/moon width and rope marker.
        // On a delayed heavy hit the old age cutoffs jumped to the endpoint.
        float BoothPosition(int sign)
        {
            if(sign==2) return boothReadout;
            var n=Trip;
            float start=sign==1?cast[BossSlot+n.ClawSlot(0,n.SignBefore)].Ground.x:800-66*n.SignBefore;
            float finish=sign==1?cast[BossSlot+n.ClawSlot(0,n.SignScore)].Ground.x:800-66*n.SignScore;
            return (boothReadout-start)/(finish-start);
        }

        IEnumerator CheckBoothTravel()
        {
            var end=new WaitForEndOfFrame();
            int prior=soloSpeed,prefs=feedback;
            int samples=0,reduced=0,quiet=0;
            float peak=0;
            foreach(int sign in new[]{1,2,5})
            for(int speed=0;speed<3;speed++) {
                uint seed=sign==1?12u:sign==2?2u:5u;
                int land=sign==1?824:sign==2?1186:694;
                feedback=2; soloSpeed=speed; me=2;
                var match=PracticeRound.BoothTrial(seed,me,1,sign);
                game=match.State;
                Go(Page.Game);
                displayAt=Clock+180;
                turnJournal.Reset();
                int guard=6000;
                while(game.Now<land-1 && game.Phase!=Phase.Result && --guard>0) StepPractice(match);
                var n=Trip;
                var h=game.Latest;
                CheckThat(guard>0 && InFight && h!=null && h.At+HitBeat.Flight==land && n.SignBefore!=n.SignScore &&
                    TurnPace.Rate(game,speed)==1+.5f*speed,"booth timing fixture "+sign);
                yield return end;
                CheckThat(shownScore==n.SignBefore,"old sign in flight "+sign);
                float previous=0;
                for(int age=0;age<=RoomContact.CatchUp;age++) {
                    StepPractice(match);
                    boothReadout=float.NaN;
                    yield return end;
                    float p=BoothPosition(sign);
                    CheckThat(renderBeat.Hit==h && renderBeat.Age==age && renderBeat.Heavy && shownScore==n.SignScore &&
                        p>=previous-.001f && p<=1.001f,"booth movement "+sign+"/"+speed+"/"+age+" "+p);
                    CheckThat(age!=0 || p==0,"held sign "+sign);
                    CheckThat(age!=RoomContact.CatchUp || Mathf.Abs(1-p)<.001f,"settled sign "+sign);
                    peak=Mathf.Max(peak,p-previous);
                    previous=p;
                    samples++;
                    if(speed==2 && (age==6 || age==8)) Shot("booth-motion-"+sign+"-"+age);
                    if(age!=6) continue;
                    CheckThat(p>.01f && p<.999f,"no instant finish "+sign+"/"+speed+" "+p);
                    if(sign==1) CheckThat(Mathf.Abs(clawSwing)>1 && Mathf.Abs(clawSwing)<=11,"crane weight");
                    feedback=1;
                    yield return end;
                    CheckThat(Mathf.Abs(BoothPosition(sign)-p)<.001f && (sign!=1 || clawSwing==0),"reduced booth "+sign);
                    reduced++;
                    feedback=0;
                    yield return end;
                    CheckThat(Mathf.Abs(BoothPosition(sign)-1)<.001f && shownScore==n.SignScore,"quiet booth "+sign);
                    quiet++;
                    feedback=2;
                }
            }
            soloSpeed=prior; feedback=prefs;
            CheckThat(peak<.48f && Notes.Shifts==0 && Notes.Found==0,"booth continuity "+peak);
            Debug.Log("FESTIVAL_BOOTH_MOTION_OK speeds=3 scenes=3 samples="+samples+
                " reduced="+reduced+" quiet="+quiet+" peak="+peak);
        }

        // Run the real street picker, a re-deal and every playable booth and detour.
        // Never set life, edit the ticket deck or force a particular result.
        IEnumerator CheckDetours(bool booth=false)
        {
            string mode=booth?"booth":"detour";
            string button=booth?"nightBooths":"nightDetours";
            int column=booth?1:2;
            int Choice() => booth?boothChoice:signChoice;
            int Trial() => booth?trialBooth:trialSign;
            int Active() => booth?Trip.Booth:Trip.Detour;
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            CheckNightArt();
            Select("nightHome"); yield return end;
            Select("nightPickRoad"); yield return end;
            Select(button); yield return end;
            Select("nightNext"); yield return end;
            Select("nightZone1"); yield return end;
            CheckThat(journalTab==2 && Choice()==1 && journalItem==4+column && journalPage==1,"detour picker");
            Shot(mode+"-picker");
            int straight=0,zero=0,twice=0,exact=0,dartFont=24;
            int battles=0,contact=0,changes=0,passed=0,cranes=0,bounces=0,levels=0;
            int initial=shiftLevel;
            int[] targets={0,1,8,13,20,26};
            for(int sign=1;sign<=(booth?NightBooth.Count:NightDetour.Count);sign++) {
                Select("nightSign"+sign); yield return end;
                Select("nightPractice"); yield return end;
                CheckThat(page==Page.Draft && trialZone==6 && Trial()==sign,"chosen sign "+sign);
                if(sign==1) {
                    Select("back"); yield return end;
                    CheckThat(page==Page.Journal && Choice()==sign && trialSign==0 && trialBooth==0,"picker back");
                    Select("nightPractice"); yield return end;
                    Select("hero2"); yield return end;
                    Shot(mode+"-draft");
                }
                Select("start"); yield return end;
                CheckThat(OnNight && Trip.IsStreetTrial && Active()==sign && studyOdds && Trip.CanReroll,"practice "+sign);
                string id=Trip.Id;
                Select("nightRoll"); yield return end;
                CheckThat(Trip.Id!=id && Trip.Zone==6 && Active()==sign,"re-deal "+sign);
                for(int zone=0;zone<30;zone++) {
                    trialZone=zone;
                    if(booth) shiftLevel=zone==targets[sign]?initial:(zone+sign)%Shift.Count;
                    levels|=1<<shiftLevel;
                    Practice((uint)(37+zone*19+sign));
                    displayAt=Clock+180;
                    var n=Trip;
                    bool still=zone==(booth?targets[sign]:sign*5);
                    yield return end;
                    for(int seat=0;seat<game.Count;seat++) {
                        var f=cast[seat];
                        CheckThat(Mathf.Abs(f.Ground.x-game.Players[seat].X)<1,"settled staff "+zone+"/"+seat);
                        for(int i=0;i<n.Front;i++) {
                            var u=cast[BossSlot+i];
                            CheckThat((f.Ground-u.Ground).magnitude>126,"covered staff "+zone+"/"+i);
                        }
                    }
                    CheckThat(Active()==sign && n.Zone==zone && n.LastFight && n.Wins==column && n.SingleStreet && n.Valid(game) &&
                        n.Key==zone/5*4+column && studyOdds && Street,"practice road "+zone+"/"+sign);
                    if(booth) CheckBoothSpacing(zone,false);
                    if(still) {
                        float deadline=Clock+18;
                        while(prediction.Battles==0 && Clock<deadline) yield return end;
                        CheckExpeditionOdds();
                        for(int i=0;i<n.Front;i++)
                            CheckThat(unitOpacity[i]>.99f && streetHP[i]==n.UnitHP(i),"paused lineup "+sign);
                        Shot(mode+"-entry"+sign);
                        Select("nightMore"); yield return end;
                        CheckThat(nightMore && studyOdds,"details");
                        Shot(mode+"-details"+sign);
                        Select("nightMore"); yield return end;
                        Select("nightSheet"); yield return end;
                        Select("nightTab1"); yield return end;
                        CheckThat(RouteOutcome(n.Key)==-1,"unsettled stamp "+zone);
                        if(sign==1) Shot(mode+"-route");
                        Select("nightClose"); yield return end;
                    }
                    Select("skip"); yield return end;
                    CheckThat(InFight && game.Picking && n.Valid(game),"roll ready "+zone+"/"+sign);
                    CheckStreetSigns(zone);
                    if(booth) CheckBoothSpacing(zone,true);
                    if(still) Shot(mode+"-start"+sign);
                    bool checkedStrike=false;
                    while(InFight && game.Now<75000) {
                        StepPractice(local);
                        // A winning contact enters replay on the very same tick.
                        if((!InFight && !(booth && Replay)) || game.Latest==null || game.Latest.At!=game.Now) continue;
                        var c=n.Pack.Trail[game.Hits.Count-1];
                        if(booth?game.Latest.Delta==0 || sign!=5 && (c.To<0 || game.Latest.Delta>=0):c.To<0 || game.Latest.Delta>=0) continue;
                        bool special=booth?sign==4 && n.SignScore==2 || sign==1 && n.SignScore==4 ||
                            sign==3 && n.SignBefore-game.Latest.Delta>7:sign==3 && c.To==5;
                        bool dart=booth && sign==3;
                        int total=dart?n.SignBefore-game.Latest.Delta:0;
                        if(checkedStrike && !special && (!dart || total!=NightBooth.Bullseye)) continue;
                        dartStep=dartPath=null;
                        displayAt=Clock+180;
                        yield return end;
                        CheckThat(shownScore==n.SignBefore && n.Valid(game),"score in flight "+zone+"/"+sign);
                        if(dart) CheckThat(dartStep==null && dartPath==null,"no early dart path");
                        contact++;
                        if(n.SignBefore!=n.SignScore) changes++;
                        for(int k=0;k<HitBeat.Flight && (InFight || Replay);k++) StepPractice(local);
                        yield return end;
                        CheckThat(shownScore==n.SignScore && n.Valid(game),"score on impact "+zone+"/"+sign);
                        if(dart && total<=7) {
                            CheckThat(dartStep==null && dartPath==null,"straight dart stays on the meter");
                            if(total==7) {
                                CheckThat(shownScore==7,"land on the bullseye");
                                exact++;
                            }
                        }
                        if(booth && special) {
                            var beat=new HitBeat(game,Present);
                            if(sign==1) {
                                CheckThat(beat.Prize>=0 && unitOpacity[beat.Prize]>.95f,"crane on "+zone);
                                cranes++;
                            }
                            if(sign==3) {
                                CheckThat(DartBounce(beat),"dart bounce "+zone);
                                int distance=-beat.Hit.Delta;
                                string path=n.SignBefore+(total<=14?" → 7 → ":total<=21?" → 7 → 0 → ":" → ")+shownScore+"점";
                                CheckStripLabel(dartStep,total<=21?distance+"칸":((total-1)/7)+"번 반사");
                                CheckStripLabel(dartPath,path);
                                CheckStripLabel(sightObjective,RoadGoal[(int)StreetGoal.Darts]);
                                dartFont=Mathf.Min(dartFont,dartStep.cachedTextGenerator.fontSizeUsedForBestFit,
                                    dartPath.cachedTextGenerator.fontSizeUsedForBestFit,sightObjective.cachedTextGenerator.fontSizeUsedForBestFit);
                                if(total==14) {
                                    CheckThat(shownScore==0,"stop at zero");
                                    if(zero++==0) Shot("dart-zero");
                                } else if(total<14) straight++;
                                else if(twice++==0) Shot("dart-double");
                                if(bounces++==0) Shot("booth-bounce");
                            }
                        }
                        if(still) {
                            if(!checkedStrike) Shot(mode+"-hit"+sign);
                            if(!booth && sign==3 && c.To==5) Shot(mode+"-tail");
                        }
                        checkedStrike=true;
                    }
                    CheckThat(Replay && n.Valid(game),"detour replay "+zone+"/"+sign);
                    if(booth && sign==1 && n.SignScore==4 && cranes==1) {
                        while(Replay && game.Age<12) StepPractice(local);
                        yield return end;
                        var beat=new HitBeat(game,Present);
                        CheckThat(beat.Prize>=0 && unitOpacity[beat.Prize]>.95f,"toy left its claw");
                        Shot("booth-lift");
                    }
                    if(still) {
                        while(Replay && game.Age<9) StepPractice(local);
                        yield return end;
                        Shot(mode+"-replay"+sign);
                    }
                    while(Replay && game.Now<75000) StepPractice(local);
                    yield return end;
                    CheckThat(game.Phase==Phase.Result && n.Valid(game) && Notes.Shifts==0 && Notes.Found==0 &&
                        !journal.Settle(game,me) && (game.Won?1:0)==RouteOutcome(n.Key),"trial writes "+zone+"/"+sign);
                    if(still) Shot(mode+"-end"+sign);
                    battles++;
                    if(game.Won) passed++;
                }
                shiftLevel=initial;
                Select("again"); yield return end;
                CheckThat(Trip.Zone==29 && Active()==sign && studyOdds,"practice again");
                Select("nightReturn"); yield return end;
                CheckThat(page==Page.Journal && trialZone<0 && trialSign==0 && trialBooth==0 && Choice()==sign,"picker survives return");
            }
            Select(button); yield return end;
            Select("nightPractice"); yield return end;
            Select("start"); yield return end;
            CheckRegularReturn();
            Select("nightReturn"); yield return end;
            Select("nightHome"); yield return end;
            CheckThat(page==Page.NightHome && Notes.Shifts==0 && contact>=120 && changes>=40,"detour coverage "+contact+" "+changes);
            if(booth) CheckThat(cranes>0 && bounces>0 && levels==63,"booth finishes "+cranes+"/"+bounces+"/"+levels);
            if(booth) {
                CheckThat(straight>0 && zero>0 && twice>0 && exact>0 && dartFont>=20,"dart route coverage "+dartFont);
                Debug.Log("FESTIVAL_DART_PATH_OK single="+straight+" zero="+zero+" double="+twice+" exact="+exact+" font="+dartFont);
                yield return CheckBoothTravel();
            }
            Debug.Log((booth?"FESTIVAL_BOOTHS_OK":"FESTIVAL_DETOURS_OK")+" zones=30 variants=5 battles="+battles+" writes=0 impact="+contact+
                " changes="+changes+" passed="+passed+" cranes="+cranes+" bounces="+bounces+" levels="+levels);
        }
    }
}
#endif
