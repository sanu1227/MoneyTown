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

        IEnumerator CheckShareNavigation(string part)
        {
            var book=turnJournal;
            var t=game.Turn;
            var end=new WaitForEndOfFrame();
            int now=game.Now,ready=t.Ready;
            bool late=part=="late";
            CheckThat(CanReview && book.HasLineup(game)!=late && !book.Pinned,"share entry "+part);
            if(!late) CheckShareHover();
            if(late) CheckThat(ReviewKeys(k=>k==KeyCode.Home),"open shares by key");
            else Select("turnShares");
            yield return end;
            CheckThat(book.Pinned && book.Shares && !PreviewHandOpen && sharesPreview,"pinned share");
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
                    Select("turnPhotoPrev"); yield return end;
                    CheckThat(book.Selected==i+length-1 && book.ChainOnly,"chain-only previous wraps");
                    if(part=="full" && slot==0) Shot("links-enemy");
                    if(part=="full" && slot==1) Shot("links-four");
                    Select("turnPhotoNext"); yield return end;
                    CheckThat(book.Selected==i && book.ChainOnly,"chain-only next wraps");
                    Select(PictureIds[i+1]); yield return end;
                    CheckThat(book.Selected==i+1,"chain-only thumbnail");
                } else {
                    CheckThat(!options.Exists(c=>c.Id=="turnPhotoNext" || c.Id=="turnPhotoPrev"),
                        "no empty arrows on one hit");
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
