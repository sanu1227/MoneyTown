using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] OtherLines={
            "한마디가 길다!", "다 들려.", "거꾸로 들었어!",
            "숨 쉬는 쪽부터!", "앵콜 안 했어!", "달그락 소리 났지?"
        };
        static readonly int[] TestPattern={Milk,Sun,Aqua,0x7aec9e,0xff86ac,Coral,0x817ef4};

        static string BroadcastBoast(Outtake c)
        {
            switch(c.Stub) {
                case SignalTicket.Quit: return "저 그만둘게요!";
                case SignalTicket.Live: return "이건 비밀인데…";
                case SignalTicket.Cannon: return "배송 출발!";
                case SignalTicket.Rescue: return "숨 쉬어! 제발!";
                case SignalTicket.Encore: return "다 같이 한 번 더!";
                default: return c.To<0?"만기입니다!":"딱 한 푼만!";
            }
        }
        static string BroadcastReply(Outtake c)
        {
            if(c.Delta==0) return c.Waste?"환불은 안 돼요?":"다시 찍어요?";
            switch(c.Stub) {
                case SignalTicket.Quit: return c.To<0?"저쪽이 관뒀네.":"사직서가 아프네.";
                case SignalTicket.Live: return c.To<0?"사장님도 들었대.":"그 마이크 켜져 있어.";
                case SignalTicket.Cannon: return c.To<0?"서명 받고 와.":"주소에 왜 널 써?";
                case SignalTicket.Rescue: return c.To<0?"그거 엔진 소리야!":"이제 숨 쉬어도 돼?";
                case SignalTicket.Encore: return c.To<0?"이쯤에서 막 내려.":"난 박수 안 쳤어!";
                default: return c.To<0?"이자가 세네.":c.Left==0?"잔액이 0이래.":"입금 그만해!";
            }
        }

        bool BroadcastHit(Impact h)
        {
            if(!HasSignals || !SignalTicket.Is(game.Turn.Stub) || h==null || h.From<0 || h.Order!=0) return false;
            var t=game.Turn;
            return t.Step==TurnStep.Acting && h.At>=t.At || t.Step==TurnStep.Landing && h.At==t.At;
        }

        // Hide aim until the room resolves the card. A present, record or
        // coin visibly charges up even if it is about to come straight back.
        void RaiseBroadcast(float wind)
        {
            if(feedback==0 || Replay || !HasSignals || game.Actor<0 || game.Streak!=0 ||
                game.Turn.Step!=TurnStep.Acting || !SignalTicket.Is(game.Turn.Stub) || wind>10 || wind<0) return;
            var t=game.Turn;
            int i=t.Stub-SignalTicket.First,owner=game.Actor;
            float charge=Smooth((10-wind)/6),side=Body(owner).Chest.x>800?-1:1;
            Vector2 p=Body(owner).Chest;
            float show=t.Star==owner?1:.65f;
            p+=new Vector2(side*64,Mathf.Max(209-p.y,-49-37*charge));
            float size=show*(54+48*charge);
            if(feedback==2) {
                if(t.Stub==SignalTicket.Cannon && owner==t.Star) {
                    // Draw only a launch tube. Its orientation is a pose.
                    var a=p+new Vector2(-side*25,53);
                    var b=p+new Vector2(side*16,15);
                    ui.Line(a,b,45,Ink,charge);
                    ui.Line(a,b,34,0xa32448,charge);
                    ui.Line(a+new Vector2(-side*6,-6),b+new Vector2(-side*6,-6),8,Coral,charge);
                    ui.Oval(a.x,a.y,43,43,Ink,0,charge);
                    ui.Oval(a.x,a.y,28,28,Sun,0,charge);
                    ui.Oval(a.x,a.y,15,15,Berry,0,charge);
                }
                float r=size*(.88f-.38f*charge);
                for(int j=0;j<6;j++) {
                    float a=j*Mathf.PI/3+wind*.095f;
                    Vector2 d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    ui.Line(p+d*r,p+d*(r+14),7,Ink,charge);
                    ui.Line(p+d*r,p+d*(r+15),3,Milk,charge);
                }
            }
            ui.Prop(BroadcastArt[i],p,size,size,side*(14-28*charge),charge);
        }

        void ThrowBroadcast(HitBeat beat,Vector2 from,Vector2 to)
        {
            var h=beat.Hit; int i=game.Turn.Stub-SignalTicket.First;
            float t=beat.FlightProgress,w=game.Turn.Star==h.From?1:.69f;
            float fade=beat.Landed?1-Smooth(beat.Age/1.2f):1;
            float side=from.x>800?-1:1;
            Vector2 launch=from+new Vector2(side*61,Mathf.Max(209-from.y,-86));
            Vector2 end=to+new Vector2(-side*26,-18);
            Vector2 p=Vector2.Lerp(launch,end,t)+new Vector2(h.From==h.To?side*82:0,-78)*Hop(t);
            if(feedback==2) {
                var tail=Vector2.Lerp(launch,p,.36f);
                var bend=(tail+p)*.5f+new Vector2(0,-47);
                ui.Stroke(tail,bend,p,24,Ink,.78f*fade);
                ui.Stroke(tail,bend,p,16,BroadcastColors[i],.91f*fade);
                ui.Stroke(tail,bend,p,5,Milk,fade);
            }
            float size=w*(102+17*Hop(t));
            ui.Prop(BroadcastArt[i],p,size,size,side*(-17+184*t),fade);
        }

        // A burst travels behind the actors, clear of the live damage label.
        // Use the actual collision point including a magnet or a bodyguard.
        void BroadcastBurst(HitBeat beat,Vector2 point)
        {
            if(!BroadcastHit(beat.Hit) || feedback==0 || beat.Age<0 || beat.Age>12) return;
            int i=game.Turn.Stub-SignalTicket.First;
            var h=beat.Hit;
            bool featured=h.From==game.Turn.Star || Mathf.Abs(h.Raw)>=28;
            float force=featured?1:.63f;
            float age=Mathf.Clamp01(beat.Age/12),fade=1-Smooth((age-.38f)/.62f);
            float radius=(34+102*(1-(1-age)*(1-age)))*force;
            int color=BroadcastColors[i];
            ui.Oval(point.x,point.y,2*radius,1.69f*radius,Ink,11*force,fade*.7f);
            ui.Oval(point.x,point.y,2*radius,1.69f*radius,color,6*force,fade);
            if(feedback<2) return;
            int count=featured?9:5;
            for(int j=0;j<count;j++) {
                float angle=Mathf.PI*2*j/count-.5f+i*.34f;
                Vector2 ray=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var p=point+ray*(radius+(21+j%3*17)*age)+new Vector2(0,force*(89*age*age-71*age));
                bool icon=j%3==0;
                float tilt=angle*57+age*277;
                if(icon) {
                    float size=force*(40+11*Hop(age));
                    ui.Prop(BroadcastArt[i],p,size,size,tilt,fade);
                } else if(i==5) {
                    ui.Prop(ParkProp.Token,p,force*(16+26*Mathf.Abs(Mathf.Sin(17*age+j))),36*force,tilt,fade);
                } else {
                    ui.Box(p.x,p.y,9*force,(19+j%2*14)*force,j%2==0?White:color,0,fade,tilt);
                    ui.Star(p+ray*22,force*28,tilt*.6f,fade);
                }
            }
        }

        string BroadcastLine(TurnState t,TurnReadout readout,HitBeat beat)
        {
            if(t.Step==TurnStep.Acting && beat.Hit!=null && beat.Hit.At>=t.At && (!beat.Landed || beat.Caption)) {
                if(!beat.Landed) return "방송 중…";
                if(beat.Hit.Order>0) return "이어서   ·   연쇄 "+(beat.Hit.Order+1);
                return NameOf(beat.Hit.From)+"   ›   "+SideName(beat.Hit)+" "+StrikeValue(beat.Hit);
            }
            if(t.Step!=TurnStep.Acting || readout.Position<0 || readout.Position>=game.Count)
                return NameOf(t.Star)+"  /  "+(SignalTicket.Closer(t.Stub)?"마지막 차례":"첫 차례");
            if(game.Streak!=0) return "이어서   ·   연쇄 "+(game.Streak+1);
            bool lead=readout.Owner==t.Star;
            switch(t.Stub) {
                case SignalTicket.Quit: return lead?"적에게  −77":"첫 타자 회복  +7";
                case SignalTicket.Live: return lead?"옆 동료에게  −77":"첫 타자 회복  +7";
                case SignalTicket.Cannon: return lead?"반반   적 / 자신  −77":"포수 회복  +7";
                case SignalTicket.Rescue: return lead?"반반   적 / 자신  +39":"반반   적 / 자신  −7";
                case SignalTicket.Encore: return "반반   적 / 자신  −"+(7<<readout.Position);
                default: return lead?"적에게  −"+SignalTicket.Cash(game.MaxTeam-game.Team):"저금통에  −7";
            }
        }

        // Keep the microphone in screen coordinates, including its cable and
        // grille. Swing it between portraits before handing it to the host.
        void Microphone(float x,float y,float size,float sway,bool behind=false)
        {
            Vector2 aim=new Vector2(Mathf.Sin(sway),Mathf.Cos(sway)),cross=new Vector2(aim.y,-aim.x);
            Vector2 point(float dx,float dy) => new Vector2(x,y)+size*(cross*dx+aim*dy);
            void rod(float dx,float a,float b,float width,int color) =>
                ui.Line(point(dx,a),point(dx,b),width*size,color);
            void grip(float dy,float w,float h,int color) =>
                ui.Line(point(-w,dy),point(w,dy),size*h,color);
            Vector2 tip=point(0,124);
            if(behind) ui.Stroke(tip,tip+new Vector2(-9,82),tip+new Vector2(-101,47),9*size,Ink);
            else ui.Stroke(tip,tip+new Vector2(11,56),tip+new Vector2(91,22),9*size,Ink);
            rod(0,11,123,36,Ink); rod(0,13,117,24,0x495279);
            rod(-7,41,115,5,White); rod(2,69,87,9,Ink); rod(2,70,77,6,Coral);
            grip(45,18,18,Ink); grip(45,14,9,Sun);
            ui.Oval(x,y,82*size,82*size,Ink);
            ui.Oval(x,y,70*size,70*size,0xb8daf2);
            for(int i=-2;i<=2;i++) {
                int r=i==0?33:Mathf.Abs(i)==1?30:21;
                rod(i*11,-r,r,4,0x343853);
                grip(i*11,r,4,0x343853);
            }
            grip(0,39,13,Ink);
            grip(-2,37,5,Milk);
            Vector2 shine=point(-14,-20);
            ui.Oval(shine.x,shine.y,16*size,10*size,White);
        }

        void BroadcastScene(TurnState t,float age)
        {
            int i=t.Stub-SignalTicket.First,lead=t.Star,hero=game.Players[lead].Hero;
            int mate=game.Players[(lead+1)%game.Count].Hero;
            bool still=feedback==0;
            float time=still?75:age;
            float wave=still?0:Mathf.Sin(time*.17f);
            float slam=still?0:1-Smooth((time-ProgrammeOpen)/8);
            int hue=BroadcastColors[i];
            ui.Box(0,81,1600,651,Ink,0,.69f);
            ui.Box(77,114,1454,590,Ink,29);
            ui.Box(70,99,1454,590,Milk,29);
            ui.Box(78,107,1438,574,Ink,22);
            bool special=Trip.ShowSlot && t.Number==1;
            ui.Box(119,126,196,54,0xce1740,5);
            ui.Oval(147,154,18,18,White,0,still?1:.8f+wave*.2f);
            ui.Words("방송 중",159,125,145,54,27,White);
            ui.Words("파도랜드 방송실",341,121,356,63,30,Milk,Left);
            string rate=special?"특집   /   "+(Trip.Boss?"보스":"첫 길")+"   ·   "+ShowOdds(RemainingShows+1):
                "정규 원정   /   1억 분의 1";
            ui.Words(rate,707,123,755,59,27,Sun,Right);
            if(time<ProgrammeOpen) {
                for(int k=0;k<7;k++) ui.Box(108+k*198,198,199,327,TestPattern[k]);
                ui.Box(109,210,1382,280,Ink,0,.72f);
                int speed=time<14?2:time<24?3:6;
                int cursor=(lead+(int)((ProgrammeOpen-time)/speed))%game.Count;
                for(int p=0;p<game.Count;p++) {
                    float sx=800+(p-(game.Count-1)*.5f)*277;
                    bool current=cursor==p;
                    ui.Oval(sx,354,224,224,current?Sun:Indigo);
                    ui.Portrait(current,game.Players[p].Hero,sx-104,247,208,false);
                    if(current) Microphone(sx+83,369,.79f,.37f);
                }
                ui.Words("어…  이거 켜져 있어요?",118,530,1363,120,57,Milk,lettering:lettering);
                return;
            }
            ui.Box(109,195,1380,325,hue,7);
            for(int j=0;j<24;j++) {
                float px=134+j*57;
                float a=(Mathf.Sin(j*19.21f+time*.19f)+1)*.5f;
                ui.Box(px,500-83*a,15,83*a+8,Ink,3,.14f);
            }
            float size=336+slam*62;
            ui.Oval(358,360,332,297,Ink);
            ui.Oval(358,360,318,283,Indigo);
            ui.Portrait(i==0 || i==2 || i==3,hero,353-size*.5f,518-size+wave*3,size,false);
            ui.Portrait(i==5,mate,1258,306-wave*3,209,true);
            ui.Balloon(1090,208,365,91,1324,344,true);
            ui.Words(OtherLines[i],1110,214,326,73,31,Ink,lettering:lettering,rotation:2);
            Microphone(434+wave*6,389-wave*5,.92f,.52f+wave*.08f);
            ui.Badge(182,458,308,58,Ink,6);
            ui.Words(NameOf(lead),193,457,285,56,27,White);
            ui.Badge(562,215,200,55,Ink,6);
            ui.Words(SignalTicket.Number(t.Stub),565,214,192,55,30,Sun);
            ui.Prop(BroadcastArt[i],new Vector2(803,246+wave*4),69,69,-13+wave*5);
            ui.Words(SignalTicket.Names[i],556,276,662,114,70+(int)(slam*12),Ink,Left,lettering:lettering,rotation:1);
            ui.Words("“"+SignalTicket.Quips[i]+"”",559,391,684,89,28,Ink,Left);
            if(!still && time<54) {
                float pop=Smooth((time-ProgrammeOpen)/23);
                for(int j=0;j<3;j++)
                    ui.Star(new Vector2(204-47*pop+j*45,248-51*pop+j*11),43-j*5,time*3+j*26,1-pop);
            }
            ui.Words(SignalTicket.Rules[i],119,529,1363,75,35,Milk);
            string tail=i==5?"저금통이 쓰러지면 돈을 못 찾아.   ·   최대 77":i==3?"체력 변화   /   "+TurnChanges(t,"변화 없음"):
                i==2 || i==4?"반반 추첨은 카드마다 새로 해.   ·   적은 맨 마지막":"표적은 장비에 따라 바뀔 수 있어.   ·   적은 맨 마지막";
            ui.Words(tail,138,604,1324,51,22,hue);
            ui.Box(103,663,1388,6,Slate);
            ui.Box(103,663,1388*(still?1:Mathf.Clamp01(age/TurnTable.Duration(t.Stub))),6,Sun);
        }
    }
}
