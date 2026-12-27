using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // Times in seconds from the start of the six-note ticket roll.
    internal static class TicketPress
    {
        internal const int Count=6;
        internal static float Beat(int i) => i*(.026f+.006f*i);
        internal static int Holes(float seconds)
        {
            int n=0;
            while(n<Count && seconds>=Beat(n)) n++;
            return n;
        }
    }

    // One pair of wings printed behind the cast. Time is the visible ticket's
    // age in game ticks, so the printer never reveals a draw during the spin.
    internal readonly partial struct DuoArt
    {
        static float StampPhase(float age,float start,float span) => Mathf.Clamp01((age-start)/span);

        // A heavy hit punches a number out of the admission strip. The
        // print stays still through hit-stop. Only its two stubs break off,
        // inside the area already kept clear for the signed number.
        internal void HitStub(int trim,float release)
        {
            var u=Vector2.right;
            float tear=release*(2-release);
            float body=46+3*tear;
            Box(Vector2.up,u,body+3,31,Ink);
            Box(Vector2.zero,u,body,30,trim);
            Box(Vector2.zero,u,body-3,27,Ink);
            for(int edge=-1;edge<=1;edge+=2) {
                float x=edge*body;
                Disk(new Vector2(x,0),6,Ink,3);
                float span=1-release*release;
                if(span<=0) continue;
                // The punch takes off both ends. A little spin and gravity
                // let them lose speed before the number itself floats away.
                // Thin the edge first as it turns away. Even when the
                // number leans 9 degrees the tips fit its 136 x 80 space.
                float face=1-release;
                var tab=new Vector2(edge*(52+8*tear),-9*release+17*release*release);
                var axis=UnitTurn(u,edge*release*.25f);
                Box(tab,axis,8*face,29*span,Ink);
                Box(tab,axis,6*face,26*span,trim);
                var normal=new Vector2(-axis.y,axis.x);
                for(int i=-1;i<=1;i++) Disk(tab+normal*(i*14*span),3.5f*face,Ink,4);
            }
        }

        // Each beat cuts a notch in the lower edge of the same strip. There
        // is no draw id, random seed or information about the next actor here.
        internal const int PressWidth=208, PressHeight=100;
        internal void PressStrip(int holes,float seconds,bool scatter)
        {
            var u=Vector2.right;
            var p=new Vector2(0,-1);
            Box(p,u,98,22,Gold);
            Box(p+Vector2.up*2,u,98,19,Sun);
            Box(p+Vector2.up*19,u,98,1.5f,Milk);
            for(int edge=-1;edge<=1;edge+=2)
                for(int j=-2;j<=2;j++) Disk(new Vector2(99*edge,9*j),4,Ink,4);
            for(int i=0;i<TicketPress.Count;i++) {
                var at=new Vector2(i*30-75,21);
                if(i<holes) {
                    Disk(at+Vector2.up*2,8,Milk,2);
                    Disk(at,8,Ink,2);
                } else Box(at+Vector2.up*3,u,4,1.5f,Orange);
            }
            if(!scatter) return;
            for(int i=0;i<holes;i++) {
                float t=(seconds-TicketPress.Beat(i))/.106f;
                if(t<0 || t>=1) continue;
                float drift=t*(2-t);
                var at=new Vector2(i*30-75+(i%2==0?-12:12)*drift,22+18*drift);
                float size=(1-t*t)*13;
                Emblem(at,size,Ink);
                Emblem(at,.77f*size,Sun);
                Glint(at-Vector2.one*size*.08f,size*.44f);
            }
        }

        // A clipped pass with a colored stub, punch holes and tear line.
        void FlyTicket(Vector2 p,Vector2 u,float size,int paper,int mark,bool night=false)
        {
            u*=size;
            var v=new Vector2(-u.y,u.x);
            for(int j=0;j<2;j++) {
                int ink=j==0?(night?mark:Ink):paper;
                float a=j==0?52:48,b=j==0?30:26;
                Box(p,u,a-7,b,ink);
                Box(p,u,a,b-7,ink);
                for(int sign=-1;sign<=1;sign+=2) {
                    var end=p+sign*u*(a-7);
                    Quad(end-v*b,end+sign*u*7-v*(b-7),end+sign*u*7+v*(b-7),end+v*b,ink);
                }
            }
            Box(p+u*36,u,8,23,mark);
            Box(p+u*36-v*15,u,5,2,Milk);
            Box(p-u*12+v*21,u,26,1.8f,mark);
            for(int j=-1;j<=1;j++) Box(p+u*21+j*v*15,v,4,2,night?Milk:Ink);
            Emblem(p-u*12,21*size,mark);
            Emblem(p-u*12,11*size,night?Ink:paper);
        }

        // The same seven starts as the rising ticket arpeggio.
        void PrizeFan(int side,float age)
        {
            Vector2 root=new Vector2(side*807,294);
            for(int i=0;i<7;i++) {
                float local=age-i*1.46f;
                if(local<0) continue;
                float t=StampPhase(local,0,29);
                var dir=new Vector2(-side*(.29f+i*.097f),-1);
                float distance=(296+(i*73)%235)*(1-(1-t)*(1-t));
                if(t<.89f) {
                    var trail=root+dir*distance*.25f;
                    PaperRay(trail,dir,distance*.84f,28*(1-t),i%2==1?Orange:Sun);
                    PaperRay(trail,dir,distance*.77f,10*(1-t),Milk);
                }
                float flight=StampPhase(local,0,36);
                var p=root+dir*distance+new Vector2(-side*57*flight,214*flight*flight-(i%2)*65);
                var u=UnitTurn(Vector2.right,side*(i*1.44f+flight*4.4f));
                float size=(.69f+.15f*(i%3))*(1-StampPhase(local,22,14));
                if(size<.08f) continue;
                FlyTicket(p,u,size,i%2==0?Sun:Milk,i%2==0?Raspberry:Blue);
                Glint(p+new Vector2(side*39,31),size*(13+8*Mathf.Sin(i+age*.6f)));
            }
        }

        // Three crooked cancellation marks, struck on the falling notes.
        void CancelMarks(int side,float age)
        {
            for(int i=0;i<3;i++) {
                float local=age-8.8f-i*3.8f;
                var p=new Vector2(side*(673+39*i),-35+126*i);
                var u=UnitTurn(Vector2.right,side*(-.28f+i*.3f));
                float land=StampPhase(local,-5,5);
                if(land<=0) continue;
                float down=1-land;
                p.y-=315*down*down;
                float fade=1-StampPhase(local,12,11);
                float r=(69-i*5)*(1+down*.7f+.24f*Mathf.Sin(StampPhase(local,0,5)*Mathf.PI))*fade;
                if(r<3) continue;
                if(local>=0 && local<10) {
                    float k=local/10;
                    for(int j=0;j<10;j++) {
                        var dir=UnitTurn(u,.6283f*j);
                        var tip=p+dir*(r+12+85*k);
                        PaperRay(tip,dir,(1-k)*(37+13*(j%2)),(1-k)*10,j%2==0?Ruby:Ink);
                    }
                }
                Disk(p,r+5,Ink);
                Disk(p,r,Ruby);
                Disk(p,r*.89f,Milk);
                Disk(p,r*.79f,Raspberry);
                InkArc(p,u,r*.84f,r*.84f,.1f,2.2f,r*.04f,Ruby);
                for(int j=0;j<8;j++)
                    Disk(p+UnitTurn(u,.57f*j)*r*.73f,r*.035f,Milk,3);
                for(int j=-1;j<=1;j+=2) Box(p,UnitTurn(u,j*.7854f),r*.62f,r*.135f,Milk);
            }
        }

        void ReversePasses(int side,float age)
        {
            var p=new Vector2(side*659,77);
            float lift=StampPhase(age,0,6)*(1-StampPhase(age,24,14));
            if(lift<=0) return;
            var u=UnitTurn(Vector2.right,side*.32f);
            var v=new Vector2(-u.y,u.x);
            float spin=side*age*.19f;
            for(int j=0;j<2;j++) {
                float a=spin+Mathf.PI*j;
                int pen=j==0?Mint:0xf098ff;
                InkArc(p,u,112*lift,168*lift,a-3,2.95f,16*lift,Ink,23);
                InkArc(p,u,112*lift,168*lift,a-2.85f,2.76f,9*lift,pen,23);
                Vector2 end=p+lift*(112*u*Mathf.Cos(a)+168*v*Mathf.Sin(a));
                FlyTicket(end,UnitTurn(u,a+1.5f),lift*(1+.18f*Mathf.Cos(a)),pen,Grape);
                Glint(end+v*43*lift,16*lift);
            }
            for(int i=0;i<2;i++) {
                var arrow=UnitTurn(u,i*Mathf.PI-spin*.5f);
                var cross=new Vector2(-arrow.y,arrow.x);
                var head=p+lift*(28*arrow+17*cross);
                int pen=i==0?Milk:Mint;
                Box(head-29*arrow*lift,arrow,29*lift,7*lift,Ink);
                Box(head-29*arrow*lift,arrow,28*lift,4*lift,pen);
                PaperRay(head-arrow*9*lift,arrow,35*lift,15*lift,Ink);
                PaperRay(head-arrow*8*lift,arrow,27*lift,10*lift,pen);
            }
        }

        // Serrated black stock. Five perforations light up with the printer,
        // then the paper tears open on the low note just after one second.
        void NightRip(int side,float age,int tint)
        {
            float bite=StampPhase(age,0,7);
            float split=StampPhase(age,20.8f,14);
            float hold=1-StampPhase(age,39,16);
            var u=Vector2.right*(-side);
            float edge=side*(835-115*bite+57*split+90*(1-hold));
            for(int i=0;i<13;i++) {
                var p=new Vector2(edge,-292+i*48);
                float k=(i*13)%41+18;
                Quad(p-u*170,p+u*k,p+Vector2.up*48+u*(k-8),p+Vector2.up*48-u*170,Ink);
                for(int j=0;j<3;j++) {
                    var off=p+(k+14-6*j)*u;
                    Quad(off-u*30,off+u*56,off+Vector2.up*48-u*16,off+Vector2.up*48-u*60,
                        j==0?Ink:j==1?tint:Ink);
                }
                Box(p-u*14+Vector2.up*15,Vector2.up,12,3,tint);
            }
            for(int i=0;i<5;i++) {
                var p=new Vector2(edge,-52+i*70);
                float local=age-7.6f-i*1.88f;
                float shine=StampPhase(local,0,2);
                float leap=StampPhase(age,20.8f+i*.85f,19);
                Vector2 dir=UnitTurn(u,-side*(i-2)*.148f);
                var label=p+dir*(35+leap*(267+i*16));
                float scale=1-StampPhase(leap,.45f,.55f);
                if(scale<=0) continue;
                if(leap>0) {
                    PaperRay(p,dir,(label-p).magnitude,16*scale,tint);
                    PaperRay(p,dir,(label-p).magnitude,9*scale,Ink);
                    FlyTicket(label,UnitTurn(u,side*leap*4),scale,Ink,tint,true);
                } else {
                    Disk(label,27,Ink,2);
                    Disk(label,22,local<0?Indigo:tint,2);
                    if(shine>0) {
                        Disk(label,17,Ink,2);
                        Glint(label,16+28*(1-shine));
                    }
                }
            }
        }

        public void TicketArt(int stub,float age,int color)
        {
            var kind=TurnTable.Kind(stub);
            for(int side=-1;side<=1;side+=2) {
                switch(kind) {
                    case Surprise.Lucky: PrizeFan(side,age); break;
                    case Surprise.Unlucky: CancelMarks(side,age); break;
                    case Surprise.Odd: ReversePasses(side,age); break;
                    case Surprise.Black: NightRip(side,age,color); break;
                }
            }
        }
    }
}
