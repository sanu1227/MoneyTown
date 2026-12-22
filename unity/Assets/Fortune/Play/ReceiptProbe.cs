#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckReceipt(string sample)
        {
            var end=new WaitForEndOfFrame();
            string before=Wire.Encode(game);
            CheckThat(RoundReceipt.Available(game) && RoundReceipt.Valid(game) && !receiptOpen,"published target counters");
            Select("readSlip");
            yield return end;
            CheckThat(receiptOpen && receiptSeat==me && receiptStage==game.Stage && !options.Exists(c=>c.Id=="again"),
                "own latest receipt with no rematch underneath");
            Shot(sample);
            int rolls=0;
            for(int stage=game.Stage;stage>=0;stage--) {
                Select("slipRound"+stage);
                yield return end;
                int selectedSeat=receiptSeat;
                CheckSheet(stage);
                Select("oddsMore");
                yield return end;
                CheckThat(receiptOpen && detailsOpen && receiptStage==stage && receiptSeat==selectedSeat &&
                    !options.Exists(c=>c.Id.StartsWith("slipWho") || c.Id=="again"),"team odds from any seat");
                Shot(sample+"-odds"+stage);
                if(stage>0) {
                    Select("slipRound0");
                    yield return end;
                    CheckThat(detailsOpen && receiptStage==0 && receiptSeat==selectedSeat,"browse previous forecast");
                    Select("slipRound"+stage);
                    yield return end;
                }
                Select("oddsMore");
                yield return end;
                CheckThat(!detailsOpen && receiptSeat==selectedSeat && receiptStage==stage,"back to same receipt");
                CheckBackAt("oddsMore");
                int subtotal=0;
                for(int seat=game.Count-1;seat>=-1;seat--) {
                    Select("slipWho"+(seat+1));
                    yield return end;
                    var slip=RoundReceipt.Read(game,stage,seat);
                    CheckThat(receiptOpen && receiptStage==stage && receiptSeat==seat &&
                        slip.Rival==game.Count && !options.Exists(c=>c.Id=="bingo"),"every active seat, team and played round");
                    if(seat>=0) subtotal+=slip.Rolls;
                    else {
                        CheckThat(slip.Rolls==subtotal && slip.Duets==slip.Assists,"all initiating rolls once");
                        rolls+=subtotal;
                    }
                    if(stage==0 && seat<0) Shot(sample+"-team");
                }
            }
            CheckThat(!options.Exists(c=>c.Id=="slipRound"+(game.Stage+1) && c.Active),"unplayed stage unavailable");
            Select("closeSlip");
            yield return end;
            CheckBackAt("readSlip");
            Select("slipWho"+game.Count);
            yield return end;
            CheckThat(receiptOpen && receiptSeat==game.Count-1 && receiptStage==game.Stage,"open from results row");
            Select("closeSlip");
            yield return end;
            CheckBackAt("slipWho"+game.Count);
            CheckThat(!receiptOpen && !bingoOpen && Wire.Encode(game)==before && rolls<=game.BasicCount,"read-only receipt");
            Debug.Log("FESTIVAL_RECEIPT_OK seats="+game.Count+" stages="+(game.Stage+1)+" draws="+rolls);
        }
    }
}
#endif
