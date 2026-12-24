using UnityEngine;
using static Sillyeok.Board;
using S=Sillyeok.StreetGoal;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] BoothColors={Milk,0xffcc45,0x7ad4ff,0xff8c7b,0xd3aeff,0x83edc3};

        void BoothIcon(int id,float x,float y,float size,float tilt=0,float opacity=1)
            => ui.BoothImage(id,x,y,size,tilt,opacity);

        void BoothIntro()
        {
            var n=Trip;
            int tint=BoothColors[n.Booth];
            float hop=feedback==0?0:Hop(game.Age/12f);
            ui.Badge(118,144,1364,78,Ink,17);
            ui.Badge(134,151,383,64,tint,12);
            BoothIcon(0,173,177,84,-7);
            ui.Words(n.IsStreetTrial?"부스 연습":"부스   "+NightBooth.Chance+"%",224,149,118,64,22,Ink);
            ui.Words(n.Mission,348,150,145,64,28,Ink);
            BoothIcon(n.Booth,575,181-4*hop,87,-8+hop*13);
            ui.Words(n.Order,639,148,804,65,26,White,Left);
        }

        // The same sun and moon remain on the counter if a carrier has left.
        void FlipToken(Vector2 p,bool sun,float side,float alpha=1,float face=1)
        {
            float x=p.x,y=p.y,w=side*Mathf.Max(.11f,face);
            int c=sun?Sun:0x526be2;
            ui.Oval(x,y,w,side,Ink,0,alpha);
            ui.Oval(x,y,w*.84f,side*.84f,c,0,alpha);
            if(sun) {
                for(int i=0;i<8;i++) {
                    float a=i*Mathf.PI*.25f;
                    Vector2 r=new Vector2(w*Mathf.Cos(a),side*Mathf.Sin(a));
                    ui.Line(p+r*.23f,p+r*.33f,side*.064f,Ink,alpha);
                }
                ui.Oval(x,y,w*.35f,side*.35f,Ink,0,alpha);
                ui.Oval(x,y,w*.17f,side*.17f,Milk,0,alpha);
            } else {
                ui.Oval(x-w*.045f,y,w*.57f,side*.59f,White,0,alpha);
                ui.Oval(x+w*.068f,y-side*.072f,w*.51f,side*.49f,c,0,alpha);
                ui.Star(p+new Vector2(w*.145f,-side*.11f),side*.22f,12,alpha);
            }
        }

        void BoothProgress()
        {
            var n=Trip;
            int kind=n.Booth,tint=BoothColors[kind];
            ui.Badge(557,17,486,67,Ink);
            ui.Badge(575,25,199,48,tint,9);
            BoothIcon(kind,599,48,61,-4);
            ui.Words(n.Mission,632,23,130,47,23,Ink);
            string label;
            switch(n.Goal) {
                case S.Claw:
                    int slot=n.ClawSlot(clearedUnits,shownScore);
                    for(int i=0;i<4;i++) {
                        float x=798+26*i;
                        bool live=(clearedUnits&(1<<i))==0;
                        ui.Oval(x,50,19,19,i==slot?Sun:live?White:Indigo);
                        if(live && i!=slot) ui.Oval(x,50,11,11,Ink);
                        if(i==slot) ui.Star(new Vector2(x,43),29,9,1);
                    }
                    label=slot<0?"성공!":"집게 밑";
                    break;
                case S.Flip:
                    for(int i=0;i<3;i++)
                        FlipToken(new Vector2(803+(StreetMap.Reversed(n)?2-i:i)*37,49),(n.FlipFaces(shownScore)&(1<<i))!=0,35);
                    label=n.BoothProgress(shownScore)==3?"일치!":"같게!";
                    break;
                case S.Darts:
                    var beat=new HitBeat(game,Present);
                    if(DartBounce(beat)) {
                        int distance=-beat.Hit.Delta;
                        int bends=(n.SignBefore+distance-1)/NightBooth.Bullseye;
                        string step=bends<=2?distance+"칸":bends+"번 반사";
                        float split=bends<=2?844:884;
                        ui.Words(step,777,21,split-779,53,22,Sun);
#if FESTIVAL_PROBE
                        dartStep=ui.LastDropText;
#endif
                        ui.Words(DartPath(n.SignBefore,bends,shownScore),split,21,1019-split,53,24,Milk);
#if FESTIVAL_PROBE
                        dartPath=ui.LastDropText;
#endif
                        return;
                    }
                    for(int i=0;i<7;i++)
                        ui.Box(788+i*15,36,12,25,i<shownScore?i==6?Sun:tint:Indigo,2);
                    label=shownScore+" / 7점";
                    break;
                case S.Bowling:
                    for(int i=0;i<2;i++) {
                        float x=820+i*42;
                        ui.Oval(x,48,32,32,i<shownScore?Sun:Indigo);
                        if(i<shownScore) ui.Star(new Vector2(x,47),30,0,1);
                    }
                    label="동시 2핀";
                    break;
                default:
                    ui.Box(789,46,103,6,Milk);
                    for(int i=-2;i<=2;i++) {
                        float x=840-24*i;
                        ui.Oval(x,49,13,13,i==2?Aqua:i== -2?Chili:Milk);
                        if(shownScore==i) ui.Oval(x,49,24,24,Sun,6);
                    }
                    label=Plus(shownScore)+" / +2";
                    break;
            }
            ui.Words(label,901,21,116,53,23,Milk);
        }

        void BoothFloor(HitBeat beat)
        {
            var n=Trip;
            if(n.Goal==S.Tug) { RopeFloor(beat); return; }
            if(n.Goal==S.Darts) { DartsFloor(beat); return; }
            if(n.Goal==S.Claw) { CraneRails(beat); return; }
            if(n.Goal!=S.Bowling) return;
            // Waxed boards and red gutters point towards the leading pin.
            float bottom=game.Phase==Phase.Draw?730:727-144*Tray();
            float top=Mathf.Max(297,bottom-325);
            for(int i=-4;i<=4;i++) {
                var a=new Vector2(800+79*i,top);
                var b=new Vector2(800+113*i,bottom);
                bool edge=Mathf.Abs(i)==4;
                ui.Line(a,b,edge?31:65,edge?Ink:i%2==0?0xffd483:0xf49046,edge?.74f:.27f);
                if(edge) {
                    ui.Line(a,b,18,Chili,.91f);
                    ui.Line(a+Vector2.right*3,b+Vector2.right*3,4,Milk,.84f);
                } else {
                    var p=Vector2.Lerp(a,b,.83f-Mathf.Abs(i)*.025f);
                    for(int sign=-1;sign<=1;sign+=2)
                        ui.Line(p,p+new Vector2(10*sign,12),6,Ink,.6f);
                }
            }
        }

        // The movement starts after the hit pause. Finish by the earliest
        // next flight even on a heavy impact with a long pose hold.
        static float BoothSlide(HitBeat beat,float duration) =>
            Smooth(beat.Motion/Mathf.Min(duration,RoomContact.CatchUp-beat.Freeze));

        void CraneRails(HitBeat beat)
        {
            var n=Trip;
            bool holding=beat.Prize>=0 && beat.Landed && beat.Age<14;
            int slot=holding?beat.Prize:n.ClawSlot(clearedUnits,shownScore);
            float rail=game.Phase==Phase.Draw?307:276-36*Tray();
            ui.Box(394,rail-12,812,23,Ink,5);
            ui.Box(400,rail-7,800,13,Sun,4);
            for(int i=0;i<23;i++) ui.Box(406+i*35,rail-7,14,13,Ink,5);
            if(slot<0) return;
            var f=cast[BossSlot+slot];
            float x=f.Ground.x,y=f.Ground.y-f.Size-f.Lift-(holding?-6:28);
            float swing=0;
            if(feedback>0 && beat.Landed && beat.Motion<6) {
                int last=n.PrizeAt(beat.Hit.At);
                if(last>=0 && last!=slot) {
                    var g=cast[BossSlot+last];
                    float t=BoothSlide(beat,6);
                    if(feedback==2) swing=Mathf.Clamp((x-g.Ground.x)*.033f,-11,11)*Hop(t);
                    x=Mathf.Lerp(g.Ground.x,x,t);
                    y=Mathf.Lerp(g.Ground.y-g.Size-g.Lift-28,y,t)-Hop(t)*26;
                }
            }
            y=Mathf.Max(rail+27,y);
            x=Mathf.Clamp(x,422,1178);
            ui.Line(new Vector2(x,rail),new Vector2(x,y),13,Ink);
            ui.Line(new Vector2(x,rail),new Vector2(x,y),5,Aqua);
            ui.Badge(x-31,rail-16,62,32,Sun,4);
            ui.Oval(x,rail,16,16,Ink);
            BoothIcon(1,x,y,96,feedback==0?0:Mathf.Sin(Present*.14f)*3+swing);
#if FESTIVAL_PROBE
            boothReadout=x;
            clawSwing=swing;
#endif
            ReserveSign(x,y,87,84);
            if(holding) return;
            ui.Oval(f.Ground.x,f.Ground.y,133,47,Ink,10);
            ui.Oval(f.Ground.x,f.Ground.y,133,47,Sun,5);
        }

        // Reaching an endpoint exactly is not another bounce. Leave the
        // official score intact even for a hit that crosses several rails.
        static string DartPath(int before,int bends,int after) =>
            before+(bends==1?" → 7 → ":bends==2?" → 7 → 0 → ":" → ")+after+"점";

        bool DartBounce(HitBeat beat) => beat.Caption && beat.Hit.To<0 && beat.Damaging &&
            Trip.SignBefore-beat.Hit.Delta>NightBooth.Bullseye;

        float DartCabinetX => StreetMap.Reversed(Trip)?826:774;

        void DartsFloor(HitBeat beat)
        {
            float x=DartCabinetX;
            // Place the cabinet in the gap between the staff and the three
            // targets, in front of the illustrated backdrop.
            float y=game.Phase==Phase.Draw?438:426-43*Tray();
            bool bounce=DartBounce(beat);
            float pulse=feedback!=0 && beat.Landed && (bounce || Trip.SignScore!=Trip.SignBefore)?
                Hop(beat.Motion/7f):0;
            ui.Oval(x,y+199,128,34,Ink,0,.33f);
            for(int dir=-1;dir<=1;dir+=2) {
                var a=new Vector2(x,y+26);
                var b=new Vector2(x+dir*49,y+193);
                ui.Line(a,b,18,Ink);
                ui.Line(a,b,9,0xd58048);
            }
            BoothIcon(3,x,y,164+pulse*24,-5+pulse*11);
            ReserveSign(x,y,152,152);
            // A running player can briefly cross the cabinet. Keep the
            // arithmetic in the stationary header and leave room for the name.
            for(int i=0;i<game.Count;i++) {
                var p=cast[i].Ground;
                if(Mathf.Abs(p.x-x)<138 && p.y>y+22 && p.y<y+326) return;
            }
            ReserveSign(x,y+109,106,55);
            ui.Badge(x-53,y+82,106,55,Ink,6);
            ui.Words(shownScore+" / 7",x-48,y+81,96,53,25,Sun);
        }

        void RopeFloor(HitBeat beat)
        {
            float y=game.Phase==Phase.Draw?559:555-90*Tray();
            float steps=shownScore,stretch=0;
            if(feedback!=0 && beat.Landed && beat.Motion<7 && Trip.SignScore!=Trip.SignBefore) {
                float t=BoothSlide(beat,7);
                steps=Mathf.Lerp(Trip.SignBefore,Trip.SignScore,t);
                stretch=Hop(t);
            }
            float x=800-66*steps;
            for(int i=-2;i<=2;i++) {
                float post=800-66*i;
                bool flag=Mathf.Abs(i)==2;
                ui.Box(post-5,y-39,10,108,Ink,1,.85f);
                ui.Box(post-2,y-35,4,97,Milk);
                if(!flag) continue;
                int color=i==2?Aqua:Chili;
                // Dashing employees can cross either goal. Leave the post
                // fixed on the scale and move its pennant above the runner.
                KeepStreetClear(false);
                var home=new Vector2(post,y-58);
                labelSpace.Start(74,46,Replay?244:198);
                labelSpace.Offer(post-37,y-81,0,0);
                if(labelSpace.Cost>1) labelSpace.Nearest(home,y-35);
                var pin=labelSpace.Take(post,y-81).center;
                if((pin-home).sqrMagnitude>4)
                    ui.Line(new Vector2(post,y-35),pin,7,Ink);
                ReserveSign(pin.x,pin.y,74,46);
                ui.Badge(pin.x-36,pin.y-21,72,43,color,6);
                ui.Words(i==2?"우리":"적",pin.x-35,pin.y-21,70,42,20,Ink);
            }
            float bob=feedback==0?0:4*Mathf.Sin(Present*.2f);
            Vector2 a=new Vector2(237,y-17),d=new Vector2(1363,y-17);
            var center=new Vector2(800,y+58-stretch*44+bob);
            ui.Stroke(a,center,d,22,Ink,.93f);
            ui.Stroke(a,center,d,12,0xfbb248);
            for(int i=1;i<=35;i++) {
                float t=(i-steps*.24f)/36;
                var p=Vector2.Lerp(Vector2.Lerp(a,center,t),Vector2.Lerp(center,d,t),t);
                ui.Line(p+new Vector2(-4,6),p+new Vector2(4,-6),6,Milk,.9f);
            }
            BoothIcon(5,x,y+27-stretch*22,139,-steps*5);
#if FESTIVAL_PROBE
            boothReadout=x;
#endif
            ReserveSign(x,y+27-stretch*22,114,92);
        }

        void BoothMarker(int i,float x,float y,float size,float fade,HitBeat beat)
        {
            var n=Trip;
            bool flip=n.Goal==S.Flip;
            if(!flip && (n.Goal!=S.Bowling || i!=n.HeadPin(clearedUnits))) return;
            float px=Mathf.Clamp(x+(x<800?-1:1)*size*.56f,37,1563);
            float py=y-size*.92f;
            float face=1;
            if(flip && feedback!=0 && beat.Landed && beat.Motion<5 &&
                ((n.SignBefore^n.SignScore)&(1<<i))!=0) face=BoothSlide(beat,5);
#if FESTIVAL_PROBE
            if(flip && ((n.SignBefore^n.SignScore)&(1<<i))!=0) boothReadout=face;
#endif
            if(flip) FlipToken(new Vector2(px,py),(n.FlipFaces(shownScore)&(1<<i))!=0,54,fade,face);
            else {
                float bob=feedback==0?0:Mathf.Sin(Present*.22f)*5;
                py+=bob;
                ui.Oval(px,py,63,63,Ink,0,fade);
                ui.Oval(px,py,54,54,Sun,0,fade);
                BoothIcon(4,px,py,58,6,fade);
            }
            ReserveSign(px,py,61,61);
        }

        void BoothHit(HitBeat beat)
        {
            if(feedback==0 || !beat.Landed || beat.Motion>=9) return;
            var n=Trip;
            if(n.SignScore==n.SignBefore || n.Goal!=S.Bowling && n.Goal!=S.Claw) return;
            float t=Smooth(beat.Motion/9f);
            if(t>=1) return;
            if(n.Goal==S.Claw && shownScore!=4) return;
            var p=cast[BossSlot+(beat.Prize>=0?beat.Prize:contactUnit)].Chest;
            for(int i=-1;i<=1;i++) {
                var at=p+new Vector2(i*(40+65*t),-42-t*(74+25*(1-Mathf.Abs(i))));
                ui.Star(at,51-19*t,16+i*52*t,1-t);
            }
        }
    }
}
