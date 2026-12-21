#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using B=Sillyeok.NightKick;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool shoeGallery;

        void ShowShoes()
        {
            ui.Box(0,0,1600,900,Ink);
            ui.Box(24,24,1552,94,Sun,8);
            ui.Words("퇴근 슛",53,23,300,94,46,Ink,Left);
            ui.Words("폐장조 신발장    /    16켤레     ×     특성 3의 부서 4곳",466,23,1070,94,30,Ink,Right);
            for(int i=0;i<16;i++) {
                float x=24+i%4*391,y=130+i/4*188;
                int id=4*i+(i+i/4)%4;
                ui.Box(x,y,379,176,ShoeBackdrop(id),7);
                ui.Oval(x+98,y+143,104,14,Ink);
                ui.KickBoot(id,x+97,y+79,194,-10);
                ui.Words(B.Label(id),x+183,y+26,181,73,25,White,Left);
                ui.Words(B.PowerText[i],x+183,y+85,181,65,19,Sun,Left);
            }
        }

        IEnumerator CheckKicks(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(PracticeRate==0,"manual stepping for kicks");
            CheckArcArt(true);
            bool muted=silent;
            int saved=feedback,volume=effectsLevel,visits=Notes.Shifts;
            var oldCounts=cueCounts;
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            int[] calls=new int[B.Outcomes];
            CheckArcSounds("kick",FirstKickCue,calls.Length);
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup1"); yield return end;
            Select("turnFilmKicks"); yield return end;
            CheckThat(kickList && ReelPages==10 && CurrentReel.Count==80,"ten pages of shoes");
            if(!whole) {
                shoeGallery=true; yield return end; Shot("kick-atlas");
                shoeGallery=false; yield return end;
            }
            int previews=0,hits=0,receipts=0;
            for(int item=0;item<80;item++) {
                int index=TurnSample.KickStart+item;
                if(item%8==0) {
                    Select("turnFilmArea"+item/8); yield return end;
                    if(!whole) Shot("kick-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"kick focus "+item);
                Select("turnFilmPick"+index); yield return end;
                int seat=sample.Employee,start=game.Now,leg=Trip.Leg;
                CheckThat(sample.Kick && !sample.Dodge && !sample.Drink && Trip.HasKick && Trip.Valid(game) &&
                    !Trip.Boss && Trip.KickLog.Length==0 && !Trip.Scored &&
                    B.Id(Trip.Kits[seat])==TurnSample.KickId(item),"shoe opening "+item);
                if(item==0) {
                    Trip.Kicks=false;
                    Activate("nightMix"); yield return end;
                    CheckThat(Trip.Valid(game) && !kickPanel && !OpenKickNote(leg).Seen &&
                        !options.Exists(c=>c.Id=="nightShoe"),"older shoes");
                    Select("nightClose"); yield return end;
                    Trip.Kicks=true;
                }
                CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"kick key");
                yield return end;
                CheckThat(ReadingNight && kickPanel && !dodgePanel && !drinkPanel && nightTab==6 && nightSeat==seat &&
                    game.Now==start && !OpenKickNote(leg).Seen && kickLeg==-1,"no early shoes "+item);
                if(!whole && (item==0 || item==6 || item>=78)) Shot("kick-plan"+item);
                if(item==0) {
                    Select("nightShoe"); yield return end;
                    CheckThat(!kickPanel && !dodgePanel && !drinkPanel && !charmPanel && nightTab==6,"shoes to clothes");
                    Shot("kick-clothes");
                    Select("nightDrinkSwitch"); yield return end;
                    CheckThat(drinkPanel && !kickPanel && ReadSheetKeys(k=>k==KeyCode.Q,k=>false),"cup to keyring");
                    yield return end;
                    CheckThat(charmPanel && !drinkPanel && !kickPanel,"pendants in late zone");
                    Select("nightCourt"); yield return end;
                    CheckThat(dodgePanel && !kickPanel && !charmPanel && ReadSheetKeys(k=>k==KeyCode.E,k=>false),"back to shoe");
                    yield return end;
                    CheckThat(kickPanel && !dodgePanel && !charmPanel && !drinkPanel && nightSeat==seat,"shoes restored");
                }
                Select("nightClose"); yield return end;
                feedback=item<3?item:2;
                if(game.Picking) Select(TurnButtons[index%4]);
                int guard=900;
                bool saw=false,hit=false;
                kickSeen=kickTossSeen=kickExtreme=-1;
                while(!SampleFinished && --guard>0) {
                    local.Tick(); displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(!saw && Trip.Flying(game) && game.TargetAt-game.PhaseTicks==8) {
                        yield return end;
                        if(kickTossSeen!=game.Latest.At) Shot("kick-missed"+item);
                        CheckThat(kickTossSeen==game.Latest.At && Trip.KickLog.Length==0 && game.Actor==seat &&
                            game.Latest.From==seat && !game.Healing && Trip.Valid(game),"kick preview "+item);
                        if(item==0 || item>=76) Shot("kick-call"+item);
                        previews++; saw=true;
                    }
                    var a=Trip.KickAt(leg);
                    if(!a.Matches(game.Latest)) continue;
                    if(game.Now==a.At) {
                        yield return end;
                        CheckThat(!OpenKickNote(leg).Seen && BeforeLanding && DamageLabel(game.Latest)==B.Title &&
                            kickSeen!=a.At && cueCounts[FirstKickCue+a.Result]==calls[a.Result],"sealed kick "+item);
                    }
                    if(game.Now==a.At+1 && (item==10 || item>=78)) { yield return end; Shot("kick-fly"+item); }
                    if(game.Now==a.At+2 && item>=78) { yield return end; Shot("kick-giant"+item); }
                    if(game.Now!=a.At+4) continue;
                    yield return end;
                    if(kickSeen!=a.At) Shot("kick-hidden"+item);
                    CheckThat(saw && !hit && kickSeen==a.At && a.Owner==seat && a.Id==TurnSample.KickId(item) &&
                        a.Result==TurnSample.KickFace(item) && a.Raw==TurnSample.KickForce(item) &&
                        a.Fallen==TurnSample.KickFallen(item) && a.Hit==TurnSample.KickHit(item) &&
                        OpenKickNote(leg).Matches(game.Latest) && DamageLabel(game.Latest)==KickName(a) && Trip.Valid(game),
                        "kick contact "+item+" screen="+kickSeen+" at="+a.At+" phase="+game.Phase);
                    CheckThat((kickExtreme==a.At)==(a.Result>=B.Orbit),"kick burst at contact "+item);
                    if(a.Result>=B.Orbit) {
                        CheckThat(skyBounds.width>=118 && !skyBounds.Overlaps(numberRect),"sky clear "+item);
                        for(int i=0;i<game.Count;i++) CheckThat(!skyBounds.Overlaps(GaugeBody(i)),"burst covers staff "+i);
                        for(int i=0;i<Trip.Units;i++) if((visibleUnits&(1<<i))!=0 && unitOpacity[i]>.08f)
                            CheckThat(!skyBounds.Overlaps(GaugeBody(BossSlot+i)),"burst covers unit "+i);
                    }
                    calls[a.Result]++;
                    yield return end;
                    CheckThat(cueCounts[FirstKickCue+a.Result]==calls[a.Result],"one landing "+item);
                    hit=true; hits++;
                    if(item>=64 || item<3) Shot("kick-hit"+item);
                }
                yield return end;
                CheckThat(guard>0 && hit && Trip.Valid(game) && Trip.KickLog.Length==1 && !Trip.Scored,"one kick "+item);
                if(item>=64 || item==3) Shot("kick-result"+item);
                Select("nightMix"); yield return end;
                CheckThat(kickPanel && nightSeat==seat && nightTab==6 && OpenKickNote(leg).Seen,"from score "+item);
                Select("nightSeat"+(seat+1)%4); yield return end;
                CheckThat(nightSeat!=seat && kickPanel,"other shoes "+item);
                Select("nightKick"+leg); yield return end;
                CheckThat(kickLeg==leg && nightSeat==seat && OpenKickNote(leg).Result==TurnSample.KickFace(item),
                    "receipt jumps to kicker "+item);
                receipts++;
                if(item==0 || item==23 || item>=72) Shot("kick-read"+item);
                Select("nightClose"); yield return end;
                if(item==78) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==index && game.Picking && Trip.KickLog.Length==0,"unseen again");
                }
                if(item==79) {
                    Select("turnFilmNext"); yield return end;
                    index=TurnSample.KickStart;
                    CheckThat(sample.Index==index && game.Picking && district==0 && sample.Kick,"kick wrap");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && kickList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to shoes "+item);
            }
            for(int i=0;i<calls.Length;i++) CheckThat(calls[i]==(i==0?64:i<4?4:i==4?2:1) &&
                cueCounts[FirstKickCue+i]==calls[i],"all landings "+i);
            yield return LeaveScreening(whole);
            feedback=saved; silent=muted; effectsLevel=volume; cueCounts=oldCounts;
            CheckThat(Notes.Shifts==visits && previews==80 && hits==80 && receipts==80,"kicks excluded from shifts");
            Debug.Log("FESTIVAL_KICK_OK shoes=16 departments=4 previews="+previews+" hits="+hits+
                " receipts="+receipts+" sounds="+calls.Length);
        }
    }
}
#endif
