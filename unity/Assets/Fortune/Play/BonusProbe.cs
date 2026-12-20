#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using B=Sillyeok.NightBonus;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckBonuses(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(PracticeRate==0,"single step gift rehearsal");
            bool muted=silent;
            int saved=feedback,volume=effectsLevel,visits=Notes.Shifts;
            var oldCounts=cueCounts;
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            int[] calls=new int[B.Weights.Length];
            for(int i=0;i<calls.Length;i++) {
                var pcm=ReadMono(tones[FirstBagCue+i]);
                float peak=0;
                double mean=0,power=0;
                foreach(float f in pcm) { mean+=f; power+=f*f; peak=Mathf.Max(peak,Mathf.Abs(f)); }
                double rms=System.Math.Sqrt(power/pcm.Length);
                CheckThat(peak>.09f && peak<.95f && rms>.012 && rms<.24 && System.Math.Abs(mean/pcm.Length)<.004 &&
                    pcm[0]==0 && pcm[pcm.Length-1]==0,"bag sound "+i+" rms="+rms);
            }
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup3"); yield return end;
            Select("turnFilmBonuses"); yield return end;
            CheckThat(bonusList && ReelPages==7 && CurrentReel.Count==56,"seven bonus pages");
            int shown=0,opening=0,paid=0;
            long used=0;
            for(int item=0;item<56;item++) {
                int index=TurnSample.BonusStart+item;
                if(item%8==0) {
                    Select("turnFilmArea"+item/8); yield return end;
                    Shot("bonus-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"bonus focus "+item);
                Select("turnFilmPick"+index); yield return end;
                int seat=sample.Employee,start=game.Now,leg=Trip.Leg;
                CheckThat(sample.Bonus && !sample.Tandem && Trip.Bonuses && Trip.Valid(game) &&
                    Trip.BonusLog.Length==0 && Trip.Final && !Trip.Scored && B.Id(Trip.Kits[seat])==TurnSample.BonusItem(item),
                    "start bonus "+item);
                if(item==0) {
                    Trip.Bonuses=false;
                    Activate("nightMix"); yield return end;
                    CheckThat(Trip.Valid(game) && !OpenBill(leg).Seen && !options.Exists(c=>c.Id=="nightBill5"),"old ticket");
                    Select("nightClose"); yield return end;
                    Trip.Bonuses=true;
                }
                CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"bonus sheet key");
                yield return end;
                CheckThat(ReadingNight && nightTab==6 && nightSeat==seat && game.Now==start &&
                    !ReceiptFor(seat).Seen && !options.Exists(c=>c.Id=="nightBill5" && c.Active),"no receipt yet");
                if(item==0 || item>=54) Shot("bonus-plan"+item);
                Select("nightClose"); yield return end;
                feedback=item<3?item:2;
                if(game.Picking) Select(TurnButtons[index%4]);
                int guard=900;
                bool saw=false,hit=false;
                bonusPreview=bonusHeadline=-1;
                while(!SampleFinished && --guard>0) {
                    local.Tick(); displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(!saw && Trip.Wrapping(game) && game.TargetAt-game.PhaseTicks==8) {
                        yield return end;
                        CheckThat(bonusPreview==game.Roll && Trip.BonusLog.Length==0 && game.Actor==seat &&
                            game.Latest.Drawn==Trip.Kits[seat].Items[1]+1,"preview "+item);
                        if(item>=54) Shot("bonus-call"+item);
                        opening++; saw=true;
                    }
                    var a=Trip.BonusAt(leg);
                    if(!a.Seen || !a.Matches(game.Latest)) continue;
                    if(game.Now==a.At) {
                        yield return end;
                        CheckThat(!OpenBill(leg).Seen && BeforeLanding && bonusHeadline!=a.At,"sealed bag "+item);
                    }
                    if(game.Now==a.At+1 && item>=54) { yield return end; Shot("bonus-fly"+item); }
                    if(game.Now!=a.At+4) continue;
                    yield return end;
                    if(bonusHeadline!=a.At) Shot("bonus-hidden"+item);
                    CheckThat(saw && !hit && bonusHeadline==a.At && a.Owner==seat && a.Id==TurnSample.BonusItem(item) &&
                        a.Result==TurnSample.BonusOutcome(item) && a.Left==(a.To<0?game.Enemy:game.Team) &&
                        a.Delta!=0 && OpenBill(leg).Matches(game.Latest) && Trip.Valid(game),
                        "bonus contact "+item+" screen="+bonusHeadline+" at="+a.At);
                    if(item==55) CheckThat(BackRowAtSign(),"back lane uses the slim receipt");
                    calls[a.Result]++;
                    CheckThat(cueCounts[FirstBagCue+a.Result]==calls[a.Result],"single bag sound "+item);
                    hit=true; shown++; used|=1L<<a.Id;
                    if(item>=48 || item<3) Shot("bonus-hit"+item);
                }
                yield return end;
                CheckThat(guard>0 && hit && Trip.Valid(game) && Trip.BonusLog.Length==1 && !Trip.Scored,
                    "only one receipt "+item);
                if(item>=48 || item==1) Shot("bonus-result"+item);
                Select("nightMix"); yield return end;
                CheckThat(nightSeat==seat && nightTab==6 && ReceiptFor(seat).Seen,"receipt seat "+item);
                Select("nightSeat"+((seat+1)%4)); yield return end;
                CheckThat(!ReceiptFor(nightSeat).Seen,"another seat "+item);
                Select("nightBill5"); yield return end;
                CheckThat(billLeg==leg && nightSeat==seat && ReceiptFor(seat).Result==TurnSample.BonusOutcome(item),
                    "ticket opens owner "+item);
                paid++;
                if(item==0 || item>=53) Shot("bonus-read"+item);
                Select("nightClose"); yield return end;
                if(item==54) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==index && game.Picking && Trip.BonusLog.Length==0,"sealed again");
                }
                if(item==55) {
                    Select("turnFilmNext"); yield return end;
                    index=TurnSample.BonusStart;
                    CheckThat(sample.Index==index && game.Picking && district==0 && sample.Bonus,"bonus wrap");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && bonusList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to bonus "+item);
            }
            for(int i=0;i<calls.Length;i++)
                CheckThat(calls[i]==(i==0?48:i<=2?3:1) && cueCounts[FirstBagCue+i]==calls[i],"all receipts "+i);
            yield return LeaveScreening(whole);
            feedback=saved; silent=muted; effectsLevel=volume; cueCounts=oldCounts;
            CheckThat(Notes.Shifts==visits && used==(1L<<48)-1 && opening==56 && shown==56 && paid==56,
                "all gifts no payouts");
            Debug.Log("FESTIVAL_BONUSES_OK sets=48 faces=5 previews="+opening+" hits="+shown+" receipts="+paid+" sounds="+calls.Length);
        }
    }
}
#endif
