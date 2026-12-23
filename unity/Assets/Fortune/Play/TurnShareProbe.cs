#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int shareChecks,chainChecks,chainButtonsSeen,singleLinks;
        readonly Text[] chainButtons=new Text[4];
        readonly string[] chainCopies=new string[4];
        readonly Text[,] shareLabels=new Text[6,3];

        int CheckShareTotals(int team,int enemy)
        {
            var book=turnJournal;
            var t=game.Turn;
            CheckThat(book.HasLineup(game),"remember the previous turn order");
            team+=t.TeamChange; enemy+=t.FoeChange;
            int index=0;
            for(int p=0;p<=game.Count;p++) {
                int seat=book.SeatAt(p),slot=seat+1;
                int hits=t.Hits[slot];
                int start=book.StartOf(game,seat,hits);
                CheckThat(start==(hits>0?index:-1),"first contact by owner "+index+"/"+start);
                int lastTeam=team,lastFoe=enemy;
                for(int j=0;j<hits;j++,index++) {
                    var mark=book.Health(index);
                    CheckThat(mark.TeamBefore==team && mark.FoeBefore==enemy && seat==book.OwnerOf(game,index),
                        "contact ownership or health "+index+" at "+game.RoundKey+" turn "+t.Id);
                    team=mark.TeamAfter; enemy=mark.FoeAfter;
                }
                CheckThat(team-lastTeam==t.Team[slot] && enemy-lastFoe==t.Foe[slot],"one owner and its assists");
            }
            CheckThat(index==book.Count && team==game.Team && enemy==game.Enemy,"whole turn totals");
            return game.Count+1;
        }

        void CheckShareHover()
        {
            var previous=previousMouse;
            bool mouse=focusMouse;
            int position=focus;
            void Point(float x,float y)
            {
                previousMouse=new Vector2(x,y);
                focusMouse=true;
                ui.Begin();
                PaintPage();
            }
            ResetPeek();
            Point(718,110);
            recapSince=Clock-1;
            Point(718,110);
            CheckThat(!sharesPreview && waitForPointer,"stationary cursor should not open a new turn");
            Point(379,554);
            Point(718,110);
            CheckThat(!sharesPreview && !turnJournal.Pinned && recapSince>=0,"skim the total");
            Point(379,554);
            Point(718,110);
            CheckThat(!sharesPreview,"leaving cancels the preview");
            recapSince=Clock-RecapDwell-.01f;
            Point(718,110);
            CheckThat(sharesPreview && !turnJournal.Pinned,"hover total");
            Point(710,164);
            CheckThat(sharesPreview,"bridge to the sheet");
            var column=options.Find(c=>c.Id==ShareIds[0]).Bounds.center;
            Point(column.x,column.y);
            CheckThat(sharesPreview && !turnJournal.Pinned,"keep hover over the opponent");
            CheckPictureButtons();
            Point(379,554);
            CheckThat(!sharesPreview && !options.Exists(c=>c.Id=="turnSheetBody"),"leave the summary");
            Point(468,105);
            CheckThat(!options.Exists(c=>c.Id==PictureIds[0]),"skim detailed ledger");
            recapSince=Clock-RecapDwell-.01f;
            Point(468,105);
            CheckThat(!sharesPreview && options.Exists(c=>c.Id==PictureIds[0]),"hover detailed ledger");
            Point(977,111);
            if(OnNight) {
                testHoldHands=true;
                Point(977,111);
                CheckThat(shownHand==me && !sharesPreview && !options.Exists(c=>c.Id=="turnSheetBody"),"explicit hand wins");
                testHoldHands=null;
                Point(977,111);
            }
            CheckThat(sharesPreview && !turnJournal.Pinned && ReviewAction(ShareIds[0]),"direct link without pinning");
            CheckThat(turnJournal.Pinned && turnJournal.Selected>=0 && ReviewAction("turnPhotoClose"),"exit after hover");
            Point(379,554);
            focusMouse=mouse; previousMouse=previous; focus=position;
        }

        int seatReviews,portraitChecks,pastChecks;
        IEnumerator CheckPastButton(string part)
        {
            var end=new WaitForEndOfFrame();
            var t=game.Turn;
            var book=turnJournal;
            bool complete=true;
            for(int i=0;i<game.Count;i++) complete&=t.Hits[i+1]>0;
            var past=options.Find(c=>c.Id=="turnPast" && c.Active);
            CheckThat(pastLink==complete && (past!=null)==complete,"past button follows totals "+part);
            if(!complete) {
                CheckThat(!ReviewAction("turnPast"),"no partial summary shortcut");
                yield break;
            }
            var bounds=past.Bounds;
            CheckThat(bounds.xMin>236 && bounds.xMax<364 && bounds.yMin>=854 && bounds.yMax<=900 &&
                !options.Exists(c=>c!=past && c.Active && c.Bounds.Overlaps(bounds)),"past button bounds "+part);
            int turn=resultTurn;
            resultTurn--;
            CheckThat(!ReviewAction("turnPast"),"stale summary shortcut");
            resultTurn=turn;
            ticketPointer=bounds.center;
            yield return end;
            CheckThat(!book.Pinned && pastLabel && pastLabel.text=="지난 턴 ›","hover only "+part);
            if(part=="full") Shot("past-shortcut");
            CheckThat(ClickOption(bounds.center),"click summary "+part);
            yield return end;
            CheckThat(PinnedReview && book.Shares && sharesPreview && !pastLink && !ReviewAction("turnPast"),
                "open summary "+part);
            if(part=="full" || part=="late") Shot("past-open-"+part);
            ticketPointer=null;
            CheckThat(ReviewKeys(k=>k==KeyCode.Escape),"close summary "+part);
            yield return end;
            CheckThat(!book.Pinned && !sharesPreview && pastLink,"restore summary shortcut "+part);
            pastChecks++;
        }

        IEnumerator CheckSeatResults(string part)
        {
            var end=new WaitForEndOfFrame();
            var t=game.Turn;
            var book=turnJournal;
            int now=game.Now,ready=t.Ready,team=game.Team,enemy=game.Enemy;
            for(int i=0;i<game.Count;i++) {
                string id=SeatResultIds[i];
                int hits=t.Hits[i+1];
                if(hits==0) {
                    CheckThat(!options.Exists(c=>c.Id==id) && !ReviewAction(id),"no guessed seat "+part);
                    continue;
                }
                var button=options.Find(c=>c.Id==id && c.Active);
                CheckThat(button!=null,"seat link "+part+"/"+i);
                var bounds=button.Bounds;
                if(OnNight) {
                    var portrait=options.Find(c=>c.Id=="nightSeat"+i && c.Active);
                    CheckThat(portrait!=null && !portrait.Bounds.Overlaps(bounds),"separate portrait and result");
                    ticketPointer=portrait.Bounds.center;
                    yield return end;
                    CheckThat(shownHand==i && !book.Pinned,"portrait still shows hand");
                    portraitChecks++;
                }
                var point=new Vector2(bounds.center.x,858);
                ticketPointer=point;
                yield return end;
                CheckThat(!book.Pinned && (!OnNight || shownHand<0),"number does not open hand or photo");
                if(i==0 && (part=="full" || part=="quick")) Shot("seat-order-"+part);
                CheckThat(ClickOption(point),"seat catches click");
                yield return end;
                int first=book.StartOf(game,i,hits);
                CheckThat(PinnedReview && book.ChainOnly && book.ChainOwner==i && book.ChainCount==hits &&
                    first>=0 && book.Selected==first && !ReviewAction(id),"open same actor's chain "+part+"/"+i);
                CheckPictureButtons();
                if(i==0 && part=="full") Shot("seat-order-chain");
                seatReviews++;
                CheckThat(ReviewKeys(k=>k==KeyCode.Escape),"close seat result");
                yield return end;
                CheckThat(!book.Pinned && !book.ChainOnly && game.Now==now && t.Ready==ready &&
                    game.Team==team && game.Enemy==enemy,"review has no cost");
            }
            ticketPointer=null;
            if(OnNight) {
                testHoldHands=true;
                CheckThat(!ReviewAction(SeatResultIds[0]) && !ReviewAction("turnPast"),"Shift wins before redraw");
                yield return end;
                CheckThat(revealHands && seatLinks==0 && !pastLink && !options.Exists(c=>c.Id=="turnPast"),
                    "Shift hides receipt buttons");
                testHoldHands=null;
            }
            showHands=false;
            yield return end;
            CheckThat(seatLinks==0 && !options.Exists(c=>System.Array.IndexOf(SeatResultIds,c.Id)>=0) &&
                !ReviewAction(SeatResultIds[0]) && !pastLink && !options.Exists(c=>c.Id=="turnPast") &&
                !ReviewAction("turnPast"),"respect hidden receipts");
            showHands=true;
            yield return end;
        }

        IEnumerator CheckShareNavigation(string part)
        {
            var book=turnJournal;
            var t=game.Turn;
            var end=new WaitForEndOfFrame();
            int now=game.Now,ready=t.Ready;
            bool late=part=="late";
            CheckThat(CanReview && book.HasLineup(game)!=late && !book.Pinned,"share entry "+part);
            yield return CheckPastButton(part);
            CheckThat(game.Now==now && t.Ready==ready,"summary does not choose or advance "+part);
            if(late) {
                // A newly joined client has no owner links. Inspect that
                // frame directly, before pressing Home on the same screen.
                foreach(string id in SeatResultIds)
                    CheckThat(!options.Exists(c=>c.Id==id) && !ReviewAction(id),"no guessed seat "+part);
                CheckThat(ReviewKeys(k=>k==KeyCode.Home),"open shares by key");
            } else {
                yield return CheckSeatResults(part);
                CheckShareHover();
                Select("turnShares");
            }
            CheckThat(book.Pinned && book.Shares,"share requested "+part);
            yield return end;
            CheckThat(book.Pinned && book.Shares && !PreviewHandOpen && sharesPreview,
                "pinned share "+part+" "+book.Pinned+"/"+book.Shares+"/"+PreviewHandOpen+"/"+sharesPreview);
            CheckPictureButtons();
            Shot("share-"+part);
            if(t.TeamChange!=0 || t.FoeChange!=0 || t.PowerChange!=0) {
                CheckStripLabel(shareLabels[0,0],"추첨");
                CheckStripLabel(shareLabels[0,1],Plus(t.TeamChange));
                CheckStripLabel(shareLabels[0,2],Plus(t.FoeChange));
            }
            for(int slot=0;slot<=game.Count;slot++) {
                string id=ShareIds[slot];
                int owner=slot-1;
                CheckStripLabel(shareLabels[slot+1,0],ShareName(owner));
                CheckStripLabel(shareLabels[slot+1,1],Plus(t.Team[slot]));
                CheckStripLabel(shareLabels[slot+1,2],Plus(t.Foe[slot]));
                if(late || t.Hits[slot]==0) {
                    CheckThat(!options.Exists(c=>c.Id==id && c.Active) && !ReviewAction(id) && book.Shares,"no guessed link");
                    continue;
                }
                Select(id); yield return end;
                int i=book.Selected;
                CheckThat(!book.Shares && book.Pinned && i>=0 && book[i].Order==0 && book.OwnerOf(game,i)==owner,
                    "open correct first hit "+id);
                if(slot==0 && part=="full") Shot("share-rival");
                CheckThat(!ReviewAction(id),"cannot jump from a closed sheet");
                int length=t.Hits[slot];
                CheckThat(book.ChainOnly && book.ChainOwner==owner && book.ChainCount==length &&
                    book.ChainFirst==i && book.FocusSeat<0 && options.Exists(c=>c.Id=="turnPhotoAll"),
                    "chain header "+part+"/"+owner);
                CheckPictureButtons();
                for(int j=0;j<book.Count;j++) {
                    bool present=j>=i && j<i+length;
                    CheckThat(present==options.Exists(c=>c.Id==PictureIds[j] && c.Active),"exact chain button "+j);
                    if(!present) CheckThat(!ReviewAction(PictureIds[j]) && book.Selected==i,"no hidden cross-chain link");
                    else { CheckStripLabel(chainButtons[j-i],chainCopies[j-i]); chainButtonsSeen++; }
                }
                chainChecks++;
                if(length>1) {
                    CheckThat(WheelPicture(PhotoBody.center,1) && book.Selected==i+length-1 &&
                        WheelPicture(PhotoBody.center,-1) && book.Selected==i && book.ChainOnly,
                        "wheel stays in the current chain");
                    Select("turnPhotoPrev"); yield return end;
                    CheckThat(book.Selected==i+length-1 && book.ChainOnly,"chain-only previous wraps");
                    if(part=="full" && slot==0) Shot("links-enemy");
                    if(part=="full" && slot==1) Shot("links-four");
                    Select("turnPhotoNext"); yield return end;
                    CheckThat(book.Selected==i && book.ChainOnly,"chain-only next wraps");
                    Select(PictureIds[i+1]); yield return end;
                    CheckThat(book.Selected==i+1,"chain-only thumbnail");
                } else {
                    CheckThat(!options.Exists(c=>c.Id=="turnPhotoNext" || c.Id=="turnPhotoPrev") &&
                        !WheelPicture(PhotoBody.center,-1) && photoControls.text=="사진 한 장",
                        "single hit has no dead navigation");
                    if(singleLinks++==0) Shot("links-one");
                }
                int held=book.Selected;
                Select("turnPhotoAll"); yield return end;
                CheckThat(book.Selected==held && book.FocusSeat<0 && !book.ChainOnly && book.Pinned &&
                    options.Exists(c=>c.Id==PictureIds[0] && c.Active) &&
                    options.Exists(c=>c.Id==PictureIds[book.Count-1] && c.Active),"return to the same hit on the whole roll");
                Select("turnShares"); yield return end;
                CheckThat(book.Selected<0 && book.Shares,"return to shares");
                shareChecks++;
            }
            if(late) for(int i=0;i<book.Count;i++) CheckThat(book.OwnerOf(game,i)== -2,"late owner unknown");
            Select("turnRecap"); yield return end;
            CheckThat(book.Pinned && !book.Shares && book.Selected<0 && !sharesPreview,"direct ledger access");
            Select("turnShares"); yield return end;
            CheckThat(book.Shares && ReviewKeys(k=>k==KeyCode.Escape),"dismiss shares");
            yield return end;
            CheckThat(!book.Shares && !book.Pinned && game.Now==now && t.Ready==ready,"read without playing a turn");
        }
    }
}
#endif
