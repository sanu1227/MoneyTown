#if FESTIVAL_PROBE
using System;
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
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

        IEnumerator CheckTurns()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            selected=2; feedback=2;
            Shot("home");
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
            Select("turnRecord"); yield return end;
            CheckThat(ShowingHistory,"quick history");
            Select("turnRecord"); yield return end;
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide,"quick rules");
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
            Select("turnAuto");
            float deadline=Clock+3;
            while(!game.Turn.Chosen(me) && Clock<deadline) yield return end;
            CheckThat(automatic && game.Turn.Chosen(me),"autopick");
            Select("turnAuto"); yield return end;
            while(game.Phase!=Phase.Result && game.Now<11000) StepPractice(local);
            yield return end;
            CheckThat(!automatic && game.Phase==Phase.Result && game.Moments.Count>0,"quick final");
            Shot("quickend");
            yield return end;
            CheckThat(RareChance(1)=="6%" && RareChance(10)=="46.1%" && RareChance(500)==">99.9%","fixed draw chances");
            int draws=game.Turn.Draws;
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && options.Count==1 && options[0].Id=="turnGuide","quick summary opens");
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
                    var probe=PracticeRound.StreetTrial(seed,me,trialZone,Notes.Shelf,true);
                    while(probe.State.Turn.Stub==0) StepPractice(probe);
                    int ticket=probe.State.Turn.Stub;
                    if(TurnTable.Kind(ticket)==Surprise.Ride && TurnTable.GoodRide(ticket)==(side==0)) break;
                }
                CheckThat(seed<=150,"ride seed "+area);
                Practice(seed); yield return end;
                Select("skip");
                for(int k=0;k<12;k++) local.Tick();
                yield return end;
                if(side==0) Shot("tray"+area);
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
            game=null; local=null;
            Go(Page.NightHome); yield return end;
            Shot("departure");
            Select("turnFilm"); yield return end;
            Shot("cinema");
            for(int index=0;index<TurnSample.Count;index++) {
                if(index==TurnTable.Rare) { Select("turnFilmRides"); yield return end; }
                if(index>=TurnTable.Rare && index%10==TurnTable.Rare%10) {
                    int zone=(index-TurnTable.Rare)/10;
                    Select("turnFilmArea"+zone); yield return end;
                    Shot("aisle"+zone);
                }
                Select("turnFilmPick"+index); yield return end;
                CheckThat(sample!=null && !SampleFinished && Trip.IsStreetTrial && Trip.Valid(game) &&
                    game.Picking && !studyOdds,"scene ready "+index);
                if(index==1 || index==4 || index==8) Shot("start"+index);
                for(int j=0;j<game.Count;j++) {
                    var hero=cast[j];
                    for(int enemy=0;enemy<Trip.Units;enemy++) {
                        if((visibleUnits&(1<<enemy))==0) continue;
                        var other=cast[BossSlot+enemy];
                        Vector2 d=hero.Chest-other.Chest;
                        CheckThat(Mathf.Abs(d.x)>=.38f*(hero.Size+other.Size) ||
                            Mathf.Abs(d.y)>=.36f*(hero.Size+other.Size),"crowded scene "+index+" seat "+j);
                    }
                }
                if(index==6 || index==12) feedback=0;
                if(index==7 || index==13) feedback=2;
                Select(TurnButtons[index%4]);
                int cap=600;
                while(!SampleFinished && --cap>0) {
                    local.Tick();
                    if(game.Turn.Step==TurnStep.Showing && game.Now-game.Turn.At==15) {
                        yield return end;
                        if(index<12 || index%2==0) Shot("scene"+index);
                    }
                }
                CheckThat(cap>0 && TurnSample.Matches(index,game.Turn.Stub) && Trip.Valid(game) &&
                    Notes.Shifts==0,"scene finish "+index);
                yield return end;
                if(index<12 || index%10==3) Shot("outcome"+index);
                if(index==1) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==1 && game.Picking && game.Team==1,"replay ticket");
                    Select("turnSlam");
                    while(!SampleFinished && --cap>0) local.Tick();
                    yield return end;
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==2 && game.Picking,"advance sample");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && sample==null && game==null,"exit scene "+index);
            }
            Select("turnFilmRare"); yield return end;
            Select("turnFilmBack"); yield return end;
            CheckThat(page==Page.NightHome && Notes.Shifts==0,"cinema archive");
            Debug.Log("FESTIVAL_TURNS_OK quick=1 rare=12 rides=12 reels="+TurnSample.Count);
        }
    }
}
#endif
