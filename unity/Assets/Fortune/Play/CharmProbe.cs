#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using Ch=Sillyeok.NightCharm;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckCharms(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(PracticeRate==0,"manual stepping for pendants");
            bool muted=silent;
            int saved=feedback,volume=effectsLevel,visits=Notes.Shifts;
            var oldCounts=cueCounts;
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            int[] calls=new int[Ch.Win.Length];
            for(int i=0;i<calls.Length;i++) {
                var pcm=ReadMono(tones[FirstCharmCue+i]);
                float peak=0;
                double mean=0,power=0;
                foreach(float f in pcm) { mean+=f; power+=f*f; peak=Mathf.Max(peak,Mathf.Abs(f)); }
                double rms=System.Math.Sqrt(power/pcm.Length);
                CheckThat(peak>.09f && peak<.95f && rms>.012 && rms<.24 && System.Math.Abs(mean/pcm.Length)<.004 &&
                    pcm[0]==0 && pcm[pcm.Length-1]==0,"charm sound "+i+" rms="+rms);
            }
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup2"); yield return end;
            Select("turnFilmCharms"); yield return end;
            CheckThat(charmList && ReelPages==4 && CurrentReel.Count==32,"four pendant pages");
            int previews=0,hits=0,receipts=0;
            for(int item=0;item<32;item++) {
                int index=TurnSample.CharmStart+item;
                if(item%8==0) {
                    Select("turnFilmArea"+item/8); yield return end;
                    Shot("charm-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"pendant focus "+item);
                Select("turnFilmPick"+index); yield return end;
                int seat=sample.Employee,start=game.Now,leg=Trip.Leg;
                CheckThat(sample.Charm && !sample.Drink && Trip.HasCharm && Trip.Valid(game) && Trip.Boss &&
                    Trip.CharmLog.Length==0 && !Trip.Scored && Ch.Ring(Trip.Kits[seat])==TurnSample.Clasp(item) &&
                    Trip.Zones[leg-1]==TurnSample.Pendant(item),"start keyring "+item);
                if(item==0) {
                    Trip.Charms=false;
                    Activate("nightMix"); yield return end;
                    CheckThat(Trip.Valid(game) && !charmPanel && !OpenCharmNote(leg).Seen &&
                        !options.Exists(c=>c.Id=="nightKeyring"),"older pendant rules");
                    Select("nightClose"); yield return end;
                    Trip.Charms=true;
                }
                CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"pendant key");
                yield return end;
                CheckThat(ReadingNight && charmPanel && !drinkPanel && nightTab==6 && nightSeat==seat &&
                    game.Now==start && !OpenCharmNote(leg).Seen && PendantPage==leg,"no early pendant "+item);
                if(item==0 || item==3 || item==23 || item>=30) Shot("charm-plan"+item);
                if(item==0) {
                    Select("nightKeyring"); yield return end;
                    CheckThat(!charmPanel && !drinkPanel && nightTab==6,"pendant to clothes");
                    Select("nightDrinkSwitch"); yield return end;
                    CheckThat(drinkPanel && !charmPanel && ReadSheetKeys(k=>k==KeyCode.Q,k=>false),"cup to keyring");
                    yield return end;
                    CheckThat(charmPanel && !drinkPanel && nightSeat==seat,"back to keyring");
                }
                Select("nightClose"); yield return end;
                feedback=item<3?item:2;
                if(game.Picking) Select(TurnButtons[index%4]);
                int guard=900;
                bool saw=false,hit=false;
                jingleAt=claspAt=mascotAt=-1;
                while(!SampleFinished && --guard>0) {
                    local.Tick(); displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(!saw && Trip.Jingling(game) && game.TargetAt-game.PhaseTicks==8) {
                        yield return end;
                        if(jingleAt!=game.Latest.At) Shot("charm-missed"+item);
                        CheckThat(jingleAt==game.Latest.At && Trip.CharmLog.Length==0 && game.Actor==seat &&
                            CharmNote.Paid(game.Latest) && !game.Healing,"keyring preview "+item);
                        if(item==0 || item>=29) Shot("charm-call"+item);
                        previews++; saw=true;
                    }
                    var a=Trip.CharmAt(leg);
                    if(!a.Matches(game.Latest)) continue;
                    if(game.Now==a.At) {
                        yield return end;
                        CheckThat(!OpenCharmNote(leg).Seen && BeforeLanding && DamageLabel(game.Latest)==Ch.Title &&
                            claspAt!=a.At && cueCounts[FirstCharmCue+a.Result]==calls[a.Result],"sealed pendant "+item);
                    }
                    if(game.Now==a.At+1 && (item==10 || item==31)) { yield return end; Shot("charm-fly"+item); }
                    if(game.Now==a.At+2 && item==28) { yield return end; Shot("charm-giant"); }
                    if(game.Now!=a.At+4) continue;
                    yield return end;
                    if(claspAt!=a.At) Shot("charm-hidden"+item);
                    CheckThat(saw && !hit && claspAt==a.At && a.Owner==seat && a.Zone==TurnSample.Pendant(item) &&
                        a.Result==TurnSample.CharmFace(item) && a.Left==(a.To<0?game.Enemy:game.Team) &&
                        OpenCharmNote(leg).Matches(game.Latest) && DamageLabel(game.Latest)==CharmName(a) && Trip.Valid(game),
                        "keyring contact "+item+" screen="+claspAt+" at="+a.At+" phase="+game.Phase);
                    CheckThat((mascotAt==a.At)==(a.Result==Ch.Giant),"mascot at contact "+item);
                    calls[a.Result]++;
                    yield return end;
                    CheckThat(cueCounts[FirstCharmCue+a.Result]==calls[a.Result],"one jingle "+item);
                    hit=true; hits++;
                    if(item>=25 || item<3) Shot("charm-hit"+item);
                }
                yield return end;
                CheckThat(guard>0 && hit && Trip.Valid(game) && Trip.CharmLog.Length==1 && !Trip.Scored,"one keyring "+item);
                if(item>=25 || item==3) Shot("charm-result"+item);
                Select("nightMix"); yield return end;
                CheckThat(charmPanel && nightSeat==seat && nightTab==6 && OpenCharmNote(leg).Seen,"from result "+item);
                Select("nightSeat"+(seat+1)%4); yield return end;
                CheckThat(nightSeat!=seat && charmPanel,"other pendant "+item);
                if(leg>1) {
                    Select("nightPendant1"); yield return end;
                    CheckThat(PendantPage==1 && !OpenCharmNote(1).Seen,"no warmup history "+item);
                }
                Select("nightPendant"+leg); yield return end;
                CheckThat(PendantPage==leg && nightSeat==seat && OpenCharmNote(leg).Result==TurnSample.CharmFace(item),
                    "keyring opens wearer "+item);
                receipts++;
                if(item==0 || item==23 || item>=29) Shot("charm-read"+item);
                Select("nightClose"); yield return end;
                if(item==30) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==index && game.Picking && Trip.CharmLog.Length==0,"unseen again");
                }
                if(item==31) {
                    Select("turnFilmNext"); yield return end;
                    index=TurnSample.CharmStart;
                    CheckThat(sample.Index==index && game.Picking && district==0 && sample.Charm,"pendant wrap");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && charmList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to keyrings "+item);
            }
            for(int i=0;i<calls.Length;i++) CheckThat(calls[i]==(i==0?25:i==1 || i==3?2:1) &&
                cueCounts[FirstCharmCue+i]==calls[i],"all jingles "+i);
            yield return LeaveScreening(whole);
            feedback=saved; silent=muted; effectsLevel=volume; cueCounts=oldCounts;
            CheckThat(Notes.Shifts==visits && previews==32 && hits==32 && receipts==32,"pendants excluded from shifts");
            Debug.Log("FESTIVAL_CHARMS_OK bosses=25 clasps=16 previews="+previews+" hits="+hits+
                " receipts="+receipts+" sounds="+calls.Length);
        }
    }
}
#endif
