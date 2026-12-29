#if FESTIVAL_PROBE
using System.Collections;
using System.IO;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const string LongGuest="막차달리기왕";
        string ProbeGuestName => Arg("result-gap")=="yes"?LongGuest:"밤샘배달";

        // The host votes while the guests still have their result open.
        // Disconnect all guest pipes together. Every guest must see the
        // same final frame again, then start a new match with fresh votes.
        IEnumerator CheckResultGap(int people)
        {
            var end=new WaitForEndOfFrame();
            var before=room;
            bool host=Hosting;
            var result=Wire.Encode(game);
            float until=Clock+45;
            CheckThat(internet && room.CanRegroup && room.Run==1 && room.ReturnSeconds==0,"internet result");
            File.WriteAllText(Path.Combine(folder,kind+"-ending.ok"),"ready");
            while(Directory.GetFiles(folder,"*-ending.ok").Length<people) {
                yield return end;
                CheckThat(Clock<until && page==Page.Game,"all reached ending");
            }
            if(host) Select("again");
            while(!room.Seats[0].Ready) {
                yield return end;
                CheckThat(Clock<until && page==Page.Game,"host voted");
            }
            if(host) {
                while(System.Array.Exists(room.Seats,s=>s.Online && s!=room.Seats[0])) {
                    yield return end;
                    CheckThat(Clock<until && page==Page.Game && room.Run==1,"protect result on drop");
                }
                CheckThat(room.ReturnSeconds>0 && room.Seats.Length==people && room.Seats[0].Ready &&
                    options.Exists(c=>c.Id=="again" && c.Active),"can undo held vote");
                int absent=0,votes=0;
                foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                    if(!label.isActiveAndEnabled) continue;
                    if(label.text=="비움") absent++;
                    if(label.text=="재경기") votes++;
                }
                CheckThat(absent==people-1 && votes==1,"status by each name "+absent+" "+votes);
                // Earlier replay checks can leave focus on a different tool.
                // Exercise the same active selection Enter/A would confirm.
                focus=options.FindIndex(c=>c.Id=="again");
                focusMouse=false;
                yield return end;
                CheckThat(focus>=0 && options[focus].Id=="again" && options[focus].Active,"can focus undo");
                Shot("hold");
                Confirm(options[focus].Id);
                while(room.Seats[0].Ready) {
                    yield return end;
                    CheckThat(Clock<until && page==Page.Game,"undo held vote");
                }
                if(room.ReturnSeconds>0 && !System.Array.Exists(room.Seats,s=>s.Online && s!=room.Seats[0]))
                    CheckThat(options[focus].Id=="regroup" && options[focus].Active,"focus after undo while alone "+options[focus].Id);
                Shot("after-undo");
            } else {
                link.Dispose();
                while(page!=Page.Lost) { yield return end; CheckThat(Clock<until,"result interrupt"); }
                CheckThat(recovery.Queued && room!=null,"queued at result");
                VisibleLines("결과 화면에 다시 연결 중입니다.");
                VisibleLines("경기 종료");
                Shot("result-disconnect");
                while(page!=Page.Game) {
                    yield return end;
                    CheckThat(Clock<until,"return at result "+problem);
                }
                CheckThat(Clock<recoveredUntil && !room.Seats[me].Ready,"fresh vote on return");
            }
            while(room.ReturnSeconds>0 || System.Array.Exists(room.Seats,s=>!s.Online) || room.Seats[0].Ready) {
                yield return end;
                CheckThat(Clock<until && page==Page.Game && room.Run==1,"all guests return");
            }
            CheckThat(room.Seats.Length==people && Rejoin.SameSeat(before,room) && Wire.Encode(game)==result &&
                room.CanRegroup && room.ReturnSeconds==0,"unchanged final after outage");
            CheckThat(System.Array.Exists(room.Seats,p=>p.Online && p.Name==LongGuest),"full game nickname on return");
            Shot("all-back");
            File.WriteAllText(Path.Combine(folder,kind+"-restored.ok"),"back");
            while(Directory.GetFiles(folder,"*-restored.ok").Length<people) {
                yield return end;
                CheckThat(Clock<until && room.Run==1,"every seat sees original result");
            }
            Debug.Log("FESTIVAL_RESULT_GAP_OK seats="+people+" host="+host);
        }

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
            CheckThat(voteHint && voteHint.text=="선택이 다릅니다\n내 선택  ·  "+(guest?"재경기":"대기실"),"split vote visible");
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
