#if FESTIVAL_PROBE
using System.Collections;
using System.IO;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckRegroup(int original)
        {
            var end=new WaitForEndOfFrame();
            float until=Clock+35;
            string key=room.Code,ticket=room.Ticket,name=room.Seats[me].Name;
            int seat=me;
            bool guest=kind=="guest";
            CheckThat(room.CanRegroup && game.Phase==Phase.Result && room.Run==1,"negotiated result options");
            Select(guest?"again":"regroup");
            while(true) {
                yield return end;
                CheckThat(page==Page.Game && room.Run==1 && room.CanRegroup && Clock<until,"wait for split decision");
                int lobby=0,again=0;
                foreach(var p in room.Seats) {
                    if(p.Lobby) lobby++;
                    if(p.Ready) again++;
                }
                if(lobby==original-1 && again==1) break;
            }
            CheckThat(room.Seats[me].Ready==guest && room.Seats[me].Lobby!=guest,"each player's vote");
            Shot("split");
            File.WriteAllText(Path.Combine(folder,kind+"-vote.ok"),"seen");
            if(guest) {
                while(Directory.GetFiles(folder,"*-vote.ok").Length<original) {
                    yield return end;
                    CheckThat(Clock<until && room.CanRegroup,"all saw split");
                }
                Select("regroup");
            }
            while(page!=Page.Lobby) {
                yield return end;
                CheckThat(Clock<until && page!=Page.Lost,"wait for lobby");
            }
            CheckThat(room.Run==1 && !room.Playing && !room.CanRegroup && !room.Seats[me].Lobby &&
                !room.Seats[me].Ready && room.Code==key && room.Ticket==ticket && room.Seats[me].Name==name &&
                seat==me && game==null && film==null && !receiptOpen && !bingoOpen && oddsStage<0 &&
                options.Exists(c=>c.Id=="copy" && c.Active),"returned with same seat, ticket and code");
            if(kind=="host") Select("pick0");
            if(guest) {
                while(room.Seats[0].Want!=1) {
                    yield return end;
                    CheckThat(Clock<until && page==Page.Lobby,"second trade request");
                }
                Select("pick2");
            }
            while(room.Seats[0].Hero!=0 || (guest && selected!=2)) {
                yield return end;
                CheckThat(Clock<until && page==Page.Lobby,"second trade");
            }
            CheckThat(room.Seats[me].Name==name,"trade preserves nickname");
            if(kind=="host") File.WriteAllText(Path.Combine(folder,"reopened.ok"),"ready");
            yield return ReopenedGame(original);
        }

        IEnumerator ReopenedGame(int original)
        {
            int people=Mathf.Min(4,original+1);
            bool late=kind=="latejoin";
            var end=new WaitForEndOfFrame();
            float until=Clock+105;
            while(room.Seats.Length<people) {
                yield return end;
                CheckThat(page==Page.Lobby && Clock<until,"late friend joins the same lobby");
            }
            CheckThat(page==Page.Lobby && !room.Playing && room.Run==1 && room.Seats.Length==people &&
                room.Code==File.ReadAllText(Path.Combine(folder,"join.txt")) && (!late || me==original),
                "newcomer joins with original code");
            if(internet) Shot("regrouped");
            Select("ready");
            while(page==Page.Lobby) {
                yield return end;
                CheckThat(Clock<until,"fresh group starts");
            }
            CheckThat(page==Page.Game && room.Run==2 && game.Count==people && game.Stage==0 &&
                game.Players[me].Hero==selected && !Readers.Used && Readers.Count==0 && !receiptOpen && !bingoOpen &&
                HasCard && new BingoView(game.Bingo).Marked==0 && sheets[1]==null && sheets[2]==null,"clean second tournament");
            while((openingWins<0 || game.Age<Reading.Settled) && Clock<until && CanRead) yield return end;
            CheckThat(CanRead,"second draw");
            CheckOdds();
            Shot("new-team");
            File.WriteAllText(Path.Combine(folder,kind+"-second.txt"),openingWins+"/"+titleWins+" "+
                string.Join(",",sheets[0].Occurred)+" "+string.Join(",",sheets[0].Ends));
            while(Directory.GetFiles(folder,"*-second.txt").Length<people) {
                yield return end;
                CheckThat(Clock<until && page==Page.Game,"every seat saw second draw");
            }
            Debug.Log("FESTIVAL_REGROUP_OK before="+original+" after="+people+" newcomer="+late);
        }
    }
}
#endif
