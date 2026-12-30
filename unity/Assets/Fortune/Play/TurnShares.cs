using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] ShareIds={"turnShareFoe","turnShare0","turnShare1","turnShare2","turnShare3"};
        string ShareName(int owner) => owner<0?(Street?"적 무리":"상대"):smallName[owner];

        // The lower portraits give the four players' net results. Include
        // the opposition and any change caused by the ticket itself here.
        // Work from the scoreboard, even if a reconnect lost the photographs.
        void ShareSheet(TurnState t)
        {
            var book=turnJournal;
            bool order=book.HasLineup(game);
            bool draw=ChangedByTicket(t);
            int columns=game.Count+1+(draw?1:0);
            float step=Mathf.Min(221,1110f/columns),width=step*columns+211,left=800-width*.5f;
            Area("turnSheetTitle",413,137,774,54,false);
            ui.Box(413,141,774,45,Ink,9);
            string title=book.Ticket>0?TurnTable.Name(game,book.Ticket):"지난 턴";
            ui.Words(title,433,141,192,43,21,Sun,Left);
            string hint=!order?"이전 순서 없음   ·   자리별 합계":book.Known<book.Count?
                "기록 없는 "+(book.Count-book.Known)+"타도 합산":"누른 차례에 이어진 타격만 보기";
            ui.Words(hint,634,141,526,43,21,Milk,Right);

            Area("turnSheetBody",left-4,191,width+8,217,false);
            recapTurn=t.Id;
            recapRect=new Rect(left-4,136,width+8,272);
            ui.Box(left-4,191,width+8,217,Ink,10);
            visibleTurn.Totals(out int team,out int foe,out _);
            ui.Words(order?"지난 순서":"합계",left+8,211,176,44,25,Aqua);
            ShareHealth(left,266,"팀",game.Team,team);
            ShareHealth(left,321,"적",game.Enemy,foe);
            for(int i=0;i<columns;i++) {
                float x=left+190+i*step;
                int pos=i-(draw?1:0);
                int owner=ShareOwner(pos,order);
                int first=owner< -1?-1:book.StartOf(game,owner,t.Hits[owner+1]);
                ShareSlip(x,step-5,owner,pos,first,t,order);
            }
        }

        void ShareHealth(float x,float y,string label,int current,int delta)
        {
            ui.Box(x+9,y,166,45,Indigo,5);
            ui.Words(label,x+17,y+1,31,45,21,Milk);
            ui.Words((current-delta)+" → "+current,x+49,y+1,119,45,23,White);
        }

        static bool ChangedByTicket(TurnState t) => t.TeamChange!=0 || t.FoeChange!=0 || t.PowerChange!=0;
        int ShareOwner(int pos,bool order) => pos<0?-2:order?turnJournal.SeatAt(pos):pos-1;

        void SharePortrait(float cx,float cy,int owner,int first,int color)
        {
            bool draw=owner== -2,foe=owner== -1;
            ui.Oval(cx,cy,51,51,Ink);
            if(draw) {
                ui.Box(cx-19,cy-11,38,23,Sun,3);
                ui.Oval(cx-18,cy+1,8,8,Ink);
                ui.Oval(cx+18,cy+1,8,8,Ink);
                for(int i=0;i<3;i++) ui.Box(cx+4,cy-8+6*i,2,3,Ink);
            } else if(!foe) {
                ui.Oval(cx,cy,46,46,color);
                ui.Portrait(true,game.Players[owner].Hero,cx-24,cy-24,48,false);
            } else if(Street && (first<0 || (uint)turnJournal.StreetAt(first).By>=Trip.Units)) {
                ui.Words("적",cx-21,cy-26,42,49,27,Coral);
            } else if(OnNight) {
                int art=Street?Trip.UnitArt(turnJournal.StreetAt(first).By):Trip.Enemy;
                ui.Rival(art,cx,cy+20,49,43);
            } else {
                EnemyFace(QuickFace(game.Stage),cx,cy,46,false);
            }
        }

        bool BrowseReview(System.Func<KeyCode,bool> down)
        {
            bool confirm=down(KeyCode.Return) || down(KeyCode.KeypadEnter) || down(KeyCode.JoystickButton0);
            if(!turnJournal.Shares) {
                if(confirm) { ReviewAction("turnShares"); return true; }
                if(!FreeArrows) return false;
                if(down(KeyCode.LeftArrow)) { ReviewAction("turnPhotoPrev"); return true; }
                if(down(KeyCode.RightArrow)) { ReviewAction("turnPhotoNext"); return true; }
                return false;
            }

            bool Row(int i) => (uint)i<options.Count && options[i].Active &&
                System.Array.IndexOf(ShareIds,options[i].Id)>=0;
            bool selected=Row(focus) && (!focusMouse || options[focus].Bounds.Contains(previousMouse));
            if(confirm) {
                // An inherited focus or a reconnect without a photo must not
                // make Enter choose the first action behind this sheet.
                if(selected) ReviewAction(options[focus].Id);
                else if(!ReviewAction(ShareIds[me+1])) ReviewAction("turnRecap");
                return true;
            }

            int step=down(KeyCode.DownArrow) && keys.Owner(KeyCode.DownArrow)<FightKeys.Attack?1:
                down(KeyCode.UpArrow) && keys.Owner(KeyCode.UpArrow)<FightKeys.Attack?-1:0;
            if(step==0) return false;
            int start=selected?focus:step>0?-1:0;
            for(int n=1;n<=options.Count;n++) {
                int i=(start+options.Count+n*step)%options.Count;
                if(!Row(i)) continue;
                focus=i;
                focusMouse=false;
                Tone(0);
                break;
            }
            return true;
        }

        // Keep the signed team and enemy totals from the room. A missing
        // photograph can disable a row but must not drop it from the record.
        void SimpleShares(TurnState t)
        {
            bool draw=ChangedByTicket(t),order=turnJournal.HasLineup(game);
            int rows=Tutoring?turnJournal.Count:game.Count+1+(draw?1:0);
            const float stride=72;
            float height=182+rows*stride,top=370-height*.5f;
            Paper(288,top,1024,height,Ink,18);
            visibleTurn.Totals(out int team,out int enemy,out _);
            ui.Words((t.Number-1)+"턴 결과",331,top+15,194,65,34,Sun,Left);
            ui.Words("팀   "+(game.Team-team)+" → "+game.Team,525,top+17,265,62,26,Milk);
            ui.Words("적   "+(game.Enemy-enemy)+" → "+game.Enemy,795,top+17,268,62,26,Milk);
            if(!Tutoring && !focusMouse &&
                ((uint)focus>=options.Count || System.Array.IndexOf(ShareIds,options[focus].Id)<0)) {
                // Close is first. A ticket summary has no button. Prefer my
                // own photo, or the first known one on a partial reconnect.
                int row=-1;
                for(int i=0;i<=game.Count;i++) {
                    int who=ShareOwner(i,order);
                    if(turnJournal.StartOf(game,who,t.Hits[who+1])<0) continue;
                    if(row<0 || who==me) row=i;
                }
                focus=pending.Count+1+row;
            }
            if(Tutoring) ui.Words("튜토리얼 완료",1066,top+22,213,55,25,Aqua);
            else Button("turnPhotoClose","Esc   닫기",1087,top+22,180,55,Indigo,22);

            for(int i=0;i<rows;i++) {
                if(Tutoring) { TutorialRow(i,top+93+i*stride); continue; }
                int owner=ShareOwner(i-(draw?1:0),order);
                SimpleShareRow(t,owner,top+93+i*stride);
            }
            float bottom=top+height-75;
            if(Tutoring) {
                ui.Words("솔로 플레이에서는 동료 세 명이 자동으로 움직여요.",316,bottom,968,53,26,Milk);
                return;
            }
            if(t.CutCount>0) Button("turnCut","F5   명장면",330,bottom,215,55,Indigo,22);
            if(!order || turnJournal.Known<turnJournal.Count)
                ui.Words("기록이 남은 장면만 볼 수 있어",560,bottom,415,53,21,Slate);
            Button("turnRecap","End   타격 목록",1000,bottom,266,55,Milk,23);
        }

        string ShareTarget(Impact hit) => hit.To<0 && Street?"적":hit.To<0?NameOf(hit.To):smallName[hit.To];

        void ShareContact(Impact hit,string prefix,float x,float y,float width,int ink)
        {
            string target=ShareTarget(hit);
            string change=hit.Delta<0?" 피해 "+(-hit.Delta):" 회복 "+hit.Delta;
            ui.Words(prefix+target+change,x,y,width,63,24,ink,Left);
        }

        void SimpleShareRow(TurnState t,int owner,float y)
        {
            bool ticket=owner== -2;
            int slot=owner+1;
            int team=ticket?t.TeamChange:t.Team[slot],enemy=ticket?t.FoeChange:t.Foe[slot];
            int first=ticket?-1:turnJournal.StartOf(game,owner,t.Hits[slot]);
            bool hot=!ticket && Area(ShareIds[slot],329,y,943,65,first>=0);
            int color=ticket?Sun:owner<0?Coral:Colors[game.Players[owner].Hero];
            ui.Box(329,y,943,65,hot?Milk:Indigo,6);
            ui.Box(340,y+6,6,53,color,2);
            SharePortrait(391,y+32,owner,first,color);
            string name=ticket?(turnJournal.Ticket>0?TurnTable.Name(game,turnJournal.Ticket):"추첨"):
                owner==me?"나 · "+ShareName(owner):ShareName(owner);
            int partner=first>=0 && turnJournal[first].From==owner?turnJournal.PartnerAt(first):-1;
            if(partner>=0 && owner>=0)
                name=Shorten(HandName(owner),4)+" + "+Shorten(HandName(partner),4);
            ui.Words(name,438,y+1,217,62,25,hot?Ink:Milk,Left);
            int hits=ticket?0:t.Hits[slot];
            var own=turnJournal.SplitChange(first,hits,false,team);
            var foe=turnJournal.SplitChange(first,hits,true,enemy);
            bool ownVisible=team!=0 || own.First!=0,foeVisible=enemy!=0 || foe.First!=0;
            // A single plain hit has room for the actual recipient. Keep
            // totals for chains, guards, aid and incomplete room histories.
            var hit=hits==1 && first>=0?turnJournal[first]:null;
            if(hit!=null && hit.From==owner && hit.Delta!=0 && (hit.To<0
                ?enemy==hit.Delta && team==0:team==hit.Delta && enemy==0)) {
                ShareContact(hit,"",671,y,206,hot?Ink:Milk);
                ShareDelta(hit.To<0?"적":"우리 팀",hit.Delta,hit.To<0,887,y,default,true);
            } else if(!ownVisible && !foeVisible) {
                string state=ticket?"합동기 "+Plus(t.PowerChange):hits==0?"행동 없음":
                    hit!=null && hit.Delta==0 && (hit.Overflow>0 || !OnNight)?
                    ShareTarget(hit)+" 회복 +0  ·  체력 가득":first<0?"체력 그대로":
                    TurnBalance.Read(turnJournal,game,owner,hits).Label;
                ui.Words(state,664,y,417,63,23,hot?Indigo:Slate);
            } else {
                if(ownVisible) ShareDelta("우리 팀",team,false,669,y,own,!foeVisible);
                if(foeVisible) ShareDelta("적",enemy,true,ownVisible || foe.First==0?878:669,y,foe,!ownVisible);
            }
            if(first>=0) ui.Words(t.Hits[slot]+"타    ›",1106,y,130,63,24,hot?Indigo:Aqua,Right);
            else if(ticket && t.PowerChange!=0 && (team!=0 || enemy!=0))
                ui.Words("합동기 "+Plus(t.PowerChange),1058,y,178,63,21,Sun,Right);
        }

        static int ShareTint(int delta,bool enemy) => delta==0?Slate:(delta<0)==enemy?Aqua:Coral;

        void ShareDelta(string side,int delta,bool enemy,float x,float y,(int First,int Second) split,bool alone)
        {
            bool mixed=split.First!=0,stack=mixed && !alone;
            ui.Box(x,y+(stack?2:8),mixed && alone?400:191,stack?61:49,Ink,6);
            ui.Words(side+"  "+Plus(delta),x+6,y+(stack?1:7),179,stack?31:48,stack?22:25,ShareTint(delta,enemy));
            if(!mixed) return;
            float left=stack?x+6:x+168;
            float top=stack?y+30:y+7;
            float width=stack?89:112;
            for(int i=0;i<2;i++) {
                int part=i==0?split.First:split.Second;
                string caption=stack?"":part<0?"피해 ":"회복 ";
                ui.Words(caption+Plus(part),left+i*width,top,width,stack?31:48,22,ShareTint(part,enemy));
            }
        }

        void ShareSlip(float x,float w,int owner,int position,int first,TurnState t,bool ordered)
        {
            bool draw=owner== -2,foe=owner== -1;
            int slot=owner+1;
            bool hot=!draw && Area(ShareIds[slot],x,197,w,203,first>=0);
            int color=draw?Sun:foe?Coral:Colors[game.Players[owner].Hero];
            int paper=hot?Sun:Milk;
            ui.Box(x,198,w,200,paper,7);
            ui.Box(x+6,202,w-12,5,color,2);
            SharePortrait(x+37,237,owner,first,color);
            string name=draw?"추첨":ShareName(owner);
            ui.Words(name,x+65,212,w-72,48,24,Ink);
            int team=draw?t.TeamChange:t.Team[slot],enemy=draw?t.FoeChange:t.Foe[slot];
#if FESTIVAL_PROBE
            shareLabels[owner+2,0]=ui.LastDropText;
#endif
            int hits=draw?0:t.Hits[slot];
            ShareAmount(x,w,266,team,false,turnJournal.SplitChange(first,hits,false,team));
#if FESTIVAL_PROBE
            shareLabels[owner+2,1]=ui.LastDropText;
#endif
            ShareAmount(x,w,321,enemy,true,turnJournal.SplitChange(first,hits,true,enemy));
#if FESTIVAL_PROBE
            shareLabels[owner+2,2]=ui.LastDropText;
#endif
            string footer;
            if(draw) footer=t.PowerChange==0?"추첨 효과":"합동기 "+Plus(t.PowerChange);
            else if(!ordered) footer=t.Hits[slot]+"타";
            else if(first<0) footer=t.Hits[slot]==0?"행동 없음":"일부 기록 없음";
            else footer=(position+1)+"번째     "+t.Hits[slot]+"타  ›";
            ui.Words(footer,x+5,366,w-10,33,19,first>=0?Ink:Indigo);
        }

        void ShareAmount(float x,float w,float y,int delta,bool enemy,(int First,int Second) split)
        {
            bool mixed=split.First!=0;
            ui.Box(x+6,y,w-12,45,!mixed && delta==0?Indigo:Ink,4);
            if(mixed) ui.Words("("+Plus(split.First)+"  "+Plus(split.Second)+")",x+w*.39f,y,w*.61f-9,43,20,Milk);
            ui.Words(Plus(delta),x+10,y,mixed?w*.39f-9:w-20,43,26,ShareTint(delta,enemy));
        }
    }
}
