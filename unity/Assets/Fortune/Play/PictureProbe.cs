#if FESTIVAL_PROBE
using System.Collections;
using System.Collections.Generic;
using C=Sillyeok.NightCatalog;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        UnityEngine.UI.Text pictureCard,pictureRate,pictureTitle,pictureCaption,pictureOdds,pictureNote;
        UnityEngine.UI.Text photoTeamLife,photoFoeLife,photoCalculation,photoFrom,photoTo;
        UnityEngine.UI.Text pictureMoment,photoUnitLife,photoUnitTitle;
        UnityEngine.UI.Text photoScope,photoNet,photoImpact,photoControls;
        int totalCaptions,wideHits,differentHits;
        UnityEngine.UI.Text photoCharge;
        int chargedPhotos,spentPhotos,chargeCombined;
        int momentRows;
        int photoGesture;
        int ingredientCount;
        readonly UnityEngine.UI.Text[] ingredientLabels=new UnityEngine.UI.Text[3];
        readonly int[] ingredientCodes=new int[3];

        // Check both skill slots, both menu orders, all pairs of clothing
        // slots, and both levels of the set with three pieces equipped.
        void CheckPhotoParts()
        {
            var k=new NightKit();
            System.Array.Fill(k.Items,-1);
            int cases=0,negative=0;
            void Expect(int code,int x,int y,int z=-1) {
                int count=PhotoParts(k,code,out int a,out int b,out int c);
                CheckThat(count==(z<0?2:3) && a==x && b==y && c==z,"recipe parts "+code);
                cases++;
            }
            void NoParts(int code) {
                CheckThat(PhotoParts(k,code,out _,out _,out _)==0,"mismatched gear "+code);
                negative++;
            }
            for(int family=0;family<C.Families;family++) {
                int offset=family*C.PerFamily;
                for(int slot=2;slot<=3;slot++) for(int blend=0;blend<=1;blend++) {
                    for(int w=1;w<=2;w++) for(int s=3;s<=5;s++) {
                        k.Items[1]=offset+w;
                        k.Items[slot]=(blend==0?family:C.Partners[family])*C.PerFamily+s;
                        int id=C.FormBase+2*family+blend;
                        Expect(id,k.Items[1],k.Items[slot]);
                        NoParts(id^1);
                        k.Items[slot]=-1;
                    }
                }
                for(int x=3;x<=5;x++) for(int y=3;y<=5;y++) if(x!=y) {
                    k.Items[2]=offset+x;
                    k.Items[3]=offset+y;
                    int code=NightRecipe.Start+NightRecipe.Id(k);
                    Expect(code,k.Items[2],k.Items[3]);
                    NoParts(code+1);
                }
                k.Items[2]=k.Items[3]=-1;
                int set=C.SuitBase+2*family;
                for(int gap=0;gap<3;gap++) {
                    for(int i=0;i<3;i++) k.Items[7+i]=i==gap?-1:offset+9+i;
                    Expect(set,offset+(gap==0?10:9),offset+(gap==2?10:11));
                    NoParts(set+1);
                }
                k.Items[9]=offset+11;
                for(int pieces=0;pieces<2;pieces++) Expect(set+pieces,offset+9,offset+10,offset+11);
                NoParts(offset+1);
            }
            Debug.Log("FESTIVAL_PHOTO_PARTS_OK recipes="+cases+" ignored="+negative);
        }
        // Navigate checks controls in reverse draw order, including disabled
        // covers. Check that a visible button really has the top mouse hit.
        void CheckPictureButtons()
        {
            if(PinnedReview) {
                int cover=options.FindIndex(c=>c.Id=="turnReviewBackdrop" && !c.Active);
                CheckThat(cover>=0 && options[cover].Bounds.Contains(new Vector2(12,499)) &&
                    options[cover].Bounds.Contains(new Vector2(1589,303)),"pinned background catches stray clicks");
                CheckThat(options.FindAll(c=>System.Array.IndexOf(TurnButtons,c.Id)>=0 && c.Active).Count==4,
                    "four choices while reviewing");
                CheckThat(options.FindIndex(c=>c.Id=="turnPhotoClose" && c.Active)>cover,"dismiss above cover");
            }
            for(int i=0;i<options.Count;i++) {
                var c=options[i];
                if(!c.Active || !(c.Id.StartsWith("turnPhoto",System.StringComparison.Ordinal) ||
                    c.Id.StartsWith("turnHitPhoto",System.StringComparison.Ordinal) ||
                    c.Id.StartsWith("turnShare",System.StringComparison.Ordinal) ||
                    System.Array.IndexOf(TurnButtons,c.Id)>=0)) continue;
                for(int j=i+1;j<options.Count;j++)
                    CheckThat(!options[j].Bounds.Contains(c.Bounds.center),c.Id+" covered by "+options[j].Id);
            }
        }

        int groupHot,groupRows,groupFirst,groupLast;
        readonly UnityEngine.UI.Text[,] rowText=new UnityEngine.UI.Text[20,4];

        IEnumerator CheckLedger(string place)
        {
            var end=new WaitForEndOfFrame();
            var book=turnJournal;
            bool mouse=focusMouse;
            int position=focus,now=game.Now,ready=game.Turn.Ready;
            var previous=previousMouse;
            var paper=options.Find(c=>c.Id=="turnSheetBody");
            CheckThat(paper!=null && !paper.Active && paper.Bounds.yMax<586,"paper above tickets");
            int repeats=0,changed=0,shown=0,cut=book.ColumnBreak();
            for(int i=0;i<book.Count;i++) {
                var choice=options.Find(c=>c.Id==PictureIds[i]);
                if(book[i]==null) {
                    CheckThat(choice==null,"unavailable picture has no row");
                    continue;
                }
                for(int j=0;j<4;j++) {
                    var label=rowText[i,j];
                    if(j==0 && book.SameSender(i) && i!=cut) {
                        CheckThat(label.text.EndsWith("연쇄"),"repeat marker");
                        repeats++;
                    }
                    var generator=label.cachedTextGenerator;
                    CheckThat(generator.lineCount==1 && generator.characterCountVisible>=label.text.Length &&
                        generator.fontSizeUsedForBestFit>=16,"row legibility "+place+" "+i+" "+j+
                        " "+label.text+" font="+generator.fontSizeUsedForBestFit);
                }
                if(book.Follows(i) && !book.SameSender(i)) changed++;
                CheckThat(choice!=null && choice.Active && paper.Bounds.Contains(choice.Bounds.center) &&
                    choice.Bounds.height>=36,"selectable receipt row");
                shown++;
            }
            // Measure every rendered label before repainting the pooled text.
            for(int i=0;i<book.Count;i++) {
                if(book[i]==null) continue;
                var choice=options.Find(c=>c.Id==PictureIds[i]);
                focusMouse=true;
                previousMouse=choice.Bounds.center;
                // Read the injected cursor in the same paint. At the start of
                // a new frame Actions samples the real desktop pointer again.
                ui.Begin();
                PaintPage();
                var s=new TurnJournal.Sequence(book,game,i);
                CheckThat(groupHot==i && groupRows==s.Last-s.First+1 && groupFirst==s.First &&
                    groupLast==s.Last && book.Pinned && book.Selected<0 &&
                    game.Now==now && game.Turn.Ready==ready,"preview exactly one chain "+i);
                if(((place=="full" || place=="late") && i==10) || (place=="road" && i==0)) {
                    focusMouse=false; previousMouse=ui.Pointer();
                    focus=options.FindIndex(c=>c.Id==PictureIds[i]);
                    yield return end;
                    CheckThat(groupHot==i,"same contact on keyboard");
                    Shot("ledger-focus-"+place);
                }
            }
            CheckThat(shown==book.Known,"all available lines");
            previousMouse=previous; focusMouse=mouse; focus=position;
            yield return end;
            Debug.Log("FESTIVAL_LEDGER_OK "+place+" contacts="+shown+" repeats="+repeats+" changed="+changed);
        }

        IEnumerator CheckFriendNavigation(string place)
        {
            var end=new WaitForEndOfFrame();
            var book=turnJournal;
            var t=game.Turn;
            int now=game.Now,ready=t.Ready,shown=0,empty=0;
            int first=-1,last=-1,most=-1;
            for(int i=0;i<game.Count;i++) {
                string id=FriendPictureIds[i];
                int count=book.SeatCount(i);
                CheckThat(options.Exists(c=>c.Id==id && c.Active==(count>0)) &&
                    !options.Exists(c=>c.Id=="nightSeat"+i && c.Active),"friend action "+i);
                if(count==0) {
                    CheckThat(!ReviewAction(id) && book.FocusSeat<0,"empty friend");
                    empty++;
                    continue;
                }
                if(first<0) first=i;
                last=i;
                if(most<0 || count>book.SeatCount(most)) most=i;
                Select(id); yield return end;
                CheckPictureButtons();
                int index=book.Selected;
                CheckThat(book.FocusSeat==i && book.Involves(index,i) && book.SeatCount(i,index)==1 &&
                    options.Exists(c=>c.Id=="turnPhotoAll") && !PreviewHandOpen,"focused participant");
                for(int j=0;j<book.Count;j++) {
                    string slot=PictureIds[j];
                    bool active=options.Exists(c=>c.Id==slot && c.Active);
                    CheckThat(active==book.Involves(j,i),"visible participant timeline "+j);
                    if(!active) CheckThat(!ReviewAction(slot) && book.Selected==index,"no ghost jumps");
                }
                var middle=PhotoBody.center;
                if(count>1) {
                    CheckThat(WheelPicture(middle,1) && book.SeatCount(i,book.Selected)==count &&
                        WheelPicture(middle,-1) && book.Selected==index && book.FocusSeat==i,
                        "wheel keeps the friend filter");
                    Select("turnPhotoPrev"); yield return end;
                    CheckThat(book.SeatCount(i,book.Selected)==count && book.Involves(book.Selected,i),"last for actor");
                    Select("turnPhotoNext"); yield return end;
                    CheckThat(book.Selected==index && book.FocusSeat==i,"first for actor");
                } else {
                    CheckThat(!WheelPicture(middle,-1) && photoControls.text=="사진 한 장" &&
                        !options.Exists(c=>c.Id=="turnPhotoNext" || c.Id=="turnPhotoPrev"),
                        "single friend photo stays put");
                }
                Select(i==first?"turnPhotoAll":id); yield return end;
                CheckThat(book.FocusSeat<0 && book.Selected==index && book.Pinned,"unfiltered photo");
                Select("turnPhoto"); yield return end;
                CheckThat(book.Selected<0 && book.Pinned,"return to list");
                shown++;
            }
            CheckThat(first>=0 && ReviewKeys(k=>k==KeyCode.PageDown) && book.FocusSeat==first,"first friend");
            yield return end;
            if(shown>1) {
                CheckThat(ReviewKeys(k=>k==KeyCode.PageUp) && book.FocusSeat==last,"prior friend");
                CheckThat(ReviewKeys(k=>k==KeyCode.JoystickButton3) && book.FocusSeat==first,"next friend");
                CheckThat(ReviewKeys(k=>k==KeyCode.JoystickButton2) && book.FocusSeat==last,"last friend");
            }
            CheckThat(ReviewKeys(k=>k==KeyCode.Home) && book.FocusSeat<0,"home to all");
            yield return end;
            Select(FriendPictureIds[most]); yield return end;
            if(place=="late") {
                int k=book.Selected;
                CheckThat(k>0 && book[k-1]!=null && PhotoMove(book[k-1])==PhotoMove(book[k]) &&
                    PhotoNote(book[k],book.StreetAt(k),book.Health(k))=="같은 효과 한 번 더 발동",
                    "two successive contacts of the same move");
            }
            Shot("friend-"+place);
            CheckThat(t.Ready==ready && game.Now==now && CanReview && book.Pinned && book.FocusSeat==most,"no stamp or clock");
            Select("turnPhoto"); yield return end;
            CheckThat(book.FocusSeat<0 && book.Selected<0 && book.Pinned,"leave friend by list");
            Debug.Log("FESTIVAL_FRIEND_PICTURES_OK "+place+" people="+shown+" empty="+empty+
                " total="+book.Count+" saved="+book.Known+" follow="+book.SeatCount(most));
        }

        IEnumerator CheckPictureNavigation(string place)
        {
            var end=new WaitForEndOfFrame();
            var book=turnJournal;
            int now=game.Now,ready=game.Turn.Ready;
            int first=book.Count-book.Known;
            CheckThat(CanReview && book.Pinned && book.Selected==-1 && first>=0 && first<book.Count,
                "open list before inspecting "+place);
            var middle=PhotoBody.center;
            CheckThat(!WheelPicture(middle,1) && book.Selected==-1,"wheel leaves list open");
            CheckPictureButtons();
            yield return CheckLedger(place);
            yield return CheckFriendNavigation(place);
            Select(PictureIds[first]); yield return end;
            CheckPictureButtons();
            CheckThat(book.Selected==first && book.Pinned && !PreviewHandOpen &&
                options.Exists(c=>c.Id=="turnSheetBody" && c.Bounds.yMax<586 && !c.Active) &&
                options.Exists(c=>c.Id=="turnPhotoNext"),"inspect selected row "+place);
            var hints=photoControls.cachedTextGenerator;
            CheckThat(hints.lineCount==1 && hints.fontSizeUsedForBestFit>=18 &&
                photoControls.text.Contains("휠")==(book.Known>1),"photo navigation hint "+place);
            CheckThat(!WheelPicture(middle,0) && !WheelPicture(new Vector2(140,310),1) &&
                !WheelPicture(new Vector2(480,650),-1) && book.Selected==first,"outside photo stays still");
            Shot("picture-"+place);
            if(book.Known>1) {
                CheckThat(WheelPicture(middle,-8) && book.Selected==first+1,"one step per wheel sample");
                yield return end;
                if(place=="full") Shot("wheel-next");
                CheckThat(WheelPicture(middle,1) && book.Selected==first &&
                    WheelPicture(middle,1) && book.Selected==book.Count-1,"wheel to last known picture");
                yield return end;
                CheckThat(WheelPicture(middle,-1) && book.Selected==first,"skip missing pictures");
                yield return end;
                if(place=="late") Shot("wheel-rejoin");
            }
            CheckThat(game.Now==now && game.Turn.Ready==ready && book.Pinned,"wheel never stamps");
            Debug.Log("FESTIVAL_PICTURE_WHEEL_OK "+place+" first="+(first+1)+" saved="+book.Known);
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
            CheckThat(!book.Pinned && book.Selected<0 && book.FocusSeat<0 &&
                !options.Exists(c=>c.Id=="turnReviewBackdrop") &&
                !ReviewAction(FriendPictureIds[me]) &&
                !options.Exists(c=>System.Array.IndexOf(FriendPictureIds,c.Id)>=0) &&
                (!OnNight || options.Exists(c=>c.Id=="nightSeat"+me && c.Active)),"close by mouse");
            Select("turnPhoto"); yield return end;
            CheckThat(book.Selected==first && ReviewKeys(k=>k==KeyCode.Escape),"close by key");
            yield return end;
            CheckThat(!book.Pinned && book.Selected<0 && !WheelPicture(middle,1),"escape only closes the paper");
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
        IEnumerator CheckBanter()
        {
            var end=new WaitForEndOfFrame();
            int lines=0,answers=0,groups=0,quiet=0,speakers=0,rivals=0;
            var guide=new NightRoutes(9090);
            for(int count=2;count<=4;count++) for(int pick=5;pick<=9;pick++) {
                var seats=count==2?new[]{0,1}:count==3?new[]{1,2,3}:new[]{0,1,2,3};
                bool split=pick==9;
                bool night=pick==7 || count==3;
                uint seed=(uint)(590+count*10+pick);
                var match=night?Match.ForNight(seed,seats,guide.Next(),31).WithTurns(true):new Match(seed,seats).WithTurns(true);
                game=match.State;
                me=count-1; nightMode=night;
                Go(Page.Game);
                displayAt=Clock+180;
                int guard=10000;
                var book=turnJournal;
                book.Reset();
                var turn=game.Turn;
                while(!game.Picking && --guard>0) match.Tick();
                CheckThat(guard>0,"start test hand");
                for(int i=0;i<count;i++) CheckThat(match.Stamp(i,turn.Id,split?5+i%2:pick),"banter picks");
                match.Tick();
                while(turn.Step!=TurnStep.Showing && --guard>0) match.Tick();
                CheckThat(guard>0,"show all picks");
                yield return end;
                var set=new HashSet<string>();
                for(int i=0;i<count;i++) {
                    var label=seatBoasts[i];
                    string expected="“"+TurnBanter.Line(turn,i)+"”";
                    CheckStripLabel(label,expected);
                    CheckThat(set.Add(expected),"unique line "+pick);
                    lines++;
                }
                CheckThat(groupResult==null && book.Reply==null,"wait for actual contacts");
                if(count==4) Shot("banter-pick"+pick);
                int last=-1;
                while(!game.Picking && game.Phase==Phase.Fight && --guard>0) {
                    match.Tick();
                    book.Observe(game);
                    if(turn.Step!=TurnStep.Acting || turn.Position<=last || game.Now-turn.At<2) continue;
                    yield return end;
                    var flow=visibleTurn;
                    if(!flow.Preparing || flow.Position!=turn.Position) continue;
                    last=flow.Position;
                    CheckTurnStrip();
                    for(int i=0;i<count;i++) {
                        if(flow.Owner==i && flow.Hits(i)==0) {
                            CheckStripLabel(seatBoasts[i],"“"+TurnBanter.Line(turn,i)+"”");
                            speakers++;
                        } else {
                            CheckThat(seatBoasts[i]==null,"only the acting seat speaks");
                            if(flow.Hits(i)==0) {
                                CheckThat(seatRoles[i]!=null,"waiting gesture or role remains visible");
                                bool special=turn.Star==i || turn.StandIn==i+1;
                                CheckStripLabel(seatRoles[i],special?seatRoles[i].text:Gestures[turn.Picks[i]-5]);
                                quiet++;
                            }
                        }
                    }
                    if(flow.Owner<0) rivals++;
                    if(count==4 && last==0 && pick==9) Shot("banter-focus");
                }
                CheckThat(guard>0 && game.Picking && book.Known==book.Count,"complete first hand "+count+"/"+pick);
                yield return end;
                CheckThat(book.Ready(game) && (book.Reply==null)==split,"genuine chorus");
                if(split) {
                    CheckThat(groupResult==null,"no group on two different promises");
                    continue;
                }
                groups++;
                CheckStripLabel(groupResult,"“"+Outtake.Boasts[pick-5]+"”    →    "+book.Reply);
                if(count==4) Shot("banter-answer"+pick);
                Select("turnRecap"); yield return end;
                CheckThat(book.Pinned && groupResult==null,"ledger has priority");
                Select("turnRecap"); yield return end;
                showHands=false; yield return end;
                CheckThat(groupResult==null,"match hand setting");
                showHands=true; yield return end;
                CheckThat(groupResult!=null && turn.Ready==0,"answer returns without stamping");
                answers++;
            }
            CheckThat(quiet>0 && speakers>0 && rivals>0,"waiting, crew and rival turns covered");
            Debug.Log("FESTIVAL_BANTER_OK hands=15 lines="+lines+" groups="+groups+" answers="+answers+
                " quiet="+quiet+" speakers="+speakers+" rivals="+rivals);
        }

        IEnumerator CheckNeutralStrip()
        {
            var end=new WaitForEndOfFrame();
            var saved=new HashSet<string>();
            var route=new NightRoutes(41163);
            int labels=0,pairs=0,hold=0;
            var required=new[]{"lost","gained","guard","waste","quick","cancel","unknown","before","impact"};
            for(int run=-3;run<24;run++) {
                int size=run<0?5+run:4;
                var seats=size==2?new[]{0,1}:size==3?new[]{0,1,2}:new[]{0,1,2,3};
                uint seed=unchecked((uint)(4342+run)*2654435761u);
                nightMode=run>=0;
                me=size-1;
                var match=nightMode?Match.ForNight(seed,seats,route.Next(),31).WithTurns(true,run%6):
                    new Match(seed,seats).WithTurns(true,0);
                game=match.State;
                Go(Page.Game);
                turnJournal.Reset();
                int guard=90000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    var t=game.Turn;
                    turnJournal.Observe(game);
                    if(game.Picking) {
                        bool rendered=false;
                        for(int i=0;i<size;i++) {
                            int hits=t.Hits[i+1];
                            if(hits<=0 || t.Team[i+1]!=0 || t.Foe[i+1]!=0) continue;
                            var line=TurnBalance.Read(turnJournal,game,i,hits);
                            string key=line.Paired?line.First<0?"lost":"gained":
                                line.Label.Contains("방어")?"guard":line.Label.Contains("초과")?"waste":
                                !nightMode && line.Label.EndsWith(" 회복 +0",System.StringComparison.Ordinal)?"quick":line.Label.Contains("상쇄")?"cancel":null;
                            if(key==null || !saved.Add(key)) continue;
                            displayAt=Clock+115;
                            yield return end;
                            CheckTurnStrip();
                            CheckStripLabel(seatReason[i],line.Label);
                            if(line.Paired) {
                                CheckStripLabel(seatOpposites[i,0],line.Lead);
                                CheckStripLabel(seatOpposites[i,1],line.Tail);
                                CheckThat(seatOpposites[i,0].rectTransform.position.x<seatOpposites[i,1].rectTransform.position.x,
                                    "opposing amounts in contact order");
                                pairs++;
                            } else CheckThat(seatOpposites[i,0]==null && seatOpposites[i,1]==null,"no stale opposing pair");
                            Shot("balance-"+key);
                            labels++;
                            rendered=true;
                        }
                        if(rendered && saved.Add("unknown")) {
                            turnJournal.Reset();
                            turnJournal.Observe(game);
                            yield return end;
                            int count=0;
                            for(int i=0;i<size;i++) if(seatReason[i]!=null) {
                                CheckStripLabel(seatReason[i],"체력 합계 0");
                                count++;
                            }
                            CheckThat(count>0,"late join zero total");
                            Shot("balance-unknown");
                        }
                        for(int i=0;i<size;i++) CheckThat(match.Stamp(i,t.Id,5+i),"stamp after neutral total");
                    }
                    int actor=game.Actor;
                    var prev=game.Latest;
                    match.Tick();
                    var h=game.Latest;
                    if(!saved.Contains("before") && nightMode && InFight && h!=null && h!=prev &&
                        h.Order==0 && actor>=0 && h.Delta==0 && h.Overflow>0) {
                        displayAt=Clock+115;
                        turnJournal.Observe(game);
                        yield return end;
                        CheckThat(seatReason[actor]==null && visibleTurn.Hits(actor)==0,"reason not shown in flight");
                        Shot("balance-before"); saved.Add("before");
                        for(int k=0;k<HitBeat.Flight;k++) match.Tick();
                        yield return end;
                        CheckThat(visibleTurn.Hits(actor)==1 && seatReason[actor]!=null &&
                            seatReason[actor].text.Contains("초과"),"reason on landing");
                        Shot("balance-impact"); saved.Add("impact"); hold++;
                    }
                }
                CheckThat(guard>0,"neutral script finishes");
                if(saved.IsSupersetOf(required)) break;
            }
            CheckThat(saved.IsSupersetOf(required) && hold==1 && pairs==2,"neutral scenes "+string.Join(",",saved));
            Debug.Log("FESTIVAL_BALANCE_OK labels="+labels+" pairs="+pairs+" late=1 flight=1");
        }

        void CheckPhotoBorder()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var v=default(UnityEngine.UIVertex);
            int checkedLayers=0;
            float gap=float.PositiveInfinity;
            for(int hero=0;hero<4;hero++)
                for(int verb=5;verb<=8;verb++)
                    for(int tick=0;tick<=20;tick++)
                        for(int layer=0;layer<2;layer++) {
                            float pop=tick*.05f;
                            var point=PhotoContact(642+pop*8,pop);
                            float diameter=440*(layer==0?PhotoWake:PhotoFlash);
                            mesh.Clear();
                            var art=new DuoArt(mesh,new Rect(0,0,diameter,diameter),255,440,440);
                            art.ContactArt(hero,Vector2.right,PhotoTravel(pop),layer==1,default,verb);
                            for(int j=0;j<mesh.currentVertCount;j++) {
                                mesh.PopulateUIVertex(ref v,j);
                                float x=point.x+v.position.x,y=point.y-v.position.y;
                                // A self hit moves the same artwork at most 136 units left.
                                gap=Mathf.Min(gap,Mathf.Min(Mathf.Min(x-136-223,777-x),Mathf.Min(y-201,508-y)));
                            }
                            checkedLayers++;
                        }
            CheckThat(gap>=3,"photo frame clearance "+gap);
            Debug.Log("FESTIVAL_PHOTO_BORDER_OK layers="+checkedLayers+" gap="+gap);
        }

        void CheckPhotoLife(int i)
        {
            var h=turnJournal[i];
            var turn=game.Turn;
            int net=turn.FoeChange;
            foreach(int value in turn.Foe) net+=value;
            CheckStripLabel(photoScope,(turn.Number-1)+"턴   합계");
            CheckStripLabel(photoNet,"적  "+Plus(net));
            CheckThat(photoScope.cachedTextGenerator.fontSizeUsedForBestFit>=20,"legible turn total");
            totalCaptions++;
            int after=turnJournal.ChargeAfter(i),gain=after-h.ChargeBefore;
            bool spent=h.Partner>=0 && gain<0;
            CheckThat(after>=0 && after<=game.Capacity,"photo meter bounds");
            if(spent || h.From>=0 && gain>0 && (h.Blunder || gain>=2)) {
                string note=spent?"사용":Plus(gain)+"칸";
                CheckStripLabel(photoCharge,"합동기 "+note+"   "+h.ChargeBefore+" → "+after);
                CheckThat(photoCharge.cachedTextGenerator.fontSizeUsedForBestFit>=19,"legible meter change");
                if(spent && ++spentPhotos==1) Shot("meter-photo-duet");
                if(!spent && ++chargedPhotos==1) Shot("meter-photo-earned");
                if(photoCalculation!=null && ++chargeCombined==1) Shot("meter-photo-both");
            } else CheckThat(photoCharge==null,"standard charge needs no extra line");
            int spill=turnJournal.StreetAt(i).Spill;
            if(spill!=0) {
                int targets=1;
                for(int k=0;k<Trip.Units;k++) if((spill&(1<<k))!=0) targets++;
                CheckStripLabel(photoImpact,targets+"마리 총 "+Plus(h.Delta));
                CheckThat(photoImpact.cachedTextGenerator.fontSizeUsedForBestFit>=32,"legible group hit");
                wideHits++;
                if(h.Delta!=net) differentHits++;
            }
            var hp=turnJournal.Health(i);
            if(h.To>=0 || hp.TeamBefore!=hp.TeamAfter)
                CheckStripLabel(photoTeamLife,hp.TeamBefore+"   →   "+hp.TeamAfter);
            else CheckThat(photoTeamLife==null,"omit unchanged bystanders");
            if(h.To<0 || hp.FoeBefore!=hp.FoeAfter)
                CheckStripLabel(photoFoeLife,hp.FoeBefore+"   →   "+hp.FoeAfter);
            else CheckThat(photoFoeLife==null,"omit unchanged opposition");
            if(Street && h.To<0 && h.Cause!=Technique.Overtime && hp.TeamBefore==hp.TeamAfter) {
                CheckThat(turnJournal.UnitHealth(game,i,out int a,out int b),"pictured target");
                CheckStripLabel(photoUnitTitle,StreetTarget(turnJournal.StreetAt(i).To));
                CheckStripLabel(photoUnitLife,a+"   →   "+b);
                CheckThat(photoUnitTitle.cachedTextGenerator.fontSizeUsedForBestFit>=20 &&
                    photoUnitLife.cachedTextGenerator.fontSizeUsedForBestFit>=28,"legible target health");
            } else CheckThat(photoUnitTitle==null && photoUnitLife==null,"team takes precedence");
            bool both=h.To<0 && hp.TeamBefore!=hp.TeamAfter && h.Aid==0;
            bool math=both || h.Aid>0 || OnNight && h.Raw!=h.Delta || h.Delta==0 && turnJournal.ActionColumn(i)==2;
            CheckThat((photoCalculation!=null)==math,"only explain a modification");
            if(math) CheckStripLabel(photoCalculation,photoCalculation.text);
            if(both) {
                CheckThat(Trip.Band.Matches(h) && !pictureNote.text.Contains("씩완장"),"split health cause");
                CheckStripLabel(photoCalculation,NightBand.Outcome(game.Turn.Level,Trip.Band.Face)+
                    "    →    우리 팀 "+Plus(hp.TeamAfter-hp.TeamBefore));
            }
            CheckStripLabel(pictureNote,pictureNote.text);
        }

        IEnumerator CheckPhotoOdds()
        {
            var end=new WaitForEndOfFrame();
            var shown=new HashSet<string>();
            var names=new[]{"파도랜드단골","대관람차조종","팝콘만열통째","사탕먹고도망"};
            var book=turnJournal;
            var joined=new TurnJournal();
            int rules=0,columns=0,labels=0,rejoined=0,excluded=0,turns=0;
            var required=new[]{"pair","third","four","popular","full","duo","self","event","chain","foe","gift","attack"};
            int gestures=0,quiet=0,doubleVerbs=0,doubled=0,protectedMoves=0;
            int members=0,smallest=99,summaries=0;
            feedback=2;
            nightMode=false;
            // Seed 64 reaches a semifinal twin stamp where Apology heals
            // the opponent hit by the duet, bypassing the usual trigger.
            for(int run=0;run<64;run++) {
                int n=2+run%3;
                var seats=new int[n];
                for(int i=0;i<n;i++) seats[i]=i;
                var match=new Match((uint)(run+1),seats).WithTurns(true,0);
                game=match.State;
                me=n-1;
                network=run%2!=0;
                room=new Report {Playing=true,State=game,Seats=new Seat[n],Self=me};
                for(int i=0;i<n;i++) room.Seats[i]=new Seat {Hero=i,Name=names[i],Online=true};
                // Synthetic rooms do not pass through Practice or Online.
                // Reset their forecasts just as a new tournament would.
                ClearOdds();
                Go(Page.Game);
                book.Reset();
                int guard=27500;
                bool plain=false;
                while(game.Phase!=Phase.Result && --guard>0) {
                    var turn=game.Turn;
                    book.Observe(game);
                    if(!game.Picking) {
                        if(turn.Step==TurnStep.Acting) plain=turn.Kind==Surprise.Normal && turn.Gilded==0;
                        match.Tick();
                        continue;
                    }
                    // Use actual room sizes and rules. The photo tests below
                    // can leave the previous rule's percentages on the board.
                    int kind=game.Rule==MarketRule.Popular?3:game.Rule==MarketRule.Knot?2:
                        game.Rule==MarketRule.Tonic?1:0;
                    int example=1<<(kind==3?9:3*kind+n-2);
                    if((summaries&example)==0) {
                        int now=game.Now;
                        ToggleTurnGuide();
                        float until=Clock+16;
                        do { yield return end; }
                        while(openingWins<0 && Clock<until);
                        CheckThat(openingWins>=0,"new room forecast ready "+kind+"/"+n);
                        CheckOdds();
                        CheckSummaryRules();
                        Shot("personal-"+kind+"-"+n);
                        ToggleTurnGuide();
                        CheckThat(!turnGuide && now==game.Now && game.Picking,"inspect a public chance without acting");
                        summaries|=example;
                    }
                    if(turn.Number>1) {
                        turns++;
                        CheckThat(book.Ready(game) && book.QuickRule==(plain?game.Rule:-1),"saved table after shuffle");
                        joined.Reset();
                        joined.Observe(game);
                        for(int i=0;i<book.Count;i++) {
                            var hit=book[i];
                            bool basic=hit.From>=0 && hit.Order==0 && (hit.Cause==Technique.Basic || hit.Cause==Technique.Duet);
                            int column=!plain || !basic?-1:hit.To<0?(hit.Delta<0?0:3):(hit.Delta<0?1:2);
                            CheckThat(book.ActionColumn(i)==column,"saved table column");
                            CheckThat(joined.ActionColumn(i)<0,"no odds without a witnessed ticket");
                            if(joined[i]!=null) rejoined++;
                            if(column<0) excluded++;
                            else { labels++; rules|=1<<game.Rule; columns|=1<<column; }
                            string key=hit.Order>0?"chain":hit.From<0?"foe":!basic?null:!plain?"event":
                                hit.Delta==0?"full":hit.Partner>=0?"duo":column==3?"gift":column==0?"attack":
                                game.Rule==MarketRule.Popular?"popular":hit.To==hit.From?"self":
                                n==2?"pair":n==3?"third":"four";
                            int verb=basic && hit.Delta<0 && hit.Partner<0 && (uint)(hit.Verb-5)<4?hit.Verb:0;
                            int flag=verb==0?0:1<<(verb-5+4*hit.From);
                            bool stamp=(gestures&flag)!=flag;
                            if(hit.Delta==0 && column==2) key="team-full";
                            if(hit.From==hit.To && hit.Partner<0 && column==1) key="self-hit";
                            bool sample=key!=null && shown.Add(key);
                            bool firstSeal=hit.Cue==SealCue.Guest && hit.Delta!=0 && shown.Add("guest");
                            bool twinHeal=hit.Cue==SealCue.Twin && hit.To<0 && hit.Delta>0 && shown.Add("twin-heal");
                            bool twinSeal=hit.Cue==SealCue.Twin && hit.Delta!=0 && shown.Add("twin");
                            int member=network && hit.Partner>=0 && column==1?
                                hit.From==hit.To?1:hit.Partner==hit.To?2:0:0;
                            bool pairSample=member>0 && (members&member)==0;
                            bool plainDouble=plain && hit.Order==0 && hit.Cause==Technique.Basic && hit.From>=0 &&
                                hit.Partner<0 && hit.Double && (uint)(hit.Verb-5)<4;
                            int doubledFlag=plainDouble?1<<(hit.Verb-5):0;
                            bool newDouble=(doubleVerbs&doubledFlag)!=doubledFlag;
                            if(plainDouble) {
                                doubled++;
                                CheckThat(PhotoMove(hit)==Gestures[hit.Verb-5]+" ×2","keep the actual doubled gesture");
                            } else if(hit.Double && hit.Partner<0) {
                                protectedMoves++;
                                CheckThat(PhotoMove(hit)==DetailMove(hit),"keep events and foe labels");
                            }
                            if(!pairSample && !sample && !stamp && !newDouble && !firstSeal && !twinSeal && !twinHeal) continue;
                            displayAt=Clock+115;
                            CheckThat(book.Select(i),"photo odds selection");
                            yield return end;
                            CheckPhotoLife(i);
                            if(firstSeal || twinSeal || twinHeal) {
                                CheckStripLabel(pictureNote,(firstSeal?"첫 손님":"쌍도장")+
                                    (hit.To<0 && hit.Delta>0?"   ·   직전 대상인 적을 회복":"   ·   조건 없이 도장 발동"));
                                if(twinHeal) CheckThat(pictureTitle.text.Contains("뒤늦은 사과"),"apology heals the duet's target");
                                Shot(firstSeal?"photo-guest":twinHeal?"photo-twin-heal":"photo-twin");
                            }
                            if(newDouble) {
                                doubleVerbs|=doubledFlag;
                                CheckThat(pictureTitle.text==Gestures[hit.Verb-5]+" ×2" &&
                                    !pictureNote.text.Contains("×2"),"multiplier only once");
                                CheckStripLabel(pictureTitle,pictureTitle.text);
                                Shot("photo-double-"+hit.Verb);
                            }
                            CheckThat(!pictureTitle.text.StartsWith("첫 타") && photoGesture==verb &&
                                !pictureNote.text.Contains("회피 시도") &&
                                !pictureNote.text.Contains("파고들기") && !pictureNote.text.Contains("공격 시도"),
                                "photo follows the actual ticket");
                            if(key=="duo" && hit.To<0 && hit.Delta<0 && hit.Verb>=5 && hit.PartnerVerb>=5)
                                CheckStripLabel(pictureNote,"자동 합동기   ·   "+Gestures[hit.Verb-5]+" + "+Gestures[hit.PartnerVerb-5]);
                            if(column<0) CheckThat(pictureOdds==null,"no ordinary label on "+key);
                            else {
                                CheckStripLabel(pictureOdds,OddsLabels[column]);
                                if(hit.To>=0) {
                                    string name=hit.From==hit.To && hit.Partner<0?"자신":NameOf(hit.To);
                                    string prefix=game.Rule==MarketRule.Popular?"인기 폭발   ·   ":"";
                                    string change=hit.Delta<0?"피해 "+(-hit.Delta):hit.Delta==0?"체력 가득 · 회복 0":"회복 "+hit.Delta;
                                    CheckStripLabel(pictureNote,prefix+name+"   ·   "+change);
                                }
                            }
                            if(sample) Shot("photo-odds-"+key);
                            if(pairSample) {
                                CheckStripLabel(myOrderName,names[me]);
                                CheckStripLabel(myNumberTag,"나");
                                CheckStripLabel(photoFrom,names[hit.From]+" + "+names[hit.Partner]);
                                CheckStripLabel(photoTo,names[hit.To]);
                                int size=photoFrom.cachedTextGenerator.fontSizeUsedForBestFit;
                                smallest=Mathf.Min(smallest,size);
                                CheckThat(size>=20 && photoFrom.cachedTextGenerator.lineCount==1 &&
                                    pictureTitle.text.Contains("합동기 오발") && !pictureNote.text.Contains("자기에게"),
                                    "two long nicknames in one row "+member+" size "+size);
                                Shot("photo-duet-"+member);
                                book.BackToList();
                                yield return end;
                                CheckStripLabel(rowText[i,2],names[hit.To]);
                                CheckStripLabel(rowText[i,0],rowText[i,0].text);
                                CheckThat(rowText[i,0].text.Contains((hit.From+1)+"P") &&
                                    rowText[i,0].text.Contains((hit.Partner+1)+"P") &&
                                    rowText[i,0].cachedTextGenerator.fontSizeUsedForBestFit>=16,
                                    "both long nicknames keep seat numbers on the ledger");
                                if(members==0) {
                                    Shot("photo-duet-rows");
                                    CheckThat(book.Select(i),"reopen tagged example");
                                    room.Seats[hit.From].Name="나";
                                    room.Seats[hit.Partner].Name="상대";
                                    yield return end;
                                    string lead=(hit.From+1)+"P 나",mate=(hit.Partner+1)+"P 상대";
                                    string target=hit.To==hit.From?lead:mate;
                                    CheckStripLabel(photoFrom,lead+" + "+mate);
                                    CheckStripLabel(photoTo,target);
                                    CheckThat(pictureNote.text.Contains(target+"   ·   피해 "),"tagged victim odds");
                                    CheckPhotoLife(i);
                                    Shot("photo-duet-tagged");
                                } else CheckThat(book.Select(i),"reopen second pair");
                                for(int seat=0;seat<n;seat++) room.Seats[seat].Name="야간근무대장";
                                yield return end;
                                string Tag(int seat) => (seat+1)+"P "+Roster.Names[game.Players[seat].Hero];
                                CheckStripLabel(myOrderName,Tag(me));
                                CheckStripLabel(photoFrom,Tag(hit.From)+" + "+Tag(hit.Partner));
                                CheckStripLabel(photoTo,Tag(hit.To));
                                CheckThat(pictureNote.text.Contains(Tag(hit.To)+"   ·   피해 "),"same nickname, right victim");
                                CheckPhotoLife(i);
                                Shot("photo-duet-same-"+n);
                                book.BackToList(); yield return end;
                                CheckStripLabel(rowText[i,2],Tag(hit.To));
                                Shot("photo-duet-same-list-"+n);
                                Select("turnRecap"); yield return end;
                                CheckThat(!book.Pinned,"close same name list");
                                for(int seat=0;seat<n;seat++) {
                                    CheckThat(tags[seat].Name==Tag(seat),"same name on the field "+seat);
                                    CheckThat(HitName(seat,NameOf(seat),false)==Tag(seat) &&
                                        HitName(seat,NameOf(seat),true)==Tag(seat).Replace(" ",""),"same name in hit "+seat);
                                }
                                Shot("photo-duet-field-"+n);
                                CheckThat(book.Select(i),"reopen after duplicate names");
                                for(int seat=0;seat<n;seat++) room.Seats[seat].Name=names[seat];
                                yield return end;
                                CheckStripLabel(photoFrom,names[hit.From]+" + "+names[hit.Partner]);
                                CheckStripLabel(photoTo,names[hit.To]);
                                Debug.Log("FESTIVAL_SAME_NAME_OK seats="+n+" pair=1 target=1 list=1 field=1 restored=1");
                                members|=member;
                            }
                            if(stamp) {
                                gestures|=flag;
                                Shot("photo-stamp-"+hit.From+"-"+verb);
                                for(int level=1;level>=0;level--) {
                                    feedback=level;
                                    yield return end;
                                    CheckThat(photoGesture==(level==1?verb:0),"photo respects reduced effects");
                                    CheckPhotoLife(i);
                                    if(hit.From==0 && verb==5) Shot("photo-quiet-"+level);
                                    quiet++;
                                }
                                feedback=2;
                            }
                            book.Pinned=false;
                        }
                    }
                    for(int i=0;i<n;i++) CheckThat(match.Stamp(i,turn.Id,5+(i+run)%4),"odds photo pose");
                    match.Tick();
                }
                CheckThat(guard>0,"photo odds sample completed");
            }
            network=false; room=null; me=2;
            CheckThat(shown.IsSupersetOf(required) && rules==(1<<Roster.Rules.Length)-1 && columns==15 && rejoined>0,
                "photo odds cases "+string.Join(",",shown)+" rules "+rules);
            CheckThat(gestures==65535 && quiet==32 && shown.Contains("team-full") && shown.Contains("self-hit"),
                "photographed gestures "+gestures+" simplified "+quiet);
            CheckThat(shown.Contains("guest") && shown.Contains("twin") && shown.Contains("twin-heal"),"guest and twin stamp exceptions");
            CheckThat(members==3,"both duet members named "+members);
            CheckThat(summaries==1023,"per-person guide examples "+summaries);
            CheckThat(doubleVerbs==15 && protectedMoves>0,"doubled gestures "+doubleVerbs+", preserved "+protectedMoves);
            Debug.Log("FESTIVAL_PHOTO_DOUBLE_OK gestures=4 hits="+doubled+" preserved="+protectedMoves);
            Debug.Log("FESTIVAL_PERSONAL_CHANCE_OK seats=2,3,4 tables=3 popular=1");
            Debug.Log("FESTIVAL_PHOTO_DUET_OK victims=2 roles=1 min="+smallest);
            Debug.Log("FESTIVAL_PHOTO_INK_OK gestures=16 reduced=32 self=1 full=1");
            Debug.Log("FESTIVAL_PHOTO_ODDS_OK columns=4 rules=10 seats=2,3,4 turns="+turns+
                " labels="+labels+" excluded="+excluded+" rejoined="+rejoined+" examples="+shown.Count);
        }

        // The departure and arrival times in the pack are independent of
        // the journal and the twelve contacts available on a fresh join.
        IEnumerator CheckStreetPhotos(int index,string kind,string label)
        {
            var end=new WaitForEndOfFrame();
            var book=turnJournal;
            int now=game.Now;
            displayAt=Clock+115;
            yield return end;
            Select("turnRecap"); yield return end;
            CheckThat(book.Pinned && book.Selected<0 && momentRows==(1<<index),"one marked row "+kind);
            Shot("goal-list-"+kind);
            Select(PictureIds[index]); yield return end;
            CheckThat(book.Selected==index && pictureOdds==null,"street photo "+kind);
            CheckStripLabel(pictureMoment,label);
            CheckPhotoLife(index);
            if(kind=="side-goal" && Trip.Marks!=0) {
                for(int i=0;i<Trip.Units;i++)
                    if((Trip.Marks&(1<<i))!=0 && Trip.Pack.Down[i]==book[index].At && i!=book.StreetAt(index).To)
                        CheckThat(pictureNote.text.Contains(StreetTarget(i)) &&
                            pictureNote.cachedTextGenerator.fontSizeUsedForBestFit>=19,"name the key bearer");
            }
            Shot("goal-frame-"+kind);
            Select("turnPhotoNext"); yield return end;
            CheckThat(book.Selected!=index && pictureMoment==null,"next photo has no goal "+kind);
            Shot("goal-next-"+kind);
            Select("turnPhotoPrev"); yield return end;
            CheckStripLabel(pictureMoment,label);
            Select("turnPhotoClose"); yield return end;
            CheckThat(game.Now==now && !book.Pinned && book.Selected<0,"close without stamping "+kind);
            CheckStripLabel(photoScope,(game.Turn.Number-1)+"턴   "+book.Count+"타");
        }

        // Capture the pack on both sides of a real tick. This oracle never
        // reconstructs a target from the group total or from later hits.
        sealed class PhotoUnitAudit
        {
            readonly FestivalGame view;
            public PhotoUnitAudit(FestivalGame view) => this.view=view;
            readonly int[] prior=new int[NightState.UnitCount(StreetGoal.Rush)];
            readonly Dictionary<Impact,(int before,int after)> readings=new Dictionary<Impact,(int,int)>();
            int hits,joined,absent,changed,dropped,spills,heals,refills;

            public void Tick(Match match)
            {
                var frame=match.State;
                var n=frame.Night;
                if(n==null || n.Boss || frame.Phase!=Phase.Fight) { match.Tick(); return; }
                var p=n.Pack;
                var previous=frame.Latest;
                p.Life.CopyTo(prior,0);
                match.Tick();
                var h=frame.Latest;
                if(h==null || h==previous || h.To>=0 || h.Cause==Technique.Overtime) return;
                int id=p.Trail[p.Trail.Count-1].To;
                readings.Add(h,(prior[id],p.Life[id]));
            }

            public void Check(Frame frame,TurnJournal book,TurnJournal fresh)
            {
                for(int j=0;j<book.Count;j++) {
                    var hit=book[j];
                    bool found=book.UnitHealth(frame,j,out int before,out int after);
                    bool again=fresh.UnitHealth(frame,j,out int first,out int last);
                    bool expected=hit.To<0 && hit.Cause!=Technique.Overtime;
                    view.CheckThat(found==expected && again==(expected && fresh[j]!=null),"known unit only "+j);
                    if(!expected) continue;
                    var mark=book.StreetAt(j);
                    view.CheckThat(readings.TryGetValue(hit,out var hp) && before==hp.before && after==hp.after,
                        "target health "+j+" expected "+hp.before+"/"+hp.after+" got "+before+"/"+after);
                    hits++;
                    if(again) {
                        view.CheckThat(first==before && last==after,"target on rejoin");
                        joined++;
                    } else absent++;
                    if(frame.Night.Pack.Life[mark.To]!=after) changed++;
                    if(after==0) dropped++;
                    if(mark.Spill!=0) spills++;
                    if(after>before) heals++;
                    if(frame.Night.Refill && mark.To>=frame.Night.Front) refills++;
                }
                readings.Clear();
            }

            public void Finish()
            {
                string result="hits="+hits+" rejoined="+joined+" absent="+absent+" later="+changed+
                    " down="+dropped+" splash="+spills+" heals="+heals+" arrivals="+refills;
                view.CheckThat(hits==joined+absent && joined>0 && absent>0 && changed>0 && dropped>0 &&
                    spills>0 && heals>0 && refills>0,"unit photos "+result);
                Debug.Log("FESTIVAL_PHOTO_UNITS_OK "+result);
            }
        }

        IEnumerator CheckDartPictures()
        {
            var end=new WaitForEndOfFrame();
            var book=turnJournal;
            int photos=0,low=30;
            network=false; local=null; me=2; nightMode=true;
            foreach(uint seed in new uint[]{5,8,27}) {
                var match=PracticeRound.BoothTrial(seed,me,1,3);
                game=match.State;
                Go(Page.Game);
                book.Reset();
                int guard=12000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    book.Observe(game);
                    if(game.Picking && game.Turn.Number==(seed==8?2:3)) break;
                    StepPractice(match);
                }
                CheckThat(guard>0 && book.Ready(game),"dart photo hand "+seed);
                if(seed==8) {
                    book.Reset();
                    book.Observe(game);
                }
                int now=game.Now,ready=game.Turn.Ready;
                displayAt=Clock+180;
                yield return end;
                Select("turnRecap"); yield return end;
                string[] paths=seed==5?new[]{"4→7→6점","6→7→3점"}:seed==8?
                    new[]{"0→7→4점","4→7→0점"}:new[]{"5→7→0→1점"};
                CheckThat(book.Pinned && book.Selected<0 && C.Bits(momentRows)==paths.Length,"marked shots "+seed);
                if(seed==5) Shot("dart-photo-list");
                int seen=0;
                for(int i=0;i<book.Count;i++) {
                    if((momentRows&(1<<i))==0) continue;
                    Select(PictureIds[i]); yield return end;
                    CheckThat(book.Selected==i && pictureOdds==null,"dart photo selected");
                    CheckStripLabel(pictureMoment,paths[seen]);
                    low=Mathf.Min(low,pictureMoment.cachedTextGenerator.fontSizeUsedForBestFit);
                    CheckPhotoLife(i);
                    Shot("dart-photo-"+seed+"-"+seen);
                    Select("turnPhotoNext"); yield return end;
                    CheckThat(book.Selected!=i && pictureMoment==null,"no label on the next shot");
                    photos++; seen++;
                }
                Select("turnPhotoClose"); yield return end;
                CheckThat(seen==paths.Length && game.Now==now && game.Turn.Ready==ready && !book.Pinned,
                    "no choice or clock advance during dart review");
            }
            CheckThat(photos==5 && low>=20,"dart photo route size "+low);
            Debug.Log("FESTIVAL_DART_PHOTOS_OK turns=3 photos="+photos+" rejoined=2 font="+low);
        }

        IEnumerator CheckPictures()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; automatic=false; showHands=true;
            network=false; local=null; me=2;
            CheckPhotoBorder();
            CheckPhotoParts();
            yield return CheckPhotoOdds();
            yield return CheckBanter();
            yield return CheckNeutralStrip();
            yield return CheckLastCall();
            var route=new NightRoutes(1952);
            var shown=new HashSet<string>();
            var book=turnJournal;
            int longest=0,late=0,opened=0,cleared=0,gaps=0;
            int ingredientFrames=0,ingredientMin=99;
            int streetHits=0,streetEvents=0,joinedEvents=0,missingEvents=0,spillEvents=0;
            var audit=new PhotoUnitAudit(this);
            var rejoined=new TurnJournal();
            int shares=0,changes=0,owners=0;
            shareChecks=chainChecks=chainButtonsSeen=singleLinks=0;
            seatReviews=portraitChecks=pastChecks=0;
            var required=new[]{"pair","three","quick","road","full","gift","rescue","duet","ribbon",
                "tape","aid","guard","over","redirect","splash","self","opponent","fourth","pendant","court","same-rival","repair","draw","activation","split","card1","card2","card3","shape","cross","mixset","menu","got-key","next-wave"};
            for(int run=-3;run<70;run++) {
                bool night=run>=0;
                var seats=run==-3?new[]{0,1}:run==-2?new[]{1,3,0}:new[]{0,1,2,3};
                string example=run==-3?"pair":run==-2?"three":night?"road":"quick";
                me=Mathf.Min(2,seats.Length-1);
                uint seed=unchecked((uint)(10586+run*4)*2654435761u);
                // One full turn with a repeated employee effect in the final
                // twelve contacts. A repeated rival move keeps its own hint.
                var generated=night?route.Next():null;
                // Pin this 20-hit recording to the rules under which it occurred.
                var match=run==0?Match.ForNight(2998632246u,seats,new[]{1,9,10,19,20,29},31,spread:false).WithTurns(true,5,tunes:false):
                    night?Match.ForNight(seed,seats,generated,31).WithTurns(true,run%6,
                    party:run%9==3,waiver:run%9==4):new Match(188,seats).WithTurns(true,0);
                game=match.State;
                nightMode=night;
                Go(Page.Game);
                int guard=80000,team=0,enemy=0;
                while(game.Phase!=Phase.Result && --guard>0) {
                    var t=game.Turn;
                    book.Observe(game);
                    if(!game.Picking) {
                        CheckThat(book.Selected<0 && !book.Pinned && !CanReview,"review outside selection");
                        audit.Tick(match); continue;
                    }
                    if(t.Number>1) {
                        bool extra=t.TeamChange!=0 || t.FoeChange!=0 || t.PowerChange!=0;
                        owners+=CheckShareTotals(team,enemy);
                        shares++;
                        if(extra) changes++;
                        int count=book.Count;
                        if(Street) {
                            rejoined.Reset();
                            rejoined.Observe(game);
                            audit.Check(game,book,rejoined);
                        }
                        if(Street && (Trip.Goal==StreetGoal.Waves || Trip.Goal==StreetGoal.Keys)) {
                            bool keys=Trip.Goal==StreetGoal.Keys;
                            for(int j=0;j<count;j++) {
                                var hit=book[j];
                                int dropped=-1;
                                if(keys) {
                                    for(int k=0;k<Trip.Units;k++)
                                        if((Trip.Marks&(1<<k))!=0 && Trip.Pack.Down[k]==hit.At) dropped=k;
                                } else if(Trip.Pack.Joined[3]==hit.At) dropped=Trip.Pack.Down[0]==hit.At?0:1;
                                string label=dropped<0?null:keys?"열쇠 획득":"둘째 무리 등장";
                                CheckThat(book.StreetMoment(game,j)==label,"match arrival or key "+j);
                                CheckThat(rejoined.StreetMoment(game,j)==(rejoined[j]!=null?label:null),
                                    "only mark surviving photos "+j);
                                streetHits++;
                                if(label==null) continue;
                                streetEvents++;
                                if(rejoined[j]!=null) joinedEvents++;
                                else missingEvents++;
                                if(book.StreetAt(j).To!=dropped) {
                                    spillEvents++;
                                    if(shown.Add("side-goal")) {
                                        Debug.Log("FESTIVAL_SIDE_GOAL zone="+Trip.Zone+" at="+hit.At+" kind="+Trip.Goal+
                                            " target="+book.StreetAt(j).To+" down="+dropped+" name="+StreetTarget(dropped));
                                        yield return CheckStreetPhotos(j,"side-goal",label);
                                    }
                                }
                                string kind=keys?"got-key":"next-wave";
                                if(count>1 && hit.From>=0 && shown.Add(kind))
                                    yield return CheckStreetPhotos(j,kind,label);
                            }
                        }
                        if(extra && !shown.Contains("extra")) {
                            shown.Add("extra");
                            displayAt=Clock+115;
                            yield return end;
                            yield return CheckShareNavigation("extra");
                        }
                        bool full=count==20 && longest<20;
                        longest=Mathf.Max(longest,count);
                        if(full || !shown.Contains(example)) {
                            displayAt=Clock+115;
                            yield return end;
                            string name=full?"full":example;
                            shown.Add(name);
                            yield return CheckShareNavigation(name);
                            Select("turnRecap"); yield return end;
                            Shot("ledger-"+name);
                            yield return CheckPictureNavigation(name);
                            Select("turnRecap"); yield return end;
                        }
                        bool changed=false;
                        int now=game.Now;
                        for(int i=0;i<count;i++) {
                            var h=book[i];
                            var rowLife=book.Health(i);
                            string test=!night?null:
                                rowLife.TeamBefore!=rowLife.TeamAfter && rowLife.FoeBefore!=rowLife.FoeAfter?"split":
                                NightCharm.Is(h.Source-1)?"pendant":
                                NightDodge.Is(h.Source-1)?"court":
                                NightTune.Is(h.Source-1)?"repair":
                                i>0 && h.Order>0 && MoveArt(h)>=0 && book[i-1].Root==h.Root &&
                                    MoveArt(book[i-1])==MoveArt(h) && h.Delta!=0 && h.Aid+h.Blocked+h.Overflow==0 &&
                                    h.Original==h.To && book.StreetAt(i).Spill==0 && !Cancelled(h)?"same-rival":
                                NightBonus.Is(h.Source-1)?"gift":
                                NightRescue.Is(h.Source-1)?"rescue":
                                HasPair(h)?"duet":
                                HasRibbon(h)?"ribbon":
                                h.Tape>0?"tape":
                                h.Aid>0?"aid":
                                h.Blocked>0?"guard":
                                h.Overflow>0?"over":
                                h.Original!=h.To?"redirect":
                                book.StreetAt(i).Spill>0?"splash":
                                h.From==h.To && h.From>=0?"self":
                                h.From<0?"opponent":h.Order==3?"fourth":
                                h.Drawn>0 && h.Verb>=5 && h.Verb<9 && !h.Double?"draw":
                                HitItem(h)>=0 && h.Order>0?"activation":null;
                            int special=HitItem(h);
                            string group=special<C.FormBase?null:special<C.SuitBase?
                                (special%2==1?"cross":"shape"):special<C.MachineBase?"mixset":"menu";
                            if(group!=null && !shown.Contains(group)) test=group;
                            int optionsAtDraw=book.DrawOptions(game,i);
                            if(test==null || !shown.Add(test)) {
                                if(optionsAtDraw<=0) continue;
                                test="card"+optionsAtDraw;
                                if(!shown.Add(test)) continue;
                            }
                            if(!changed) { displayAt=Clock+115; yield return end; }
                            feedback=opened%3;
                            if(!book.Pinned) { Select("turnRecap"); yield return end; }
                            Select(PictureIds[i]); yield return end;
                            CheckThat(book.Selected==i && book.Pinned && CanReview && !PreviewHandOpen &&
                                t.Ready==0 && game.Now==now,"photo without time advance "+test);
                            CheckPhotoLife(i);
                            CheckThat(pictureOdds==null && book.ActionColumn(i)<0,"no quick odds on an expedition");
                            var desc=PhotoNote(h,book.StreetAt(i),book.Health(i));
                            CheckThat(!string.IsNullOrEmpty(desc) && desc.Length<108,"photo reason "+test);
                            if(test=="guard" && h.To>=0 && book.Health(i).TeamAfter>1)
                                CheckThat(desc.Contains("피해 "+(h.Blocked-h.Delta)+" 중 방어 "+h.Blocked),"pre-guard loss");
                            if(test=="repair") {
                                var job=OpenTune(Trip.Leg);
                                CheckThat(job.Matches(h) && PhotoMove(h)==TuneName(job) &&
                                    book.Involves(i,job.Owner) && book.PartnerAt(i)==job.Mate &&
                                    book.Involves(i,job.Mate) && h.Partner==-1,"settled machine photo");
                                if(h.Blocked+h.Aid+h.Overflow==0 && h.Original==h.To && !Cancelled(h))
                                    CheckThat(desc==NightTune.Jobs[job.Result]+"   "+TuneRate(job),"machine rate");
                            }
                            if(test=="court") {
                                var ball=OpenDodgeNote(Trip.Leg);
                                CheckThat(ball.Matches(h) && PhotoMove(h)==DodgeName(ball),"settled dodge photo");
                            }
                            if(test=="pendant") CheckThat(OpenCharmNote(Trip.Leg).Matches(h) &&
                                PhotoMove(h)==CharmName(Trip.CharmAt(Trip.Leg)),"settled keyring photo");
                            if(test=="same-rival") CheckThat(desc==NightCatalog.StageHint[MoveArt(h)],"rival keeps hint");
                            if(h.Drawn>0) {
                                CheckStripLabel(pictureCard,NightCatalog.Label(h.Drawn-1));
                                CheckThat(optionsAtDraw>=1 && optionsAtDraw<=3,"hand size on a card photo");
                                CheckStripLabel(pictureRate,optionsAtDraw==1?"확정":optionsAtDraw+"장 중 1장");
                                CheckThat(pictureRate.rectTransform.position.x>pictureCard.rectTransform.position.x,
                                    "draw chance belongs to the card");
                                CheckThat(HitItem(h)<0 && PhotoMove(h)==DetailMove(h),"draw is separate from gesture");
                                if(test=="draw") CheckThat(PhotoMove(h)==Gestures[h.Verb-5],"first gesture");
                            } else CheckThat(pictureCard==null && pictureRate==null,"no draw on a follow-up");
                            if(test=="activation") {
                                int code=h.Source-1;
                                CheckThat(PhotoMove(h)==NightCatalog.Label(code) &&
                                    pictureTitle.text.Contains(ItemKind(code)),"actual item credit");
                                CheckStripLabel(pictureTitle,pictureTitle.text);
                            }
                            if(group==null) CheckThat(ingredientCount==0,"no invented combination "+test);
                            else {
                                var kit=Trip.Kits[h.From];
                                bool suit=group=="mixset";
                                CheckThat(h.Drawn==0 && ingredientCount==(suit?kit.Pieces:2),"combination size "+test);
                                for(int j=0;j<ingredientCount;j++) {
                                    int part=ingredientCodes[j];
                                    if(suit) CheckThat(part/C.PerFamily==kit.Suit && kit.Slot(part)>=7 && kit.Slot(part)<=9,
                                        "worn gear only");
                                    else CheckThat(part==kit.Items[group=="menu"?2+j:j==0?1:kit.FormSlot],
                                        "recorded part "+test);
                                    string label=ingredientCount==3?C.SlotName[7+j]:C.Label(part);
                                    CheckStripLabel(ingredientLabels[j],label);
                                    ingredientMin=Mathf.Min(ingredientMin,ingredientLabels[j].cachedTextGenerator.fontSizeUsedForBestFit);
                                }
                                ingredientFrames++;
                            }
                            Shot("frame-"+test);
                            opened++;
                            changed=true;
                        }
                        // Re-open a genuine completed turn as a newly joined
                        // client. Check all eight gap sizes against the original
                        // before the next hand clears the journal.
                        int lost=count-12;
                        bool gapCheck=night && lost>=1 && lost<=8 && (gaps&(1<<lost))==0;
                        var start=book.Health(0);
                        var finish=gapCheck?book.Health(lost-1):default;
                        if(full) {
                            book.Reset(); book.Observe(game);
                            yield return end;
                            yield return CheckShareNavigation("late");
                            Select("turnRecap"); yield return end;
                            late=book.Known;
                            CheckThat(book.Count==20 && late==12 && !ReviewAction(PictureIds[7]) &&
                                book.Selected<0 && !options.Exists(c=>c.Id==PictureIds[7] && c.Active),"missing contacts");
                            Shot("ledger-late");
                            yield return CheckPictureNavigation("late");
                            Select(PictureIds[19]); yield return end;
                            CheckThat(!options.Exists(c=>c.Id==PictureIds[4] && c.Active),"missing timeline button");
                            CheckStripLabel(pictureCaption,(t.Number-1)+"턴   사진 8장 없음");
                            CheckStripLabel(photoScope,(t.Number-1)+"턴   합계");
                            Shot("frame-late");
                            changed=true;
                        }
                        if(gapCheck) {
                            if(full) { Select("turnPhoto"); yield return end; }
                            else {
                                book.Reset(); book.Observe(game);
                                yield return end;
                                Select("turnRecap"); yield return end;
                            }
                            CheckThat(book.Gap(game,0,out int lastMissing,out var hp) && lastMissing==lost-1 &&
                                hp.TeamBefore==start.TeamBefore && hp.TeamAfter==finish.TeamAfter &&
                                hp.FoeBefore==start.FoeBefore && hp.FoeAfter==finish.FoeAfter,"gap HP "+lost);
                            CheckPictureButtons();
                            for(int j=0;j<count;j++) {
                                int row=j;
                                CheckThat(options.Exists(c=>c.Id==PictureIds[row] && c.Active)==(j>=lost),"gap row "+j);
                                if(j<lost) CheckThat(book.DrawOptions(game,j)==0 && book.StreetMoment(game,j)==null,
                                    "no odds or goal on missing card");
                                else CheckThat((book.DrawOptions(game,j)>0)==(book[j].Drawn>0),"remaining draw on rejoin");
                            }
                            if(!full) {
                                Shot("ledger-gap"+lost);
                                Select("turnRecap"); yield return end;
                            }
                            else { Select(PictureIds[19]); yield return end; }
                            gaps|=1<<lost;
                        }
                        if(changed) {
                            Select("turnGuide"); yield return end;
                            CheckThat(turnGuide && !CanReview && !ReviewKeys(k=>k==KeyCode.LeftBracket) &&
                                !WheelPicture(PhotoBody.center,1),"guide priority");
                            Select("turnGuide"); yield return end;
                        }
                        if(!night) break;
                    }
                    team=game.Team; enemy=game.Enemy;
                    bool reviewing=book.Selected>=0;
                    for(int seat=0;seat<seats.Length;seat++) CheckThat(match.Stamp(seat,t.Id,5+seat),"pose accepted beside photo");
                    match.Tick();
                    book.Observe(game);
                    if(reviewing) {
                        CheckThat(book.Selected<0 && !book.Pinned && !CanReview,"advance closes review");
                        cleared++;
                    }
                }
                CheckThat(guard>0,"picture search stopped");
                if(shown.IsSupersetOf(required) && longest==20 && gaps==510) break;
            }
            CheckThat(gaps==510,"gap sizes seen "+gaps);
            Debug.Log("FESTIVAL_LEDGER_GAPS_OK lengths=8");
            CheckThat(longest==20 && late==12 && shown.IsSupersetOf(required) && cleared>0,
                "picture coverage "+longest+"/"+late+" labels "+string.Join(",",shown));
            CheckThat(shares>0 && changes>0 && owners>=3*shares && shareChecks>=20,"owner coverage");
            CheckThat(chainChecks==shareChecks && chainButtonsSeen>chainChecks && singleLinks>0,"selected chains");
            CheckThat(ingredientMin>=19 && ingredientFrames>=4,"composition text "+ingredientMin);
            Debug.Log("FESTIVAL_PHOTO_MIX_OK types=4 frames="+ingredientFrames+" min="+ingredientMin);
            audit.Finish();
            CheckThat(chargedPhotos>0 && spentPhotos>0,"both changes of charge");
            Debug.Log("FESTIVAL_PHOTO_CHARGE_OK gains="+chargedPhotos+" spent="+spentPhotos+" combined="+chargeCombined);
            CheckThat(totalCaptions>wideHits && wideHits>0 && differentHits>0,"turn net versus single hit");
            Debug.Log("FESTIVAL_PHOTO_TOTALS_OK frames="+totalCaptions+" group="+wideHits+" distinct="+differentHits);
            CheckThat(streetEvents>=2 && joinedEvents>0 && streetHits>streetEvents && spillEvents>0,"street photo coverage");
            Debug.Log("FESTIVAL_PHOTO_GOALS_OK types=2 hits="+streetHits+" events="+streetEvents+
                " rejoined="+joinedEvents+" missing="+missingEvents+" splash="+spillEvents);
            Debug.Log("FESTIVAL_PHOTO_CARDS_OK sizes=3 gaps=8");
            Debug.Log("FESTIVAL_CHAIN_PICTURES_OK chains="+chainChecks+" frames="+chainButtonsSeen+" full=4 late=1");
            Debug.Log("FESTIVAL_SHARE_OK turns="+shares+" extra="+changes+" owners="+owners+" links="+shareChecks+" late=1");
            CheckThat(seatReviews>=13 && portraitChecks>=4 && pastChecks>=4,"direct review coverage");
            Debug.Log("FESTIVAL_SEAT_REVIEW_OK links="+seatReviews+" portraits="+portraitChecks+" past="+pastChecks+" hidden=1 late=1");
            yield return CheckDartPictures();
            Debug.Log("FESTIVAL_PICTURES_OK quick=1 night=1 longest="+longest+" joined="+late+
                " examples="+opened+" advance="+cleared+" cases="+string.Join(",",shown));
        }
    }
}
#endif
