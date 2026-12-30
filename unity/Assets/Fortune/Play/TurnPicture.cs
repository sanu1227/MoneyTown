using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Use the selected hit, not a neighbouring draw or the next hand.
        static int PhotoParts(NightKit k,int code,out int a,out int b,out int c)
        {
            a=b=c=-1;
            if(code<C.FormBase) return 0;
            if(code<C.SuitBase) {
                if(k.Form!=code-C.FormBase) return 0;
                a=k.Items[1];
                b=k.Items[k.FormSlot];
            } else if(code<C.MachineBase) {
                int family=(code-C.SuitBase)/2;
                if(k.Suit!=family || k.Pieces<2+(code-C.SuitBase)%2) return 0;
                for(int slot=7;slot<=9;slot++) {
                    int item=k.Items[slot];
                    if(!C.Fits(slot,item) || item/C.PerFamily!=family) continue;
                    if(a<0) a=item;
                    else if(b<0) b=item;
                    else c=item;
                }
            } else if(NightRecipe.Is(code) && NightRecipe.Id(k)==code-NightRecipe.Start) {
                a=k.Items[2];
                b=k.Items[3];
            }
            return b<0?0:c<0?2:3;
        }

        void PhotoIngredients(Impact h)
        {
            if(h.From<0 || h.Drawn>0) return;
            int code=HitItem(h);
            if(code<C.FormBase) return;
            int count=PhotoParts(Trip.Kits[h.From],code,out int a,out int b,out int c);
            if(count==0) return;
            bool outfit=code>=C.SuitBase && code<C.MachineBase;
            ui.Badge(237,453,526,49,Ink,7);
            ui.Words(outfit?"착용":"재료",242,454,66,46,22,Aqua);
            float width=446f/count;
            for(int i=0;i<count;i++) {
                int part=i==0?a:i==1?b:c;
                float x=311+i*width;
                if(i>0) ui.Words("+",x-21,454,22,46,24,Sun);
                ImpactIcon(part,x+22,477,35);
                // A two-piece effect can fire with all three pieces worn.
                // Label all occupied slots without picking an arbitrary pair.
                string label=count==3?C.SlotName[7+i]:C.Label(part);
                ui.Words(label,x+46,454,width-66,46,22,White,Left);
#if FESTIVAL_PROBE
                ingredientLabels[i]=ui.LastDropText;
                ingredientCodes[i]=part;
                ingredientCount++;
#endif
            }
        }

        static readonly string[] PictureIds=MakePictureIds();
        static string[] MakePictureIds()
        {
            var ids=new string[20];
            for(int i=0;i<ids.Length;i++) ids[i]="turnHitPhoto"+i;
            return ids;
        }
        Rect recapRect;
        int recapTurn=-1;
        float reviewAt;
        bool suppressRecap;
        bool CanReview => showHands && TurnFight && !menu && !ReadingNight && !ShowingHistory &&
            !ComicOpen && !turnGuide && turnJournal.Ready(game);

        bool PinnedReview => turnJournal.Pinned && CanReview;
        static readonly Rect PhotoBody=new Rect(209,190,1182,388);

        bool MorePictures()
        {
            var book=turnJournal;
            return book.ChainOnly?book.ChainCount>1:
                book.FocusSeat>=0?book.SeatCount(book.FocusSeat)>1:book.Known>1;
        }

        // A wheel event moves at most one photo, even on a fast touchpad.
        // The hand and the backdrop own their own space below and around it.
        bool WheelPicture(Vector2 pointer,float delta)
        {
            if(delta==0 || !PhotoBody.Contains(pointer) || !PinnedReview || PlayingPhoto ||
                turnJournal.Selected<0 || !MorePictures()) return false;
            return ReviewAction(delta>0?"turnPhotoPrev":"turnPhotoNext");
        }

        // A pinned sheet owns the empty space behind it. Mouse0 there must not
        // fall through to CombatInput, where it is also the default gesture.
        void ReviewCurtain()
        {
            Area("turnReviewBackdrop",0,0,1600,900,false);
            ui.Box(0,0,1600,900,Ink,0,.76f);
            ui.Box(0,0,1600,82,Ink,0,.55f);
        }

        void ReviewPage(TurnState t)
        {
            if(sharesPreview) ShareSheet(t);
            else if(turnJournal.Selected>=0) ContactPicture(t);
            else ContactSheet(t);
        }

        void ReviewTicket(int i,bool chosen,bool wait,bool sending)
        {
            var rect=TicketBounds(i);
            float x=rect.x,y=rect.y;
            bool hot=Area(TurnButtons[i],x,y,rect.width,rect.height,!wait);
            int shade=hot?Sun:chosen?sending?Aqua:Mint:Indigo;
            int ink=hot || chosen?Ink:wait?Slate:Milk;
            ui.Box(x,y+8,298,104,shade,11);
            ui.Box(x+13,y+17,5,85,hot || chosen?Ink:wait?Slate:StubColors[i],2);
            ui.Box(x+30,y+30,86,59,Ink,6);
            ui.Words(chosen?sending?"내 선택":"확정":TurnKey(i),x+32,y+31,82,54,23,chosen?Mint:wait?Slate:Milk);
            ui.Words(Gestures[i],x+127,y+29,158,55,26,ink);
        }

        // Never pause the host, draw a new outcome or stamp a ticket when
        // browsing. The four ordinary ticket keys remain live below the photo.
        bool ReviewKey(string action)
        {
            if(!ReviewAction(action)) return false;
            focusMouse=false;
            return true;
        }

        bool ReviewKeys(Func<KeyCode,bool> down)
        {
            if(!CanReview) return false;
            if(PlayingPhoto && (down(KeyCode.Escape) || down(KeyCode.JoystickButton1) ||
                down(KeyCode.Return) || down(KeyCode.KeypadEnter) || down(KeyCode.JoystickButton0)))
                return ReviewKey("turnStill");
            if(CanPlayPhoto && keys.Owner(KeyCode.R)<0 && down(KeyCode.R))
                return ReviewKey(PlayingPhoto?"turnStill":"turnPlay");
            if(turnJournal.Pinned && (down(KeyCode.Escape) || down(KeyCode.JoystickButton1)))
                return ReviewKey("turnPhotoClose");
            // From the cards, Up opens the one visible strip or the usual
            // list. Inside the sheet Up moves rows.
            // Leave custom combat/cheer bindings and Home alone.
            if(SimpleFight && pastLink && !turnJournal.Pinned && down(KeyCode.UpArrow) &&
                keys.Owner(KeyCode.UpArrow)<FightKeys.Attack)
                return ReviewKey(ShowMoment && momentIndex>=0?"turnMoment":
                    MyCardChain()>=0?"turnFirstCard":"turnPast");
            if(down(KeyCode.PageUp) || down(KeyCode.JoystickButton2)) return ReviewKey("turnPhotoPrevSeat");
            if(down(KeyCode.PageDown) || down(KeyCode.JoystickButton3)) return ReviewKey("turnPhotoNextSeat");
            if(SimpleFight && PinnedReview && !PlayingPhoto && down(KeyCode.End) && keys.Owner(KeyCode.End)<0) {
                if(turnJournal.Shares) return ReviewKey("turnRecap");
                if(turnJournal.Selected>=0) return ReviewKey("turnPhoto");
            }
            if(down(KeyCode.Home) && keys.Owner(KeyCode.Home)<0)
                return ReviewKey(turnJournal.FocusSeat>=0 || SimpleFight && turnJournal.ChainOnly?
                    "turnPhotoAll":"turnShares");
            if(down(KeyCode.LeftBracket) || down(KeyCode.JoystickButton4)) return ReviewKey("turnPhotoPrev");
            if(down(KeyCode.RightBracket) || down(KeyCode.JoystickButton5)) return ReviewKey("turnPhotoNext");
            return false;
        }

        bool ReviewAction(string id)
        {
            if(!CanReview) return false;
            if(id=="turnPlay") return StartPlayback();
            if(id=="turnStill") {
                if(!PlayingPhoto) return false;
                reelTurn=-1;
                Tone(0);
                return true;
            }
            var book=turnJournal;
            int seat=Array.IndexOf(FriendPictureIds,id);
            int slot=Array.IndexOf(ShareIds,id);
            int owner=Array.IndexOf(SeatResultIds,id);
            if(owner>=0 || id=="turnPast" || id=="turnMoment" || id=="turnFirstCard") {
                // A new turn or Shift may have replaced the strip since paint.
                if(book.Pinned || resultTurn!=game.Turn.Id || revealHands || HoldingHands) return false;
                if(owner>=0) {
                    if((seatLinks&(1<<owner))==0 || !book.OpenChain(game,owner)) return false;
                } else if(id=="turnFirstCard") {
                    if(momentIndex>=0 || MyCardChain()<0 || !book.OpenChain(game,me)) return false;
                } else if(id=="turnMoment") {
                    if(!ShowMoment || momentIndex<0 || momentIndex!=book.Highlight(game) ||
                        !book.Select(momentIndex)) return false;
                } else {
                    if(!pastLink) return false;
                    book.ShowShares();
                }
            } else if(slot>=0) {
                if(slot>game.Count || !(book.Shares || sharesPreview && recapTurn==game.Turn.Id)) return false;
                if(!book.OpenChain(game,slot-1)) return false;
            } else if(id=="turnShares") {
                if(book.Shares) book.Pinned=false;
                else book.ShowShares();
            } else if(seat>=0) {
                if(!book.Pinned || !book.Focus(seat)) return false;
            } else if(id=="turnPhotoPrevSeat" || id=="turnPhotoNextSeat") {
                if(!book.NextSeat(game.Count,id=="turnPhotoPrevSeat"?-1:1)) return false;
            } else if(id=="turnPhotoAll") {
                if(!book.ClearFilter()) return false;
            } else if(id=="turnRecap" && book.Shares) book.BackToList();
            else if(id=="turnRecap") book.Pinned=!book.Pinned;
            else if(id=="turnPhoto" && book.Selected>=0) book.BackToList();
            else if(id=="turnPhoto" || id=="turnPhotoNext") {
                if(!book.Move(1)) return false;
            } else if(id=="turnPhotoPrev") {
                if(!book.Move(-1)) return false;
            } else if(id=="turnPhotoClose") book.Pinned=false;
            else if(!book.Select(Array.IndexOf(PictureIds,id))) return false;
            reelTurn=-1;
            suppressRecap=!book.Pinned;
            recapTurn=-1;
            reviewAt=Clock;
            Tone(0);
            return true;
        }

        string PhotoPlayer(int seat) => seat>=0 && turnName[seat]!=fullName[seat]?
            turnName[seat]:SeatCaption(seat,OnNight?NameOf(-1):null);
        string PhotoActor(int who,int unit) => who>=0?PhotoPlayer(who):!Street?NameOf(who):
            (uint)unit<Trip.Units?StreetTarget(unit):"적 무리";
        string PhotoMove(Impact h)
        {
            if(!OnNight && h.Cause!=Technique.Basic && h.Partner>=0) return Duo.Name(DuoId(h.From,h.Partner));
            // Match the gesture printed on the receipt. Only a witnessed
            // ordinary draw can use this shortcut. Events keep their name.
            if(h.Double && turnJournal.QuickRule>=0 && h.Order==0 && h.From>=0 &&
                h.Cause==Technique.Basic && h.Partner<0 && (uint)(h.Verb-5)<4)
                return Gestures[h.Verb-5]+" ×2";
            return DetailMove(h);
        }

        string PhotoTarget(Impact h,int column)
        {
            string name=h.To==h.From && h.Partner<0?"자신":PhotoPlayer(h.To);
            string what=column==1?"피해 "+(-h.Delta):h.Delta==0?"체력 가득 · 회복 0":"회복 "+h.Delta;
            return (turnJournal.QuickRule==MarketRule.Popular?"인기 폭발   ·   ":"")+name+"   ·   "+what;
        }

        string PhotoNote(Impact h,StreetContact unit,TurnJournal.ContactHealth hp,int column=-1)
        {
            if(!OnNight) {
                if(h.Cue==SealCue.Guest || h.Cue==SealCue.Twin) {
                    string rule=h.Cue==SealCue.Guest?"첫 손님":"쌍도장";
                    if(h.Delta==0) return rule+"   ·   체력이 가득 차서 회복 0";
                    if(h.To<0 && h.Delta>0) return rule+"   ·   직전 대상인 적을 회복";
                    return rule+"   ·   조건 없이 도장 발동";
                }
                if(h.Double) {
                    int card=EventOverDouble(h.From,turnJournal.Ticket,game.Turn?.Gilded??0);
                    if(card>0) return TurnTable.Rule(game,card);
                }
                if(column==1 || column==2) return PhotoTarget(h,column);
                if(h.Delta==0) return "체력이 가득 차서 회복 0";
                if(h.Partner>=0 && h.To>=0 && (h.To==h.From || h.To==h.Partner))
                    return "합동기   ·   "+PhotoPlayer(h.To)+(h.Delta<0?" 피해 ":" 회복 ")+Mathf.Abs(h.Delta);
                if(h.From==h.To) return h.Delta<0?"자기 공격에 맞음":"자신의 체력 회복";
                if(h.From>=0 && h.To<0 && h.Delta>0) return "적 체력 회복";
                if(h.Blunder) return "동료에게 피해";
                if(h.Partner>=0 && h.Verb>=5 && h.PartnerVerb>=5)
                    return "자동 합동기   ·   "+FinishName(h.Verb)+" + "+FinishName(h.PartnerVerb);
                if(column==0 && h.Cause==Technique.Basic && (uint)(h.Verb-5)<4)
                    return NameOf(h.To)+"   ·   피해 "+(-h.Delta);
                if(h.From>=0 && h.Order==0 && h.Cause==Technique.Basic && (uint)(h.Verb-5)<4)
                    return ShareTarget(h)+(h.Delta>0?" 회복 +":" 피해 ")+Mathf.Abs(h.Delta);
                return h.From<0?"상대 차례":h.Order>0?"직전 타격으로 발동":Reason(h);
            }
            string note="";
            if(h.Original!=h.To) note="표적 변경   "+(h.Original<0?"적":Shorten(NameOf(h.Original),5))+" → "+Shorten(NameOf(h.To),5)+"   ";
            if(h.Aid>0) note+="맞기 전에 먼저 회복   ";
            if(h.Blocked>0) {
                // Lethal damage is clamped. One last HP can also be a rescue.
                // Show the incoming amount only when no such clamp is possible.
                bool exact=h.To>=0?hp.TeamAfter>1:!Street?hp.FoeAfter>0:
                    (uint)unit.To<Trip.Units && Trip.Pack.Down[unit.To]!=h.At && !Trip.Band.Matches(h);
                if(exact) note+="피해 "+(h.Blocked-unit.MainChange(h.Delta))+" 중 ";
                note+="방어 "+h.Blocked+"   ";
            }
            if(h.Overflow>0) note+="초과 회복 "+h.Overflow+"   ";
            if(Street && unit.Spill!=0) {
                int extra=C.Bits(unit.Spill);
                // A splash may claim a key while the pictured opponent lives.
                int keys=unit.Spill&Trip.Marks;
                string owner=null;
                for(int i=0;keys!=0 && i<Trip.Units;i++)
                    if((keys&(1<<i))!=0 && Trip.Pack.Down[i]==h.At)
                        owner=owner==null?StreetTarget(i):owner+" + "+StreetTarget(i);
                if(owner!=null) note+="옆 "+extra+"마리 −1씩   "+owner+"의 열쇠   ";
                else note+="주 표적 "+Plus(unit.MainChange(h.Delta))+"   다른 "+extra+"마리 −1씩   ";
            }
            if(Cancelled(h)) note+="효과 상쇄   ";
            if(Street && Trip.OnDuty && Trip.Band.Matches(h)) {
                int level=game.Turn.Level;
                if(NightBand.Guards(level)) note+="완장 방어";
                else if(level==NightBand.Stroll) note+="합동기 "+Plus(Trip.Band.Change);
                else if(Trip.Band.Change==0) note+=NightBand.Outcome(level,Trip.Band.Face)+"   체력 그대로";
                else if(note.Length==0 && h.Raw!=h.Delta) note+="기본 "+Plus(h.Raw)+"    →    실제 "+Plus(h.Delta);
            }
            if(note.Length>0) return note.TrimEnd();
            if(NightScratch.Is(h.Source-1)) {
                var a=Trip.Scratch;
                return a.Matches(h)?NightScratch.Marks[a.Result]+"   "+ScratchRate(a):NightScratch.Title;
            }
            if(NightTune.Is(h.Source-1)) {
                var job=OpenTune(Trip.Leg);
                return job.Matches(h)?NightTune.Jobs[job.Result]+"   "+TuneRate(job):NightTune.Title;
            }
            if(NightKick.Is(h.Source-1)) {
                var a=OpenKickNote(Trip.Leg);
                return a.Matches(h)?NightKick.Title+"   "+NightKick.Distance[a.Result]+"   "+KickOdds(a):NightKick.Title;
            }
            if(NightDodge.Is(h.Source-1)) {
                var noteBall=OpenDodgeNote(Trip.Leg);
                return noteBall.Matches(h)?Shorten(NameOf(noteBall.Pitcher),5)+"에게 받음   "+DodgeRate(noteBall):NightDodge.Title;
            }
            if(NightCharm.Is(h.Source-1)) {
                var pendant=OpenCharmNote(Trip.Leg);
                return pendant.Matches(h)?"할증 −"+pendant.Fee+"   키링   "+CharmRate(pendant):NightCharm.Title;
            }
            if(NightFizz.Is(h.Source-1)) return SodaRate(Trip.DrinkAt(Trip.Leg));
            if(NightRescue.Is(h.Source-1)) return RescueRate(Trip.RescueAt(Trip.Leg));
            if(NightBonus.Is(h.Source-1)) return BonusRate(Trip.BonusAt(Trip.Leg));
            if(HasPair(h)) return ActRate(Trip.TandemAt(Trip.Leg));
            if(HasRibbon(h)) return "리본   "+RibbonRoute(Trip.Tie(h.From),Trip.Kits[h.From]);
            if(h.Tape>0) return TapeNumbers(h);
            int move=MoveArt(h);
            if(move>=0) return C.StageHint[move];
            int previous=turnJournal.Selected-1;
            if(h.Order>0 && previous>=0 && turnJournal[previous] is Impact prior && prior.Root==h.Root) {
                string last=PhotoMove(prior);
                return last==PhotoMove(h)?"같은 효과 한 번 더 발동":last+" 다음에 발동";
            }
            if(h.Blunder) return h.To<0?"적 체력 회복":h.Partner>=0?"합동기로 팀에 피해":
                h.From==h.To?"자기 공격에 맞음":"동료에게 피해";
            if(h.Order>0) return "앞선 타격에 이어진 효과";
            if(h.From<0) return "상대 차례";
            if(h.Drawn>0) return "동작 후 장비 추첨";
            return h.Verb>=5 && h.Verb<9?"선택한 동작    "+Gestures[h.Verb-5]:"자동 행동";
        }

        Figure PhotoFighter(int seat,int unit,float x,float feet,float size,bool acting,bool hurt,float pop,int reaction=0)
        {
            float lift=hurt?pop*15:0;
            ui.Oval(x,feet,size*.78f,size*.12f,Ink,opacity:.45f);
            float tilt=hurt?-7-6*pop:acting?3*pop:0;
            int frame=hurt?3:reaction!=0 && feedback>0?reaction:acting?2:1;
            var pose=new Figure {Ground=new Vector2(x,feet),Lift=lift,Tilt=tilt,Left=!acting,Size=size,Pose=frame};
            DrawPhotoFighter(pose,seat,unit,acting,hurt);
            return pose;
        }

        void DrawPhotoFighter(Figure pose,int seat,int unit,bool acting,bool hurt)
        {
            float x=pose.Ground.x,feet=pose.Ground.y,size=pose.Size,lift=pose.Lift,tilt=pose.Tilt;
            if(seat>=0) {
                int hero=game.Players[seat].Hero;
                ui.Oval(x,feet,size*.79f,size*.13f,Colors[hero],4);
                ui.Crew(hero,pose.Pose,x,feet,size,pose.Left,lift,tilt,rim:3);
            } else if(OnNight) {
                int id=Street && (uint)unit<Trip.Units?Trip.UnitArt(unit):Trip.Enemy;
                ui.Rival(id,x,feet-lift,size*1.14f,size*.89f,acting,1,tilt,rim:3);
            } else {
                int stage=game.Stage;
                string atlas=stage==2?"Plush":hurt?"RivalHit":"Rivals";
                int cell=stage==2?(hurt?2:acting?1:3):2*stage+(acting || hurt?1:0);
                ui.Actor(atlas,cell,x,feet,size,acting,lift,tilt,rim:3);
            }
        }

        const float PhotoWake=.69f,PhotoFlash=.6f;
        static Vector2 PhotoContact(float to,float pop) => new Vector2(to-51,389-pop*10);
        static float PhotoTravel(float pop) => .21f-pop*.1f;

        void PictureStill(Impact h,int partner,StreetContact mark,float pop,int column)
        {
            const float left=223,top=201,width=554,height=307,feet=473;
            if(Street) ui.Panorama(Roads[Trip.Zone],Trip.Round*.5f,left,top,width,height);
            else ui.Art(Venue,-1,left,top,width,height);
            ui.Box(left,top,width,height,Ink,0,.21f);
            bool self=h.From==h.To && h.Partner<0 && (!Street || h.From>=0 || mark.By==mark.To);
            bool hurt=h.Delta<0,couple=partner>=0;
            float to=self?514:642+pop*8,from=couple?403:350;
            int style=h.From>=0?Weapon(h.From):-1;
            int verb=hurt && style>=0?ContactGesture(h,style):0;
            var point=PhotoContact(to,pop);
            float travel=PhotoTravel(pop);
            if(hurt) {
                if(verb==0 && feedback>0) ui.Art("Broadcast",2,to-118,255-pop*6,236,236,false,feedback>1?.95f:.42f,11-9*pop);
                else if(verb!=0 && feedback>1) ui.Contact(style,point,Vector2.right,PhotoWake,travel,.99f,false,default,verb);
            } else if(h.Delta>0) {
                ui.Oval(to,365,221,216,0x1adb92,opacity:.68f);
                ui.Oval(to,365,228,224,Milk,4,.8f);
            } else {
                ui.Oval(to,366,221,211,Aqua,opacity:.35f);
                ui.Oval(to,366,221,211,Aqua,7,.9f);
            }
            // If the victim is in the duet, show the other hand at full size
            // opposite them. Repair crews use a separate saved technician.
            int flub=h.Partner>=0 && h.Blunder?(h.To<0?PoseFrame.Dismay:PoseFrame.Flub):0;
            if(h.Partner>=0 && (h.From==h.To || partner==h.To))
                PhotoFighter(h.From==h.To?partner:h.From,-1,350+pop*14,feet,209,true,false,pop,flub);
            else {
                if(couple && partner!=h.To) PhotoFighter(partner,-1,316,403,148,true,false,pop,flub);
                if(!self) PhotoFighter(h.From,mark.By,from+pop*14,feet,couple?176:209,true,false,pop,flub);
            }
            var pose=PhotoFighter(h.To,mark.To,to,feet,211,false,hurt,pop);
            if(verb!=0) {
                float scale=feedback==1?.45f:PhotoFlash;
                var edge=h.To>=0?FaceEdge(pose,Weapon(h.To),scale,ref point):default;
                ui.Contact(style,point,Vector2.right,scale,travel,1,true,edge,verb);
            }
#if FESTIVAL_PROBE
            photoGesture=verb;
#endif
            if(h.Delta>0) ui.Prop(ParkProp.Hearts,new Vector2(to+71,302-pop*12),67,67,12);
            int move=MoveArt(h);
            if(move>=0) ui.MoveStamp(move,self?347:493,387-pop*22,108,-9);
            else if(IsMachineCode(h.Source-1))
                ui.RepairUnit(Trip.Machine,self?347:493,390-pop*24,105,-9);
            else if(NightKick.Is(h.Source-1))
                ui.KickBoot(h.Source-NightKick.Start-1,self?347:493,390-pop*24,105,-9);
            else if(NightDodge.Is(h.Source-1))
                ui.CourtBall(h.Source-NightDodge.Start-1,self?347:493,390-pop*24,105,-9);
            else if(NightCharm.Is(h.Source-1))
                CharmPin(h.Source-NightCharm.Start-1,self?347:493,390-pop*24,105,-9);
            else if(NightFizz.Is(h.Source-1))
                ui.SodaCup(h.Source-NightFizz.Start-1,self?347:493,390-pop*24,105,1,-9);
            else if(NightRescue.Is(h.Source-1))
                ui.RescueRing(h.Source-NightRescue.Start-1,self?347:493,390-pop*24,105,1,-9);
            else if(NightBonus.Is(h.Source-1))
                ui.LuckyBag(h.Source-NightBonus.Start-1,self?347:493,390-pop*24,105,1,-9);
            else if(h.Tape>0) ui.TapeIcon(TapeResult(h),self?350:497,405-pop*15,72);
            else if(HasPair(h)) ui.Clapper(Trip.TandemAt(Trip.Leg).Roles,503,403-pop*17,85);
            else if(HasTram(h)) ui.Tram(Trip.Transfer(h.From).Result,473,395-pop*9,108);
            else {
                int item=HitItem(h);
                if(item>=0) ImpactIcon(item,self?352:493,399-pop*13,76,pop);
            }
#if FESTIVAL_PROBE
            pictureCard=pictureRate=null;
            ingredientCount=0;
#endif
            if(h.Drawn>0 && (h.Drawn<=C.SuitBase || NightRecipe.Is(h.Drawn-1))) {
                int choices=turnJournal.DrawOptions(game,turnJournal.Selected);
                ui.Badge(237,453,526,49,Ink,7);
                ui.Words("뽑은 장비",247,453,112,47,21,Aqua);
                ImpactIcon(h.Drawn-1,385,477,36);
                ui.Words(C.Label(h.Drawn-1),410,453,206,47,23,White,Left);
#if FESTIVAL_PROBE
                pictureCard=ui.LastDropText;
#endif
                if(choices>0) {
                    ui.Box(619,461,2,33,Slate);
                    ui.Words(choices==1?"확정":choices+"장 중 1장",624,453,132,47,22,Sun);
#if FESTIVAL_PROBE
                    pictureRate=ui.LastDropText;
#endif
                }
            }
            else if(OnNight) PhotoIngredients(h);
            string value=h.Delta==0?(OnNight?StrikeValue(h):"가득!"):Plus(h.Delta);
            if(mark.Spill!=0) value=(1+C.Bits(mark.Spill))+"마리 총 "+value;
            ui.Words(value,self?549:408,220-pop*9,213,92,value.Length>4?46:67,
                hurt?Sun:h.Delta>0?Mint:White,border:5,rotation:8);
#if FESTIVAL_PROBE
            photoImpact=ui.LastDropText;
            pictureOdds=pictureMoment=null;
#endif
            string moment=turnJournal.StreetMoment(game,turnJournal.Selected);
            if(column>=0) {
                ui.Badge(234,211,168,41,OddsColors[column],7);
                ui.Words(OddsLabels[column],238,211,158,40,21,Ink);
#if FESTIVAL_PROBE
                pictureOdds=ui.LastDropText;
#endif
            } else if(moment!=null) {
                ui.Badge(234,211,177,41,Sun,7);
                ui.Words(moment,238,211,167,40,22,Ink);
#if FESTIVAL_PROBE
                pictureMoment=ui.LastDropText;
#endif
            } else if(h.Blunder) {
                ui.Badge(234,211,146,39,Chili,7);
                ui.Words(h.To<0?"적 회복":self?"자폭":"오발",237,211,137,38,23,White);
            }
        }

        // Use the totals saved at contact. The enemy or a teammate may
        // have recovered again before the player opened this photo.
        void PictureHealth(bool foe,int before,int after,bool split,int unit=-1)
        {
            int cap=unit>=0?Trip.UnitHP(unit):foe?game.MaxEnemy:game.MaxTeam;
            int tone=after==before?Slate:(after<before)==foe?Aqua:Coral;
            float x=split && foe && unit<0?1088:804,w=split?267:551;
            string title=unit>=0?StreetTarget(unit):foe?(Street?"적 무리 체력":"적 체력"):"우리 팀 체력";
            ui.Box(x,393,w,103,Ink,7);
            ui.Words(title,x+17,split?394:397,split?w-34:191,split?37:62,split?22:25,Milk,Left);
#if FESTIVAL_PROBE
            if(unit>=0) photoUnitTitle=ui.LastDropText;
#endif
            ui.Words(before+"   →   "+after,x+(split?17:208),split?426:396,split?w-34:318,split?42:63,
                split?31:36,tone,split?Left:Right);
#if FESTIVAL_PROBE
            if(unit>=0) photoUnitLife=ui.LastDropText;
            else if(foe) photoFoeLife=ui.LastDropText;
            else photoTeamLife=ui.LastDropText;
#endif
            float track=w-36;
            float length=track/Mathf.Max(1,cap);
            float kept=Mathf.Min(before,after)*length;
            float change=Mathf.Abs(after-before)*length;
            ui.Box(x+18,469,track,12,Indigo);
            if(kept>0) ui.Box(x+18,469,kept,12,foe?Chili:Aqua);
            if(change>0) ui.Box(x+18+kept,469,change,12,after>before?Mint:Sun);
        }

        string PhotoCalculation(Impact h,int column,int extraTeam)
        {
            if(extraTeam!=0)
                return NightBand.Outcome(game.Turn.Level,Trip.Band.Face)+"    →    우리 팀 "+Plus(extraTeam);
            if(h.Aid>0) return "선회복 +"+h.Aid+"    피해 "+(-h.Delta)+"    →    팀 "+Plus(h.Aid+h.Delta);
            if(h.Delta==0 && column==2) return "체력이 가득 차서 변화 없음";
            if(OnNight && h.Raw!=h.Delta)
                return "기본 "+Plus(h.Raw)+"    →    "+(h.Delta==0?"체력 변화 없음":"실제 "+Plus(h.Delta));
            return null;
        }

        // A single photograph answers a different question from the whole
        // turn. Keep its label and actors together; totals live in the list.
        void SimplePictureBar(TurnJournal book,Impact h,int number,string headline,bool more)
        {
            int seat=book.FocusSeat;
            string title=book.ChainOnly?ShareName(book.ChainOwner)+" 차례":
                seat>=0?smallName[seat]+"  ·  "+FocusRole(h,seat):
                book.Known==book.Count && TurnTable.Kind(book.Ticket)==Surprise.Normal?"전체 타격":headline;
            int hit=book.ChainOnly?book.Selected-book.ChainFirst+1:
                seat>=0?book.SeatCount(seat,book.Selected):book.Selected+1;
            int count=book.ChainOnly?book.ChainCount:seat>=0?book.SeatCount(seat):book.Count;
            if(count>1) title+="    "+hit+" / "+count+"타";
            ui.Badge(208,100,1184,83,Ink,12);
            Button("turnShares","‹  차례별",224,113,182,58,Milk,24);
            ui.Words(number+"턴   "+title,435,107,431,66,28,Sun,Left);
#if FESTIVAL_PROBE
            simplePictureHeading=ui.LastDropText;
#endif
            if(book.ChainOnly || seat>=0)
                Button("turnPhotoAll","Home  "+(book.Known==book.Count?"전체 ":"남은 ")+book.Known+"타",883,113,267,58,Indigo,23);
            else ui.Words(more?(FreeArrows?"← → 또는 휠로 넘기기":"휠 또는 [ ] 로 넘기기"):"사진 한 장",867,111,280,59,22,Slate);
            Button("turnPhotoClose","Esc   닫기",1173,113,198,58,Indigo,23);
            if(game.Turn.CutCount>0) Button("turnCut","F5  명장면",217,612,227,61,Indigo,23);
            Button("turnPhoto","End  타격 목록",1157,612,228,61,Indigo,23);
        }

        void ContactPicture(TurnState t)
        {
            var book=turnJournal;
            int index=book.Selected;
            var h=book[index];
            var mark=book.StreetAt(index);
            var hp=book.Health(index);
            float pop=feedback>1?Hop(Mathf.Clamp01((Clock-reviewAt)/.25f)):0;
            int partner=book.PartnerAt(index);
            string actor=partner<0?PhotoActor(h.From,mark.By):NightTune.Is(h.Source-1)?
                RepairPair(h.From,partner):PhotoPlayer(h.From)+" + "+PhotoPlayer(partner);
            string target=PhotoActor(h.To,mark.To);
            int missing=book.Count-book.Known;
            string headline=missing>0?"사진 "+missing+"장 없음":
                book.Ticket>0?TurnTable.Name(game,book.Ticket):"기록 "+book.Count+"타";
            int tone=ResultInk(h);
            bool more=MorePictures();
            if(SimpleFight && PinnedReview) SimplePictureBar(book,h,t.Number-1,headline,more);
            else {
                Area("turnSheetTitle",413,137,774,54,false);
                ui.Box(413,141,774,45,Ink,9);
                PictureHeading(book,h,t.Number-1,index,headline);
                ui.Box(1010,147,2,32,Indigo);
                ui.Words(more?"휠 · [ ] 넘기기":"사진 한 장",1017,144,160,38,19,Slate);
#if FESTIVAL_PROBE
                photoControls=ui.LastDropText;
#endif
            }
            Area("turnSheetBody",PhotoBody.x,PhotoBody.y,PhotoBody.width,PhotoBody.height,false);
            ui.Box(PhotoBody.x,PhotoBody.y,PhotoBody.width,PhotoBody.height,Ink,9);
            ui.Box(216,194,1168,319,Milk,4);
            int column=book.ActionColumn(index);
#if FESTIVAL_PROBE
            if(column>=0) SetChances(book.QuickRule);
#endif
            PictureStill(h,partner,mark,pop,column);
            ui.Box(788,201,587,307,Indigo,5);
            ui.Box(796,208,571,48,tone,6);
            int extra=partner>=0 && actor.Length>10 && target.Length<=8?64:0;
            ui.Words(actor,813,208,238+extra,46,24,Ink,Left);
#if FESTIVAL_PROBE
            photoFrom=ui.LastDropText;
#endif
            ui.Words("›",1051+extra,207,45,44,32,Ink);
            ui.Words(target,1097+extra,208,251-extra,46,24,Ink,Right);
#if FESTIVAL_PROBE
            photoTo=ui.LastDropText;
#endif
            // The header already numbers the visible photos. In the full list
            // hit 6 can start a new chain, so "first hit" would be misleading.
            bool simple=SimpleFight && PinnedReview;
            string context=simple || h.Order==0?"":"연쇄 "+(h.Order+1)+"타";
            int starter=book.OwnerOf(game,index);
            if(!book.ChainOnly && starter>=-1 && (h.Order>0 || starter!=h.From))
                context=ShareName(starter)+" 차례"+(simple || h.Order==0?"":"   "+(h.Order+1)+"타");
            if(!OnNight && h.Partner>=0 && h.Blunder && h.To>=0)
                context+=(context.Length>0?"   ·   ":"")+"합동기 오발";
            int source=HitItem(h);
            if(source>=0 && (source<C.SuitBase || source>=C.MachineBase))
                context+=(context.Length>0?"   ·   ":"")+ItemKind(source);
            string move=PhotoMove(h);
            if(context.Length>0) move=context+(simple?"   ·   ":"    ")+move;
            ui.Words(move,812,260,533,48,28,Sun,Left);
#if FESTIVAL_PROBE
            pictureTitle=ui.LastDropText;
#endif
            // A defeated foreman can alter our health on an enemy hit.
            // Keep its effect separate from the damage to the enemy group.
            int extraTeam=h.To<0?hp.TeamAfter-hp.TeamBefore-h.Aid:0;
            string math=PhotoCalculation(h,column,extraTeam);
            int chargeAfter=book.ChargeAfter(index);
            int gain=ExtraCharge(h,chargeAfter);
            bool spent=h.Partner>=0 && chargeAfter>=0 && chargeAfter<h.ChargeBefore;
            bool meter=gain>0 || spent;
            bool single=math==null && !meter;
            ui.Words(PhotoNote(h,mark,hp,column),812,single?315:302,540,single?61:43,single?25:22,Milk,Left);
#if FESTIVAL_PROBE
            pictureNote=ui.LastDropText;
            photoCharge=null;
            photoTeamLife=photoFoeLife=photoCalculation=photoUnitLife=photoUnitTitle=null;
#endif
            if(math!=null) {
                int lineTone=extraTeam!=0?(extraTeam>0?Aqua:Coral):
                    h.Aid==0?tone:h.Aid+h.Delta>0?Aqua:h.Aid+h.Delta==0?Slate:Coral;
                ui.Words(math,812,344,meter?312:539,43,23,lineTone,Left);
#if FESTIVAL_PROBE
                photoCalculation=ui.LastDropText;
#endif
            }
            if(meter) {
                // Keep health arithmetic on its own side of the frame.
                float x=math==null?811:1131;
                string change=spent?"사용":Plus(gain)+"칸";
                ui.Box(x,347,222,36,Ink,5);
                ui.Words("합동기 "+change+"   "+h.ChargeBefore+" → "+chargeAfter,x+5,344,212,43,22,spent?Milk:Sun);
#if FESTIVAL_PROBE
                photoCharge=ui.LastDropText;
#endif
            }
            bool team=h.To>=0 || hp.TeamBefore!=hp.TeamAfter;
            bool foe=h.To<0 || hp.FoeBefore!=hp.FoeAfter;
            // One pair at most. Keep both teams when a hit changes both.
            bool split=team && foe;
            if(team) PictureHealth(false,hp.TeamBefore,hp.TeamAfter,split);
            else if(foe && Street && book.UnitHealth(game,index,out int before,out int after)) {
                PictureHealth(true,before,after,true,mark.To);
                split=true;
            }
            if(foe) PictureHealth(true,hp.FoeBefore,hp.FoeAfter,split);
            PictureStrip(book,more);
            if(CanPlayPhoto) PlaybackButton();
        }

        // In this view one button is one actual hit. The numbers are HP
        // differences at that instant, including prepaid aid and armbands.
        void ChainPictures(TurnJournal book)
        {
            float cell=211,start=800-cell*book.ChainCount*.5f;
            for(int step=0;step<book.ChainCount;step++) {
                int index=book.ChainFirst+step;
                float x=start+step*cell;
                var hit=book[index];
                var mark=book.StreetAt(index);
                var hp=book.Health(index);
                int own=hp.TeamAfter-hp.TeamBefore,enemy=hp.FoeAfter-hp.FoeBefore;
                bool selected=index==book.Selected,hot=Area(PictureIds[index],x,516,cell,56);
                int paper=selected?Sun:hot?Aqua:Indigo;
                ui.Box(x+3,520,cell-6,49,paper,6);
                ui.Words((step+1)+"타",x+5,522,45,44,20,hot || selected?Ink:Milk);
                int face=HitPortrait(hit.From,mark.By);
                if(hit.Partner>=0) {
                    ChainHead(face,x+66,539,29,Milk);
                    ChainHead(HitPortrait(hit.Partner,-1),x+84,550,29,Milk);
                } else ChainHead(face,x+74,544,39,Milk);
                string value=own!=0 && enemy!=0?"팀"+Plus(own)+" 적"+Plus(enemy):
                    own!=0?"팀 "+Plus(own):enemy!=0?"적 "+Plus(enemy):
                    hit.Blocked>0?"방어":hit.Overflow>0?"가득":"변화 0";
                ui.Box(x+103,526,98,37,Ink,6);
                int color=own!=0 && enemy!=0?Milk:own==enemy?Slate:own>0 || enemy<0?Aqua:Coral;
                ui.Words(value,x+105,525,94,37,21,color);
#if FESTIVAL_PROBE
                chainButtons[step]=ui.LastDropText;
                chainCopies[step]=value;
#endif
            }
        }

        void PictureStrip(TurnJournal book,bool more)
        {
            if(more) {
                bool prev=Area("turnPhotoPrev",221,515,136,59);
                bool next=Area("turnPhotoNext",1243,515,136,59);
                ui.Box(223,522,133,46,prev?Sun:Indigo,6);
                ui.Box(1244,522,133,46,next?Sun:Indigo,6);
                ui.Words("[   이전",227,522,122,44,22,prev?Ink:Milk);
                ui.Words("다음   ]",1247,522,122,44,22,next?Ink:Milk);
            }
            if(book.ChainOnly) { ChainPictures(book); return; }
            int seat=book.FocusSeat;
            int total=seat<0?book.Count:book.SeatCount(seat),shown=0;
            float width=Mathf.Min(104,872f/total);
            for(int i=0;i<book.Count;i++) {
                if(seat>=0 && !book.Involves(i,seat)) continue;
                float x=800+(shown++-total*.5f)*width;
                bool seen=book[i]!=null;
                bool hot=Area(PictureIds[i],x,516,width,56,seen);
                bool here=i==book.Selected;
                ui.Box(x+2,521,width-4,47,here?Sun:hot?Aqua:Indigo,3);
                bool eventHit=book.StreetMoment(game,i)!=null;
                if(seen) ui.Box(x+5,560,width-10,6,ResultInk(book[i]),2);
                if(eventHit && !here) ui.Box(x+6,521,width-12,5,Sun,2);
                ui.Words(seen?(i+1).ToString():"–",x+2,521,width-4,40,21,hot||here?Ink:eventHit?Sun:seen?Milk:Slate);
            }
        }
    }
}
