#if FESTIVAL_PROBE
using System;
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The collection still lists rarity. Keep live event captions about
        // the action that is about to play, even in the full battle layout.
        void CheckEventCaption(string message,string extraRate=null)
        {
            VisibleLines(message);
            foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                if(!label.isActiveAndEnabled || label.color.a<.5f) continue;
                var line=label.text;
                CheckThat(!line.StartsWith("매 턴 ") && !line.StartsWith("이 손님을 만났을 때") &&
                    !line.StartsWith("탈 전체 ") && !line.Contains("억 분의 1") &&
                    !line.Contains("1,000만 분의 1") && line!=extraRate,"live event odds "+line);
            }
        }

        // Leave each section through its own first reel. Its last tab is
        // remembered, so a shortcut on another shelf may no longer exist.
        IEnumerator LeaveScreening(bool whole)
        {
            var end=new WaitForEndOfFrame();
            if(!whole) {
                Select("turnFilmBack"); yield return end;
                yield break;
            }
            Select(SceneRack.Get(SceneRack.Groups[CurrentReel.Section][0]).Id); yield return end;
            Select("turnFilmGroup0"); yield return end;
            Select("turnFilmRare"); yield return end;
            CheckThat(reel==Reel.Rare && options[0].Id=="turnFilmPick0","returned to first ticket");
        }

        IEnumerator CheckFilmMenu()
        {
            var end=new WaitForEndOfFrame();
            for(int i=0;i<SceneRack.Groups.Length;i++) {
                CheckThat(SectionKey(k=>k==(i%2==0?KeyCode.Alpha1:KeyCode.Keypad1)+i),"shelf key "+i);
                yield return end;
                CheckThat(CurrentReel.Section==i && options.Exists(x=>x.Id=="turnFilmLuck"),"shelf "+i);
                foreach(var group in SceneRack.Groups[i]) {
                    var row=SceneRack.Get(group);
                    Select(row.Id); yield return end;
                    CheckThat(row==CurrentReel && options.Exists(c=>c.Id=="turnFilmPick"+(row.Start+row.PerPage*district)),
                        "first ticket of section "+row.Title);
                }
                Shot("shelf"+i);
            }
            Select("turnFilmArea5"); yield return end;
            Select("turnFilmGroup1"); yield return end;
            Select("turnFilmGroup4"); yield return end;
            CheckThat(tuneList && district==5,"saved page of last tab in a section");
            Select("turnFilmRibbons"); yield return end;
            Select("turnFilmArea4"); yield return end;
            Select("turnFilmGroup1"); yield return end;
            Select("turnFilmGroup4"); yield return end;
            CheckThat(ribbonList && district==4,"ribbon page survives section change");
            Select("turnFilmLuck"); yield return end;
            int first=sample.Index;
            CheckThat(randomScreening && Trip.IsRehearsal && !Trip.Scored && game.Picking &&
                scenes.Remaining==TurnSample.Total-1,"first random showing");
            int guard=620;
            Select("turnSlam");
            while(!SampleFinished && --guard>0) local.Tick();
            yield return end;
            CheckThat(guard>0 && SampleFinished && Notes.Shifts==0,"random showing finished");
            Shot("randomEnd");
            Select("turnFilmNext"); yield return end;
            int next=sample.Index;
            CheckThat(next!=first && scenes.Remaining==TurnSample.Total-2 && game.Picking,"second random showing");
            Select("turnFilmList"); yield return end;
            CheckThat(!randomScreening && CurrentReel==SceneRack.Get(SceneRack.At(next)) &&
                options[CurrentReel.Focus(next)].Id=="turnFilmPick"+next,"back to last random scene "+next);
            Select("turnFilmGroup0"); yield return end;
            Select("turnFilmRare"); yield return end;
            CheckThat(reel==Reel.Rare && options[0].Id=="turnFilmPick0","first catalogue section");
            Debug.Log("FESTIVAL_RACK_OK groups="+SceneRack.Groups.Length+" reels="+System.Enum.GetValues(typeof(Reel)).Length+" shuffle=2 deck="+TurnSample.Total);
        }

        static void StepPractice(PracticeRound p)
        {
            if(p.State.Picking) p.Stamp(p.State.Turn.Id,5+p.State.Turn.Number%4);
            p.Tick();
        }

        // Locate naturally dealt demonstrations, never edit a ticket, an
        // outcome, combat data, a save or the shipping random generator.
        static uint[] FindFirstStubs()
        {
            var seeds=new uint[13];
            int found=0;
            for(uint seed=1;seed<100000 && found<12;seed++) {
                var probe=new PracticeRound(seed,1,new NightRoutes(17).Next(),1,true);
                while(probe.State.Turn.Stub==0) StepPractice(probe);
                int ticket=probe.State.Turn.Stub;
                if(ticket>12 || seeds[ticket]!=0) continue;
                seeds[ticket]=seed;
                found++;
            }
            if(found!=12) throw new InvalidOperationException("missing real ticket");
            return seeds;
        }

        // Compare pixels in the scenery above the combatants, discarding
        // letterboxing. The same hand is still waiting in both pictures.
        int SceneryDelta(string before,string after)
        {
            var image=new Texture2D(2,2,TextureFormat.RGB24,false);
            try {
                Color32[] Photo(string title)
                {
                    string file=System.IO.Path.Combine(folder,kind+"-"+title+".png");
                    CheckThat(image.LoadImage(System.IO.File.ReadAllBytes(file)) &&
                        image.width==Screen.width && image.height==Screen.height,"park capture "+title);
                    return image.GetPixels32();
                }
                var a=Photo(before);
                var b=Photo(after);
                int count=0;
                for(int y=133;y<=278;y+=3) {
                    int row=(image.height/2+Mathf.RoundToInt((450-y)*ui.Scale))*image.width;
                    for(int x=39;x<=1561;x+=4) {
                        int p=row+image.width/2+Mathf.RoundToInt((x-800)*ui.Scale);
                        if(Math.Abs(a[p].r-b[p].r)+Math.Abs(a[p].g-b[p].g)+Math.Abs(a[p].b-b[p].b)>28)
                            count++;
                    }
                }
                return count;
            } finally { Destroy(image); }
        }

        IEnumerator CheckTurns()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            selected=2; feedback=2;
            Shot("home");
            CheckThat(!options.Exists(c=>c.Id=="shiftMenu"),"no manual difficulty on title");
            Activate("shiftMenu"); yield return end;
            CheckThat(!shiftOpen && page==Page.Home,"legacy difficulty shortcut retired");
            Select("turnFilm"); yield return end;
            Select("turnFilmBack"); yield return end;
            CheckThat(page==Page.Home,"title to cinema and back");
            Select("settings"); yield return end;
            Shot("settings");
            Select("keyEdit"); yield return end;
            CheckThat(ControlName(FightKeys.Dodge)=="점프" && ControlName(FightKeys.Dash)=="돌진","turn remap names");
            Shot("turnkeys");
            Select("keyDiscard"); yield return end;
            Select("pause"); yield return end;
            Practice(188);
            yield return end;
            CheckThat(game.Turn!=null && !OnNight,"quick turns");
            yield return end;
            Select("skip"); yield return end;
            for(int i=0;i<65;i++) local.Tick();
            CheckThat(game.Picking && game.Turn.Ready==3 && !game.Turn.Chosen(me) && game.Hits.Count==0,"solo hold");
            yield return end;
            Shot("quick");
            for(int i=1;i<=3;i++) {
                Select("turnPace"); yield return end;
                CheckThat(soloSpeed==i%3 && TurnPace.Rate(game,soloSpeed)==1 && game.Picking && !automatic,"solo pace keeps hand");
                if(i==1) Shot("pace");
            }
            Select("turnRecord"); yield return end;
            CheckThat(ShowingHistory && !PaceKeys(k=>k==KeyCode.Plus),"quick history");
            Select("turnRecord"); yield return end;
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && !PaceKeys(k=>k==KeyCode.Equals),"quick rules");
            Select("turnGuide"); yield return end;
            Select("turnHop"); yield return end;
            CheckThat(game.Turn.Picks[me]==6 && !StampTurn(7),"one turn stamp");
            int until=9000;
            while(!game.Picking || game.Turn.Id==1) {
                if(--until<=0 || game.Phase==Phase.Result) break;
                StepPractice(local);
                if(game.Latest!=null && game.Now==game.Latest.At+5) yield return end;
            }
            yield return end;
            CheckThat(game.Picking && game.Turn.Id==2 && game.Turn.Hits[me+1]>0,"results survive between turns");
            Shot("second");
            int beforePick=game.Turn.Ready;
            Select("turnRecap"); yield return end;
            CheckThat(turnJournal.Pinned && turnJournal.Count>=5 && turnJournal.Count==turnJournal.Known &&
                game.Picking && game.Turn.Ready==beforePick,"opening turn details did not choose a pose");
            CheckThat(options.Exists(c=>c.Id=="turnSheetBody" && !c.Active && c.Bounds.yMax<=590) &&
                options.Exists(c=>c.Id=="turnSheetTitle" && !c.Active),"paper consumes empty-space clicks");
            Shot("turnDetails");
            yield return CheckPictureNavigation("quick");
            CheckThat(ClickOption(new Vector2(14,506)) && ClickOption(new Vector2(1585,310)) &&
                PinnedReview && game.Turn.Ready==beforePick,"empty margins consume attack clicks");
            Select("turnAuto");
            float holdUntil=Clock+.65f;
            while(Clock<holdUntil) yield return end;
            CheckThat(PinnedReview && automatic && !game.Turn.Chosen(me),"no auto stamp over pinned ledger");
            Shot("turnReadAuto");
            Select("turnRecap"); yield return end;
            CheckThat(!turnJournal.Pinned && !options.Exists(c=>c.Id=="turnSheetBody") &&
                ClickOption(new Vector2(14,506)) && !game.Turn.Chosen(me),"release turn details without a floor pick");
            float deadline=Clock+3;
            while(!game.Turn.Chosen(me) && Clock<deadline) yield return end;
            CheckThat(automatic && game.Turn.Chosen(me),"autopick");
            Select("turnAuto"); yield return end;
            while(game.Phase!=Phase.Result && game.Now<11000) StepPractice(local);
            yield return end;
            CheckThat(!automatic && game.Phase==Phase.Result && game.Moments.Count>0,"quick final");
            Shot("quickend");
            yield return end;
            CheckThat(game.Turn.CutCount>=2,"naturally rolled punchlines");
            Select("turnCut"); yield return end;
            int first=game.Now;
            CheckThat(ComicOpen && comicIndex==0,"quick strip");
            comicAt=Clock-2; yield return end;
            Shot("strip");
            Select("turnCutNext"); yield return end;
            CheckThat(comicIndex==1,"next strip");
            Select("turnCutPick0"); yield return end;
            for(int i=1;i<=3;i++) {
                Select("turnCutEnd"); yield return end;
                CheckThat(endingGag==i && comicIndex==0,"strip reaction");
            }
            Select("turnCutAgain"); yield return end;
            CheckThat(Clock-comicAt<1 && endingGag==3,"replay reaction");
            comicAt=Clock-2; yield return end;
            Shot("smug");
            Select("turnCutSave"); yield return end;
            var printedComic=new Texture2D(2,2,TextureFormat.RGB24,false);
            try {
                CheckThat(!string.IsNullOrEmpty(comicFile) && printedComic.LoadImage(
                    System.IO.File.ReadAllBytes(System.IO.Path.Combine(PrintDirectory,comicFile))) &&
                    printedComic.width==1600 && printedComic.height==900,"PNG print");
            } finally { Destroy(printedComic); }
            Select("turnCutBack"); yield return end;
            CheckThat(!ComicOpen && game.Now==first && options.Exists(o=>o.Id=="again"),"close restored scoreboard");
            CheckThat(RareChance(1)=="6.5%" && RareChance(10)=="48.9%" && RareChance(1,false)=="6%" && RareChance(500)==">99.9%","fixed draw chances");
            int draws=game.Turn.Draws;
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && options.Count==3 && options[0].Id=="turnGuide" &&
                options[1].Id=="turnBlack" && options[2].Id=="turnGold","quick summary opens");
            Shot("quickreceipt");
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && game.Turn.Draws==draws && options.Exists(o=>o.Id=="again"),"quick summary closed");

            nightMode=true;
            var seeds=FindFirstStubs();
            for(int stub=1;stub<=12;stub++) {
                trialZone=(stub+3)%5;
                Practice(seeds[stub]);
                yield return end;
                if(stub==1) {
                    float limit=Clock+8;
                    while(prediction.Battles==0 && Clock<limit) yield return end;
                    Shot("before");
                    Select("turnGuide"); yield return end;
                    Shot("rules");
                    Select("turnBlack"); yield return end;
                    CheckThat(blackGuide && turnGuide,"black list");
                    Shot("black-rules");
                    Select("turnGold"); yield return end;
                    CheckThat(goldGuide && !blackGuide && turnGuide && game.Turn.Gold,"gold list");
                    Shot("gold-rules");
                    Select("turnGold"); yield return end;
                    Select("turnGuide"); yield return end;
                }
                Select("skip");
                for(int k=0;k<10;k++) local.Tick();
                yield return end;
                CheckThat(game.Turn.Ready==3 && game.Picking && game.Night.Valid(game),"waiting "+stub);
                if(stub==1 || stub==3 || stub==5) Shot("pick"+stub);
                int verb=5+(stub-1)%4;
                if(stub==1 || stub==2) {
                    // Click in the arena with the default binding and after
                    // swapping the primary mouse button to the jump card.
                    string original=keys.Serialize();
                    if(stub==2) CheckThat(keys.Assign(FightKeys.Dodge,KeyCode.Mouse0,true),"remap left click");
                    ReadFightControls(k=>k==KeyCode.Mouse0,k=>false);
                    CheckThat(keys.Load(original),"restore mouse action");
                } else Select(TurnButtons[verb-5]);
                CheckThat(game.Turn.Picks[me]==verb,"keyboard or click");
                while(game.Turn.Step!=TurnStep.Showing) local.Tick();
                CheckThat(game.Turn.Stub==stub && Trip.Valid(game),"genuine rare "+stub);
                for(int i=0;i<13;i++) local.Tick();
                yield return end;
                Shot("rare"+stub);
                while(game.Turn.Step==TurnStep.Showing) local.Tick();
                while(InFight && game.Hits.Count==0) local.Tick();
                for(int i=0;i<5;i++) local.Tick();
                yield return end;
                if(stub<7) Shot("contact"+stub);
                if(stub==7) {
                    Select("turnGuide"); yield return end;
                    Shot("log");
                    Select("turnGuide"); yield return end;
                }
            }
            int[] inspect={0,9,13,16,23,27};
            for(int area=0;area<6;area++) for(int side=0;side<=1;side++) {
                trialZone=inspect[area];
                uint seed=1;
                for(;seed<=150;seed++) {
                    var probe=PracticeRound.RegularStreet(seed,me,trialZone,Notes.Shelf);
                    while(probe.State.Turn.Stub==0) StepPractice(probe);
                    int ticket=probe.State.Turn.Stub;
                    if(TurnTable.Kind(ticket)==Surprise.Ride && TurnTable.GoodRide(ticket)==(side==0)) break;
                }
                CheckThat(seed<=150,"ride seed "+area);
                Practice(seed); yield return end;
                Select("skip");
                for(int k=0;k<12;k++) local.Tick();
                yield return end;
                if(side==0) {
                    Shot("tray"+area);
                    int heldAt=game.Now, tickets=game.Turn.Draws;
                    float scenery=rideTime,latest=Clock+4;
                    while(rideTime<scenery+.56f && Clock<latest) {
                        local.Tick();
                        yield return end;
                    }
                    CheckThat(rideTime>=scenery+.56f && game.Now==heldAt && game.Picking &&
                        game.Turn.Draws==tickets && game.Turn.Ready==3,"scenery without rolling "+area);
                    Shot("park"+area);
                    int changes=SceneryDelta("tray"+area,"park"+area);
                    CheckThat(changes>24,"moving park "+area+" pixels="+changes);
                    Debug.Log("FESTIVAL_DISTRICT_MOTION "+area+" changed="+changes);
                    if(area==1) {
                        feedback=0; yield return end;
                        Shot("still0");
                        float fixedAt=Clock;
                        while(Clock<fixedAt+.41f) yield return end;
                        Shot("still1");
                        int changesOff=SceneryDelta("still0","still1");
                        CheckThat(changesOff<10,"disabled scenery "+changesOff);
                        feedback=2; yield return end;
                    }
                }
                while(game.Turn.Stub==0) StepPractice(local);
                for(int k=0;k<11;k++) local.Tick();
                yield return end;
                CheckThat(Trip.Valid(game) && game.Turn.Kind==Surprise.Ride && TurnTable.GoodRide(game.Turn.Stub)==(side==0),
                    "ride outcome "+area+" "+side);
                Shot("ride"+area+"-"+side);
                while(game.Between) local.Tick();
                for(int k=0;k<5;k++) local.Tick();
                yield return end;
                if(side==0) Shot("field"+area);
            }
            CheckThat(Notes.Shifts==0,"rehearsal archive");
            Debug.Log("FESTIVAL_LIVING_PARK_OK districts=6 frozenHands=6");
            game=null; local=null;
            Go(Page.NightHome); yield return end;
            Shot("departure");
            Select("turnFilm"); yield return end;
            Shot("cinema");
            yield return CheckMenuScenes();
            yield return CheckMasks(true);
            yield return CheckRibbons(true);
            yield return CheckTransfers(true);
            yield return CheckTandems(true);
            yield return CheckBonuses(true);
            yield return CheckRescues(true);
            yield return CheckDrinks(true);
            yield return CheckCharms(true);
            yield return CheckDodges(true);
            yield return CheckKicks(true);
            yield return CheckTunes(true);
            int floors=0;
            int checkedStrips=0,tapeHits=0,tapeClips=0,visits=0,habitHits=0,habitClips=0;
            int rides=0,gear=0,broadcasts=0,parcels=0,horns=0,passed=0,bends=0,agreements=0,stamped=0;
            CheckThat(RoadLines.Length==2*NightRoad.Vehicles.Length,"road stories");
            for(int index=0;index<TurnSample.MenuStart;index++) {
                int section=SceneRack.Get(SceneRack.At(index)).Section;
                if(section!=CurrentReel.Section) {
                    Select("turnFilmGroup"+section); yield return end;
                    CheckThat(CurrentReel.Section==section,"choose reel group "+index);
                }
                int habit=index-TurnSample.HabitStart,visit=habit>=0?-1:index-TurnSample.VisitorStart;
                if(habit==0) { Select("turnFilmHabits"); yield return end; }
                if(habit>=0 && habit%4==0) {
                    Select("turnFilmArea"+habit/4); yield return end;
                    CheckThat(habitList && district==habit/4 && options[6].Id=="turnFilmPick"+index,"habit pages "+habit);
                    Shot("habitPage"+district);
                }
                if(visit==0) {
                    Select("turnFilmVisitors"); yield return end;
                    silent=false; effectsLevel=7;
                }
                if(visit>=0 && visit%4==0) {
                    Select("turnFilmArea"+visit/4); yield return end;
                    CheckThat(visitorList && district==visit/4 && options[6].Id=="turnFilmPick"+index,"visitor pages "+visit);
                    Shot("guestPage"+district);
                }
                int tape=habit>=0 || visit>=0?-1:index-TurnSample.TapeStart;
                if(tape==0) { Select("turnFilmTape"); yield return end; }
                if(tape>=0 && tape%10==0) {
                    Select("turnFilmArea"+tape/10); yield return end;
                    CheckThat(tapeList && district==tape/10 && options[4].Id=="turnFilmPick"+index,"tape pages "+tape);
                    Shot("tapePage"+district);
                }
                if(index==TurnSample.BandStart) { Select("turnFilmBands"); yield return end; Shot("bands"); }
                int signed=index-TurnSample.ClauseStart;
                int road=index-TurnSample.RoadStart;
                if(signed==0) { Select("turnFilmClauses"); yield return end; Shot("agreements"); }
                if(road==0) {
                    Select("turnFilmRoads"); yield return end;
                    // Count actual Play() calls even on slow ticks. A held windup
                    // frame may be rendered multiple times without a second horn.
                    silent=false; effectsLevel=7;
                    cueCounts=new int[tones.Length];
                }
                bool horn=false;
                if(signed<0 && road>=0 && road%15==0) {
                    Select("turnFilmArea"+road/15); yield return end; Shot("garage"+road/15);
                }
                bool takeRoad=road>=0 && (road<3 || road%9==5 || road==86 || road==75 || road==89);
                int parcel=index-TurnSample.CarryStart;
                if(parcel==0) { Select("turnFilmCases"); yield return end; }
                if(road<0 && parcel>=0 && parcel%5==0) {
                    Select("turnFilmArea"+parcel/5); yield return end; Shot("depot"+parcel/5);
                }
                int episode=index-TurnSample.SignalStart;
                if(episode==0) { Select("turnFilmSignals"); yield return end; Shot("broadcast"); }
                int mix=index-TurnSample.MixStart;
                if(mix==0) { Select("turnFilmMix"); yield return end; }
                if(mix>=0 && episode<0 && mix%16==0) {
                    Select("turnFilmArea"+mix/16); yield return end;
                    Shot("mix"+mix/16);
                }
                if(index==TurnSample.Count) { Select("turnFilmStunts"); yield return end; }
                if(mix<0 && index>=TurnSample.Count && (index-TurnSample.Count)%4==0) {
                    int districtId=(index-TurnSample.Count)/4;
                    Select("turnFilmArea"+districtId); yield return end;
                    Shot("boarding"+districtId);
                }
                if(index==TurnTable.Rare) { Select("turnFilmRides"); yield return end; }
                if(index==TurnSample.BlackStart) { Select("turnFilmBlack"); yield return end; Shot("black"); }
                if(index==TurnSample.GoldStart) { Select("turnFilmGold"); yield return end; Shot("gold"); }
                if(index>=TurnTable.Rare && index<TurnSample.BlackStart && index%10==TurnTable.Rare%10) {
                    int zone=(index-TurnTable.Rare)/10;
                    Select("turnFilmArea"+zone); yield return end;
                    Shot("aisle"+zone);
                }
                Select("turnFilmPick"+index); yield return end;
                CheckThat(sample!=null && !SampleFinished && Trip.IsRehearsal && Trip.Boss==TurnSample.Boss(index) && Trip.Valid(game) &&
                    game.Picking && !studyOdds,"scene ready "+index);
                if(index==1 || index==4 || index==8) Shot("start"+index);
                for(int j=0;j<game.Count;j++) {
                    var hero=cast[j];
                    for(int enemy=0;!Trip.Boss && enemy<Trip.Units;enemy++) {
                        if((visibleUnits&(1<<enemy))==0) continue;
                        var other=cast[BossSlot+enemy];
                        Vector2 d=hero.Chest-other.Chest;
                        CheckThat(Mathf.Abs(d.x)>=.38f*(hero.Size+other.Size) ||
                            Mathf.Abs(d.y)>=.36f*(hero.Size+other.Size),"crowded scene "+index+" seat "+j+" unit "+enemy+" delta "+d);
                        if(Trip.Goal==StreetGoal.Waves) {
                            StreetMap.Position(Trip,enemy,out int center,out _);
                            CheckThat(Mathf.Abs(hero.Ground.x-center)-33>=.38f*(hero.Size+other.Size),
                                "wave path "+index+" seat "+j+" unit "+enemy);
                        }
                    }
                }
                if(index==TurnSample.TapeStart+17) Shot("tapeWave");
                if(index==6 || index==12) feedback=0;
                if(index==7 || index==13) feedback=2;
                if(sample.Road) feedback=road==6?0:road==7?1:2;
                if(sample.Clause) {
                    feedback=signed==1?0:signed==2?1:2;
                    CheckThat(!Trip.Waiver && Trip.Clauses && !Trip.Scored,"real signed scene");
                    if(signed==0) {
                        Select("turnGuide"); yield return end;
                        CheckThat(turnGuide && !clauseGuide,"real odds");
                        Shot("realOdds");
                        Select("turnClauses"); yield return end;
                        CheckThat(clauseGuide,"all fine print");
                        Shot("finePrint");
                        Select("turnClauses"); yield return end;
                        Select("turnGuide"); yield return end;
                    }
                }
                int began=game.Now,lastSeal=-1;
                CheckThat(!options.Exists(c=>c.Id=="turnPace") && !PaceKeys(k=>k==KeyCode.KeypadPlus),"demonstrations keep their timing");
                Select(TurnButtons[index%4]);
                int cap=600;
                while(!SampleFinished && --cap>0) {
                    local.Tick();
                    int floor=(int)StreetMap.Floor(Trip.Zone);
                    if(feedback==2 && game.Turn.Step==TurnStep.Acting && game.Latest!=null &&
                        game.Latest.Delta<0 && game.Now-game.Latest.At==6 && (floors&(1<<floor))==0) {
                        yield return end;
                        Shot("floor"+floor);
                        floors|=1<<floor;
                    }
                    if(sample.Visitor && game.Turn.Step==TurnStep.Showing) {
                        int age=game.Now-game.Turn.At;
                        if(age==1 || age==9 || age==40) yield return end;
                        if(age==40) {
                            CheckThat(game.Turn.Stub==VisitorTicket.First+visit && Trip.Valid(game) &&
                                game.Turn.Star==sample.Employee && !Trip.Scored,"natural visitor "+visit);
                            int card=game.Turn.Stub;
                            CheckEventCaption("이번 턴만 적용",
                                VisitorTicket.Visitors[VisitorTicket.Guest(card)]+"   "+VisitorTicket.Rate(card));
                            VisibleLines(VisitorTicket.Rules[visit]);
                            if(visit==16) {
                                string order=Shorten(NameOf(game.Turn.Order[0]),6);
                                for(int seat=1;seat<game.Count;seat++) order+="  →  "+Shorten(NameOf(game.Turn.Order[seat]),6);
                                VisibleLines(order);
                            }
                            if(visit%4==0 || visit==15 || visit==23) Shot("guest"+visit);
                            visits++;
                        }
                    }
                    if(sample.Habit && Trip.Repeating(game) && game.Now-game.Latest.At==14) {
                        yield return end;
                        CheckThat(Trip.Valid(game) && Trip.Kits[sample.Employee].Habit.Mark(Trip.Leg)==0 && !game.Healing,
                            "pending habit "+habit);
                        if(habit==11) Shot("habitWind");
                    }
                    if(sample.Habit && sample.HabitHit!=null && game.Now-sample.HabitHit.At==5) {
                        yield return end;
                        CheckThat(Trip.Valid(game) && Trip.Kits[sample.Employee].Habit.Matches(sample.HabitHit) &&
                            sample.HabitHit.Source==NightHabit.Start+1+habit,"habit contact "+habit);
                        habitHits++;
                        if(habit==0 || habit==2 || habit==11 || habit==17 || habit==23) Shot("habitHit"+habit);
                    }
                    if(sample.Tape && sample.TapeHit!=null && game.Now-sample.TapeHit.At==5) {
                        yield return end;
                        var item=sample.TapeHit;
                        CheckThat(item.From==sample.Employee && NightTape.Clip(NightTape.Id(item.Tape),TapeResult(item))==tape,
                            "spliced contact "+tape);
                        tapeHits++;
                        if(tape==8 || tape==11 || tape==19 || tape==26 || tape==38) Shot("tapeShow"+tape);
                    }
                    if(sample.Mix && Trip.Mixing(game) && sample.Employee==Trip.MixBy) {
                        int age=game.Now-Trip.MixAt;
                        if(age==7) yield return end;
                        if(age==14) {
                            yield return end;
                            CheckThat(lastBoot==game.Roll && Trip.Valid(game),"gear cue "+mix);
                            if(mix%16==0 || mix==3) Shot("assemble"+mix);
                            gear++;
                        }
                    }
                    if(sample.Mix && mix<4 && game.Latest!=null && game.Latest.Source==NightMix.Start+mix+1 &&
                        game.Now-game.Latest.At==6) {
                        yield return end;
                        Shot("shoe"+mix);
                    }
                    if(sample.Stunt && Trip.Mounted(game) && game.TargetAt-game.PhaseTicks==27) yield return end;
                    if(sample.Stunt && Trip.Mounted(game) && game.TargetAt-game.PhaseTicks==17) {
                        yield return end;
                        Shot("ride"+Trip.StuntId);
                        rides++;
                        CheckThat(Trip.StuntId==index-TurnSample.Count && lastBoarding==game.Roll,"boarding cue "+index);
                    }
                    if(index>=TurnSample.GoldStart && index<TurnSample.Count && game.Turn.Step==TurnStep.Showing) {
                        int age=game.Now-game.Turn.At;
                        if(age==56 || age==117 || age==136) {
                            if(age==117) feedback=0;
                            yield return end;
                            if(age==56 || age==117) CheckEventCaption("이번 경기 끝까지",GoldTicket.Rate);
                            Shot("gold"+index+"-"+age);
                            feedback=2;
                        }
                    }
                    if(sample.Road && Trip.Approaching) {
                        int ticks=game.TargetAt-game.PhaseTicks;
                        if(ticks==17) {
                            yield return end;
                            CheckThat(Trip.Valid(game) && !Trip.Crossing.HasEffect && lastHorn==game.Roll,"horn "+road);
                            horn=true;
                        }
                        if(ticks==8 && (takeRoad || road==6 || road==7)) {
                            yield return end;
                            Shot("horn"+road);
                        }
                    }
                    if(sample.Road && Trip.Crossing.Hit && game.Now-Trip.Crossing.At==6) {
                        yield return end;
                        var truck=Trip.Crossing;
                        CheckThat(Trip.Valid(game) && truck.HasEffect && Trip.Round==road%3 && Trip.Zone==road/3,"pass "+road);
                        if(takeRoad || road==6 || road==7) Shot("truck"+road);
                        CheckThat(horn && cueCounts[FirstRoadCue+floor]==1,"one horn per lane "+road);
                        for(int type=0;type<6;type++) {
                            int cue=FirstRoadCue+type;
                            horns+=cueCounts[cue];
                            cueCounts[cue]=0;
                        }
                        if(truck.Aim!=truck.To) bends++;
                        passed++;
                    }
                    if(sample.Parcel && Trip.InFlight(game)) {
                        int time=game.Now-Trip.CaseAt;
                        if(time==8) yield return end;
                        if(time==16) {
                            yield return end;
                            CheckThat(Trip.Valid(game) && Trip.CaseBy==sample.Employee &&
                                !Trip.Incoming.Opened && lastCase==game.Roll,"parcel sealed "+parcel);
                            if(parcel%5==0 || parcel==19 || parcel==24) Shot("sealed"+parcel);
                        }
                    }
                    if(sample.Parcel && Trip.Incoming.Opened && game.Now-Trip.Incoming.At==6) {
                        yield return end;
                        if(parcel%5==3 || parcel==19 || parcel==24) Shot("opened"+parcel);
                    }
                    if(sample.Clause) {
                        var t=game.Turn;
                        if(t.Step==TurnStep.Showing) {
                            int age=game.Now-t.At;
                            if(age==0 || age==29 || age==97) yield return end;
                            if(age==29 && signed==0) Shot("wax");
                            if(age==97) {
                                CheckThat(t.Kind==Surprise.Clause && t.Star==sample.Employee &&
                                    t.Stub==ClauseTicket.First+signed/2 && Trip.Valid(game),"clause casting "+signed);
                                CheckEventCaption(ClauseTicket.Rules[signed/2]);
                                agreements++;
                                Shot("clause"+signed);
                            }
                        }
                        if(t.Step==TurnStep.Acting && game.TargetAt-game.PhaseTicks==4 && game.Streak==0 && t.Position==0) {
                            yield return end;
                            Shot("raise"+signed);
                        }
                        if(game.Latest!=null && game.Latest.At>began && game.Latest.Order==0) {
                            int age=game.Now-game.Latest.At;
                            if(age==2 || age==6) yield return end;
                            if(age==6 && lastSeal!=game.Latest.Root) {
                                stamped++;
                                lastSeal=game.Latest.Root;
                                Shot("ink"+signed+"-"+lastSeal);
                            }
                        }
                    }
                    if(sample.Signal && game.Turn.Step==TurnStep.Acting && game.Actor==sample.Employee &&
                        game.Streak==0 && game.TargetAt-game.PhaseTicks==3) {
                        yield return end; Shot("signalWind"+episode);
                    }
                    if(sample.Signal && game.Turn.Step==TurnStep.Showing) {
                        int age=game.Now-game.Turn.At;
                        if(age==0 || age==43 || age==101) {
                            if(episode==2 && age==101) feedback=0;
                            yield return end;
                            if(age==43) {
                                CheckThat(game.Turn.Star==sample.Employee && !Trip.Party && Trip.Valid(game),"signal casting");
                                CheckEventCaption(SignalTicket.Rules[game.Turn.Stub-SignalTicket.First]);
                                broadcasts++;
                                Shot("broadcast"+episode);
                            }
                            if(episode==2 && age==101) { Shot("reduced"); feedback=2; }
                        }
                    }
                    if(sample.Signal && game.Latest!=null && game.Latest.From==game.Turn.Star &&
                        game.Latest.At+5==game.Now && game.Latest.Order==0 && game.Latest.At>game.Turn.At) {
                        yield return end;
                        Shot("signalHit"+episode);
                    }
                    if(!sample.Road && !sample.Mix && game.Turn.Step==TurnStep.Showing && game.Now-game.Turn.At==15) {
                        yield return end;
                        if(index<12 || index%2==0 || index>=TurnSample.BlackStart) Shot("scene"+index);
                    }
                }
                CheckThat(cap>0 && TurnSample.Matches(index,game.Turn.Stub) && Trip.Valid(game) &&
                    Notes.Shifts==0 && (!sample.Stunt || Trip.Arrived && Trip.StuntId==index-TurnSample.Count),"scene finish "+index);
                yield return end;
                if(sample.Mix) {
                    var kit=Trip.Kits[sample.Employee];
                    CheckThat(kit.MixFace>0 && kit.MixDelta!=0 && NightMix.Code(kit)==mix+NightMix.Start,
                        "featured gear "+mix);
                    if(mix%16==0 || mix==3 || mix==63) Shot("outcome"+index);
                    if(mix==3) {
                        Select("nightMix"); yield return end;
                        CheckThat(nightSheet && nightTab==6 && nightSeat==sample.Employee,"featured employee");
                        Shot("receipt");
                        Select("nightClose"); yield return end;
                    }
                } else if(!sample.Road && (index<12 || index%10==3 || index>=TurnSample.BlackStart)) Shot("outcome"+index);
                if(game.Turn.CutCount>0 && game.Turn.Cuts[0].From>=0 && game.Turn.Cuts[0].To<0 &&
                    game.Turn.Cuts[0].Delta>0 && checkedStrips==0) {
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen && SampleFinished,"sample strip");
                    comicAt=Clock-2; yield return end;
                    Shot("medic");
                    Select("turnCutBack"); yield return end;
                    checkedStrips++;
                }
                if(sample.Road) {
                    CheckThat(game.Turn.CutCount==1 && game.Turn.Cuts[0].Joke==Gag.Traffic &&
                        game.Turn.Cuts[0].Vehicle==Trip.Crossing.Face,"horn clip "+road);
                    if(takeRoad) Shot("pass"+road);
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen,"road comic "+road);
                    comicAt=Clock-3; yield return end;
                    if(takeRoad) Shot("roadComic"+road);
                    Select("turnCutBack"); yield return end;
                }
                if(sample.Parcel) {
                    CheckThat(Trip.Incoming.Opened && Trip.Origin==parcel && Trip.Incoming.Opener==sample.Employee &&
                        game.Turn.CutCount==1 && game.Turn.Cuts[0].Parcel==parcel+1,"delivery slip "+parcel);
                    if(parcel%5==3 || parcel==19 || parcel==24) Shot("slip"+parcel);
                    Select("nightCarry"); yield return end;
                    CheckThat(ReadingNight && nightTab==7,"carry guide");
                    if(parcel%5==0 || parcel==24) Shot("ledger"+parcel);
                    Select("nightCase"+(parcel/5+1)%5); yield return end;
                    CheckThat(caseView==(parcel/5+1)%5,"carry receipt selected");
                    if(parcel==0) Shot("nextBox");
                    Select("nightClose"); yield return end;
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen && game.Turn.Cuts[0].Joke==Gag.Delivery,"carry comic");
                    comicAt=Clock-3; yield return end;
                    if(parcel%5==3 || parcel==24) Shot("caseComic"+parcel);
                    Select("turnCutBack"); yield return end;
                    parcels++;
                }
                if(sample.Clause) {
                    CheckThat(game.Turn.CutCount==1 && game.Turn.Cuts[0].Joke==Gag.Clause && !Trip.Scored,
                        "signed gag "+signed);
                    Shot("invoice"+signed);
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen,"filed incident "+signed);
                    comicAt=Clock-3; yield return end;
                    Shot("stampGag"+signed);
                    Select("turnCutBack"); yield return end;
                }
                if(sample.Signal) {
                    CheckThat(game.Turn.CutCount==1 && game.Turn.Cuts[0].Joke==Gag.Broadcast,"live mic strip");
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen,"show comic");
                    comicAt=Clock-3; yield return end;
                    Shot("signalGag"+episode);
                    Select("turnCutBack"); yield return end;
                }
                if(sample.Stunt) {
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen && game.Turn.Cuts[0].Ride==Trip.StuntId+1,"boarding strip "+index);
                    comicAt=Clock-2; yield return end;
                    Shot("gag"+Trip.StuntId);
                    // Same privacy-safe print path as P. The offline manual
                    // gets a JPEG, never a screenshot of the operating system.
                    Select("turnCutSave"); yield return end;
                    var image=new Texture2D(2,2,TextureFormat.RGB24,false);
                    try {
                        CheckThat(!string.IsNullOrEmpty(comicFile) && image.LoadImage(
                            System.IO.File.ReadAllBytes(System.IO.Path.Combine(PrintDirectory,comicFile))) &&
                            image.width==1600 && image.height==900,"stunt comic export "+index);
                        string dir=System.IO.Path.Combine(folder,"strips");
                        System.IO.Directory.CreateDirectory(dir);
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,
                            Trip.StuntId.ToString("D2")+".jpg"),image.EncodeToJPG(89));
                    } finally { Destroy(image); }
                    Select("turnCutBack"); yield return end;
                }
                if(sample.Band) {
                    CheckThat(Trip.Band.Used && game.Turn.CutCount==1 && game.Turn.Cuts[0].Joke==Gag.Foreman,"band strip "+index);
                }
                if(sample.Tape) {
                    var item=sample.TapeHit;
                    CheckThat(item!=null && item.At>began && item.Raw+TapeChange(item)==item.Delta &&
                        TapeLines.Length==NightTape.Clips && Trip.Taped && !Trip.Scored,"clean tape result "+tape);
                    if(tape%5==0 || tape==8 || tape==11 || tape==19 || tape==26 || tape==29 || tape==39) Shot("tapeTicket"+tape);
                    tapeClips++;
                }
                if(sample.Habit) {
                    CheckThat(game.Turn.CutCount==1 && game.Turn.Cuts[0].Joke==Gag.Habit &&
                        HabitLines.Length==NightHabit.Count && HabitReplies.Length==NightHabit.Count,"habit black box "+habit);
                    habitClips++;
                    if(habit==0 || habit==2 || habit==11 || habit==17 || habit==23) {
                        Shot("habitResult"+habit);
                        Select("nightHabit"); yield return end;
                        CheckThat(nightSheet && nightTab==9 && nightSeat==sample.Employee,"featured habit "+habit);
                        Shot("habitSheet"+habit);
                        int next=(sample.Employee+1)%game.Count;
                        Select("nightSeat"+next); yield return end;
                        CheckThat(nightTab==9 && nightSeat==next,"other employee habit "+habit);
                        Select("nightClose"); yield return end;
                        Select("turnCut"); yield return end;
                        CheckThat(ComicOpen,"habit clip "+habit);
                        comicAt=Clock-3; yield return end;
                        Shot("habitComic"+habit);
                        Select("turnCutBack"); yield return end;
                    }
                }
                if(sample.Visitor) {
                    CheckThat(game.Turn.CutCount==1 && game.Turn.Cuts[0].Joke==Gag.Visitor &&
                        GuestReplies.Length==VisitorTicket.Count,"visitor black box "+visit);
                    if(visit==0 || visit==15 || visit==23 || visit%4==1) {
                        Shot("guestResult"+visit);
                        Select("turnCut"); yield return end;
                        CheckThat(ComicOpen,"visitor clip "+visit);
                        comicAt=Clock-3; yield return end;
                        Shot("guestComic"+visit);
                        Select("turnCutBack"); yield return end;
                    }
                }
                if(index==TurnSample.MenuStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.HabitStart && game.Picking && sample.Habit && district==0,"wrap habits");
                }
                if(index==TurnSample.HabitStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.VisitorStart && game.Picking && sample.Visitor && district==0,"wrap visitors");
                }
                if(index==TurnSample.VisitorStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.TapeStart && game.Picking && sample.Tape && district==0,"wrap tape");
                }
                if(index==TurnSample.TapeStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.BandStart && game.Picking && sample.Band,"wrap armbands");
                }
                if(index==TurnSample.BandStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.ClauseStart && game.Picking && sample.Clause,"wrap signed scenes");
                }
                if(index==TurnSample.ClauseStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.RoadStart && game.Picking && sample.Road && district==0,"wrap roads");
                }
                if(index==TurnSample.RoadStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.CarryStart && game.Picking && sample.Parcel && district==0,"wrap parcels");
                }
                if(index==TurnSample.CarryStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.SignalStart && game.Picking && sample.Signal,"wrap shows");
                }
                if(index==TurnSample.SignalStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.MixStart && game.Picking && district==0,"wrap gear scenes");
                }
                if(index==TurnSample.MixStart-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.Count && game.Picking && district==0,"wrap boarding scenes");
                }
                if(index==1) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==1 && game.Picking && game.Team==1,"replay ticket");
                    Select("turnSlam");
                    while(!SampleFinished && --cap>0) local.Tick();
                    yield return end;
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==2 && game.Picking,"advance sample");
                }
                int viewed=sample.Index;
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && sample==null && game==null,"exit scene "+index);
                CheckThat(options[CurrentReel.Focus(viewed)].Id=="turnFilmPick"+viewed,"restored page "+viewed);
            }
            CheckThat(scenes.Remaining==0,"opened the whole rack");
            yield return CheckFilmMenu();
            Select("turnFilmBack"); yield return end;
            CheckThat(page==Page.NightHome && Notes.Shifts==0,"cinema archive");
            CheckThat(floors==63,"floor contacts "+floors);
            CheckThat(checkedStrips>0,"rival medic");
            Debug.Log("FESTIVAL_STRIP_OK quick=1 endings=4 medic=1 print=1600x900");
            CheckThat(tones[RevealCue+(int)Surprise.Gold].length>5f,"gold receipt sound");
            Debug.Log("FESTIVAL_GOLD_OK four=4 motion=3");
            Debug.Log("FESTIVAL_FLOOR_HITS_OK surfaces=6");
            CheckThat(rides==24,"all passengers "+rides);
            CheckThat(gear==NightMix.Count,"all shoes "+gear);
            CheckThat(parcels==25 && broadcasts==12 && tones[RevealCue+(int)Surprise.Signal].length>6,"all show scenes and music");
            int stampsPlayed=0;
            for(int i=0;i<ClauseTicket.Count;i++) {
                CheckThat(cueCounts[FirstStampCue+i]>=2,"missing clause audio "+i);
                stampsPlayed+=cueCounts[FirstStampCue+i];
            }
            CheckThat(agreements==12 && tones[RevealCue+(int)Surprise.Clause].length>7 &&
                cueCounts[RevealCue+(int)Surprise.Clause]==12 && stamped>=30,"twelve contracts and contact sounds");
            Debug.Log("FESTIVAL_CLAUSES_OK scenes="+agreements+" contacts="+stamped+" sounds="+stampsPlayed);
            cueCounts=null;
            CheckThat(horns==90 && passed==90 && bends==17,"crossings "+horns+"/"+passed+"/"+bends);
            CheckThat(habitHits==NightHabit.Count && habitClips==NightHabit.Count,"all habits "+habitHits+" "+habitClips);
            CheckThat(visits==VisitorTicket.Count && tones[RevealCue+(int)Surprise.Visitor].length>2,"all visitor hands "+visits);
            CheckThat(tapeHits==NightTape.Clips && tapeClips==tapeHits,"all forty tape shows "+tapeHits+"/"+tapeClips);
            Debug.Log("FESTIVAL_TURNS_OK quick=1 rare=12 rides=12 reels="+TurnSample.Total+" boardings="+rides+" gear="+gear+" broadcasts="+broadcasts+" parcels="+parcels+" roads="+passed+" tapes="+tapeClips+" guests="+visits+" habits="+habitClips);
        }
    }
}
#endif
