using UnityEngine;
using static Sillyeok.Board;
using V=Sillyeok.VisitorTicket;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool HasVisitors => OnNight && Trip.Visitors;
        const int VisitColor=0xffad70;
        static readonly int[] ParkTints={0xff9c68,0x72e9e0,0xffcc52,0x8bbdff,0xff9bc7,0xb6f287};
        int visitorPage;

        void VisitorScene(TurnState t,float age)
        {
            int card=t.Stub,guest=V.Guest(card),act=V.Act(card);
            int hue=act==3?Sun:ParkTints[guest];
            float tick=feedback==0?39:age;
            float slide=1-Smooth(tick/6),bounce=Hop((tick-6)/8);
            float pose=feedback==0?0:Mathf.Sin(.24f*tick);
            float x=121-slide*579;
            float offset=slide*570;
            ui.NextGroup();
            ui.Box(-4,78,1608,651,Ink,0,.73f);
            ui.Box(x+41,144,395,502,Ink,44);
            ui.Box(x+51,154,375,482,hue,40);
            for(int j=0;j<15;j++) {
                float a=j*Mathf.PI*2/15;
                var v=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                var c=new Vector2(x+233,382);
                ui.Line(c+v*100,c+v*(171+5*(j%2)),7,Milk,.65f);
            }
            ui.Box(594+offset,158,864,458,Ink,38);
            ui.Box(608+offset,170,836,434,Milk,36);
            ui.Box(625+offset,186,794,64,Ink,15);
            ui.Words("손님 난입",652+offset,185,432,64,30,hue,Left);
            ui.Words("이번 턴만 적용",1083+offset,185,309,64,31,Milk,Right);
            ui.Words(V.Names[card-V.First],650+offset,254,753,118,72,Ink,Left);
            ui.Words("“"+V.Lines[card-V.First]+"”",641+offset,358,747,91,43,Indigo,Left,lettering:lettering);
            ui.Box(608+offset,459,782,3,Ink);
            int effect=card-V.First;
            string note=null;
            if(effect==15) note="피해 대상   "+(t.PhotoSide==1?"적":Shorten(NameOf(t.Star),7));
            else if(effect==0 || effect==1 || effect==10 || effect==12 || effect==14 || effect>=16 && effect<=21) {
                // Position matters for these rules. The first and last names
                // alone cannot explain the middle two hits of a rising scale.
                note=Shorten(NameOf(t.Order[0]),6);
                for(int i=1;i<game.Count;i++) note+="  →  "+Shorten(NameOf(t.Order[i]),6);
            }
            ui.Words(V.Rules[effect],639+offset,note==null?499:476,743,63,33,Ink,Left);
            if(note!=null) ui.Words(note,639+offset,541,743,44,24,Indigo,Left);
            ui.Visitor(guest,x+17-bounce*9,156-17*bounce+pose*3,431+18*bounce,pose*2-11*slide);
            ui.Badge(x+20,544,395,78,Ink,12);
            ui.Words(V.Visitors[guest],x+34,544,367,75,38,hue);
        }

        void VisitorRail(TurnState t)
        {
            int guest=V.Guest(t.Stub);
            ui.Visitor(guest,127,737,53);
            ui.Words(TurnTable.Name(game,t.Stub),185,734,255,32,20,ParkTints[guest],Left);
            ui.Words(V.Visitors[guest],185,763,253,27,16,Milk,Left);
        }

        // Six customer buttons are shared between F2 in a match and the
        // scene library. Opening a probability page never samples a draw.
        void VisitorCards(int selectedGuest,float top,bool cinema)
        {
            for(int i=0;i<V.Guests;i++) {
                float x=58+i*248;
                bool hot=Area((cinema?"turnFilmArea":"turnGuest")+i,x,top,233,151);
                int shade=i==selectedGuest?ParkTints[i]:hot?Milk:Indigo;
                int fg=hot || i==selectedGuest?Ink:Milk;
                ui.Box(x,top,233,151,shade,8);
                ui.Visitor(i,x+64,top+5,106,hot?-4:0);
                ui.Words((V.Envelope+i).ToString(),x+8,top+6,58,33,17,fg);
                ui.Words(V.Visitors[i],x+5,top+111,220,34,23,fg);
                if(i==selectedGuest) ui.Box(x+113,top+141,18,18,shade,0,1,45);
            }
        }
        void VisitorCases(int guest,float top,bool cinema)
        {
            int hue=ParkTints[guest];
            ui.Box(56,top,1479,53,hue,8);
            ui.Words("사건",100,top,262,52,23,Ink,Left);
            ui.Words("손님이 왔을 때",391,top,190,52,22,Ink);
            ui.Words("매 턴",586,top,151,52,22,Ink);
            ui.Words("이번 턴 직원 카드   /   적은 마지막에 행동",770,top,709,52,23,Ink,Left);
            for(int i=0;i<V.Cases;i++) {
                int act=guest*4+i,code=V.First+act;
                float y=top+62+i*105;
                bool drawn=!cinema && (game.Turn.VisitorMask&(1<<act))!=0;
                bool hot=cinema && Area("turnFilmPick"+(TurnSample.VisitorStart+act),57,y,1478,95);
                int paper=hot?Sun:drawn?0xfdf3bb:Milk;
                ui.Box(57,y,1478,94,paper,9);
                ui.Box(75,y+9,10,76,i==3?0xff4775:Indigo,2);
                ui.Words(V.Number(code)+(drawn?"   만남":""),102,y+6,281,29,18,DeepSea,Left);
                ui.Words(V.Names[act],102,y+30,284,55,29,Ink,Left);
                ui.Words(V.Weights[i]+"%",406,y+6,157,58,32,Ink);
                ui.Box(408,y+65,152,10,Ink,1,.14f);
                ui.Box(408,y+65,1.52f*V.Weights[i],10,DeepSea);
                ui.Words(V.Rate(code),582,y+7,158,80,30,i==3?0xb51a3c:Ink);
                ui.Words(V.Rules[act],765,y+3,cinema?683:736,86,25,Ink,Left);
                if(cinema) ui.Words("›",1459,y+4,65,78,39,DeepSea);
            }
        }
        // Effects are credited to the original employee's turn. The rolling
        // impact list may have dropped the first card in a long chain.
        string VisitorContact(TurnState t,int position)
        {
            int count=t.Hits[t.Order[position]+1],at=game.Hits.Count;
            for(int i=game.Count;i>=position;i--) at-=t.Hits[t.Order[i]+1];
            if(at>=0 && at<game.Hits.Count) {
                var h=game.Hits[at];
                if(h.Order==0 && h.From==t.Order[position]) {
                    if(h.Original!=h.To) return h.To<0?"팀 → 적":h.Original<0?"적 → 팀":"대상 변경";
                    if(h.Tape!=0) return "테이프 개조";
                    if(h.Blocked>0) return "방어 "+h.Blocked;
                    if(h.Overflow>0) return "초과 회복 "+h.Overflow;
                }
            }
            return count>1?count+"회 연쇄":"단일 판정";
        }

        void VisitorResult(TurnState t)
        {
            int stub=t.Stub,guest=V.Guest(stub),accent=ParkTints[guest];
            ui.Box(266,119,1067,130,Ink,10);
            ui.Visitor(guest,285,124,120);
            ui.Words(V.Visitors[guest]+"    /    "+V.Names[stub-V.First],425,126,627,64,36,accent,Left);
            string intention=stub==V.First+15?"전원 "+(t.PhotoSide==1?"적":Shorten(NameOf(t.Star),7))+"에게 피해 20씩":V.Rules[stub-V.First];
            ui.Words("기본   "+intention,425,188,867,46,24,Milk,Left);
            ui.Words("장비와 연쇄가 반영된 실제 체력 변화",286,248,1015,44,22,Ink);
            ui.Badge(1080,138,215,47,accent,9);
            ui.Words("매 턴   "+V.Rate(stub),1087,137,202,45,22,Ink);
            for(int i=0;i<=game.Count;i++) {
                float x=287+i*208;
                int a=t.Order[i],slot=a+1;
                bool acted=t.Hits[slot]>0;
                ui.Box(x,297,194,243,Indigo,8,acted?1:.58f);
                if(a>=0) ui.Portrait(t.Team[slot]>=0 && t.Foe[slot]<=0,game.Players[a].Hero,x+54,300,86,false);
                else ui.Words("적",x+12,300,170,86,47,Coral);
                ui.Words(a<0?"적 차례":Shorten(NameOf(a),7),x+5,379,184,42,24,Milk);
                if(!acted) { ui.Words("행동 전 종료",x+5,436,184,66,22,Milk); continue; }
                ui.Words(VisitorContact(t,i),x+5,418,184,34,18,accent);
                ui.Words("팀   "+Plus(t.Team[slot]),x+6,454,182,39,23,t.Team[slot]<0?Coral:t.Team[slot]>0?Mint:Slate);
                ui.Words("적   "+Plus(t.Foe[slot]),x+6,494,182,39,23,t.Foe[slot]>0?Coral:t.Foe[slot]<0?Mint:Slate);
            }
            ui.Words("팀 체력  "+sample.Team+" → "+game.Team+"       적  "+sample.Enemy+" → "+game.Enemy+
                "       합동기  "+sample.Charge+" → "+game.Charge,284,542,1032,59,26,Ink);
            Dashes(300,604,995,Ink);
            ui.Words("“"+V.Lines[stub-V.First]+"”",307,609,t.CutCount>0?735:983,62,31,Indigo,lettering:lettering);
            if(t.CutCount>0) Button("turnCut","F5   주요 장면",1056,614,235,51,Aqua,22);
        }

        void VisitorGuide()
        {
            var t=game.Turn;
            string extra=Signing || Scheduled?"특집·약관 확정 턴은 제외":"매 턴 3%   /   손님마다 0.5%";
            ui.Words("손님 난입   "+t.VisitorCount+"번      "+extra,62,81,964,58,27,VisitColor,Left);
            ui.Words("얼굴을 눌러 결말 비교",839,81,354,58,22,Milk,Right);
            VisitorCards(visitorPage,145,false);
            VisitorCases(visitorPage,312,false);
            ui.Words("피해와 회복은 장비 적용 전 값이야. 순서와 위력은 행동 카드를 고르기 전에 정한 규칙을 따라.",70,797,1456,52,22,Milk,Left);
        }
    }
}
