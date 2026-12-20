#if FESTIVAL_PROBE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Navigate checks controls in reverse draw order, including disabled
        // covers. Check that a visible button really has the top mouse hit.
        void CheckPictureButtons()
        {
            for(int i=0;i<options.Count;i++) {
                var c=options[i];
                if(!c.Active || !(c.Id.StartsWith("turnPhoto",System.StringComparison.Ordinal) ||
                    c.Id.StartsWith("turnHitPhoto",System.StringComparison.Ordinal) ||
                    System.Array.IndexOf(TurnButtons,c.Id)>=0)) continue;
                for(int j=i+1;j<options.Count;j++)
                    CheckThat(!options[j].Bounds.Contains(c.Bounds.center),c.Id+" covered by "+options[j].Id);
            }
        }

        IEnumerator CheckPictureNavigation(string place)
        {
            var end=new WaitForEndOfFrame();
            var book=turnJournal;
            int now=game.Now,ready=game.Turn.Ready;
            int first=book.Count-book.Known;
            CheckThat(CanReview && book.Pinned && book.Selected==-1 && first>=0 && first<book.Count,
                "open list before inspecting "+place);
            CheckPictureButtons();
            Select(PictureIds[first]); yield return end;
            CheckPictureButtons();
            CheckThat(book.Selected==first && book.Pinned && !PreviewHandOpen &&
                options.Exists(c=>c.Id=="turnSheetBody" && c.Bounds.yMax<586 && !c.Active) &&
                options.Exists(c=>c.Id=="turnPhotoNext"),"inspect selected row "+place);
            Shot("picture-"+place);
            Select("turnPhotoPrev"); yield return end;
            CheckThat(book.Selected==book.Count-1 && ReviewKeys(k=>k==KeyCode.RightBracket),"back to first");
            yield return end;
            CheckThat(book.Selected==first && ReviewKeys(k=>k==KeyCode.LeftBracket),"return to last");
            yield return end;
            CheckThat(book.Selected==book.Count-1 && ReviewKeys(k=>k==KeyCode.JoystickButton5),"shoulder forward");
            yield return end;
            CheckThat(book.Selected==first && ReviewKeys(k=>k==KeyCode.JoystickButton4),"shoulder back");
            yield return end;
            CheckThat(book.Selected==book.Count-1,"last visible");
            Select("turnPhotoClose"); yield return end;
            CheckThat(!book.Pinned && book.Selected<0,"close by mouse");
            Select("turnPhoto"); yield return end;
            CheckThat(book.Selected==first && ReviewKeys(k=>k==KeyCode.Escape),"close by key");
            yield return end;
            CheckThat(!book.Pinned && book.Selected<0,"escape only closes the paper");
            showHands=false;
            CheckThat(!CanReview && !ReviewKeys(k=>k==KeyCode.RightBracket) && !book.Pinned,"hide with hand HUD");
            showHands=true;
            CheckThat(ReviewKeys(k=>k==KeyCode.RightBracket),"key from tickets");
            yield return end;
            Select("turnPhoto"); yield return end;
            CheckThat(book.Pinned && book.Selected==-1 && game.Now==now && game.Turn.Ready==ready &&
                options.Exists(c=>c.Id==PictureIds[first] && c.Active),"review kept tickets unchosen");
        }

        // Find real contacts, including a full twenty-hit turn. Show only
        // hands after combat. The game never receives an injected impact.
        IEnumerator CheckPictures()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; automatic=false; showHands=true;
            network=false; local=null; me=2;
            var seats=new[]{0,1,2,3};
            var route=new NightRoutes(1952);
            var shown=new HashSet<string>();
            var book=turnJournal;
            int longest=0,late=0,opened=0,cleared=0;
            const int need=14;
            for(int run=-1;run<70;run++) {
                bool night=run>=0;
                uint seed=unchecked((uint)(10586+run*4)*2654435761u);
                var match=night?Match.ForNight(seed,seats,route.Next(),31).WithTurns(true,run%6,
                    party:run%9==3,waiver:run%9==4):new Match(188,seats).WithTurns(true,0);
                game=match.State;
                nightMode=night;
                Go(Page.Game);
                int guard=80000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    var t=game.Turn;
                    book.Observe(game);
                    if(!game.Picking) {
                        CheckThat(book.Selected<0 && !book.Pinned && !CanReview,"review outside selection");
                        match.Tick(); continue;
                    }
                    if(t.Number>1) {
                        int count=book.Count;
                        bool full=count==20 && longest<20;
                        longest=Mathf.Max(longest,count);
                        if(full || !shown.Contains(night?"road":"quick")) {
                            displayAt=Clock+115;
                            yield return end;
                            string name=full?"full":night?"road":"quick";
                            shown.Add(name);
                            Select("turnRecap"); yield return end;
                            Shot("ledger-"+name);
                            yield return CheckPictureNavigation(name);
                            Select("turnRecap"); yield return end;
                        }
                        bool changed=false;
                        int now=game.Now;
                        for(int i=0;i<count;i++) {
                            var h=book[i];
                            string test=!night?null:
                                NightBonus.Is(h.Source-1)?"gift":
                                HasPair(h)?"duet":
                                HasRibbon(h)?"ribbon":
                                h.Tape>0?"tape":
                                h.Aid>0?"aid":
                                h.Blocked>0?"guard":
                                h.Overflow>0?"over":
                                h.Original!=h.To?"redirect":
                                book.StreetAt(i).Spill>0?"splash":
                                h.From==h.To && h.From>=0?"self":
                                h.From<0?"opponent":h.Order==3?"fourth":null;
                            if(test==null || !shown.Add(test)) continue;
                            if(!changed) { displayAt=Clock+115; yield return end; }
                            feedback=opened%3;
                            if(!book.Pinned) { Select("turnRecap"); yield return end; }
                            Select(PictureIds[i]); yield return end;
                            CheckThat(book.Selected==i && book.Pinned && CanReview && !PreviewHandOpen &&
                                t.Ready==0 && game.Now==now,"photo without time advance "+test);
                            var desc=PhotoNote(h,book.StreetAt(i),book.Health(i));
                            CheckThat(!string.IsNullOrEmpty(desc) && desc.Length<108,"photo reason "+test);
                            if(test=="guard" && h.To>=0 && book.Health(i).TeamAfter>1)
                                CheckThat(desc.Contains("피해 "+(h.Blocked-h.Delta)+" 중 방어 "+h.Blocked),"pre-guard loss");
                            Shot("frame-"+test);
                            opened++;
                            changed=true;
                        }
                        if(full) {
                            book.Reset(); book.Observe(game);
                            yield return end;
                            Select("turnRecap"); yield return end;
                            late=book.Known;
                            CheckThat(book.Count==20 && late==12 && !ReviewAction(PictureIds[7]) &&
                                book.Selected<0 && !options.Exists(c=>c.Id==PictureIds[7] && c.Active),"missing contacts");
                            Shot("ledger-late");
                            yield return CheckPictureNavigation("late");
                            Select(PictureIds[19]); yield return end;
                            CheckThat(!options.Exists(c=>c.Id==PictureIds[4] && c.Active),"missing timeline button");
                            Shot("frame-late");
                            changed=true;
                        }
                        if(changed) {
                            Select("turnGuide"); yield return end;
                            CheckThat(turnGuide && !CanReview && !ReviewKeys(k=>k==KeyCode.LeftBracket),"guide priority");
                            Select("turnGuide"); yield return end;
                        }
                        if(!night) break;
                    }
                    bool reviewing=book.Selected>=0;
                    for(int seat=0;seat<4;seat++) CheckThat(match.Stamp(seat,t.Id,5+seat),"pose accepted beside photo");
                    match.Tick();
                    book.Observe(game);
                    if(reviewing) {
                        CheckThat(book.Selected<0 && !book.Pinned && !CanReview,"advance closes review");
                        cleared++;
                    }
                }
                CheckThat(guard>0,"picture search stopped");
                if(shown.Count>=need+1 && longest==20) break;
            }
            CheckThat(longest==20 && late==12 && shown.Count>=need+1 && cleared>0,
                "picture coverage "+longest+"/"+late+" labels "+string.Join(",",shown));
            Debug.Log("FESTIVAL_PICTURES_OK quick=1 night=1 longest="+longest+" joined="+late+
                " examples="+opened+" advance="+cleared+" cases="+string.Join(",",shown));
        }
    }
}
#endif
