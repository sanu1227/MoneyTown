using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly TurnJournal turnJournal=new TurnJournal();

        // Opening a large sheet on the way to F2 hid the arena. Wait only
        // for a fresh mouse preview. Clicks, key presses, and travel between
        // the header and an already-open sheet always respond straight away.
        const float RecapDwell=.22f;
        int hoverTurn=-1;
        float recapSince=-1;
        bool waitForPointer;
        Vector2 parkedAt;

        void ResetPeek()
        {
            recapTurn=hoverTurn=-1;
            recapSince=-1;
            sharesPreview=false;
        }

        bool WantsPeek(int turn,bool list,bool shares)
        {
            if(hoverTurn!=turn) {
                hoverTurn=turn;
                recapSince=-1;
                waitForPointer=list || shares;
                parkedAt=previousMouse;
            }
            // Retain the dwell while moving between the two totals, down
            // into a column or briefly holding Shift to see a hand.
            bool inside=list || shares || recapTurn==turn && recapRect.Contains(previousMouse);
            if(!focusMouse || suppressRecap || !inside) {
                waitForPointer=false;
                recapSince=-1;
                return false;
            }
            if(waitForPointer && (parkedAt-previousMouse).sqrMagnitude<=4) return false;
            waitForPointer=false;
            if(recapSince<0) recapSince=Clock;
            return recapTurn==turn || Clock-recapSince>=RecapDwell;
        }

        bool sharesPreview;
        bool PeekTurn(TurnState t,TurnReadout readout)
        {
            readout.Totals(out int team,out int foe,out int hits);
            bool ready=CanReview;
            bool list=Area("turnRecap",413,87,186,50,ready);
            bool shares=Area("turnShares",599,87,438,50,ready);
            bool image=Area("turnPhoto",1037,87,150,50,ready);
            bool picture=turnJournal.Selected>=0,pinned=turnJournal.Pinned;
            if(!list && !shares) suppressRecap=false;
            if(!ready || pinned) ResetPeek();
            bool peek=ready && !pinned && WantsPeek(t.Id,list,shares);
            // Holding Shift explicitly asks for the hand above a passive hover.
            bool open=ready && (pinned || peek && !HoldingHands);
            sharesPreview=open && (pinned?turnJournal.Shares:shares || !list && sharesPreview);
            recapTurn=-1;
            ui.Box(413,88,774,48,Ink,10,.97f);
            bool close=pinned && !sharesPreview;
            bool current=list || close && !picture;
            ui.Box(420,93,175,37,current?Sun:Indigo,7);
            string action=list && open?(close?"닫기":"고정"):picture?"합계":hits+"타";
            ui.Words((t.Number-1)+"턴   "+action,424,92,166,36,21,current?Ink:Milk);
#if FESTIVAL_PROBE
            photoScope=ui.LastDropText;
#endif
            ui.Words("우리 팀  "+Plus(team),599,89,157,43,23,team==0?Milk:team<0?Coral:Aqua);
            ui.Box(763,101,2,22,Indigo);
            ui.Words("적  "+Plus(foe),766,89,133,43,23,foe==0?Milk:foe>0?Coral:Aqua);
#if FESTIVAL_PROBE
            photoNet=ui.LastDropText;
#endif
            ui.Box(908,93,125,37,shares || sharesPreview?Sun:Indigo,7);
            ui.Words(shares && sharesPreview?pinned?"닫기":"고정":"차례별",911,92,119,36,20,
                shares || sharesPreview?Ink:ready?Aqua:Slate);
            ui.Box(1039,93,139,37,image||picture?Sun:Indigo,8);
            ui.Words(picture?"목록으로":"한 타씩  ›",1042,92,133,36,20,image||picture?Ink:ready?Aqua:Slate);
            return open;
        }

        string DetailMove(Impact h)
        {
            int stub=turnJournal.Ticket;
            if(h.Order==0 && (ClauseTicket.Is(stub) || h.From>=0 && SignalTicket.Is(stub)))
                return TurnTable.Name(game,stub);
            if(HasRibbon(h)) return RibbonHitName(h);
            if(HasPair(h)) return DamageLabel(h);
            if(HasTram(h)) return "환승  "+NightTransfer.Names[Trip.Transfer(h.From).Result];
            if(h.Tape>0 || h.Source>0 || h.Combo>0) return DamageLabel(h);
            if(h.Double) return DoubleLabel(h.From,stub);
            if(h.Cause==Technique.Duet && h.Partner>=0 && h.Blunder && h.To>=0) return "합동기 오발";
            if(h.Cause==Technique.Basic && h.Verb>=5 && h.Verb<=8) return Gestures[h.Verb-5];
            return Technique.Name(h.Cause);
        }

        string DetailValue(Impact h)
        {
            if(Cancelled(h) && h.Delta==0) return "상쇄  0";
            string strike=h.Delta==0 && h.Blocked==0 && h.Overflow==0?"0":StrikeValue(h);
            if(h.Aid>0) return strike+"  선불 +"+h.Aid;
            if(!Street || !Trip.OnDuty || !Trip.Band.Matches(h)) return strike;
            int level=game.Turn.Level;
            if(NightBand.Guards(level)) return strike+"  완장 방어";
            return strike+"  "+(level==NightBand.Stroll?"합동기 ":"팀 ")+Plus(Trip.Band.Change);
        }

        // A chain uses one coloured spine throughout. It may change hands.
        // The row number still opens the original photograph, even if a
        // connection gap or the fold separates it from its first contact.
        void ContactSheet(TurnState t)
        {
            var book=turnJournal;
            int count=book.Count,cut=book.ColumnBreak(),rows=Mathf.Max(cut,count-cut);
            bool wide=count>10;
            float pitch=rows<=6?58:rows==7?53:rows==8?47:rows==9?42:38;
            float width=wide?1512:968,left=800-width*.5f,step=wide?756:width;
            float span=step-16,height=rows*pitch+14;
            Area("turnSheetTitle",413,137,774,54,false);
            Area("turnSheetBody",left-3,191,width+6,height,false);
            recapTurn=t.Id;
            recapRect=new Rect(left-3,136,width+6,height+55);
            ui.Box(left-3,191,width+6,height,Ink,10);
            ui.Box(left,194,width,height-6,Indigo,6);
            if(wide) ui.Box(798,199,4,height-16,Slate,0,.68f);

            int hot=-1;
            for(int i=0;i<count;i++) {
                float x=left+8+(i<cut?0:step),y=198+pitch*(i<cut?i:i-cut);
                if(book[i]!=null && Area(PictureIds[i],x,y,span,pitch-1)) hot=i;
            }
            var group=hot<0?default:new TurnJournal.Sequence(book,game,hot);
            ListCaption(t,hot,group);
#if FESTIVAL_PROBE
            momentRows=0;
            groupHot=hot; groupRows=0; groupFirst=group.First; groupLast=group.Last;
#endif
            int tint=Slate;
            for(int i=0;i<count;i++) {
                float x=left+8+(i<cut?0:step),y=198+pitch*(i<cut?i:i-cut);
                var h=book[i];
                if(h==null) {
                    if(book.Gap(game,i,out int end,out var hp)) {
                        MissingStrip(i,end,hp,x,y,span,(end+1-i)*pitch);
                        i=end;
                    }
                    continue;
                }
                bool before=book.Follows(i),after=book.Follows(i+1);
                bool repeat=before && i!=cut && book.SameSender(i);
                if(!before) {
                    int seat=book.OwnerOf(game,i);
                    tint=seat< -1?Slate:seat<0?Coral:Colors[game.Players[seat].Hero];
                }
                bool on=hot>=0 && group.Has(i),selected=hot==i;
#if FESTIVAL_PROBE
                if(on) groupRows++;
#endif
                int paper=selected?0x19395a:on?0x233168:Ink;
                float top=before && i!=cut?0:3,mid=y+pitch*.5f;
                ui.Box(x,y+top,span,pitch-1-top,paper,3);
                if(selected) {
                    ui.Box(x,y+top,span,pitch-top-1,Aqua,4);
                    ui.Box(x+3,y+top+3,span-6,pitch-7-top,paper,2);
                }
                bool eventHit=book.StreetMoment(game,i)!=null;
                if(eventHit) ui.Box(x+4,mid-13,32,28,Sun,3);
                ui.Words((i+1).ToString(),x+2,mid-16,36,32,wide?18:21,eventHit?Ink:on?Aqua:Slate);
#if FESTIVAL_PROBE
                if(eventHit) momentRows|=1<<i;
#endif
                float a=before?y:mid,b=after?y+pitch:mid;
                if(b>a) ui.Box(x+42,a,5,b-a,tint);
                if(h.Order==0) {
                    ui.Oval(x+44,mid,16,16,tint);
                    ui.Oval(x+44,mid,7,7,paper);
                } else {
                    ui.Box(x+42,mid-2,13,4,tint);
                    if(!before) ui.Box(x+42,mid-11,4,10,Slate);
                }
                bool across=before && i==cut;
                if(across || after && i+1==cut) ui.Box(x+39,across?y:y+pitch-3,11,3,Sun);
                ContactRow(i,x,mid,span,pitch,repeat,selected);
            }
        }

        void ListCaption(TurnState t,int hot,TurnJournal.Sequence group)
        {
            var book=turnJournal;
            ui.Box(413,141,774,45,Ink,9,.98f);
            if(hot>=0) {
                string owner=group.Owner< -1?"남은 기록":ShareName(group.Owner)+" 차례";
                string span=group.First==group.Last?(hot+1)+"타":(group.First+1)+"~"+(group.Last+1)+"타";
                ui.Words(owner+"   "+span,428,141,302,43,22,Sun,Left);
                ui.Words("팀 "+Plus(group.Team),736,141,120,43,21,ValueInk(group.Team,false));
                ui.Words("적 "+Plus(group.Foe),863,141,120,43,21,ValueInk(group.Foe,true));
                string moment=book.StreetMoment(game,hot);
                ui.Words(moment!=null?moment+"  ›":(hot+1)+"타 사진  ›",992,141,175,43,21,
                    moment!=null?Sun:Aqua,Right);
                return;
            }
            bool changed=t.TeamChange!=0 || t.FoeChange!=0 || t.PowerChange!=0;
            string info=book.Ticket>0?TurnTable.Name(game,book.Ticket):changed?"시작 추첨":"직전 턴";
            if(t.TeamChange!=0) info+="    팀 "+Plus(t.TeamChange);
            if(t.FoeChange!=0) info+="    적 "+Plus(t.FoeChange);
            if(t.PowerChange!=0) info+="    합동기 "+Plus(t.PowerChange);
            if(book.Known<book.Count) info+="    /    사진 "+(book.Count-book.Known)+"장 없음";
            else {
                string hint=!book.Pinned?"누르면 한 타씩":focusMouse?"아래 초상화로 모아 보기":"PgUp / PgDn  인물별 보기";
                for(int i=0;i<book.Count;i++) {
                    string moment=book.StreetMoment(game,i);
                    if(moment==null) continue;
                    hint=(i+1)+"타   "+moment+"  ›";
                    break;
                }
                info+="    /    "+hint;
            }
            ui.Words(info,424,142,752,41,21,Sun);
        }

        // Keep the row numbers and column break shared with the other clients.
        // One ticket over the lost frames is legible even with eight missing.
        void MissingStrip(int first,int last,TurnJournal.ContactHealth hp,float x,float y,float w,float h)
        {
            string tag=(first+1)+(first==last?"":"~"+(last+1))+"타";
            int ally=hp.TeamAfter-hp.TeamBefore,foe=hp.FoeAfter-hp.FoeBefore;
            float mid=y+h*.5f;
            ui.Box(x,y+3,w,h-6,0x1b1c41,6);
            if(h<98) {
                ui.Box(x+8,mid-14,108,28,Slate,7);
                ui.Words(tag,x+10,mid-15,104,30,19,Ink);
                ui.Words("사진 없음",x+133,mid-17,144,34,21,Milk,Left);
                ui.Words("팀 "+Plus(ally),x+285,mid-17,140,34,21,ValueInk(ally,false));
                ui.Words("적 "+Plus(foe),x+431,mid-17,140,34,21,ValueInk(foe,true));
                ui.Words("합계에 포함",x+w-158,mid-17,141,34,19,Slate,Right);
                return;
            }
            float height=Mathf.Min(184,h-16),left=x+25,wide=w-50,top=mid-height*.5f;
            bool tall=height>=127;
            ui.Box(left,top,wide,height,Ink,7);
            ui.Box(left+4,top+4,wide-8,height-8,0x2b305d,7);
            ui.Box(left+4,top+4,170,height-8,Slate,6);
            for(int i=0;i<7;i++)
                ui.Box(left+180,top+6+i*(height-12)/7,2,(height-12)/12,Slate,0,.73f);
            ui.Oval(left+180,top,16,16,0x1b1c41);
            ui.Oval(left+180,top+height,16,16,0x1b1c41);
            ui.Words(tag,left+14,mid-35,148,38,27,Ink);
            ui.Words("사진 없음",left+13,mid,149,34,21,Indigo);
            if(tall)
                ui.Words("기록을 받지 못한 "+(last-first+1)+"타도 합계에 포함했어.",
                    left+199,mid-61,wide-216,41,21,Milk,Left);
            float row=mid+(tall?20:0),half=(wide-218)*.5f;
            GapValue(left+198,row,half,"팀",hp.TeamBefore,hp.TeamAfter,false);
            GapValue(left+204+half,row,half,"적",hp.FoeBefore,hp.FoeAfter,true);
        }

        static int ValueInk(int amount,bool foe) => amount==0?Milk:(amount<0)==foe?Aqua:Coral;
        void GapValue(float x,float y,float width,string name,int before,int after,bool foe)
        {
            ui.Box(x,y-29,width,58,Ink,5);
            ui.Words(name,x+5,y-19,40,38,21,Slate);
            ui.Words(before+" → "+after,x+49,y-19,width-119,38,23,Milk,Left);
            ui.Words(Plus(after-before),x+width-71,y-19,60,38,24,ValueInk(after-before,foe),Right);
        }

        // The split ledger is 121 px wide here. Identify both seats even
        // when two nicknames start with the same letters. The photo keeps
        // the full names.
        string RowPair(Impact h,int mate,bool narrow)
        {
            string a=PhotoPlayer(h.From),b=PhotoPlayer(mate);
            string join=h.Partner>=0?"+":"×";
            if(!network || a.Length+b.Length<=(narrow?5:8)) return a+" "+join+" "+b;
            string Tag(int seat) {
                string name=turnName[seat]==fullName[seat]?NameOf(seat):Roster.Names[game.Players[seat].Hero];
                return (seat+1)+"P"+(narrow?"":" ")+name.Substring(0,Mathf.Min(name.Length,narrow?1:2));
            }
            return Tag(h.From)+join+Tag(mate);
        }

        void ContactRow(int i,float x,float y,float span,float pitch,bool repeat,bool selected)
        {
            var book=turnJournal;
            var h=book[i];
            var unit=book.StreetAt(i);
            int mate=book.PartnerAt(i);
            bool pair=mate>=0;
            float room=span-740;
            int font=pitch>45?23:21;
            float start=x+238+room*.27f;
            if(repeat) {
                ui.Words("↳   "+(h.Order+1)+"연쇄",x+75,y-16,144,33,20,selected?Aqua:Slate,Left);
            } else {
                float size=Mathf.Min(48,pitch-6);
                int face=HitPortrait(h.From,unit.By);
                if(face>=4) EnemyFace(face,x+81,y,size,true);
                else if(face>=0) {
                    ui.Oval(x+81,y,size-2,size-2,Colors[face]);
                    ui.Portrait(!h.Blunder,face,x+81-size*.5f,y-size*.5f,size,false);
                }
                string by=pair?RowPair(h,mate,room==0):
                    Street && h.From<0 && unit.By>=0?StreetTarget(unit.By):PhotoPlayer(h.From);
                ui.Words(by,x+111,y-17,start-x-117,34,font,White,Left);
            }
#if FESTIVAL_PROBE
            rowText[i,0]=ui.LastDropText;
#endif
            bool mark=ContactMark(h,start+15,y);
            float arrow=x+410+room*.55f,label=start+(mark?34:0);
            ui.Words(DetailMove(h),label,y-17,arrow-label-4,34,font-1,
                h.Tape>0?TapeColor(TapeResult(h)):h.Order>0?Sun:Milk);
#if FESTIVAL_PROBE
            rowText[i,1]=ui.LastDropText;
#endif
            ui.Words("›",arrow,y-19,28,38,26,Aqua);
            string target=Street && h.To<0?unit.Spill!=0?(NightCatalog.Bits(unit.Spill)+1)+"마리":
                unit.To>=0?StreetTarget(unit.To):"적 무리":PhotoPlayer(h.To);
            float value=x+586+room*.8f;
            ui.Words(target,arrow+36,y-17,value-arrow-39,34,font,Milk,Left);
#if FESTIVAL_PROBE
            rowText[i,2]=ui.LastDropText;
#endif
            bool bad=h.To<0?h.Delta>0:h.Delta<0;
            ui.Words(DetailValue(h),value,y-17,x+span-value-13,34,font+1,bad?Coral:h.Delta==0?Slate:Aqua,Right);
#if FESTIVAL_PROBE
            rowText[i,3]=ui.LastDropText;
#endif
        }

        bool ContactMark(Impact h,float cx,float cy)
        {
            int move=MoveArt(h);
            int item=HitItem(h);
            bool mark=move>=0 || item>=0 || HasPair(h) || HasTram(h) || IsMachineCode(h.Source-1) || NightKick.Is(h.Source-1) || NightDodge.Is(h.Source-1) || NightCharm.Is(h.Source-1) || NightFizz.Is(h.Source-1) || NightRescue.Is(h.Source-1) || NightBonus.Is(h.Source-1) || h.Tape>0;
            if(move>=0) RivalSeal(move,cx,cy,31);
            else if(h.Tape>0) ui.TapeIcon(TapeResult(h),cx,cy,32);
            else if(HasPair(h)) ui.Clapper(Trip.TandemAt(Trip.Leg).Roles,cx,cy,34);
            else if(IsMachineCode(h.Source-1)) ui.RepairUnit(Trip.Machine,cx,cy,38);
            else if(NightKick.Is(h.Source-1)) ui.KickBoot(h.Source-1-NightKick.Start,cx,cy,38);
            else if(NightDodge.Is(h.Source-1)) ui.CourtBall(h.Source-1-NightDodge.Start,cx,cy,38);
            else if(NightCharm.Is(h.Source-1)) CharmPin(h.Source-1-NightCharm.Start,cx,cy,38);
            else if(NightFizz.Is(h.Source-1)) ui.SodaCup(h.Source-1-NightFizz.Start,cx,cy,38);
            else if(NightRescue.Is(h.Source-1)) ui.RescueRing(h.Source-1-NightRescue.Start,cx,cy,38);
            else if(NightBonus.Is(h.Source-1)) ui.LuckyBag(h.Source-1-NightBonus.Start,cx,cy,38);
            else if(HasTram(h)) ui.Tram(Trip.Transfer(h.From).Result,cx,cy,41);
            else if(item>=0) ImpactIcon(item,cx,cy,28);
            return mark;
        }
    }
}
