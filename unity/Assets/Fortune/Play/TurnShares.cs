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
            bool draw=t.TeamChange!=0 || t.FoeChange!=0 || t.PowerChange!=0;
            int columns=game.Count+1+(draw?1:0);
            float step=Mathf.Min(221,1110f/columns),width=step*columns+211,left=800-width*.5f;
            Area("turnSheetTitle",413,137,774,54,false);
            ui.Box(413,141,774,45,Ink,9);
            string title=book.Ticket>0?TurnTable.Name(game,book.Ticket):"지난 턴";
            ui.Words(title,433,141,192,43,21,Sun,Left);
            string hint=!order?"이전 순서 없음   ·   자리별 합계":book.Known<book.Count?
                "기록 없는 "+(book.Count-book.Known)+"타도 합산":"연쇄는 시작한 차례에 합산   ·   누르면 첫 타";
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
                int owner=pos<0?-2:order?book.SeatAt(pos):pos-1;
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

        void ShareSlip(float x,float w,int owner,int position,int first,TurnState t,bool ordered)
        {
            bool draw=owner== -2,foe=owner== -1;
            int slot=owner+1;
            bool hot=!draw && Area(ShareIds[slot],x,197,w,203,first>=0);
            int color=draw?Sun:foe?Coral:Colors[game.Players[owner].Hero];
            int paper=hot?Sun:Milk;
            ui.Box(x,198,w,200,paper,7);
            ui.Box(x+6,202,w-12,5,color,2);
            float cx=x+37;
            ui.Oval(cx,237,51,51,Ink);
            if(draw) {
                ui.Box(cx-19,226,38,23,Sun,3);
                ui.Oval(cx-18,238,8,8,Ink);
                ui.Oval(cx+18,238,8,8,Ink);
                for(int i=0;i<3;i++) ui.Box(cx+4,229+6*i,2,3,Ink);
            } else if(!foe) {
                ui.Oval(cx,237,46,46,color);
                ui.Portrait(true,game.Players[owner].Hero,cx-24,213,48,false);
            } else if(Street && (first<0 || (uint)turnJournal.StreetAt(first).By>=Trip.Units)) {
                ui.Words("적",cx-21,211,42,49,27,Coral);
            } else if(OnNight) {
                int art=Street?Trip.UnitArt(turnJournal.StreetAt(first).By):Trip.Enemy;
                ui.Rival(art,cx,257,49,43);
            } else {
                int stage=game.Stage;
                ui.Actor(stage==2?"Plush":"Rivals",stage==2?1:stage*2,cx,260,48);
            }
            string name=draw?"추첨":ShareName(owner);
            ui.Words(name,x+65,212,w-72,48,24,Ink);
            int team=draw?t.TeamChange:t.Team[slot],enemy=draw?t.FoeChange:t.Foe[slot];
#if FESTIVAL_PROBE
            shareLabels[owner+2,0]=ui.LastDropText;
#endif
            ShareAmount(x,w,266,team,false);
#if FESTIVAL_PROBE
            shareLabels[owner+2,1]=ui.LastDropText;
#endif
            ShareAmount(x,w,321,enemy,true);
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

        void ShareAmount(float x,float w,float y,int delta,bool enemy)
        {
            int tint=delta==0?Slate:(delta<0)==enemy?Aqua:Coral;
            ui.Box(x+6,y,w-12,45,delta==0?Indigo:Ink,4);
            ui.Words(Plus(delta),x+12,y,w-24,43,26,tint);
        }
    }
}
