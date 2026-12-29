using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Keep the objective on the same clock as the individual health bars.
        int shownScore;
        const int SocketBlue=0x68ecff,SocketOrange=0xffa63f;
        static int SocketInk(bool circle) => circle?SocketBlue:SocketOrange;

        void Socket(Vector2 p,bool circle,bool live,float size,float alpha=1)
        {
            int color=live?SocketInk(circle):Slate;
            ui.Oval(p.x,p.y,size,size,Ink,0,alpha);
            if(!live) {
                ui.Line(p+new Vector2(-.21f,0)*size,p+new Vector2(.21f,0)*size,size*.12f,color,alpha);
                return;
            }
            if(circle) ui.Oval(p.x,p.y,size*.53f,size*.53f,color,size*.13f,alpha);
            else {
                var a=p+new Vector2(0,-.30f)*size;
                var b=p+new Vector2(-.27f,.19f)*size;
                var c=p+new Vector2(.27f,.19f)*size;
                ui.Line(a,b,size*.12f,color,alpha);
                ui.Line(b,c,size*.12f,color,alpha);
                ui.Line(c,a,size*.12f,color,alpha);
            }
        }

        void DetourProgress()
        {
            var n=Trip;
            int sign=n.Detour;
            int taken=n.Progress(clearedUnits,shownScore);
            int need=n.StreetNeed,ink=SignColors[sign];
            ui.Badge(557,17,486,67,Ink);
            ui.Badge(574,25,196,48,ink,9);
            ui.DetourIcon(sign,595,48,62,-6);
            ui.Words(EntryTitle(),627,23,135,47,24,Ink);
#if FESTIVAL_PROBE
            if(n.Refill) swapTitle=ui.LastDropText;
#endif
            switch(n.Goal) {
                case StreetGoal.Circuit:
                    Socket(new Vector2(810,49),true,(clearedUnits&n.CircuitA)==0,36);
                    Socket(new Vector2(860,49),false,(clearedUnits&(15^n.CircuitA))==0,36);
                    break;
                case StreetGoal.Balloons:
                    for(int i=0;i<4;i++) {
                        float x=797+i*28;
                        if((shownScore&(1<<i))==0) ui.DetourIcon(1,x,48,28);
                        else ui.Star(new Vector2(x,48),23,8,1);
                    }
                    break;
                case StreetGoal.Tail:
                    int ahead=3-C.Bits(clearedUnits);
                    bool here=(visibleUnits&32)!=0 && Present-n.Pack.Joined[5]-HitBeat.Flight>=StreetHandoff;
                    string where=taken==1?"잡았다!":here?"꼬리표 잡기":ahead<=0?"오는 중":"앞에 "+ahead+"마리";
                    ui.Words(where,777,22,128,52,22,ink);
#if FESTIVAL_PROBE
                    swapStatus=ui.LastDropText;
#endif
                    break;
                case StreetGoal.Meter:
                    for(int j=0;j<10;j++)
                        ui.Box(783+10*j,59-j*2,8,11+j*2,j*need<taken*10?j<7?Aqua:Sun:Indigo,2);
                    break;
                default:
                    ui.Words("한 방",778,25,115,44,23,Sun);
                    break;
            }
            ui.Words(taken+" / "+need,895,21,117,53,27,White);
        }

        void DetourIntro()
        {
            var n=Trip;
            int sign=n.Detour;
            float tilt=feedback==0?0:Mathf.Sin(Present*.25f)*Mathf.Max(0,1-game.Age*.055f)*10;
            ui.Badge(167,144,1268,78,Ink,17);
            ui.Badge(183,151,353,64,SignColors[sign],12);
            ui.DetourIcon(0,200,176,80,-11);
            ui.Words(n.IsStreetTrial?"샛길 연습":"샛길   "+NightDetour.Percent[sign]+"%",242,151,143,59,21,Ink);
            ui.Words(n.Mission,382,150,147,62,27,Ink);
            ui.DetourIcon(sign,592,178,86,tilt);
            ui.Words(n.Order,650,149,749,63,26,White,Left);
        }

        // Lay both cables on the walking surface, below every character.
        void DetourFloor()
        {
            var n=Trip;
            if(n.Goal!=StreetGoal.Circuit) return;
            for(int pair=0;pair<2;pair++) {
                bool circle=pair==0;
                int mask=circle?n.CircuitA:15^n.CircuitA;
                bool lit=(mask&clearedUnits)==0;
                if(!lit) continue;
                Vector2 start=default,end=default;
                for(int i=0;i<4;i++) if((mask&(1<<i))!=0) {
                    // The ticket tray compresses the front row. Use the same
                    // animated feet as the sprites, including while they walk in.
                    Vector2 foot=cast[BossSlot+i].Ground;
                    if(start==default) start=foot;
                    else end=foot;
                }
                Vector2 a=Vector2.Lerp(start,end,.5f)+new Vector2(circle?24:-24,circle?-20:20);
                float opacity=.86f;
                int color=SocketInk(circle);
                ui.Line(start,a,13,Ink,opacity); ui.Line(a,end,13,Ink,opacity);
                ui.Line(start,a,5,color,opacity); ui.Line(a,end,5,color,opacity);
                if(feedback!=0) {
                    float k=Mathf.Repeat(Present*.042f,1);
                    var spark=k<.5f?Vector2.Lerp(start,a,2*k):Vector2.Lerp(a,end,2*k-1);
                    ui.Oval(spark.x,spark.y,15,15,color);
                    ui.Oval(spark.x,spark.y,8,8,White);
                }
                Socket(a,circle,true,37,opacity);
            }
        }

        void DetourMarker(int i,float x,float y,float size,float alpha)
        {
            var n=Trip;
            int sign=n.Detour;
            bool balloon=sign==1,circuit=sign==2;
            if(sign==0 || sign==4 || sign==3 && i!=5 || balloon && (shownScore&(1<<i))!=0) return;
            float side=x>800?1:-1;
            float bob=feedback==0?0:Mathf.Sin(Present*.21f+i)*4;
            float radius=circuit?42:sign==3?61:51;
            float px=Mathf.Clamp(x+side*(size*.49f+6),38,1562);
            float py=y-size*(circuit?.65f:.94f)-5+bob;
            if(circuit) {
                bool a=(n.CircuitA&(1<<i))!=0;
                Socket(new Vector2(px,py),a,(clearedUnits&(a?n.CircuitA:15^n.CircuitA))==0,radius,alpha);
            } else {
                if(balloon) {
                    Vector2 knot=new Vector2(x+side*size*.35f,y-size*.45f);
                    ui.Line(knot,new Vector2(px,py),5,Ink,alpha);
                    ui.Line(knot,new Vector2(px,py),2,Milk,alpha);
                }
                ui.DetourIcon(sign,px,py,radius,side*(bob+6),alpha);
            }
            ReserveSign(px,py,radius,radius);
        }

        void PopBalloons(HitBeat beat)
        {
            if(Trip.Goal!=StreetGoal.Balloons || !beat.Landed || beat.Age>=9 || feedback==0) return;
            int lost=Trip.SignScore&~Trip.SignBefore;
            float t=Mathf.Clamp01(beat.Motion/8);
            for(int i=0;i<4;i++) if((lost&(1<<i))!=0) {
                var f=cast[BossSlot+i];
                float side=f.Ground.x>800?1:-1;
                var p=new Vector2(Mathf.Clamp(f.Ground.x+side*(f.Size*.49f+6),38,1562),
                    f.Ground.y-f.Lift-f.Size*.94f-5);
                ui.Star(p,75*(1-t),25*t,1-t);
                ui.Oval(p.x,p.y,30+78*t,30+78*t,SignColors[1],6,1-t);
            }
        }
    }
}
