#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int barsTested,barsShifted,barsRaised,barsRescued,barScreens;
        float farPin,farNumber;
        int streetNumbers,farCount,smallMarks,compactNumbers,pennants,raisedFlags;
        Vector2 amountPoint;
        int signedPoints,nearOther,wrongSide,crowdedSample;
        float worstGap;
        bool checkedCounter;
        Impact lastSample;
        Vector2 lastOffset,lastAmount;
        int sampledMoves,offsetJumps,screenJumps,ownerShots;

        void CheckAmountOwner(HitBeat beat)
        {
            if(beat.Hit.Delta==0) return;
            signedPoints++;
            int target=beat.Hit.To<0?BossSlot+contactUnit:beat.Hit.To;
            Vector2 offset=amountPoint-cast[target].Chest;
            if(lastSample==beat.Hit) {
                sampledMoves++;
                if((offset-lastOffset).sqrMagnitude>100*100) {
                    offsetJumps++;
                    if((amountPoint-lastAmount).sqrMagnitude>100*100) screenJumps++;
                }
            }
            lastAmount=amountPoint;
            lastSample=beat.Hit;
            lastOffset=offset;
            float own=offset.magnitude;
            float other=float.MaxValue;
            for(int i=0;i<game.Count+Trip.Units;i++) {
                int unit=i-game.Count,slot=unit<0?i:BossSlot+unit;
                if(slot==target || unit>=0 && ((visibleUnits&(1<<unit))==0 || unitOpacity[unit]<=.08f)) continue;
                other=Mathf.Min(other,Vector2.Distance(cast[slot].Chest,amountPoint));
            }
            // First regular visits to the pinball basement, lost and
            // found, and canteen. Other routes can have the same tick.
            int scene=Trip.Zone==4 && target==1 && game.Now==188?1:
                Trip.Zone==11 && target==2 && game.Now==7483?2:
                Trip.Zone==14 && target==2 && game.Now==8655?3:0;
            if(scene!=0 && (ownerShots&(1<<scene))==0) {
                ownerShots|=1<<scene;
                Shot("gauge-home-"+scene);
                CheckThat(other>=own,"misplaced amount "+scene+" @"+game.Now);
            }
            if(Trip.Zone==10 && game.Now==6545 && target==2 && !checkedCounter) {
                checkedCounter=true;
                Debug.Log("FESTIVAL_CANTEEN own="+own+" other="+other+" age="+beat.Age+" pos="+amountPoint);
                Shot("gauge-home-counter");
            }
            if(other>=own) return;
            nearOther++;
            float gap=own-other;
            worstGap=Mathf.Max(gap,worstGap);
            if(gap>24) {
                wrongSide++;
                if(crowdedSample<6) {
                    string tag="gauge-owner-"+(++crowdedSample);
                    Debug.Log("FESTIVAL_GAUGE_OWNER "+tag+" target="+target+" tick="+game.Now+" gap="+gap);
                    Shot(tag);
                }
            }
        }

        // Nothing is injected into the room. Compare the old underfoot box
        // with what the actual renderer chose, including the case in which
        // a reinforcement crosses a moving player.
        void AssertGauges(HitBeat beat)
        {
            CheckGuardStamp();
            for(int i=0;i<roadSignCount;i++) {
                var r=roadSigns[i];
                if((Trip.Goal==StreetGoal.Flowers && r.width==320 || Trip.Goal==StreetGoal.Drums && r.width==68) && numberRect.width>0)
                    CheckThat(!r.Overlaps(numberRect),"parade display under hit "+Trip.Goal+" at "+game.Now);
                if(Trip.Goal==StreetGoal.Tug && r.width==74 && r.height==46) {
                    pennants++;
                    for(int j=0;j<game.Count;j++)
                        CheckThat(!r.Overlaps(GaugeBody(j)),"pennant behind employee "+j+" at "+game.Now);
                    for(int j=0;j<Trip.Units;j++) if((visibleUnits&(1<<j))!=0 && unitOpacity[j]>.08f)
                        CheckThat(!r.Overlaps(GaugeBody(BossSlot+j)),"pennant and enemy "+j);
                    if(Mathf.Abs(r.center.x-668)>.5f && Mathf.Abs(r.center.x-932)>.5f &&
                        ++raisedFlags<=3) Shot("gauge-pennant"+raisedFlags);
                }
                if(!((r.width==65 && r.height==52) || (r.width==48 && r.height==48))) continue;
                smallMarks++;
                CheckThat(r.y>=194 && r.yMax<=GaugeLimit+.01f && !r.Overlaps(numberRect),"small sign and main amount "+r);
                for(int j=0;j<game.Count;j++) CheckThat(!r.Overlaps(GaugeBody(j)),"small sign and player "+j);
                for(int j=0;j<i;j++) CheckThat(!r.Overlaps(roadSigns[j]),"stacked small signs "+i+"/"+j);
            }
            if(numberRect.width>0) {
                streetNumbers++;
                CheckAmountOwner(beat);
                if(Trip.Goal==StreetGoal.Darts || Trip.Goal==StreetGoal.Tug) {
                    for(int i=0;i<roadSignCount;i++) {
                        var r=roadSigns[i];
                        if(r.width==74 || r.width==106 || r.width==152 || r.width==114)
                            CheckThat(!r.Overlaps(numberRect),"hit over booth "+r);
                    }
                }
                var hit=Body(beat.Hit.To);
                float length=Vector2.Distance(hit.Chest,numberRect.center);
                if(smallAmount && ++compactNumbers<=3) Shot("gauge-tight"+compactNumbers);
                if(Replay && Trip.Goal==StreetGoal.Flip && Trip.Zone==1 && beat.Hit.To<0 && beat.Age==7)
                    Shot("gauge-flip"+game.Now);
                if(Trip.Goal==StreetGoal.Tug &&
                    beat.Hit.Delta==2 && beat.Hit.Order==1 && DamageLabel(beat.Hit)=="메가폰")
                    Shot("gauge-rope"+game.Now);
                if(length>232 && ++farCount<=6) {
                    Debug.Log("FESTIVAL_GAUGE_FAR zone="+Trip.Zone+" round="+Trip.Round+" goal="+Trip.Goal+
                        " tick="+game.Now+" to="+beat.Hit.To+" distance="+length+" rect="+numberRect);
                    Shot("gauge-far"+farCount);
                }
                farNumber=Mathf.Max(farNumber,length);
                CheckThat(numberRect.x>=0 && numberRect.xMax<=1600 && numberRect.y>=195 &&
                    numberRect.yMax<=GaugeLimit+.01f,"floating bounds "+game.Now);
                for(int i=0;i<game.Count;i++) CheckThat(!numberRect.Overlaps(GaugeBody(i)),"floating hit over seat "+i);
                for(int i=0;i<Trip.Units;i++) if((visibleUnits&(1<<i))!=0 && unitOpacity[i]>.08f)
                    CheckThat(!numberRect.Overlaps(GaugeBody(BossSlot+i)),"floating hit over unit "+i);
            }
            for(int i=0;i<Trip.Units;i++) {
                var f=cast[BossSlot+i];
                if(beat.Prize==i || (visibleUnits&(1<<i))==0 || streetHP[i]<=0 || unitOpacity[i]<=0 ||
                    f.Ground.x<0 || f.Ground.x>1600) continue;
                var b=UnitGauge(i);
                string id=Trip.Zone+"/"+Trip.Goal+" @"+game.Now+" unit "+i+" "+b;
                CheckThat(b.width==(UnitLetter(i)==""?125:145) && b.height==26 && b.xMin>=0 && b.xMax<=1600 &&
                    b.yMin>=201 && b.yMax<=GaugeLimit+.01f,"HP bounds "+id);
                if(numberRect.width>0) CheckThat(!numberRect.Overlaps(b),"HP and number "+id);
                for(int j=0;j<roadSignCount;j++) CheckThat(!roadSigns[j].Overlaps(b),"HP and sign "+id);
                bool saved=false;
                var home=FootGauge(i);
                for(int seat=0;seat<game.Count;seat++) {
                    var actor=GaugeBody(seat);
                    saved|=home.Overlaps(actor);
                    CheckThat(!b.Overlaps(actor) && !b.Overlaps(PlayerBounds(seat)),"HP and player "+seat+" "+id);
                    CheckThat(!b.Overlaps(nameplates[seat]),"HP and label "+seat+" "+id);
                    if(balloons[seat].width>0) CheckThat(!b.Overlaps(balloons[seat]),"HP and speech "+seat+" "+id);
                }
                for(int j=0;j<Trip.Units;j++) {
                    if(j!=i && unitBars[j].width>0) CheckThat(!unitBars[j].Overlaps(b),"HP pair "+j+" "+id);
                    if((visibleUnits&(1<<j))==0 || unitOpacity[j]<=.08f) continue;
                    CheckThat(!b.Overlaps(GaugeBody(BossSlot+j)),"HP and other unit "+j+" "+id);
                }
                var anchor=new Vector2(f.Ground.x,barOver[i]?f.Ground.y-f.Lift-f.Size:f.Ground.y);
                var pin=new Vector2(Mathf.Clamp(anchor.x,b.xMin,b.xMax),Mathf.Clamp(anchor.y,b.yMin,b.yMax));
                farPin=Mathf.Max(farPin,(pin-anchor).magnitude);
                barsTested++;
                if(Mathf.Abs(b.x-home.x)>1 || Mathf.Abs(b.y-home.y)>1) barsShifted++;
                if(barOver[i]) barsRaised++;
                if(saved) barsRescued++;
                if(saved && barScreens<3 && unitOpacity[i]>.96f && !Replay && !game.Picking) {
                    Shot("gauge-shift"+barScreens++);
                }
            }
        }

        IEnumerator CheckGauges()
        {
            var end=new WaitForEndOfFrame();
            nightMode=true;
            bossTrial=false;
            PracticeRate=0;
            silent=true;
            int frames=0,stages=0,goals=0,fromHand=0,incoming=0,landed=0,trays=0,renderModes=0;
            using var strokes=new UnityEngine.UI.VertexHelper();
            var points=new System.Collections.Generic.List<UIVertex>();
            int before=0,after=0;
            int sets=int.TryParse(Arg("gauge-sets"),out int wanted)?Mathf.Clamp(wanted,1,10):1;
            // Rotate the six parades, five stalls and five detours across
            // the same thirty zones. All 480 variants run in six sets.
            for(int batch=0;batch<sets;batch++)
            for(int series=0;series<4;series++) for(int z=0;z<30;z++) {
                selected=(z+batch)%4;
                feedback=(series+z/5+batch)%3;
                renderModes|=1<<feedback;
                shiftLevel=(series+z+batch)%Shift.Count;
                trialZone=z;
                trialSign=series==2?(z+batch)%NightDetour.Count+1:0;
                trialBooth=series==1?(z+batch)%NightBooth.Count+1:0;
                trialParade=series==3?(z+batch)%NightParade.Count+1:0;
                Practice((uint)(541+z*739+series*41+batch*28573));
                CheckThat(OnNight && Trip.Zone==z && Trip.Parade==trialParade && Trip.Detour==trialSign && Trip.Booth==trialBooth,"real practice "+series+"/"+z);
                studyOdds=false;
                displayAt=Clock+600;
                int street=-1,samples=0;
                while(game.Phase!=Phase.Result && game.Now<75000) {
                    if(InFight || Replay) {
                        var n=Trip;
                        if(street!=n.Round) {
                            street=n.Round;
                            samples=0;
                            goals|=1<<(int)n.Goal;
                            stages++;
                        }
                        var beat=new HitBeat(game,Present);
                        bool hand=game.Picking && samples==0;
                        bool tray=Tray()>.12f && Tray()<.89f;
                        bool joining=n.Pack.LastEntry>0 && game.Now-n.Pack.LastEntry==8;
                        bool hit=beat.Landed && (beat.Age==0 || beat.Age==4 || beat.Age==7);
                        if(hand || joining || samples<9 && (hit || tray && samples==1 || game.Age==26)) {
                            yield return end;
                            CheckThat(n.Valid(game),"sample "+stages+"/"+game.Now);
                            AssertGauges(beat);
                            if(numberRect.width>0 && beat.Damaging) {
                                int overlap=ui.CheckTrails(strokes,points);
                                if((overlap&1)!=0 && ++before<=3) Shot("ink-street-"+before);
                                if((overlap&2)!=0) after++;
                            }
                            if(hand) fromHand++;
                            if(joining) incoming++;
                            if(hit) landed++;
                            if(tray) trays++;
                            samples++; frames++;
                        }
                    }
                    StepPractice(local);
                }
                CheckThat(game.Phase==Phase.Result && Notes.Shifts==0,"practice stopped");
            }
            CheckThat(frames>900*sets && barsTested>1900*sets && barsShifted>0 && barsRaised>0 && barsRescued>0 &&
                NightCatalog.Bits(goals)==21 && renderModes==7 && incoming>0 && fromHand>110 && landed>500 && trays>50 && streetNumbers>500 && smallMarks>0 && farNumber<235,
                "coverage "+frames+"/"+barsTested+"/"+barsRescued+"/"+goals+"/"+incoming+"/"+fromHand+"/"+trays+
                " numbers="+streetNumbers+" maxOffset="+farNumber+" small="+smallMarks+" tight="+compactNumbers+" raised="+barsRaised);
            Debug.Log("FESTIVAL_GAUGE_TARGET samples="+signedPoints+" closer="+nearOther+
                " over24="+wrongSide+" worst="+worstGap+" moves="+sampledMoves+" jumps="+offsetJumps+" screen="+screenJumps+" scenes="+ownerShots);
            CheckThat(ownerShots==14 && signedPoints>550*sets && sampledMoves>300*sets &&
                nearOther*20<signedPoints && wrongSide*100<signedPoints && screenJumps*100<sampledMoves,
                "street number ownership and movement");
            Debug.Log("FESTIVAL_STREET_BRUSH numbers="+streetNumbers+" previous="+before+" remaining="+after);
            CheckThat(after==0,"street stroke across a signed number");
            Debug.Log("FESTIVAL_GAUGE_MOTION_OK stages="+stages+" frames="+frames+" bars="+barsTested+
                " shifted="+barsShifted+" raised="+barsRaised+" player="+barsRescued+" maxLine="+farPin+
                " numbers="+streetNumbers+" small="+smallMarks+" far="+farCount+" maxOffset="+farNumber+
                " flags="+pennants+" moved="+raisedFlags+" tight="+compactNumbers+" sets="+sets+" goals="+NightCatalog.Bits(goals)+" incoming="+incoming+" impacts="+landed+" trays="+trays+" writes=0");
        }
    }
}
#endif
