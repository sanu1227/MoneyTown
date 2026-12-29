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
        int testedFootBars,atShoes;
        int arrivingViews,arrivingBlocked;
        // Leave the space below a player's shoes free. This is where their
        // name and highlight normally identify the current attacker.
        bool ReadsAsPlayerBar(Rect bar,int seat)
        {
            var actor=cast[seat];
            float sole=actor.Ground.y-actor.Lift;
            float gap=bar.yMin-sole;
            return gap>=0 && gap<32 && Mathf.Abs(bar.center.x-actor.Ground.x)<bar.width*.5f+actor.Size*.2f;
        }
        Impact lastSample;
        Vector2 lastOffset,lastAmount;
        int sampledMoves,offsetJumps,screenJumps,ownerShots;

        int lockedSlots,stampedKeys,keyFlashes,keysDrawn;
        int keyFrames,keyPairs,keyStates,keyLevels,keyFlights,keyContacts,keyDoubles;
        bool firstLatch,bothLatches,quietLatch,oneBefore,softLatch;
        void CheckKeyMeter(HitBeat beat)
        {
            var n=Trip;
            int marked=0,visible=0,glints=0,newKeys=0;
            for(int i=0;i<n.Units;i++) {
                if((n.Marks&(1<<i))==0) continue;
                marked++;
                int down=n.Pack.Down[i];
                if(down<0) continue;
                // Calculate from the visible hit, independently of the cast.
                if(beat.Hit!=null && down==beat.Hit.At && !beat.Landed) {
                    keyFlights++;
                    if(!oneBefore && feedback==2) { Shot("keys-before"); oneBefore=true; }
                    continue;
                }
                visible++;
                if(feedback>0 && Present-down<HitBeat.Flight+8) glints++;
                if(beat.Hit!=null && down==beat.Hit.At && beat.Age==0) newKeys++;
            }
            CheckThat(marked==2 && visible==stampedKeys && lockedSlots+visible==2 && keyFlashes==glints,
                "key meter at "+n.Zone+"/"+game.Now+" visible "+visible+" shown "+stampedKeys+
                " locked "+lockedSlots+" glow "+keyFlashes+"/"+glints);
            CheckThat(keysDrawn==2 && keyCount==2-visible,"keys should move from the enemy to the counter");
            for(int j=0;j<keyCount;j++) if(numberRect.width>0)
                CheckThat(!roadSigns[j].Overlaps(numberRect),"key over damage at "+n.Zone+"/"+game.Now);
            keyFrames++;
            keyPairs|=1<<n.Marks;
            keyStates|=1<<visible;
            if(newKeys>0) { keyContacts+=newKeys; keyLevels|=1<<feedback; }
            if(newKeys==2 && ++keyDoubles==1) Shot("keys-double");
            // The old floating key crossed the -6 in the lost-and-found.
            if(n.Zone==11 && beat.Age==8 && numberRect.width>0 && feedback==2) Shot("keys-clear-"+game.Now);
            if(beat.Age!=2 || beat.Hit==null) return;
            if(feedback==0 && !quietLatch) { Shot("keys-off"); quietLatch=true; }
            if(feedback==1 && !softLatch) { Shot("keys-low"); softLatch=true; }
            if(feedback==2 && visible==1 && !firstLatch) { Shot("keys-first"); firstLatch=true; }
            if(feedback==2 && visible==2 && !bothLatches) { Shot("keys-both"); bothLatches=true; }
        }

        UnityEngine.UI.Text waveLabel;
        int waveSide,waveCalls,waveBefore,waveContacts,waveSides,waveLevels,waveMatched;
        int waveFont=99,waveProof,wavePreviews;
        bool quietWave,firstWave,wavePrize;
        bool MixOpeningVisible()
        {
            var n=Trip;
            if(!HasMix || !n.Mixing(game) || Present-n.MixAt<10) return false;
            int code=NightMix.Code(n.Kits[n.MixBy]);
            return ui.HasStrikeText(NightMix.Label(code)) &&
                ui.HasStrikeText(NightMix.Boots[NightMix.Shoe(code)]);
        }

        bool CaseOpeningVisible() => HasCarry && Trip.Leg>0 && Trip.InFlight(game) &&
            Present-Trip.CaseAt>=10 && ui.HasStrikeText("인계품") && ui.HasStrikeText("개봉 중");

        bool DispatchVisible() => Trip.Crossing.Seen && !Trip.Crossing.Hit &&
            ui.HasStrikeText("긴급 출동") && ui.HasStrikeText(NightRoad.Vehicles[Trip.Zone]) &&
            ui.HasStrikeText(NightRoad.Chances[Trip.Round]);

        void CheckWaveCall(HitBeat beat)
        {
            var n=Trip;
            bool second=beat.Landed;
            CheckStripLabel(waveLabel,second?"둘째 무리":n.Mission);
            waveFont=Mathf.Min(waveFont,waveLabel.cachedTextGenerator.fontSizeUsedForBestFit);
            CheckThat((visibleUnits&12)==(second?12:0),"visible pair "+n.Zone+"/"+game.Now);
            int active=visibleUnits&~clearedUnits;
            CheckThat(active!=0 && waveSide!=0,"wave side left empty");
            for(int i=0;i<4;i++) if((active&(1<<i))!=0)
                CheckThat(waveSide==(cast[BossSlot+i].Ground.x<800?-1:1),"wave direction "+n.Zone+"/"+game.Now);
            if(!second) {
                waveBefore++;
                if(!firstWave && n.Zone==12 && game.Now==7166) { Shot("waves-flight"); firstWave=true; }
                return;
            }
            waveCalls++;
            if(beat.Age>=9) for(int i=2;i<4;i++) {
                var centre=cast[BossSlot+i].Chest;
                arrivingViews++;
                for(int seat=0;seat<game.Count;seat++) if(GaugeBody(seat).Contains(centre)) {
                    if(arrivingBlocked++<3) {
                        Debug.Log("FESTIVAL_WAVE_OBSCURED zone="+n.Zone+" at="+game.Now+" seat="+seat+" toy="+i);
                        Shot("wave-crowd-"+arrivingBlocked);
                    }
                    break;
                }
            }
            if(beat.Age==0) {
                waveContacts++;
                waveSides|=waveSide<0?1:2;
                waveLevels|=1<<feedback;
            }
            // Stunts, badges and dispatches have their own headline. Read
            // the actual value it printed, including a badge's team effect.
            string result=n.OnDuty && n.Band.Used && n.Band.Matches(beat.Hit)?
                BandEffectText(game.Turn.Level,n.Band):StrikeValue(beat.Hit);
            if(!ui.HasStrikeText(result)) {
                // A new effect can start while the old number is still on the
                // field. Only accept its actual windup after the first hit.
                bool habit=HasHabits && n.Repeating(game) && Present-beat.Hit.At>=9 &&
                    ui.HasStrikeText("직업병") && ui.HasStrikeText("첫인상");
                bool ride=n.Mounted(game) && Present-n.StuntAt>=5 &&
                    ui.HasStrikeText(n.StuntTitle) && ui.HasStrikeText("위력 "+n.StuntPower);
                bool opening=CaseOpeningVisible() || MixOpeningVisible() || DispatchVisible();
                CheckThat(beat.Age>0 && numberRect.width>0 && (habit || ride || opening),
                    "missing wave result "+result+" at "+n.Zone+"/"+game.Now+" age="+beat.Age);
                if(opening) CheckWaveAmount(beat);
                wavePreviews++;
                if(n.Zone==6 && game.Now==2276) Shot("waves-next");
            } else if(headlineShown==beat.Hit) waveMatched++;
            if(n.Zone==4 && game.Now==941 && !wavePrize) { Shot("waves-prize"); wavePrize=true; }
            if(beat.Age!=2) return;
            if(feedback==0 && !quietWave) { Shot("waves-still"); quietWave=true; }
            if(n.Zone==12 && game.Now==7169 || n.Zone==25 && game.Now==16336) {
                CheckThat(headlineShown==beat.Hit && numberRect.width>0,"visible wave headline "+n.Zone);
                Shot(n.Zone==12?"waves-left":"waves-right");
                waveProof|=n.Zone==12?1:2;
            }
        }

        UnityEngine.UI.Text swapTitle,swapStatus;
        int swapChecks,swapCovered,swapInvisible,swapAmount,swapLate,swapTail,swapDouble,swapSplash;
        int swapText,swapWait,swapReveal,swapFont=99,swapDispatch,swapLastMiss=-1,swapSamples;
        int swapLevels,swapMiss,swapReplaced,swapShots,swapWind,swapNumber;
        void CheckSwap(HitBeat beat)
        {
            var n=Trip;
            int age=(int)beat.Age;
            bool tail=n.Goal==StreetGoal.Tail;
            bool after=age>=6;
            bool replaced=n.Pack.Down[contactUnit]==beat.Hit.At;
            int joined=0;
            for(int i=3;i<n.Units;i++) if(n.Pack.Joined[i]==beat.Hit.At) joined|=1<<i;
            int extra=NightCatalog.Bits(joined);
            CheckThat(extra>0,"matching reinforcements");
            bool tagged=tail && (joined&32)!=0;
            string expected=after && (!tagged || extra>1)?extra+"마리 난입":n.Mission;
            CheckStripLabel(swapTitle,expected);
            swapFont=Mathf.Min(swapFont,swapTitle.cachedTextGenerator.fontSizeUsedForBestFit);
            if(tail) {
                int ahead=3-NightCatalog.Bits(clearedUnits);
                string label=tagged && after?"꼬리표 잡기":ahead<=0?"오는 중":"앞에 "+ahead+"마리";
                CheckStripLabel(swapStatus,label);
                swapFont=Mathf.Min(swapFont,swapStatus.cachedTextGenerator.fontSizeUsedForBestFit);
                if(tagged && age==2) swapWait++;
                if(tagged && age==6) swapReveal++;
            }
            if(age<0) return;
            if(age==0) {
                swapAmount++;
                if(tail) swapTail++;
                if(extra>1) swapDouble++;
                if(!replaced) swapSplash++;
            }
            if(replaced && after && numberRect.width>0) swapNumber++;
            string result=n.OnDuty && n.Band.Used && n.Band.Matches(beat.Hit)?
                BandEffectText(game.Turn.Level,n.Band):StrikeValue(beat.Hit);
            bool has=ui.HasStrikeText(result);
            bool cover=ui.HasStrikeText("꼬리표 등장!") || ui.HasStrikeText("추가 난입!");
            bool preview=false;
            if(!has && !cover && age>0) {
                // A following effect can start before this caption expires.
                // Confirm both the state and the lines the player can read.
                preview=MixOpeningVisible();
                if(DispatchVisible()) {
                    if(after) swapDispatch++;
                    preview=true;
                }
                preview|=n.Kicks && n.Flying(game) && kickTossSeen==beat.Hit.At &&
                    ui.HasStrikeText(NightKick.Title) && ui.HasStrikeText("신발이 벗겨졌다!");
                preview|=n.Dodges && n.Returning(game) && catchSeen==beat.Hit.At &&
                    ui.HasStrikeText(NightDodge.Title) && ui.HasStrikeText("잡았다!");
                preview|=HasHabits && n.Repeating(game) && Present-beat.Hit.At>=9 &&
                    ui.HasStrikeText("직업병") && ui.HasStrikeText("첫인상");
                preview|=n.Mounted(game) && Present-n.StuntAt>=5 &&
                    ui.HasStrikeText(n.StuntTitle) && ui.HasStrikeText("위력 "+n.StuntPower);
            }
            if(preview && after) swapWind++;
            if(!has && !cover && !preview) {
                swapMiss++;
                if(swapLastMiss!=beat.Hit.At && swapSamples<8) {
                    swapLastMiss=beat.Hit.At;
                    Debug.Log("FESTIVAL_SWAP_MISS "+n.Zone+"/"+game.Now+" age="+age+
                        " type="+beat.Hit.Cause+" expected="+result+" replaced="+replaced);
                    Shot("swap-miss-"+(++swapSamples));
                }
            }
            if(age==2 && (joined&32)!=0 && tail && swapLate==0) Shot("swap-wait");
            if(!after) return;
            swapChecks++;
            CheckThat((visibleUnits&joined)==joined,"incoming enemy present");
            if(!tagged) swapText++;
            swapLevels|=1<<feedback;
            if(cover) swapCovered++;
            if(!has && !preview && numberRect.width<=0) swapInvisible++;
            if(age==6 && replaced) swapReplaced++;
            if(age==6 && (joined&32)!=0 && tail) swapLate++;
            int type=tail && (joined&32)!=0?1:extra>1?2:!replaced?3:feedback==0?4:feedback==2?5:6;
            if(age==7 && (swapShots&(1<<type))==0) {
                Shot("swap-"+type);
                Debug.Log("FESTIVAL_SWAP_CASE id="+type+" zone="+n.Zone+" now="+game.Now+" replaced="+
                    replaced+" extra="+extra+" effect="+feedback+" dmg="+result);
                swapShots|=1<<type;
            }
        }

        UnityEngine.UI.Text gaugeDigits;
        int measuredDigits;
        float tallestDigits;
        void CheckCompactDigits(HitBeat beat)
        {
            if(!smallAmount || beat.Hit.Delta==0) return;
            var text=gaugeDigits;
            CheckThat(text && text.isActiveAndEnabled && text.cachedTextGenerator.lineCount==1,
                "one readable signed number");
            var vertices=text.cachedTextGenerator.verts;
            float half=0;
            for(int i=0;i<vertices.Count;i++) half=Mathf.Max(half,Mathf.Abs(vertices[i].position.y));
            half=half/text.pixelsPerUnit+4; // Include the actual outline.
            tallestDigits=Mathf.Max(tallestDigits,half);
            measuredDigits++;
            CheckThat(half>4 && half<=numberRect.height*.5f,
                "signed number fits its reserved height: "+text.text+" half="+half+" height="+numberRect.height);
        }

        float NearestAmountNeighbor(int target,out int beside)
        {
            float other=float.MaxValue;
            beside=-1;
            for(int i=0;i<game.Count+Trip.Units;i++) {
                int unit=i-game.Count,slot=unit<0?i:BossSlot+unit;
                if(slot==target || unit>=0 && ((visibleUnits&(1<<unit))==0 || unitOpacity[unit]<=.08f)) continue;
                float d=Vector2.Distance(cast[slot].Chest,amountPoint);
                if(d<other) { other=d; beside=slot; }
            }
            return other;
        }

        void CheckAmountOwner(HitBeat beat)
        {
            if(beat.Hit.Delta==0) return;
            signedPoints++;
            CheckCompactDigits(beat);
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
            float other=NearestAmountNeighbor(target,out int beside);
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
            // Small ambiguities can still look like a hit on a running
            // coworker. Keep them separate from the 24-unit error budget.
            if(gap<=24 && nearOther<=4) {
                Debug.Log("FESTIVAL_GAUGE_NEAR zone="+Trip.Zone+" key="+Trip.Key+" at="+beat.Hit.At+
                    " age="+beat.Age+" delta="+beat.Hit.Delta+" target="+target+" neighbor="+beside+
                    " gap="+gap+" point="+amountPoint+" own="+cast[target].Chest+" other="+cast[beside].Chest+
                    " small="+smallAmount+" sign="+trialSign+" booth="+trialBooth+" parade="+trialParade);
                Shot("gauge-near-"+nearOther);
            }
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
                CheckThat(b.width==(UnitLetter(i)==""?135:155) && b.height==32 && b.xMin>=0 && b.xMax<=1600 &&
                    b.yMin>=201 && b.yMax<=GaugeLimit+.01f,"HP bounds "+id);
                if(numberRect.width>0) CheckThat(!numberRect.Overlaps(b),"HP and number "+id);
                for(int j=0;j<roadSignCount;j++) CheckThat(!roadSigns[j].Overlaps(b),"HP and sign "+id);
                bool saved=false;
                testedFootBars++;
                for(int j=0;j<game.Count;j++) if(ReadsAsPlayerBar(b,j)) {
                    atShoes++;
                    if(atShoes<=3) Shot("shoes-crowd-"+atShoes);
                    break;
                }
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

        void BeginGaugeStage(int z,int series,int batch)
        {
            selected=(z+batch)%4;
            feedback=(series+z/5+batch)%3;
            shiftLevel=(series+z+batch)%Shift.Count;
            trialZone=z;
            trialSign=series==2?(z+batch)%NightDetour.Count+1:0;
            trialBooth=series==1?(z+batch)%NightBooth.Count+1:0;
            trialParade=series==3?(z+batch)%NightParade.Count+1:0;
            Practice((uint)(541+z*739+series*41+batch*28573));
            CheckThat(OnNight && Trip.Zone==z && Trip.Parade==trialParade && Trip.Detour==trialSign && Trip.Booth==trialBooth,"real practice "+series+"/"+z);
            studyOdds=false;
            displayAt=Clock+600;
        }

        void CheckWaveAmount(HitBeat beat)
        {
            var trail=Trip.Pack.Trail[beat.Index];
            CheckStripLabel(gaugeDigits,Plus(trail.MainChange(beat.Hit.Delta)));
            CheckThat(numberRect.width>0 && gaugeDigits.color.a>=.2f,"wave number faded too early "+game.Now);
        }

        // Hand the headline to the next effect only after the damage is
        // readable. The actual number should last through the transition.
        IEnumerator CheckWaveHandoff()
        {
            var end=new WaitForEndOfFrame();
            int hits=0,openings=0;
            var cases=new (string tag,int zone,int batch,int at,int delta,int firstPreview)[] {
                ("carry",9,3,3467,-2,8), ("mix",23,4,13531,-1,8), ("road",12,4,6617,-1,6)
            };
            foreach(var sample in cases) {
                string tag=sample.tag;
                int at=sample.at;
                BeginGaugeStage(sample.zone,0,sample.batch);
                var play=local;
                local=null;
                int guard=at+100;
                while(game.Now<at && game.Phase!=Phase.Result && --guard>0) StepPractice(play);
                var h=game.Latest;
                CheckThat(guard>0 && h!=null && h.At==at && h.Delta==sample.delta &&
                    Trip.Goal==StreetGoal.Waves && Trip.Pack.LastEntry==at,"wave follow-up "+tag);
                while(game.Now<at+HitBeat.Flight+HitBeat.CaptionTicks && --guard>0) {
                    waveLabel=gaugeDigits=null;
                    yield return end;
                    var beat=renderBeat;
                    if(beat.Landed) {
                        CheckThat(beat.Hit==h,"same wave contact "+tag);
                        CheckStripLabel(waveLabel,"둘째 무리");
                        CheckWaveAmount(beat);
                        bool opening=tag=="carry"?CaseOpeningVisible():
                            tag=="mix"?MixOpeningVisible():DispatchVisible();
                        bool damage=ui.HasStrikeText(StrikeValue(h));
                        CheckThat(opening==(beat.Age>=sample.firstPreview) && damage!=opening,
                            "wave result then preview "+tag+"/"+beat.Age+" result="+damage+" preview="+opening);
                        if(opening) openings++; else hits++;
                        if(beat.Age==0 || beat.Age==sample.firstPreview) Shot("wave-"+tag+(opening?"-opening":"-hit"));
                    }
                    StepPractice(play);
                }
                CheckThat(guard>0,"wave handoff timeout "+tag);
            }
            CheckThat(hits==22 && openings==17,"wave caption duration "+hits+"/"+openings);
            Debug.Log("FESTIVAL_WAVE_FOLLOWUP results="+hits+" previews="+openings+" signed="+(hits+openings));
        }

        // Crew hits in tight corners, then enemies under a badge, a key,
        // a moving rope and the crane. Include the time spent waiting for cards.
        // Exercise both the local 60 Hz clock and a skipped-frame arrival.
        IEnumerator CheckTightNumbers()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=1;
            int checks=0,overlaps=0,wrong=0;
            float worst=0,leap=0;
            var cases=new (int zone,int series,int batch,int tick,int seat,int delta)[] {
                (21,1,1,13893,3,2), (11,2,2,7263,2,2), (4,3,2,186,3,-3),
                (11,0,0,7481,2,-1), (10,0,3,6536,2,-6),
                (23,1,3,15280,-1,-5), (0,0,4,1695,-1,-4),
                (25,1,4,19122,-1,-8), (25,1,5,21003,-1,-2),
                (4,0,0,576,-1,-1)
            };
            for(int route=0;route<cases.Length;route++) for(int pass=0;pass<2;pass++) {
                var sample=cases[route];
                int at=sample.tick,slot=sample.seat;
                BeginGaugeStage(sample.zone,sample.series,sample.batch);
                var play=local;
                local=null;
                int guard=90000;
                while(game.Now<at && game.Phase!=Phase.Result && --guard>0) StepPractice(play);
                CheckThat(game.Now==at && game.Latest!=null && game.Latest.At==at && game.Latest.To==slot &&
                    game.Latest.Delta==sample.delta,"gauge contact "+route+" at "+game.Now);
                Vector2 prior=default,first=default;
                float jump=0,travel=0;
                int count=0;
                while(game.Latest!=null && game.Latest.At==at && game.Now<=at+12 && --guard>0) {
                    int age=game.Now-at-(int)HitBeat.Flight;
                    if(pass==0 || age==0 || age==4 || age==7) {
                        for(int i=0;i<(pass==0?3:1);i++) {
                            carry=i/(3f*Frame.Rate);
                            yield return end;
                            if(age<0) continue;
                            CheckThat(numberRect.width>0,"missing signed amount "+route+"/"+age);
                            var target=Body(slot).Chest;
                            var offset=amountPoint-target;
                            if((sample.zone==11 || sample.zone==10) && sample.series==0) {
                                CheckCompactDigits(renderBeat);
                                float gap=NearestAmountNeighbor(slot,out _)-offset.magnitude;
                                if(i==0 && (age==0 || age==4 || age==7)) {
                                    Debug.Log("FESTIVAL_DIGIT_OWNER zone="+sample.zone+" pass="+pass+" age="+age+
                                        " point="+amountPoint+" margin="+gap+" compact="+smallAmount+
                                        " target="+target+" top="+cast[3].Chest+" lift="+cast[3].Lift);
                                    Shot((sample.zone==10?"gauge-duo-":"gauge-focus-")+pass+"-"+age);
                                }
                                if(gap<0 && wrong==0)
                                    Debug.Log("FESTIVAL_DIGIT_MISS zone="+sample.zone+" age="+age+"."+i+" gap="+gap);
                            }
                            float step=count==0?0:Vector2.Distance(offset,prior);
                            if(slot<0) CheckCompactDigits(renderBeat);
                            if(slot<0 && (step>48 || i==0 && (age==0 || age==4 || age==7))) {
                                Debug.Log("FESTIVAL_SLIDE id="+route+" pass="+pass+" age="+age+"."+i+
                                    " offset="+offset+" pos="+amountPoint+" size="+Body(slot).Size+" compact="+
                                    smallAmount+" step="+step+" signs="+roadSignCount);
                                Shot("slide-"+route+"-"+pass+"-"+age+"-"+i);
                            }
                            if(count==0) first=offset;
                            travel=Mathf.Max(travel,Vector2.Distance(offset,first));
                            jump=Mathf.Max(jump,step);
                            int recipient=slot<0?BossSlot+contactUnit:slot;
                            float allowance=slot>=0 && sample.series!=0?24:0;
                            if(NearestAmountNeighbor(recipient,out _)+allowance<offset.magnitude) wrong++;
                            for(int j=0;j<game.Count;j++)
                                if(numberRect.Overlaps(GaugeBody(j))) overlaps++;
                            for(int j=0;j<Trip.Units;j++)
                                if((visibleUnits&(1<<j))!=0 && unitOpacity[j]>.08f &&
                                    numberRect.Overlaps(GaugeBody(BossSlot+j))) overlaps++;
                            if(step>60) Debug.Log("FESTIVAL_NUDGE "+route+"/"+pass+" "+age+"."+i+" step="+step);
                            if(pass==0 && i==0 && (age==0 || age==4 || age==6))
                                Shot("steady-"+route+"-"+age);
                            prior=offset;
                            count++;
                        }
                        carry=0;
                    }
                    StepPractice(play);
                }
                CheckThat(guard>0 && (pass==0?count>=24:count==3),"gauge play stopped "+route);
                Debug.Log("FESTIVAL_TIGHT_CASE id="+route+" pace="+pass+" n="+count+" jump="+jump+" travel="+travel);
                checks+=count;
                worst=Mathf.Max(worst,jump);
                leap=Mathf.Max(leap,travel);
            }
            PracticeRate=0;
            Debug.Log("FESTIVAL_TIGHT_NUMBERS samples="+checks+" overlaps="+overlaps+" wrong="+wrong+
                " step="+worst+" drift="+leap);
            CheckThat(overlaps==0 && wrong==0 && worst<80 && leap<100,"unstable street numbers");
        }

        // Same lost-and-found duet as EntryClip. Compare local interpolation
        // with a player who only sees a few room snapshots.
        IEnumerator CheckPassingBars()
        {
            var end=new WaitForEndOfFrame();
            const int hit=8303;
            int samples=0,blocked=0,focus=0;
            float[] sent=new float[3];
            PracticeRate=1;
            for(int level=0;level<3;level++) for(int pass=0;pass<2;pass++) {
                BeginGaugeStage(11,0,0);
                feedback=level;
                var play=local;
                local=null;
                int guard=hit+100;
                while(game.Now<hit && game.Phase!=Phase.Result && --guard>0) StepPractice(play);
                var h=game.Latest;
                CheckThat(guard>0 && h!=null && h.At==hit && h.From==0 && h.Partner>=0 &&
                    h.To<0 && h.Delta==-9 && Trip.Goal==StreetGoal.Keys,"lost-and-found duet");
                int start=blocked;
                for(int age=-2;age<=8;age++) {
                    if(pass==0 || age==0 || age==2 || age==6) for(int sub=0;sub<(pass==0?3:1);sub++) {
                        carry=sub/(3f*Frame.Rate);
                        yield return end;
                        int count=0;
                        for(int i=0;i<Trip.Units;i++) {
                            var bar=UnitGauge(i);
                            if(bar.width<=0) continue;
                            count++;
                            if(ReadsAsPlayerBar(bar,h.From)) blocked++;
                        }
                        CheckThat(count==(age<0?4:3),"duet target bars "+age+"/"+count);
                        samples++;
                        if(age==0 && sub==0) {
                            var hitFloor=Trip.Pack.Trail[renderBeat.Index];
                            CheckThat((hitFloor.Spill&1)!=0 && hitFloor.To==1,"splash on the other key bearer");
                            float x=cast[BossSlot].Ground.x;
                            if(pass==0) sent[level]=x;
                            else CheckThat(Mathf.Abs(x-sent[level])<1,"same recoil when frames are skipped");
                            focus++;
                        }
                        if(sub==0 && pass==0 && (age==0 || age==2 || age==5))
                            Shot("shoes-duet-"+level+"-"+age);
                    }
                    carry=0;
                    StepPractice(play);
                }
                Debug.Log("FESTIVAL_SHOES_PASS level="+level+" skipped="+pass+" near="+(blocked-start));
            }
            PracticeRate=0;
            Debug.Log("FESTIVAL_SHOES_PATH off="+sent[0]+" reduced="+sent[1]+" normal="+sent[2]+" near="+blocked);
            CheckThat(focus==6 && samples==108 && blocked==0 && sent[2]>sent[1]+14 && sent[1]>sent[0]+14,
                "duet bar coverage "+samples+" near="+blocked);
            Debug.Log("FESTIVAL_SHOES_FOCUS frames="+samples+" near="+blocked+" push=3");
        }

        // Employee 1 stands at (381,607) on the left landing pad. Keep
        // the handoff tied to the hit, even if the client skips the entrance.
        IEnumerator CheckWaveFooting()
        {
            var end=new WaitForEndOfFrame();
            int samples=0,early=0,settled=0,hidden=0;
            float nearest=999,step=0;
            const int at=1299;
            PracticeRate=1;
            for(int level=0;level<3;level++) {
                Vector2 landing=default;
                for(int pass=0;pass<2;pass++) {
                    BeginGaugeStage(0,0,0);
                    feedback=level;
                    var play=local;
                    local=null;
                    int guard=at+100;
                    while(game.Now<at && game.Phase!=Phase.Result && --guard>0) StepPractice(play);
                    var pack=Trip.Pack;
                    CheckThat(guard>0 && Trip.Goal==StreetGoal.Waves && pack.Joined[2]==at &&
                        game.Latest!=null && game.Latest.At==at && game.Latest.From==1,"prize street second pair");
                    Vector2 last=default;
                    for(int age=-2;age<=10;age++) {
                        if(pass==0 || age==-1 || age==0 || age==6 || age==9)
                            for(int sub=0;sub<(pass==0?3:1);sub++) {
                                carry=sub/(3f*Frame.Rate);
                                var player=game.Players[1];
                                int x=player.X,y=player.Y;
                                yield return end;
                                CheckThat(x==player.X && y==player.Y && game.Now==at+2+age,
                                    "presentation leaves the move and clock alone");
                                var feet=cast[1].Ground;
                                if(age<0) {
                                    CheckThat((visibleUnits&12)==0 && WaveSidestep(1,Present,1,false)==default,
                                        "no step before arrival");
                                    early++;
                                }
                                if(age>=6) {
                                    var toy=cast[BossSlot+2];
                                    float gap=Vector2.Distance(feet,toy.Ground);
                                    nearest=Mathf.Min(nearest,gap);
                                    if(GaugeBody(1).Contains(toy.Chest)) hidden++;
                                    CheckThat((visibleUnits&12)==12 && UnitGauge(2).width>0,"show both newcomers");
                                    settled++;
                                }
                                if(sub==0 && age==6) {
                                    if(pass==0) landing=feet;
                                    else CheckThat(Vector2.Distance(landing,feet)<.5f,"same place on late update");
                                }
                                if(pass==0 && level>0 && age>=0) step=Mathf.Max(step,Vector2.Distance(feet,last));
                                if(pass==0 && sub==0 && (age==6 || level==2 && (age==-1 || age==3 || age==9)))
                                    Shot("wave-step-"+level+"-"+age);
                                last=feet;
                                samples++;
                            }
                        carry=0;
                        StepPractice(play);
                    }
                }
            }
            PracticeRate=0;
            Debug.Log("FESTIVAL_WAVE_STEP frames="+samples+" before="+early+" settled="+settled+
                " blocked="+hidden+" nearest="+nearest+" maxStep="+step);
            CheckThat(samples==129 && early==21 && settled==51 && hidden==0 && nearest>91 && step<42,
                "clear wave landing in all motion settings");
        }

        IEnumerator CheckGauges()
        {
            var end=new WaitForEndOfFrame();
            nightMode=true;
            bossTrial=false;
            PracticeRate=0;
            silent=true;
            yield return CheckTightNumbers();
            yield return CheckWaveHandoff();
            yield return CheckPassingBars();
            yield return CheckWaveFooting();
            int frames=0,stages=0,goals=0,fromHand=0,incoming=0,landed=0,trays=0,renderModes=0;
            using var strokes=new UnityEngine.UI.VertexHelper();
            var points=new System.Collections.Generic.List<UIVertex>();
            int before=0,after=0;
            int sets=int.TryParse(Arg("gauge-sets"),out int wanted)?Mathf.Clamp(wanted,1,10):1;
            // Rotate the six parades, five stalls and five detours across
            // the same thirty zones. All 480 variants run in six sets.
            for(int batch=0;batch<sets;batch++)
            for(int series=0;series<4;series++) for(int z=0;z<30;z++) {
                BeginGaugeStage(z,series,batch);
                renderModes|=1<<feedback;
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
                        bool mark=n.Marks!=0 && hand;
                        if(n.Marks!=0 && beat.Hit!=null && beat.Age<10 && !game.Picking)
                            for(int i=0;i<n.Units;i++)
                                mark|=(n.Marks&(1<<i))!=0 && n.Pack.Down[i]==beat.Hit.At;
                        bool gauge=hand || joining || samples<9 && (hit || tray && samples==1 || game.Age==26);
                        bool wave=n.Goal==StreetGoal.Waves && n.Pack.LastEntry>0 && beat.Hit!=null &&
                            n.Pack.LastEntry==beat.Hit.At && beat.Age<HitBeat.CaptionTicks && !game.Picking && !Replay;
                        if(wave) waveLabel=gaugeDigits=null;
                        bool swap=n.Refill && n.Pack.LastEntry>0 && beat.Hit!=null &&
                            n.Pack.LastEntry==beat.Hit.At && beat.Age<HitBeat.CaptionTicks && !game.Picking && !Replay;
                        if(swap) swapTitle=swapStatus=null;
                        if(mark || gauge || wave || swap) yield return end;
                        if(swap) CheckSwap(beat);
                        if(wave) CheckWaveCall(beat);
                        if(mark) CheckKeyMeter(beat);
                        if(gauge) {
                            CheckThat(n.Valid(game),"sample "+stages+"/"+game.Now);
                            int previousJumps=screenJumps;
                            AssertGauges(beat);
                            if(previousJumps!=screenJumps && screenJumps<=6) {
                                Debug.Log("FESTIVAL_SLIDE_SAMPLE zone="+z+" series="+series+" batch="+batch+
                                    " at="+beat.Hit.At+" age="+beat.Age+" to="+beat.Hit.To+" delta="+beat.Hit.Delta);
                                Shot("slide-sample-"+screenJumps);
                            }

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
            Debug.Log("FESTIVAL_STREET_KEYS_OK frames="+keyFrames+" pairs="+NightCatalog.Bits(keyPairs)+
                " states="+keyStates+" feedback="+keyLevels+" flying="+keyFlights+
                " contacts="+keyContacts+" both="+keyDoubles);
            CheckThat(keyFlights>0 && keyContacts>0 && keyDoubles>0 && NightCatalog.Bits(keyPairs)==6 &&
                keyStates==7 && keyLevels==7,
                "key pickup before and after impact in all effects settings");
            CheckThat(waveBefore>0 && waveContacts>0 && waveSides==3 && waveLevels==7 &&
                waveMatched>0 && waveProof==3 && quietWave && firstWave && wavePrize && waveMatched<waveCalls,"incoming waves, both sides and all settings");
            Debug.Log("FESTIVAL_WAVE_SPACE views="+arrivingViews+" covered="+arrivingBlocked);
            CheckThat(arrivingViews>0 && arrivingBlocked==0,"visible second pair "+arrivingBlocked);
            Debug.Log("FESTIVAL_WAVE_CALLS_OK before="+waveBefore+" contacts="+waveContacts+
                " sides="+waveSides+" levels="+waveLevels+" frames="+waveCalls+" hits="+waveMatched+" special="+(waveCalls-waveMatched-wavePreviews)+
                " next="+wavePreviews+
                " font="+waveFont+" proofs="+waveProof);
            Debug.Log("FESTIVAL_SWAP hits="+swapAmount+" tail="+swapTail+" tagged="+swapLate+" spread="+swapSplash+
                " multi="+swapDouble+" settings="+swapLevels+" replaced="+swapReplaced+" shots="+swapShots+
                " frames="+swapChecks+" covered="+swapCovered+" lost="+swapInvisible+" wind="+swapWind+
                " dispatch="+swapDispatch+" unexpected="+swapMiss+" leftover="+swapNumber);
            CheckThat(swapAmount>0 && swapLevels==7 && swapReplaced>0 && swapWait>0 &&
                swapReveal>0 && swapText>0 && swapFont>=19 && swapMiss==0 && swapNumber==0 &&
                swapCovered==0 && swapInvisible==0,"reinforcement result, countdown and replacement");
            Debug.Log("FESTIVAL_ENTRY_OK arrivals="+swapAmount+" before="+swapWait+" target="+swapReveal+
                " headline="+swapText+" font="+swapFont+" covered="+swapCovered+" leftover="+swapNumber);
            CheckThat(measuredDigits>0,"no compact digits sampled");
            Debug.Log("FESTIVAL_COMPACT_DIGITS_OK measured="+measuredDigits+" half="+tallestDigits);
            Debug.Log("FESTIVAL_GAUGE_TARGET samples="+signedPoints+" closer="+nearOther+
                " over24="+wrongSide+" worst="+worstGap+" moves="+sampledMoves+" jumps="+offsetJumps+" screen="+screenJumps+" scenes="+ownerShots);
            CheckThat(ownerShots==14 && signedPoints>550*sets && sampledMoves>300*sets &&
                nearOther*20<signedPoints && wrongSide*100<signedPoints && screenJumps*100<sampledMoves,
                "street number ownership and movement");
            Debug.Log("FESTIVAL_FOOT_BARS tested="+testedFootBars+" near="+atShoes);
            CheckThat(testedFootBars==barsTested && atShoes==0,"opponent health under shoes "+atShoes);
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
