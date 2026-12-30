#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // These conservative circles describe a head and the centre of a
        // torso. They are readability estimates, not collision or targeting.
        float BystanderMargin(HitBeat beat,Vector2 centre,out bool crew)
        {
            float closest=9999;
            crew=false;
            var h=beat.Hit;
            int spill=Street?Trip.Pack.Trail[beat.Index].Spill:0;
            for(int k=0;k<game.Count+(Street?Trip.Units:1);k++) {
                bool friend=k<game.Count;
                int unit=k-game.Count;
                if(friend) {
                    if(k==h.From || k==h.Partner || k==h.To) continue;
                } else {
                    if((h.To<0 || h.From<0) && unit==contactUnit) continue;
                    if(Street && ((visibleUnits&(1<<unit))==0 || streetHP[unit]<=0 ||
                        unitOpacity[unit]<.5f || (spill&(1<<unit))!=0)) continue;
                }
                var f=cast[friend?k:BossSlot+unit];
                var neck=f.Ground-new Vector2(0,f.Lift+f.Size*(friend?.69f:.61f));
                var middle=f.Ground-new Vector2(0,f.Lift+f.Size*.39f);
                float d=Mathf.Min(Vector2.Distance(centre,neck)-f.Size*.215f,
                    Vector2.Distance(centre,middle)-f.Size*(friend?.19f:.255f));
                d-=beat.Power*(h.To<0?48:35);
                if(d<closest) { closest=d; crew=friend; }
            }
            return closest;
        }

        // The four-client simulation never taps movement keys. Exercise
        // actual solo bots, including their free steps and the return path.
        IEnumerator CheckMovingSight()
        {
            var end=new WaitForEndOfFrame();
            int samples=0,crowded=0,direct=0,deep=0,started=0,stayed=0,shots=0;
            int first=0,crew=0,against=0,blocked=0,adjusted=0,proof=0;
            float furthest=0;
            using var brush=new UnityEngine.UI.VertexHelper();
            var vertices=new System.Collections.Generic.List<UIVertex>();
            int flashes=0,hides=0,original=0,receipts=0,heroes=0,examples=0;
            me=2; local=null;
            var routes=new NightRoutes(8524);
            var views=new CrewViewCheck();
            var between=new CrewViewCheck(views);
            var paths=new CrewViewCheck(views);
            var directPaths=new CrewViewCheck(views);
            int detours=0,extra=0,better=0;
            int coveredScenes=0;
            const int matches=48;
            for(int run=0;run<matches;run++) {
                feedback=run%3;
                nightMode=run%4!=0;
                uint seed=(uint)(169+run*31);
                var round=new PracticeRound(seed,me,nightMode?routes.Next():null,31,true,run%6);
                game=round.State;
                Go(Page.Game);
                displayAt=Clock+600;
                int guard=90000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    StepPractice(round);
                    if(!InFight || game.Latest==null || game.Picking) continue;
                    var t=game.Turn;
                    if(t.Step==TurnStep.Landing && t.At==game.Now) {
                        foreach(var p in game.Players) {
                            if(p.X==p.StartX && p.Y==p.StartY) stayed++;
                            else started++;
                            if(feedback>0) CheckThat(HomeTravel(p,HitBeat.Flight)==0 &&
                                HomeTravel(p,TurnTable.Landing-1)==1,"regroup after contact");
                        }
                    }
                    var beat=new HitBeat(game,game.Now);
                    if(t.Step==TurnStep.Landing && game.Now-t.At>=3 && beat.Hit!=null &&
                        t.Kind!=Surprise.Mask && feedback!=0) {
                        for(int step=1;step>=0;step--) {
                            float now=game.Now+step*.5f;
                            var sampleBeat=new HitBeat(game,now);
                            straightReturns=true;
                            PoseExchange(sampleBeat,now,200,out _,out _,out _);
                            directPaths.Measure(this,sampleBeat);
                            straightReturns=false;
                            PoseExchange(sampleBeat,now,200,out _,out _,out _);
                            paths.Measure(this,sampleBeat);
                            if((paths.latest&~directPaths.latest)!=0) extra++;
                            if((directPaths.latest&~paths.latest)!=0) better++;
                        }
                        if(directPaths.latest!=0 && paths.latest==0 && detours<4 && feedback==2) {
                            straightReturns=true;
                            yield return end;
                            Shot("home-old"+detours);
                            straightReturns=false;
                            yield return end;
                            Shot("home-bend"+detours++);
                        }
                    }
                    if(!beat.Damaging || !beat.Landed || beat.Motion>=4 || beat.Hit.Cause==Technique.Overtime) continue;
                    var h=beat.Hit;
                    visibleTurn=new TurnReadout(game,beat);
                    StageCast(beat,game.Now,game.Between?200:game.TargetAt-game.PhaseTicks);
                    var a=Body(h.From); var b=Body(h.To);
                    var push=h.From==h.To?h.Partner>=0?(b.Chest-Body(h.Partner).Chest).normalized:
                        new Vector2(b.Left?1:-1,0):(b.Chest-a.Chest).normalized;
                    if(OnNight && IsFareOrScratch(h)) push=Vector2.up;
                    var aim=AimAt(beat,push);
                    float old=BystanderMargin(beat,aim,out _);
                    var point=StrikePoint(beat,push);
                    if(Street) TumbleToys(beat,game.Now);
                    if(beat.Age<1 && old<0) blocked++;
                    float shift=Vector2.Distance(point,aim);
                    if(shift>0) { adjusted++; furthest=Mathf.Max(shift,furthest); }
                    float gap=BystanderMargin(beat,point,out bool friend);
                    samples++;
                    if(beat.Age<1) first++;
                    if(beat.Age<1 && old< -15 && gap>=0 && proof<5) {
                        yield return end;
                        Shot("sight-clear"+proof++);
                    }
                    // A solo step can pass behind the victim between logic ticks.
                    // Include both intervening 60 Hz poses while the crew move.
                    if(h.To>=0 && feedback>0) {
                        for(int frame=1;frame<=2;frame++) {
                            float now=game.Now+frame/3f;
                            var sampleBeat=new HitBeat(game,now);
                            PoseExchange(sampleBeat,now,game.Between?200:game.TargetAt-game.PhaseTicks-frame/3f,
                                out _,out _,out _);
                            between.Measure(this,sampleBeat);
                            if(between.latest!=0 && between.hidden<=8)
                                Debug.Log("FESTIVAL_BETWEEN_BLOCKED run="+run+" now="+now+" seatMask="+between.latest+
                                    " from="+h.From+" to="+h.To+" partner="+h.Partner);
                        }
                    }
                    PoseExchange(beat,game.Now,game.Between?200:game.TargetAt-game.PhaseTicks,
                        out var aimAxis,out var hitPoint,out _);
                    bool behind=views.Measure(this,beat);
                    if(views.latest!=0 && views.hidden<=4) {
                        Debug.Log("FESTIVAL_CREW_BLOCKED run="+run+" tick="+game.Now+" age="+beat.Age+
                            " from="+h.From+" to="+h.To+" partner="+h.Partner+" seats="+views.latest);
                        yield return end;
                        Shot("blocked-face"+views.hidden);
                    }
                    if(behind && coveredScenes<8 && beat.Age<1) {
                        yield return end;
                        Shot("cast-cover"+coveredScenes++);
                        Debug.Log("FESTIVAL_CREW_COVER run="+run+" tick="+game.Now+" from="+h.From+
                            " to="+h.To+" zone="+(Street?Trip.Goal.ToString():"boss"));
                    }
                    if(h.To>=0) {
                        var reaction=Body(h.To);
                        if(reaction.Pose==3) {
                            measuringSpark=true;
                            sparkSample=default;
                            try { PrintContact(beat,hitPoint,aimAxis,true); }
                            finally { measuringSpark=false; }
                            if(sparkSample.size>0) {
                                int hero=game.Players[h.To].Hero;
                                bool oldCover=CoveredFeatures(brush,vertices,reaction,hero,hitPoint)!=0;
                                if(oldCover) original++;
                                if(CoveredFeatures(brush,vertices,reaction,hero)!=0) hides++;
                                heroes|=1<<hero;
                                flashes++;
                                if(IsFareOrScratch(h)) receipts++;
                                if(oldCover && (examples&(1<<hero))==0) {
                                    examples|=1<<hero;
                                    int saved=feedback;
                                    for(int level=0;level<3;level++) {
                                        feedback=level;
                                        yield return end;
                                        Shot("flash-face"+hero+"-"+level);
                                    }
                                    feedback=saved;
                                }
                            }
                        }
                    }
                    if(gap>=0) continue;
                    crowded++;
                    if(beat.Age<1) direct++;
                    if(gap< -16) deep++;
                    if(friend) crew++;
                    if(h.To>=0) against++;
                    if(shots<6 && (beat.Age<1 || gap< -5)) {
                        yield return end;
                        Shot("sight-moving"+shots++);
                        Debug.Log("FESTIVAL_WALK_TRACE run="+run+" tick="+game.Now+" gap="+gap+
                            " from="+h.From+" to="+h.To+" hero="+friend+" pose="+t.Step+
                            " at="+beat.Age+" zone="+(Street?Trip.Goal.ToString():"boss")+" aim="+aim+" hit="+point+
                            " target="+b.Chest+" size="+b.Size);
                    }
                }
                CheckThat(guard>0,"solo campaign terminates");
                if(run%3==0) yield return end;
            }
            Debug.Log("FESTIVAL_PATHS frames="+paths.frames+" faces="+paths.tests+" before="+directPaths.hidden+
                " after="+paths.hidden+" beforeTarget="+directPaths.targets+" target="+paths.targets+
                " beforeLead="+directPaths.attackers+" lead="+paths.attackers+" regressed="+extra+" improved="+better);
            CheckThat(paths.tests>90000 && better>0 && paths.hidden<directPaths.hidden &&
                paths.targets==0 && paths.attackers==0 && extra==0,"return without hiding a new face");
            Debug.Log("FESTIVAL_CREW_TWEEN frames="+between.frames+" faces="+between.tests+" hidden="+between.hidden+
                " lead="+between.attackers+" target="+between.targets+" watching="+between.atRest);
            Debug.Log("FESTIVAL_CREW_SIGHT frames="+views.frames+" faces="+views.tests+" onInk="+views.seen+
                " hidden="+views.hidden+" lead="+views.attackers+" target="+views.targets+" watching="+views.atRest+
                " byLead="+views.coverByStrike+" travel="+views.coveredWithTravel+
                " before="+views.previous+" priorTargets="+views.previousTargets+" regressions="+views.regressions);
            CheckThat(views.tests>200000 && views.seen>=views.tests*.99f,"face registration and alpha readback");
            CheckThat(views.hidden==0 && between.tests>160000 && between.seen>=between.tests*.99f &&
                between.hidden==0,"keep crew visible at contact and in the following 60 Hz frames");
            Debug.Log("FESTIVAL_SIGHT_FLASHES count="+flashes+" heroes="+heroes+" before="+original+
                " hidden="+hides+" fare="+receipts);
            CheckThat(flashes>5000 && receipts>100 && heroes==15 && hides==0,"moving hit expressions");
            CheckThat(samples>5000 && started>500 && stayed>250,"moving and standing solo coverage");
            Debug.Log("FESTIVAL_WALK_STATS matches="+matches+" samples="+samples+" first="+first+" crowded="+crowded+
                " direct="+direct+" deep="+deep+" crew="+crew+" against="+against+
                " steps="+started+" stayed="+stayed+" blocked="+blocked+" shifted="+adjusted+" furthest="+furthest);
        }

        UnityEngine.UI.Text sightObjective,sightVenue,guideSurface;

        int CheckStreetGoal()
        {
            CheckStripLabel(sightObjective,RoadGoal[(int)Trip.Goal]);
            int size=sightObjective.cachedTextGenerator.fontSizeUsedForBestFit;
            CheckThat(size>=19,"small goal "+Trip.Goal+" size "+size+" "+sightObjective.text);
            return size;
        }

        IEnumerator CheckSight()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; automatic=false; showHands=true; network=false; local=null;
            int frames=0,old=0,player=0,onRoad=0,goals=0,stage=0,images=0,worst=0;
            int initial=0,handoff=0,plain=0,quiet=0,sameLane=0,detail=0;
            var buckets=new int[(int)StreetGoal.Misfire+1];
            int spins=0,waiting=0,entered=0;
            bool wheel=false,cars=false,swap=false;
            int take=-1,briefs=0,rules=0,notices=0,grades=0;
            int smallest=999,spinningGoals=0,strikeGoals=0,finishGoals=0,surfaces=0;
            CheckThat(RoadGoal.Length==NightCatalog.Orders.Length,"one reminder per goal");
            for(int size=2;size<=4;size++) {
                var seats=size==2?new[]{0,1}:size==3?new[]{1,2,3}:new[]{0,1,2,3};
                me=size-1;
                var route=new NightRoutes((uint)(791+size));
                for(int run=0;run<36;run++) {
                    feedback=run%3;
                    uint seed=unchecked((uint)(11398+run*41+size)*2654435761u);
                    var match=run%6==0?new Match(seed,seats).WithTurns(true,run%6):
                        Match.ForNight(seed,seats,route.Next(),31).WithTurns(true,run%6,party:run%11==3,waiver:run%11==4);
                    game=match.State; nightMode=game.Night!=null;
                    Go(Page.Game);
                    int ticks=0;
                    displayAt=Clock+600;
                    while(game.Phase!=Phase.Result && ++ticks<90000) {
                        var t=game.Turn;
                        if(game.Picking) {
                            int bit=Street?1<<(int)Trip.Goal:0;
                            int rule=OnNight?0:1<<game.Rule;
                            int grade=Street?(HasBands && Trip.OnDuty?Trip.Standing?2:4:1):0;
                            int notice=!OnNight?0:Street?HasStunts && BoardingNext?2:1:Trip.PunchesLeft>0?4:8;
                            int floor=Street?1<<(int)StreetMap.Floor(Trip.Zone):0;
                            if(((bit&~briefs)|(rule&~rules)|(grade&~grades)|(notice&~notices)|(floor&~surfaces))!=0) {
                                displayAt=Clock+600; yield return end;
                                if(Street) {
                                    CheckStreetGoal();
                                    int badges=options.FindAll(o=>o.Id=="turnBands").Count;
                                    CheckThat(badges==(grade==2?1:0),"one link while the armband is active");
                                } else if(!OnNight) {
                                    CheckStripLabel(sightVenue,Roster.Rounds[game.Stage]+"   /   "+Roster.Streets[game.Stage]);
                                    CheckStripLabel(sightObjective,Shift.Names[t.Level]+"   ·   "+Roster.Rules[game.Rule]+(game.Frenzy?" 발동":""));
                                }
                                int sizeUsed=sightObjective.cachedTextGenerator.fontSizeUsedForBestFit;
                                smallest=Mathf.Min(sizeUsed,smallest);
                                bool work=options.Exists(o=>o.Id=="nightWork"),ride=options.Exists(o=>o.Id=="nightRide");
                                CheckThat(ride==(notice==2) && !(work && ride) && (notice!=8 || !work) &&
                                    (notice!=4 || work),"only relevant notices "+notice);
                                if((grade&~grades)!=0) Shot("badge-"+grade);
                                if((notice&~notices)!=0) Shot("notice-"+notice);
                                if((bit&~briefs)!=0) Shot("goal-"+Trip.Goal);
                                if((rule&~rules)!=0) Shot("quick-rule-"+game.Rule);
                                briefs|=bit; rules|=rule; grades|=grade; notices|=notice;
                                if((floor&~surfaces)!=0) {
                                    int tick=game.Now;
                                    Select("turnGuide"); yield return end;
                                    CheckSummaryRules();
                                    string tip=StreetTip(Trip.Goal);
                                    CheckStripLabel(guideSurface,RoadNote+"    ·    "+tip);
                                    if(Trip.Goal==StreetGoal.Balloons) CheckThat(tip.Contains("풍선"),"balloon reset");
                                    if(Trip.Goal==StreetGoal.Claw) CheckThat(tip.Contains("집게"),"claw movement");
                                    if(Trip.Goal==StreetGoal.Flip) CheckThat(tip.Contains("세 판"),"flip goal");
                                    Shot("floor-rule-"+StreetMap.Floor(Trip.Zone));
                                    Select("turnGuide"); yield return end;
                                    CheckThat(!turnGuide && game.Now==tick && game.Picking,"read the floor without picking");
                                    CheckStreetGoal();
                                    surfaces|=floor;
                                }
                            }
                        }
                        if(game.Picking) for(int i=0;i<size;i++)
                            CheckThat(match.Stamp(i,t.Id,5+(i+t.Id)%4),"stamp sight");
                        match.Tick();
                        if(InFight && Street && game.Turn.Step==TurnStep.Spinning &&
                            (spinningGoals&(1<<(int)Trip.Goal))==0) {
                            sightObjective=null;
                            displayAt=Clock+600; yield return end;
                            smallest=Mathf.Min(smallest,CheckStreetGoal());
                            if(Trip.Goal==StreetGoal.Waves || Trip.Goal==StreetGoal.Drums) Shot("goal-spin-"+Trip.Goal);
                            spinningGoals|=1<<(int)Trip.Goal;
                        }
                        if((!InFight && !Replay) || game.Picking || game.Hits.Count==0) continue;
                        var beat=new HitBeat(game,game.Now);
                        // A single blow can win the street. Its live contact
                        // is already in Phase.Replay two ticks after the roll.
                        if(Street && beat.Age==0 && beat.Caption) {
                            int bit=1<<(int)Trip.Goal;
                            if(((Replay?finishGoals:strikeGoals)&bit)==0) {
                                sightObjective=null;
                                displayAt=Clock+600; yield return end;
                                smallest=Mathf.Min(smallest,CheckStreetGoal());
                                if(Replay) {
                                    if(Trip.Goal==StreetGoal.Bell) Shot("goal-finish-Bell");
                                    finishGoals|=bit;
                                } else {
                                    if(Trip.Goal==StreetGoal.Waves || Trip.Goal==StreetGoal.Drums) Shot("goal-hit-"+Trip.Goal);
                                    strikeGoals|=bit;
                                }
                            }
                        }
                        if(t.Step==TurnStep.Spinning && t.Number>1 && t.At==game.Now) {
                            CheckThat(!beat.Caption && !beat.Receipt && beat.VisibleCount==game.Hits.Count &&
                                beat.Team==game.Team && beat.Enemy==game.Enemy,"spinner clears ink but keeps receipts");
                            spins++;
                            if(!wheel && size==4 && OnNight && !Street) {
                                displayAt=Clock+600;
                                yield return end;
                                CheckThat(headlineShown==null && numberRect.width==0,"one spinner, no prior hit");
                                Shot("sight-wheel"); wheel=true;
                            }
                        }
                        if(Street && Trip.Refill && feedback==0 && beat.Landed && !Replay &&
                            Trip.Pack.LastEntry==beat.Hit.At && beat.Age<=StreetHandoff) {
                            StageCast(beat,game.Now,game.TargetAt-game.PhaseTicks);
                            bool arrived=beat.Age>=StreetHandoff;
                            for(int i=0;i<Trip.Units;i++) {
                                bool visible=(visibleUnits&(1<<i))!=0;
                                if(Trip.Pack.Down[i]==beat.Hit.At)
                                    CheckThat(visible!=arrived,"visible until replacement");
                                if(Trip.Pack.Joined[i]!=beat.Hit.At) continue;
                                CheckThat(visible==arrived,"only one occupant in the lane");
                                if(arrived) entered++; else waiting++;
                            }
                            if(!swap && take<0 && beat.Age==0 && beat.Hit.Partner>=0 && Trip.Goal==StreetGoal.Tail) {
                                take=beat.Hit.At;
                                displayAt=Clock+600; yield return end;
                                Shot("sight-out");
                            } else if(take==beat.Hit.At && arrived && !swap) {
                                displayAt=Clock+600; yield return end;
                                Shot("sight-in"); swap=true;
                            }
                        }
                        if(!cars && Street && Trip.Goal==StreetGoal.Cars && beat.Age==5 && beat.Hit.To<0 &&
                            !beat.Finisher && feedback==2 && Trip.Pack.Down[Trip.Pack.Trail[beat.Index].To]==beat.Hit.At) {
                            displayAt=Clock+600; yield return end;
                            Shot("sight-cars"); cars=true;
                        }
                        if(!beat.Damaging || !beat.Landed || beat.Motion>=4 || beat.Hit.Cause==Technique.Overtime) continue;
                        var h=beat.Hit;
                        visibleTurn=new TurnReadout(game,beat);
                        float wind=game.Between?200:Replay?0:game.TargetAt-game.PhaseTicks;
                        StageCast(beat,game.Now,wind);
                        var a=Body(h.From); var b=Body(h.To);
                        var push=h.From==h.To?h.Partner>=0?(b.Chest-Body(h.Partner).Chest).normalized:
                            new Vector2(b.Left?1:-1,0):(b.Chest-a.Chest).normalized;
                        if(OnNight && IsFareOrScratch(h)) push=Vector2.up;
                        var point=StrikePoint(beat,push);
                        if(Street) TumbleToys(beat,game.Now);
                        float before=BystanderMargin(beat,point,out bool friend);
                        if(Street) { goals|=1<<(int)Trip.Goal; stage|=1<<Trip.Zone; }
                        frames++;
                        if(beat.Age<1) initial++;
                        if(before>=0) continue;
                        old++;
                        if(Street) buckets[(int)Trip.Goal]++;
                        if(Street && h.To<0 && Trip.Refill && Trip.Pack.LastEntry==h.At && Trip.Pack.Down[contactUnit]==h.At)
                            handoff++;
                        if(feedback==0) quiet++;
                        if(beat.Age<1) plain++;
                        if(before< -16 && beat.Age<1) sameLane++;
                        if(before< -16 && detail++<5)
                            Debug.Log("FESTIVAL_SIGHT_TRACE "+(Street?Trip.Goal.ToString():"boss")+" fb="+feedback+
                                " end="+beat.Finisher+" crew="+friend+" from="+h.From+" to="+h.To+" at="+beat.Age+" gap="+before);
                        if(friend) player++;
                        if(Street) onRoad++;
                        if(before< -16) worst++;
                        if(images<4 && before< -6 && beat.Age>0 && (int)beat.Age%2==1) {
                            displayAt=Clock+600;
                            yield return end;
                            Shot("sight"+images);
                            Debug.Log("FESTIVAL_SIGHT_FRAME "+images+" "+(Street?Trip.Goal.ToString():"boss")+
                                " run="+run+" tick="+game.Now+" from="+h.From+" to="+h.To+" gap="+before);
                            images++;
                        }
                    }
                    CheckThat(game.Phase==Phase.Result,"finish sight "+run);
                    if((run&3)==3) yield return end;
                }
            }
            int goalCount=NightCatalog.Bits(briefs),ruleCount=NightCatalog.Bits(rules);
            Debug.Log("FESTIVAL_OBJECTIVES goals="+goalCount+" quick="+ruleCount+" notices="+notices+" grades="+grades+" min="+smallest);
            CheckThat(goalCount==RoadGoal.Length-1 && ruleCount==Roster.Rules.Length && grades==7 && notices==15 && smallest>=19,
                "mission and notice coverage");
            Debug.Log("FESTIVAL_STEADY_GOALS pick="+goalCount+" spin="+NightCatalog.Bits(spinningGoals)+
                " strike="+NightCatalog.Bits(strikeGoals|finishGoals)+" floors="+NightCatalog.Bits(surfaces)+" min="+smallest+
                " live="+NightCatalog.Bits(strikeGoals)+" final="+NightCatalog.Bits(finishGoals)+" finalOnly="+(finishGoals&~strikeGoals));
            CheckThat(spinningGoals==briefs && finishGoals==briefs && NightCatalog.Bits(strikeGoals)>=20 &&
                NightCatalog.Bits(surfaces)==NightCatalog.Footing.Length,
                "same street goals through the draw and impact, all surfaces in F2");
            CheckThat(frames>10000 && NightCatalog.Bits(stage)==30,"sight coverage "+frames);
            Debug.Log("FESTIVAL_SIGHT_STATS early="+initial+" touch="+plain+" deep="+sameLane+" swap="+handoff+
                " low="+quiet+" goals="+string.Join(",",buckets));
            Debug.Log("FESTIVAL_LANES_OK spins="+spins+" waiting="+waiting+" entered="+entered+" shots="+wheel+"/"+swap+"/"+cars);
            CheckThat(spins>1000 && waiting>0 && entered>0 && plain==0 && handoff==0 && worst==0,
                "quiet handoff and impact space");
            yield return CheckMovingSight();
            yield return CheckArenaNumbers();
            Debug.Log("FESTIVAL_SIGHT_OK games=108 contacts="+frames+" covered="+old+" crew="+player+" streets="+onRoad+
                " deep="+worst+" maps="+NightCatalog.Bits(stage)+" goals="+NightCatalog.Bits(goals)+" images="+images);
        }
    }
}
#endif
